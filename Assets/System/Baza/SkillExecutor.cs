using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Diagnostics;
using Random = UnityEngine.Random;

public class SkillExecutor : MonoBehaviour
{
    public static SkillExecutor instance;
    public static event Action<RObj, UiLoopVideo> BasicAttackVideoStarted;
    public static event Action<RObj, RObj, int> AssassinUltimateHit;
    [SerializeField] private GameObject mageUltimateLaser;
    internal const string StageSummonSkill = "summon_zombie1";
    // charVideo_cult_boss's attack forms the chain wheel around frame 24 at 24 fps.
    private const float CultistChainImpactTime = 1f;
    internal const string CultistChainWheelSkill = "cultist_chain_wheel";
    private const string WarriorUltimate = "ult_warrior";
    private const string AssassinUltimate = "ult_thief";
    // The four blade passes span frames 32 through 54 of assasin_ult at 24 fps.
    private const int AssassinHits = 4;
    private const float AssassinFirstHitTime = 32f / 24f;
    private const float AssassinHitInterval = (54f - 32f) / (24f * (AssassinHits - 1));
    // Laser attack starts emitting at .3s, with two .1s particle bursts per damage hit.
    private const int MageLaserHits = 5;
    private const float MageLaserStartDelay = .3f;
    private const float MageLaserHitInterval = .2f;
    private const float WarriorSpinDistance = .8f;
    private const int WarriorSpinStartFrame = 21;
    private const int WarriorSpinEndFrame = 57;
    // Hammer sweep on each turn of charVideo_armoured's ult clip.
    private static readonly int[] WarriorSpinHitFrames = { 23, 32, 42, 51 };
    public event Func<RObj, string, bool> StageEnemySummon;

    public Transform summonPos1;
    public Transform summonPos2;

    public Transform targetersRoot;
    public Targeter curTargeter;

    public PathChecker movePath;

    public static float timeWait = 0.5f;
    public static bool rotateTowards = false;
    
    private void Awake()
    {
        instance = this;
        EventManager.SUB("use_skill", SubExecute);
    }

    public static Dictionary<string, int> mapFilter = new Dictionary<string, int>
    {
        { "any", -1 },
        { "lowest", 0 },
        { "highest", 1 },
    };

    //my_side wave
    public List<RObj> GetAllTargets(RObj who, RObj skl, string meta1 = "", string meta2 = "", List<string> metas = null,
        Vector3 overPos = default, List<RObj> except = null)
    {
        List<RObj> targets = new List<RObj>();
        foreach (var v1 in MainStates.instance.allMetas)
        {
            var v = v1.Value;
            if (meta1 != "" && !v.META_TAGS.Contains(meta1)) continue;
            if (meta2 != "" && !v.META_TAGS.Contains(meta2)) continue;
            if (except != null && except.Contains(v)) continue;
            if (v.GetPar("immortal") > 0) continue;

            float d = 0;
            if (overPos == default)
                d = MainStates.instance.GetDistance(who, v, out float dd);
            else
                d = MainStates.instance.GetDistance(overPos, v, out float dd);

            if (d > skl.GetPar("range")) continue;

            targets.Add(v);
        }

        targets = GetTargets(who, targets, "filter_target", "x", (int)skl.GetPar("target"), overPos);
        targets = GetTargets(who, targets, "filter_self", "x", (int)skl.GetPar("filter_self"), overPos);
        targets = GetTargets(who, targets, "filter_val", "range", (int)skl.GetPar("filter_range"), overPos);
        targets = GetTargets(who, targets, "filter_ratio_val", "health", (int)skl.GetPar("filter_hp"), overPos);
        targets = GetTargets(who, targets, "filter_val", "attack", (int)skl.GetPar("filter_atk"), overPos);

        return targets;
    }

    public List<RObj> GetTargets(RObj who, List<RObj> targets, string filterName, string filterPar, int filterVal,
        Vector3 overPos = default)
    {
        if (filterVal == -1) return targets;

        if (filterName == "filter_target")
        {
            if (filterVal == 0)
            {
                return targets.FindAll(x => x.tags[0] != who.tags[0]);
            }
            else if (filterVal == 2)
            {
                return targets;
            }
            else
            {
                return targets.FindAll(x => x.tags[0] == who.tags[0]);
            }
        }

        if (filterPar == "range")
        {
            if (filterVal == 0)
            {
                if (overPos == default)
                    targets = targets.OrderBy(x => MainStates.instance.GetDistance(who, x, out float dd)).ToList();
                else
                    targets = targets.OrderBy(x => MainStates.instance.GetDistance(overPos, x, out float dd)).ToList();
            }
            else
            {
                if (overPos == default)
                    targets = targets.OrderBy(x => 10000 - MainStates.instance.GetDistance(who, x, out float dd))
                        .ToList();
                else
                    targets = targets.OrderBy(x => 10000 - MainStates.instance.GetDistance(overPos, x, out float dd))
                        .ToList();
            }

            return targets;
        }

        if (filterName == "filter_self")
        {
            if (filterVal == 1)
            {
                targets.Remove(who);
            }

            return targets;
        }

        if (filterName == "filter_ratio_val")
        {
            if (filterVal == 1)
            {
                targets = targets.OrderBy(x => 1 - x.GetPar(filterPar) / x.GetPar("max_" + filterPar)).ToList();
            }
            else
            {
                targets = targets.OrderBy(x => x.GetPar(filterPar) / x.GetPar("max_" + filterPar)).ToList();
            }

            return targets;
        }

        if (filterName == "filter_val")
        {
            if (filterVal == 1)
            {
                targets = targets.OrderBy(x => 10000 - x.GetPar(filterPar)).ToList();
            }
            else
            {
                targets = targets.OrderBy(x => x.GetPar(filterPar)).ToList();
            }

            return targets;
        }

        return new List<RObj>();
    }

    public ExecReso ExecuteSkill(RObj who, string skl, RObj target, Dictionary<string, float> addPars = null)
    {
        var h0 = DatabaseAll.instance.CreateProjectile(who, skl, Vector3.zero, false, false, addPars: addPars);
        return ExecuteSkill(who, h0, target, addPars: addPars);
    }

    public void SubExecute(ArgPass e)
    {
        ExecuteSkill(e.who, e.what, null);
        //nea, manual dt
        //MainStates.instance.HandleCds(1, e.who);
        
    }

    public ExecReso ExecuteSkill(RObj who, RObj skl, RObj target = null, Vector3 overPos = default, bool overCd = false,
        List<RObj> except = null, Bon change = null, bool useSame = false,
        string reqTag = "", Dictionary<string, float> addPars = null)
    {
        float d = 1e+10f;
        bool playBasicAttackVfx = overPos == default && IsBasicAttackForVfx(who, skl);
        //cur weapon skill ?
        skl = who.GetSKillReplace(skl);

        if (skl.dbObj.ID == StageSummonSkill)
            return ExecuteStageSummon(who, skl, overCd);

        if (RumbleSkills.Handles(skl.dbObj.ID))
            return RumbleSkills.Execute(this, who, skl, target, overPos, overCd, except, reqTag, addPars);

        var targ = GetAllTargets(who, skl, reqTag, "", null, overPos, except);
        if (targ.Count == 0) return ExecReso.NO_TARGETS;
        else
        {
            if (!targ.Contains(target))
                target = targ[0];
            else
            {
                targ.Remove(target);
                targ.Insert(0, target);
            }
        }

        if (target == null)
        {
            target = MainStates.instance.GetClosestEnemy(who, out d, reqTag: reqTag);
        }
        else
        {
            var vec = target.Position - (overPos == default ? who.Position : overPos);
            if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.coord_mode_xy) > 0) vec.z = 0;
            if (overPos == default)
                d = MainStates.instance.GetDistance(who, target, out float dd);
            else
                d = MainStates.instance.GetDistance(overPos, target, out float dd);
        }

        if (d > skl.GetPar("range")) return ExecReso.NO_TARGETS;
        if (targ.Count == 0) return ExecReso.NO_TARGETS;
        float mr1 = (1 + who.GetPar("mana_reduction") / 100.0f);
        if (who.GetPar("mana") < skl.GetPar("manacost") * mr1 && !overCd) return ExecReso.NO_MANA;

        if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.req_line_sight) > 0)
        {
            RaycastHit2D h;
            if (overPos == default)
                h = Physics2D.Raycast(who.Position, target.Position - who.Position, skl.GetPar("range"),
                    1 << LayerMask.NameToLayer("Nopass"));
            else
                h = Physics2D.Raycast(overPos, target.Position - overPos, skl.GetPar("range"),
                    1 << LayerMask.NameToLayer("Nopass"));

            if (h.collider != null)
            {
                return ExecReso.NO_SIGHT;
            }
        }

        if (overPos == default && IsDarkHeroUltimate(skl.dbObj.ID))
            return ExecuteDarkHeroUltimate(who, skl, targ, overCd, reqTag, except);

        var ll = ResourceHolder.instance.GetMeSkillEtc(who.dbObj, skl.dbObj.ID);
        int projSpawnType = 0;
        bool isEmpty = false;
        if (ll == null || ll.proj == null || ll.proj.name.ToLower().IndexOf("empty") >= 0)
            isEmpty = true;

        var jj = skl.GetPar("target");
        //who main player ? self effect ?
        int spellType = 0;
        
        if (ll == null && (who.RID == "second_main" || who.RID == "main_player") && jj == 1)
        {
            var kk = Instantiate(ResourceHolder.instance.effSelf);
            //find head
            kk.transform.position = who.Position + new Vector3(0, 2, 0);
            kk.SetActive(true);
            kk.transform.GetChild(0).GetComponent<SpriteRenderer>().sprite = ResourceHolder.instance.skills[skl.dbObj.ID];
            //sprite bounds
            Vector2 size = kk.transform.GetChild(0).GetComponent<SpriteRenderer>().bounds.size;
            if (size.x > 1)
                kk.transform.localScale /= size.x;

            if (MainStates.isCameraFace) kk.transform.forward = Camera.main.transform.forward;
            
            spellType = 1;
            Destroy(kk, 2);
        }

        if (ll == null && jj == 0)
        {
            var dmgType = skl.GetPar("dmg_type");
            ll = new SkillEtc();
            var slashes = ResourceHolder.instance.defaultSlashes;
            if (!slashes.TryGetValue((int)dmgType, out var defaultSlash))
                slashes.TryGetValue(0, out defaultSlash);
            ll.projHit = defaultSlash;
            ll.conds.Add("_any");
            ll.conds.Add(skl.dbObj.ID);
            ll.angle = 45;
            ResourceHolder.instance.skillEffects.Add(ll);
        }

        if (ll != null)
        {
            projSpawnType = ll.projSpawnType;
        }
        
        if (ll != null && ll.effSelf != null)
        {
            var kk = Instantiate(ll.effSelf);
            kk.transform.position = who.Position;
            Destroy(kk, 1);
        }
        
        bool isVideoCharacter = who.visMain.GetComponent<UiLoopVideo>() != null;
        bool useNaprig = overPos == default && UsesNaprig(skl);
        bool cultistChain = overPos == default && MainStates.instance.inBattle && who.dbID == "cultist_boss" &&
            (skl.dbObj.ID == CultistChainWheelSkill || skl.dbObj.ID == "basic_aoe");
        var attackVideo = overPos == default ? GetProjectileAttackVideo(who, ll, cultistChain) : null;
        cultistChain &= attackVideo != null;
        float projectileDelay = cultistChain ? CultistChainImpactTime : ll != null ? Mathf.Max(0, ll.projDelay) : 0;
        if (!isVideoCharacter && target != who && overPos == default)
            who.SetScale(target.Position.x > who.Position.x);
        
        //animation attack
        if (overPos == default && !useNaprig)
        {
            if (skl.dbObj.pars["anim_type"] > 0)
                DoCustom(who, skl, targ[0]);
            else if (who.visuals.TryGetValue("animator", out var animator))
                animator.GetComponentInChildren<XDanimator>().SetState("attack");
            UnitActionTracker.WatchAnimation(who);
        }

        if (ll != null && ll.angle == 45) spellType = 2;
            
        
        int p = (int)skl.GetPar("proj_amount");
        float dt = skl.GetPar("dt");
        float ft = skl.GetPar("first");

        if (overPos == default)
        {
            float mr =  (1 + who.GetPar("mana_reduction")/100.0f);
            var h0 = who.GetPar("mana_siphon");
            if (h0 > 0)
            {
                var roll = Random.Range(0, 100);
                if (roll > h0)
                {
                    who.ChangePar("mana", -skl.GetPar("manacost")*mr);
                }
                else
                {
                    //we dont use mana !!!
                }
            }
            else
            {
                who.ChangePar("mana", -skl.GetPar("manacost")*mr);
            }
        }

        // Canvas video characters face sideways; a 3D yaw turns their canvas edge-on.
        if (rotateTowards && targ[0].tags[0] != "player" && !isVideoCharacter)
        {
            var vv = targ[0].Position - who.Position;
            vv.y = 0;
            who.main.transform.forward = vv;
        }
        
        void LaunchProjectiles()
        {
            if (who.main == null || !who.main.activeInHierarchy || (useNaprig && who.GetPar("health") <= 0)) return;
            if (cultistChain)
            {
                if (!IsUltimateParticipantActive(who) || !MainStates.instance.inBattle) return;
                SoundManager.instance.PlayAny(skl.dbObj.ID);
                foreach (var hero in GetCultistChainTargets(skl, who.main.transform.position, reqTag, except))
                    if (IsUltimateParticipantActive(hero)) MainStates.instance.DealDamage(hero, skl);
                return;
            }
            if (overPos == default) SoundManager.instance.PlayAny(skl.dbObj.ID, spellType);
            var videoOrigin = GetProjectileVideoOrigin(attackVideo, ll);
            if (skl.dbObj.spawn != "")
            {
                var gg = Instantiate(ResourceHolder.instance.skillsWorld[skl.dbObj.spawn], who.main.transform);
                gg.GetComponent<SkillBehavior>().SetTarget(targ[0]);
            }
            else
            {
                for (int i = 0; i < Mathf.Min(targ.Count, skl.GetPar("targets")); i++)
                {
                    var projectileTarget = targ[i];
                    if (projectileTarget?.main == null || !projectileTarget.main.activeInHierarchy) continue;

                    for (int j = 0; j < p; j++)
                    {
                        UnitActionTracker.Schedule(who, () =>
                        {
                        if (who.main == null || !who.main.activeInHierarchy) return;
                        RObj ro = null;
                        if (!useSame)
                        {
                            ro = DatabaseAll.instance.CreateProjectile(who, skl.dbObj.ID, overPos == default ? Vector3.zero : overPos - who.Position, addPars:addPars);
                            //ro = skl.Clone();
                            //?
                            var tt = who.visMain.transform.Find("legs");
                            var tt1 = who.visMain.transform.Find("head");
                            var hh = who.GetScale();
                            ro.main.transform.position = (tt.position + tt1.position) / 2 + new Vector3(hh * 0.2f, 0, 0);

                            if (projSpawnType == 1)
                            {
                                ro.main.transform.position =
                                    (tt.position + targ[0].main.transform.position)/2 + new Vector3(0, 4, 0);
                            }
                            if (videoOrigin.HasValue) PlaceProjectileAtVideoOrigin(ro, videoOrigin.Value);
                            //
                            ro.Position = ro.main.transform.position;
                            ro.AddViz("coll");
                        }
                        else
                        {
                            ro = skl;
                        }

                        UnitActionTracker.WatchProjectile(who, ro.main);
                        if (change != null)
                            ro.ChangePar(change.Key, change.Value);

                        if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.use_exact_target) == 1 && ft == 0)
                            ro.exact = target;

                        // These melee clips depict the impact itself. Resolve it on the cue using
                        // the normal collision handler, without adding projectile flight time.
                        if (useNaprig && ll != null && ll.syncProjectileToAttackVideo &&
                            ro.visuals.TryGetValue("coll", out var collision) && collision != null &&
                            collision.TryGetComponent<XDcoll>(out var hit) &&
                            ro.main.TryGetComponent<ObjHolder>(out var projectileHolder) &&
                            projectileTarget.main.TryGetComponent<ObjHolder>(out var targetHolder))
                        {
                            ro.main.SetActive(false);
                            try { hit.Do(projectileHolder, targetHolder); }
                            finally { if (ro.main != null) Destroy(ro.main); }
                            return;
                        }
                    
                        if (ro.dbObj.ID == "put")
                        {
                            ro.main.transform.position = who.Position + new Vector3(0,0.5f,0);
                            ro.Position = ro.main.transform.position;
                            if (who.attachables.Count > 0)
                            {
                                for (int o = who.attachables.Count - 1; o >= 0; o--)
                                {
                                    who.attachables[o].parent = ro.main.transform;
                                    ro.attachables.Add(who.attachables[o]);
                                }
                                who.attachables.Clear();
                            }
                        }

                        float yy = useNaprig || attackVideo != null ? 0f : timeWait;
                        if (!useNaprig && attackVideo == null && isEmpty) yy -= 0.3f;

                        if (ro.dbObj.ID == "move") yy = 0;
                    
                        ro.main.SetActive(false);
                        UnitActionTracker.Schedule(who, () =>
                        {
                            if (ro.main != null) ro.main.SetActive(true);
                        }, yy);
                    
                        UnitActionTracker.Schedule(who, () =>
                        {
                            if (ro.main == null || projectileTarget.main == null || !projectileTarget.main.activeInHierarchy)
                            {
                                if (ro.main != null) Destroy(ro.main);
                                return;
                            }
                            Transform tt_1 = null;
                            Transform tt_2 = null;
                        
                            if (projectileTarget.visMain == null)
                            {
                                tt_1 = ro.main.transform;
                                tt_2 = ro.main.transform;
                            }
                            else
                            {
                                tt_1 = projectileTarget.visMain.transform.Find("legs");
                                tt_2 = projectileTarget.visMain.transform.Find("head");
                            }

                            if (tt_1 == null) tt_1 = projectileTarget.visMain.transform;
                            if (tt_2 == null) tt_2 = projectileTarget.visMain.transform;
                        
                        
                            UtilsControl.Instance.MoveTo(ro.main.transform, skl.GetPar("speed"),
                                (tt_1.position + tt_2.position) / 2,
                                () =>
                                {
                                    //Debug.Log("NYAM");
                                    ro.RemoveViz("coll");
                                    if (ro.GetPar("aoe") > 0)
                                    {
                                        Explode(ro);
                                    }
                                    else
                                    {
                                        if (ro.exact == who)
                                        {
                                            MainStates.instance.DealDamage(who, ro);
                                        }

                                        Destroy(ro.main);
                                    }

                                }, null, dltTime:yy);
                        }, 0);
                        }, dt * (float)j);


                    }

                }
            }
        }
        if (useNaprig)
        {
            var attackTarget = target;
            MainStates.instance.DoNaprig(who, target, () =>
            {
                PlayNaprigAttack(who, skl, attackTarget);
                ScheduleAttackProjectiles(who, attackVideo, LaunchProjectiles, projectileDelay, playBasicAttackVfx);
            });
        }
        else ScheduleAttackProjectiles(who, attackVideo, LaunchProjectiles, projectileDelay, playBasicAttackVfx);

        if (overPos == default)
            skl.SetPar("cd", skl.GetPar("cooldown"));
        
        var affected = targ.GetRange(0, Mathf.Min(targ.Count, Mathf.Max(1, (int)skl.GetPar("targets"))));
        if (cultistChain)
        {
            var center = who.main.transform.position;
            if (useNaprig)
                center = Vector3.LerpUnclamped(center, target.Position,
                    ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.naprig_prc));
            affected = GetCultistChainTargets(skl, center, reqTag, except);
        }
        EventManager.INV("skill_casted", new ArgPass
        {
            who = who,
            who2 = skl,
            what1 = overPos == default ? "primary" : "secondary",
            whats = affected
        });
        
        return ExecReso.OK;
    }

    private static List<RObj> GetCultistChainTargets(RObj skill, Vector3 center, string reqTag, List<RObj> except)
    {
        var state = MainStates.instance;
        float radius = skill.GetPar("aoe");
        var targets = state.GetMines(string.IsNullOrEmpty(reqTag) ? "sword" : reqTag);
        targets.RemoveAll(hero => !IsUltimateParticipantActive(hero) || !state.awaitUnits.ContainsKey(hero.RID) ||
            (except != null && except.Contains(hero)) || hero.GetPar("immortal") > 0 ||
            state.GetDistance(center, hero, out _) > radius);
        return targets;
    }

    internal static bool IsDarkHeroUltimate(string id) =>
        id == AssassinUltimate || id == WarriorUltimate || id == "ult_mage" ||
        (id != null && id.StartsWith("ult_cast_", StringComparison.Ordinal));

    internal static (int Count, bool SplitsDamage, bool IsAreaSweep) GetSkillHitPattern(RObj skill)
    {
        return skill.dbObj.ID switch
        {
            AssassinUltimate => (AssassinHits, true, false),
            "ult_mage" => (MageLaserHits, true, false),
            WarriorUltimate => (WarriorSpinHitFrames.Length, false, true),
            _ => (string.IsNullOrEmpty(skill.dbObj.spawn) ? Mathf.Max(1, (int)skill.GetPar("proj_amount")) : 1, false, false)
        };
    }

    private static bool IsUltimateParticipantActive(RObj unit) =>
        unit?.main != null && unit.main.activeInHierarchy && unit.GetPar("health") > 0;

    private ExecReso ExecuteDarkHeroUltimate(RObj caster, RObj skill, List<RObj> targets, bool overCd,
        string reqTag, List<RObj> except)
    {
        if (!IsUltimateParticipantActive(caster) || (!overCd && skill.GetPar("cd") > 0) ||
            caster.visMain == null || !caster.visMain.TryGetComponent<UiLoopVideo>(out var video) ||
            !video.isActiveAndEnabled || !video.HasAnimation("ult")) return ExecReso.NO_TARGETS;

        targets.RemoveAll(target => !IsUltimateParticipantActive(target));
        if (targets.Count == 0) return ExecReso.NO_TARGETS;
        var approachTarget = targets[0];
        bool spinning = skill.dbObj.ID == WarriorUltimate;
        if (spinning)
            targets = GetWarriorSpinTargets(caster, reqTag, except);
        else
        {
            int count = Mathf.Min(targets.Count, Mathf.Max(1, (int)skill.GetPar("targets")));
            targets = targets.GetRange(0, count);
        }

        float manaCost = skill.GetPar("manacost") * (1 + caster.GetPar("mana_reduction") / 100f);
        if (manaCost > 0) caster.ChangePar("mana", -manaCost);
        skill.SetPar("cd", skill.GetPar("cooldown"));

        var animator = caster.visuals.TryGetValue("animator", out var view) && view != null
            ? view.GetComponentInChildren<XDanimator>() : null;
        bool approach = UsesNaprig(skill);
        void StartUltimate()
        {
            if (animator != null) animator.SetState("ult", autoIdle: false);
            if (spinning)
            {
                video.PlayFrameSynced("ult");
                StartCoroutine(PlayWarriorSpin(caster, skill, video, animator, reqTag, except));
            }
            else
            {
                video.Play("ult");
                StartCoroutine(PlayDarkHeroUltimate(caster, skill, targets, video, animator, approach));
            }
        }
        if (approach) MainStates.instance.DoNaprig(caster, approachTarget, StartUltimate, attackAnimation: "ult");
        else StartUltimate();
        EventManager.INV("skill_casted", new ArgPass { who = caster, who2 = skill, what1 = "primary", whats = targets });
        return ExecReso.OK;
    }

    private static List<RObj> GetWarriorSpinTargets(RObj caster, string reqTag, List<RObj> except)
    {
        var battleTag = string.IsNullOrEmpty(reqTag) ? "sword" : reqTag;
        return MainStates.instance.allMetas.Values.Where(target =>
            IsUltimateParticipantActive(target) && target.it == ItemType.monster &&
            target.META_TAGS.Contains(battleTag) && target.tags.Count > 0 && target.tags[0] != caster.tags[0] &&
            target.GetPar("immortal") <= 0 && (except == null || !except.Contains(target))).ToList();
    }

    private static Vector3 WarriorSpinPosition(Vector3 start, long frame)
    {
        float progress = Mathf.InverseLerp(WarriorSpinStartFrame, WarriorSpinEndFrame, frame);
        return start + Vector3.right * (WarriorSpinDistance * Mathf.SmoothStep(0f, 1f, progress));
    }

    private IEnumerator PlayWarriorSpin(RObj caster, RObj skill, UiLoopVideo video, XDanimator animator,
        string reqTag, List<RObj> except)
    {
        using var action = UnitActionTracker.Begin(caster);
        Vector3 start = caster.main.transform.position;
        float deadline = Time.unscaledTime + video.GetAnimationDuration("ult") + 5f;
        int nextHit = 0;
        while (IsUltimateParticipantActive(caster) && video != null && video.isActiveAndEnabled &&
               Time.unscaledTime < deadline)
        {
            if (animator != null && animator.prevState != "ult") yield break;
            if (video.TryGetAnimationFrame("ult", out long frame))
            {
                while (nextHit < WarriorSpinHitFrames.Length && frame >= WarriorSpinHitFrames[nextHit])
                {
                    Vector3 hitPosition = WarriorSpinPosition(start, WarriorSpinHitFrames[nextHit++]);
                    caster.main.transform.position = caster.Position = hitPosition;
                    foreach (var target in GetWarriorSpinTargets(caster, reqTag, except))
                    {
                        if (!IsUltimateParticipantActive(target)) continue;
                        MainStates.instance.DealDamage(target, skill);
                        if (!IsUltimateParticipantActive(caster)) yield break;
                    }
                }

                caster.main.transform.position = caster.Position = WarriorSpinPosition(start, frame);
            }
            if (video.IsAnimationFinished("ult")) yield break;
            yield return null;
        }
    }

    private IEnumerator PlayDarkHeroUltimate(RObj caster, RObj skill, List<RObj> targets,
        UiLoopVideo video, XDanimator animator, bool approach)
    {
        using var action = UnitActionTracker.Begin(caster);
        bool assassin = skill.dbObj.ID == AssassinUltimate;
        float impactTime = assassin ? AssassinFirstHitTime : Mathf.Max(0, skill.GetPar("ult_impact_ms")) / 1000f;
        float deadline = Time.unscaledTime + video.GetAnimationDuration("ult") + 5f;
        bool mage = skill.dbObj.ID == "ult_mage";
        int hitCount = GetSkillHitPattern(skill).Count;
        bool castStarted = false;
        bool damageStarted = false;
        float damageAt = float.PositiveInfinity;
        while (IsUltimateParticipantActive(caster) && video != null && video.isActiveAndEnabled)
        {
            if (animator != null && animator.prevState != "ult") yield break;
            bool finished = video.IsAnimationFinished("ult") || Time.unscaledTime >= deadline;
            if (!castStarted && (finished || video.HasReachedAnimationTime("ult", impactTime)))
            {
                castStarted = true;
                damageAt = Time.time + (mage ? MageLaserStartDelay : 0f);
                if (mage)
                    foreach (var target in targets)
                        if (IsUltimateParticipantActive(target)) SpawnMageUltimateLaser(target);
            }
            if (!damageStarted && Time.time >= damageAt)
            {
                damageStarted = true;
                foreach (var target in targets)
                {
                    if (!IsUltimateParticipantActive(target)) continue;
                    if (mage) MainStates.instance.DealDamage(target, skill, hitCount, MageLaserHitInterval);
                    else if (assassin)
                        MainStates.instance.DealDamage(target, skill, hitCount, AssassinHitInterval,
                            (victim, index) => AssassinUltimateHit?.Invoke(caster, victim, index));
                    else MainStates.instance.DealDamage(target, skill);
                }
            }
            if (finished && damageStarted)
            {
                if (!approach)
                {
                    if (animator != null) animator.SetState("idle");
                    else video.Play("idle");
                }
                yield break;
            }
            yield return null;
        }
    }

    private void SpawnMageUltimateLaser(RObj target)
    {
        if (mageUltimateLaser == null) return;
        var head = target.visMain != null ? target.visMain.transform.Find("head") : null;
        var position = head != null ? head.position : target.main.transform.position + Vector3.up * 2f;
        position.y = -1.33f;
        var effect = Instantiate(mageUltimateLaser, position, Quaternion.Euler(0f, 90f, 0f));
        var canvas = target.visMain != null ? target.visMain.GetComponentInParent<Canvas>() : null;
        if (canvas != null)
            foreach (var renderer in effect.GetComponentsInChildren<ParticleSystemRenderer>())
            {
                renderer.sortingLayerID = canvas.sortingLayerID;
                renderer.sortingOrder = canvas.sortingOrder + 1;
            }
        Destroy(effect, 2f);
    }

    private ExecReso ExecuteStageSummon(RObj caster, RObj skill, bool overCd)
    {
        if (MainStates.instance?.inBattle != true || (!overCd && skill.GetPar("cd") > 0) ||
            skill.dbObj.extraPars.Count == 0) return ExecReso.NO_TARGETS;
        float manaCost = skill.GetPar("manacost") * (1 + caster.GetPar("mana_reduction") / 100f);
        if (!overCd && caster.GetPar("mana") < manaCost) return ExecReso.NO_MANA;
        if (StageEnemySummon?.Invoke(caster, skill.dbObj.extraPars[0].Key) != true) return ExecReso.NO_TARGETS;
        StartCoroutine(PlayStageSummonCast(caster));

        skill.SetPar("cd", skill.GetPar("cooldown"));
        if (manaCost > 0) caster.ChangePar("mana", -manaCost);
        EventManager.INV("skill_casted", new ArgPass { who = caster, who2 = skill, whats = new List<RObj> { caster } });
        return ExecReso.OK;
    }

    private IEnumerator PlayStageSummonCast(RObj caster)
    {
        if (caster.visMain == null || !caster.visMain.TryGetComponent<UiLoopVideo>(out var video) ||
            !video.isActiveAndEnabled || !video.HasAnimation("ult")) yield break;

        using var action = UnitActionTracker.Begin(caster);
        var animator = caster.visuals.TryGetValue("animator", out var view) && view != null
            ? view.GetComponentInChildren<XDanimator>() : null;
        if (animator != null) animator.SetState("ult", autoIdle: false);
        video.Play("ult");

        float deadline = Time.unscaledTime + video.GetAnimationDuration("ult") + 5f;
        while (IsUltimateParticipantActive(caster) && video != null && video.isActiveAndEnabled)
        {
            if (animator != null && animator.prevState != "ult") yield break;
            if (video.IsAnimationFinished("ult") || Time.unscaledTime >= deadline)
            {
                if (animator != null) animator.SetState("idle");
                else video.Play("idle");
                yield break;
            }

            yield return null;
        }
    }

    private bool reqAction = false;
    public RObj lastWho;
    public RObj lastSkl;
    
    public void CastSkill(RObj who, RObj skl, RObj target = null, string skill = "")
    {
        if (skill != "")
        {
            skl = DatabaseAll.instance.CreateProjectile(who, skill, Vector3.zero, false, false);
            skl.SetPar("cd", 0);
        }
        
        if (MainStates.instance.InIteration && UnitActionTracker.For(who)?.Busy == true) return;
        if (skl.GetPar("cd") > 0) return;
        if (who.GetPar("mana") < skl.GetPar("manacost")) return;
        
        lastSkl = skl;
        lastWho = who;

        var actReq = skl.GetPar("action_req") > 0;
        if (MainStates.instance.awaitUnits.ContainsKey(who.RID) && !actReq)
        {
            MainStates.instance.awaitUnits[who.RID]--;
        }
        
        //?
        var ss = skl.dbObj.extraPars;
        if (ss.Count > 0 && skl.GetPar("req2") < 1 && skl.dbObj.ID != StageSummonSkill)
        {
            CastUniqueSkill(who, skl, target);
            return;
        }

        if (skl.GetPar("action_req") > 0)
        {
            //?
            //DatabaseAll.instance.CreateOnlyVizual(skl, who.main.transform.position);
            
            curTargeter = GetTargeter(skl.dbObj.ID);
            curTargeter.gameObject.SetActive(true);
            
            reqAction = true;
            return;
        }
        else
        {
            ExecuteSkill(who, skl, target);
        }
        
    }

    public Targeter GetTargeter(string sklName)
    {
        for (int i = 0; i < targetersRoot.childCount; i++)
        {
            if (targetersRoot.GetChild(i).name == sklName)
            {
                return targetersRoot.GetChild(i).GetComponent<Targeter>();
            }
        }

        return targetersRoot.GetChild(0).GetComponent<Targeter>();
    }
    
    public void CastUniqueSkill(RObj who, RObj skl, RObj target = null)
    {
        if (skl.GetPar("cd") > 0) return;
        
        if (skl.dbObj.ID == "podkrep")
        {
            WaveSpawner.instance.DoSpawnAny(skl.dbObj.extraPars, "player", summonPos1, summonPos2, true, Vector3.zero, Vector3.zero);
            skl.SetPar("cd", skl.GetPar("cooldown"));
            SoundManager.instance.PlayAny(skl.dbObj.ID);
            EventManager.INV("skill_casted", new ArgPass
            {
                who = who, who2 = skl, whats = new List<RObj> { who }
            });
            return;
        }
        else if (skl.dbObj.ID.IndexOf("summon") >= 0)
        {
            RObj trg = who;
            if (skl.dbObj.second != "") trg = MainStates.instance.all[skl.dbObj.second]; 
            WaveSpawner.instance.DoSpawnAny(skl.dbObj.extraPars, "player", null, null, true, trg.Position - new Vector3(1,1,0), trg.Position + new Vector3(1,1,0), isSummon:true);
            skl.SetPar("cd", skl.GetPar("cooldown"));
            SoundManager.instance.PlayAny(skl.dbObj.ID);
            EventManager.INV("skill_casted", new ArgPass
            {
                who = who, who2 = skl, whats = new List<RObj> { trg }
            });
            return;
        }
        
        
    }

    public void Explode(RObj skl, RObj exact = null, RObj extraTarget = null)
    {
        var dd = GetTargetsInRange(skl, skl.GetPar("aoe"), exact);
        
        if (extraTarget != null && !dd.Contains(extraTarget))
            dd.Add(extraTarget);
        
        foreach (var d in dd)
        {
            MainStates.instance.DealDamage(d, skl);
        }
        SoundManager.instance.PlayAny(skl.dbObj.ID + "_expl");
        Destroy(skl.main);
    }

    public List<RObj> GetTargetsInRange(RObj skl, float range, RObj other = null)
    {
        List<RObj> targets = new List<RObj>();
        var aoe = skl.GetPar("aoe");
        //combats or all ?
        foreach (var v1 in MainStates.instance.combats)
        {
            var v = v1;
            if (v.it != ItemType.monster) continue;
            var d = MainStates.instance.GetDistance(v, other == null ? skl : other, out float dd);
            if (d > aoe) continue;

            if (skl.GetPar("target") == 2)
            {
                targets.Add(v);    
            }
            else if (v.tags[0] == skl.owner.tags[0] && (skl.GetPar("target") == 1 || skl.dbObj.pars["target"] == 1))
            {
                targets.Add(v);
            }
            else if (v.tags[0] != skl.owner.tags[0] && (skl.GetPar("target") == 0 || skl.dbObj.pars["target"] == 0))
            {
                targets.Add(v);
            }
        }
        
        return targets;
    }

    public void CancelAction()
    {
        if (curTargeter != null) curTargeter.Deactivate();
        reqAction = false;
        MainStates.instance.HideRange();
    }

    public void Update()
    {
        if (lastSkl != null && lastSkl.dbObj.ID == "move")
        {
            if (movePath) movePath.gameObject.SetActive(true);
        }
        else
        {
            if (movePath) movePath.gameObject.SetActive(false);
        }
        
        if (!reqAction) return;
        if (Input.GetMouseButtonDown(1))
        {
            if (reqAction)
            {
                curTargeter.Deactivate();
                reqAction = false;
                MainStates.instance.HideRange();
                return;
            }
        }

        if (reqAction)
        {
            Vector3 pos = Vector3.zero;
            
            if (MainStates.is3D)
            {
                var ray = Camera.main.ScreenPointToRay(Input.mousePosition);
                var h = Physics.Raycast(ray, out RaycastHit hit, 100, 1<< LayerMask.NameToLayer("Earth"));
                pos = hit.point;
            }            
            else if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.coord_mode_xy) > 0)
            {
                pos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                pos.z = -0.1f;
            }


            curTargeter.MouseMoved(pos);
        }
        
        if (Input.GetMouseButtonDown(0) && !curTargeter.handleExec)
        {
            if (UtilsControl.IsPointerOverUIElement()) return;
            if (curTargeter.reqFind && curTargeter.find == null && !MainStates.instance.freeTargeting) return;
            
            if (reqAction)
            {
                var pos = UtilsControl.GetMousePoint();
                curTargeter.Deactivate();
                reqAction = false;
                
                MainStates.instance.HideRange();
                
                //?
                if (MainStates.instance.awaitUnits.ContainsKey(lastWho.RID))
                {
                    MainStates.instance.awaitUnits[lastWho.RID]--;
                }

                if (MainStates.instance.freeTargeting)
                {
                    //pos stays from mouse cast
                    if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.coord_mode_xy) > 0)
                        pos.z = 0;
                    else
                        pos.y = 0.3f;
                }
                else if (lastSkl.GetPar("aoe") == 0)
                {
                    if (curTargeter.find == null)
                    {
                        var gg = MainStates.instance.GetClosestEnemy(lastWho, out var df, fromPos: pos);
                        pos = gg.Position;
                        lastSkl.exact = gg;
                    }
                    else
                    {
                        var gg = curTargeter.find;
                        pos = gg.Position;
                        lastSkl.exact = gg;
                    }
                }
                else if (curTargeter.find != null)
                {
                    lastSkl.exact = curTargeter.find;
                }
                
                int p = (int)lastSkl.GetPar("proj_amount");
                float dt = lastSkl.GetPar("dt");
                float ft = lastSkl.GetPar("first");
                float da = lastSkl.GetPar("angle")* Mathf.Deg2Rad;;
                
                string savedSkl = lastSkl.dbObj.ID;
                
                
                
                var tmpSkl = lastSkl;
                //if (!tmpSkl.HasVis("coll")) tmpSkl.AddViz("coll");       
                
                var ll = ResourceHolder.instance.GetMeSkillEtc(lastWho.dbObj, lastSkl.dbObj.ID);
                if (ll != null && ll.effSelf != null)
                {
                    var kk = Instantiate(ll.effSelf);
                    kk.transform.position = lastWho.Position;
                    Destroy(kk, 1);
                }
                

                
                var projectileOwner = lastWho;
                var projectileSkill = lastSkl;
                var projectileTarget = curTargeter.find;
                bool playBasicAttackVfx = IsBasicAttackForVfx(projectileOwner, projectileSkill);
                bool freeTargeting = MainStates.instance.freeTargeting;
                bool useTargetedNaprig = UsesNaprig(projectileSkill);
                var attackVideo = GetProjectileAttackVideo(projectileOwner, ll);
                float projectileDelay = ll != null ? Mathf.Max(0, ll.projDelay) : 0;
                void LaunchTargetedProjectiles()
                {
                    if (projectileOwner.main == null || !projectileOwner.main.activeInHierarchy ||
                        (useTargetedNaprig && projectileOwner.GetPar("health") <= 0)) return;
                    var videoOrigin = GetProjectileVideoOrigin(attackVideo, ll);
                    SoundManager.instance.PlayAny(savedSkl);
                    if (projectileSkill.dbObj.spawn != "")
                    {
                        var gg = Instantiate(ResourceHolder.instance.skillsWorld[projectileSkill.dbObj.spawn], projectileOwner.main.transform);
                        if (freeTargeting)
                            gg.GetComponent<SkillBehavior>().SetTarget(pos);
                        else gg.GetComponent<SkillBehavior>().SetTarget(projectileTarget);
                    }
                    else
                    {
                        for (int j = 0; j < p; j++)
                        {
                            UnitActionTracker.Schedule(projectileOwner, () =>
                            {
                                if (projectileOwner.main == null || !projectileOwner.main.activeInHierarchy ||
                                    (useTargetedNaprig && projectileOwner.GetPar("health") <= 0)) return;
                                var ro = DatabaseAll.instance.CreateProjectile(
                                    projectileOwner,
                                    savedSkl, Vector3.zero);
                                if (videoOrigin.HasValue)
                                    PlaceProjectileAtVideoOrigin(ro, videoOrigin.Value);
                                else if (useTargetedNaprig && projectileOwner.visMain != null)
                                {
                                    var legs = projectileOwner.visMain.transform.Find("legs");
                                    var head = projectileOwner.visMain.transform.Find("head");
                                    ro.main.transform.position = legs != null && head != null
                                        ? (legs.position + head.position) * 0.5f : projectileOwner.main.transform.position;
                                    ro.Position = ro.main.transform.position;
                                }
                                UnitActionTracker.WatchProjectile(projectileOwner, ro.main);
                                ro.AddViz("coll#scale:0.2");

                                if (ro.dbObj.ID == "put")
                                {
                                    ro.main.transform.position = projectileOwner.Position + new Vector3(0,0.5f,0);
                                    ro.Position = ro.main.transform.position;
                                    if (projectileOwner.attachables.Count > 0)
                                    {
                                        for (int o = projectileOwner.attachables.Count - 1; o >= 0; o--)
                                        {
                                            projectileOwner.attachables[o].parent = ro.main.transform;
                                            ro.attachables.Add(projectileOwner.attachables[o]);
                                        }
                                        projectileOwner.attachables.Clear();
                                    }
                                }
                            
                                if (projectileSkill.exact != null)
                                    ro.exact = projectileSkill.exact;
                                ro.trg = pos;
                                Vector3 ep = pos + new Vector3(0, MainStates.instance.LIFT_PROJ, 0);
                                if (da > 0)
                                {
                                    var vec = pos + new Vector3(0, MainStates.instance.LIFT_PROJ, 0) - ro.Position;
                                    Vector3 rotatedVector = Quaternion.Euler(0, 0, Random.Range(-da, da)) * vec;
                                    ep = ro.Position + rotatedVector;
                                }

                                UtilsControl.Instance.MoveTo(ro.main.transform, ro.GetPar("speed"),
                                    ep,
                                    () =>
                                    {
                                        ro.RemoveViz("coll");
                                        Explode(ro);
                                        if (ro.effect != null)
                                        {
                                            var go = Instantiate(ro.effect);
                                            go.transform.position = ep; //ro.main.transform.position;
                                            go.transform.Rotate(0,0, ro.angle);
                                            Destroy(go, 1);
                                            ro.RemoveViz("vis_main");
                                        }

                                        //
                                        if (ro.dbObj.ID == "move")
                                        {
                                            if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.mode_manhattan) > 0 
                                                || ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.mode_isometric) > 0
                                                ||  ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.mode_hex) > 0)
                                            {
                                                var savedOwner = ro.owner;
                                                var savedPos = ro.main.transform.position;
                                                UtilsControl.Instance.MoveToMany(savedOwner.main.transform, 10, UtilsControl.ConvertPath(movePath.lastPath), 0,
                                                    () =>
                                                    {
                                                        savedOwner.Position = savedPos;
                                                        savedOwner.AdjustPosition();
                                                        if (savedOwner == MainStates.instance.mainPlayer)
                                                        {
                                                            EventManager.INV("main_move", new ArgPass { pos = savedPos });
                                                        }
                                                    }, () =>
                                                    {
                                                        savedOwner.Position = savedOwner.main.transform.position;
                                                        savedOwner.AdjustPosition();
                                                    });
                                            }
                                            else
                                            {
                                                var savedOwner = ro.owner;
                                                var savedPos = ro.main.transform.position;
                                                var bn = PositionSetter.instance.GetClosestPos(savedPos);
                                                savedOwner.ref_pos_x = bn.Item1;
                                                savedOwner.ref_pos_y = bn.Item2;

                                                UtilsControl.Instance.MoveTo(ro.owner.main.transform,
                                                    ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.global_move), ro.main.transform.position,
                                                    () =>
                                                    {
                                                        savedOwner.Position = savedPos;
                                                        savedOwner.AdjustPosition();
                                                        if (savedOwner == MainStates.instance.mainPlayer)
                                                        {
                                                            EventManager.INV("main_move", new ArgPass { pos = savedPos });
                                                        }

                                                    }, null, useRight: false);                                            
                                            }

                                        
                                        
                                        }
                                        else if (ro.dbObj.ID == "teleport")
                                        {
                                            ro.owner.main.transform.position = ro.main.transform.position;
                                            ro.owner.Position = ro.main.transform.position;
                                            ro.owner.AdjustPosition();
                                            if (ro.owner == MainStates.instance.mainPlayer)
                                            {
                                                EventManager.INV("main_move", new ArgPass { pos = ro.owner.Position });
                                            }
                                        }
                                        else if (ro.dbObj.ID == "put")
                                        {
                                            foreach (var v in ro.attachables)
                                            {
                                                v.parent = null;
                                                v.GetComponentInChildren<XDpick>().picked = false;
                                                v.GetComponentInChildren<XDpick>().EnableCollider();
                                            
                                                var kk = v.GetComponent<ObjHolder>();
                                                kk.enabled = true;
                                                kk.obj.Position = v.position;
                                                kk.obj.AdjustPosition();
                                                var tt = v.GetComponent<MoveDir>();
                                                if (tt != null) tt.enabled = true;
                                            }
                                        }
                                        else if (ro.dbObj.ID.IndexOf("summon") >= 0)
                                        {
                                            var gg = WaveSpawner.instance.DoSpawnAny(ro.dbObj.extraPars, "player", null,
                                                null, false,
                                                ro.Position, ro.Position, true);
                                            foreach (var v in gg)
                                            {
                                                v.AdjustPosition();
                                            }
                                            //action_req ? or mark them as summon ?
                                        }

                                    }, null, travelType: (TravelType)ro.GetPar("travel"));
                            }, dt * (float)j);



                        }
                    }

                }
                if (useTargetedNaprig)
                {
                    MainStates.instance.DoNaprig(projectileOwner, pos + new Vector3(0, MainStates.instance.LIFT_PROJ, 0), () =>
                    {
                        PlayNaprigAttack(projectileOwner, projectileSkill, projectileSkill.exact);
                        ScheduleAttackProjectiles(projectileOwner, attackVideo, LaunchTargetedProjectiles, projectileDelay, playBasicAttackVfx);
                    });
                }
                else
                {
                    if (attackVideo != null &&
                        projectileOwner.visuals.TryGetValue("animator", out var attackAnimator) && attackAnimator != null)
                        attackAnimator.GetComponentInChildren<XDanimator>()?.SetState("attack");
                    ScheduleAttackProjectiles(projectileOwner, attackVideo, LaunchTargetedProjectiles, projectileDelay, playBasicAttackVfx);
                }

                lastSkl.SetPar("cd", lastSkl.GetPar("cooldown"));
                lastWho.ChangePar("mana", -lastSkl.GetPar("manacost")); 
                
                lastSkl = null;
                EventManager.INV("skill_casted", new ArgPass
                {
                    who = projectileOwner,
                    who2 = projectileSkill,
                    pos = pos,
                    whats = projectileSkill.exact != null ? new List<RObj> { projectileSkill.exact } :
                        projectileTarget != null ? new List<RObj> { projectileTarget } : new List<RObj>()
                });
                EventManager.INV("casted", new ArgPass{what = savedSkl});                
                
                
            }
        }
    }

    private static UiLoopVideo GetProjectileAttackVideo(RObj who, SkillEtc effect, bool forceSync = false)
    {
        var video = (forceSync || (effect != null && effect.syncProjectileToAttackVideo)) && who.visMain != null
            ? who.visMain.GetComponent<UiLoopVideo>() : null;
        return video != null && video.isActiveAndEnabled && video.HasAnimation("attack") ? video : null;
    }

    private static Vector3? GetProjectileVideoOrigin(UiLoopVideo video, SkillEtc effect)
    {
        if (video != null && effect.projectileOriginUV != Vector2.zero &&
            video.TryGetComponent<UiVideoAspect>(out var aspect) &&
            aspect.TryGetWorldPoint(effect.projectileOriginUV, out var point))
            return point;
        return null;
    }

    private static void PlaceProjectileAtVideoOrigin(RObj projectile, Vector3 origin)
    {
        projectile.main.transform.position = origin;
        projectile.Position = origin;
        // Align the visible emitter too: effect prefabs can carry a local placement offset.
        if (projectile.visuals.TryGetValue("vis_main", out var effect) && effect != null)
            effect.transform.localPosition = Vector3.zero;
    }

    private static bool IsBasicAttackForVfx(RObj who, RObj skill) =>
        BasicAttackVideoStarted != null && who.GetBasicSkill()?.dbID == skill.dbID;

    private void ScheduleAttackProjectiles(RObj who, UiLoopVideo video, Action launch, float delay, bool playBasicVfx)
    {
        if (video != null)
        {
            video.PlayFrameSyncedAttack();
            StartCoroutine(WaitForAttackRelease(who, video, launch, delay));
        }
        else
            UnitActionTracker.Schedule(who, launch, delay);

        if (playBasicVfx && BasicAttackVideoStarted != null && MainStates.instance.inBattle &&
            who.visMain != null &&
            who.visMain.TryGetComponent<UiLoopVideo>(out var playback) && playback.isActiveAndEnabled)
            BasicAttackVideoStarted.Invoke(who, playback);
    }

    private static IEnumerator WaitForAttackRelease(RObj who, UiLoopVideo video, Action launch, float delay)
    {
        using (UnitActionTracker.Begin(who))
        {
            float deadline = Time.realtimeSinceStartup + video.GetAnimationDuration("attack") + 5f;
            while (who.main != null && who.main.activeInHierarchy && who.GetPar("health") > 0 &&
                   video != null && video.isActiveAndEnabled && Time.realtimeSinceStartup < deadline)
            {
                if (video.HasReachedAnimationTime("attack", delay))
                {
                    launch();
                    yield break;
                }
                yield return null;
            }
        }
    }

    public static bool UsesNaprig(RObj skill) =>
        skill.dbObj.ID == "ult_warrior" || skill.dbObj.ID == AssassinUltimate ||
        (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.use_naprig) == 1 &&
         (skill.dbObj.ID == "basic_melee" || skill.dbObj.ID == CultistChainWheelSkill || skill.GetPar("use_naprig") > 0));

    private void PlayNaprigAttack(RObj who, RObj skill, RObj target)
    {
        if (skill.dbObj.pars["anim_type"] > 0 && target != null)
            DoCustom(who, skill, target);
        else if (who.visuals.TryGetValue("animator", out var animator) && animator != null)
            animator.GetComponentInChildren<XDanimator>()?.SetState("attack", autoIdle: false);
        UnitActionTracker.WatchAnimation(who);
    }

    public void DoCustom(RObj who, RObj skl, RObj targ)
    {
        if (targ?.main == null ||
            !who.visuals.TryGetValue("vis_main", out var casterVisual) || casterVisual == null) return;

        var slotter = casterVisual.GetComponentInChildren<Slotter>();
        if (slotter == null) return;

        var target = targ.main.transform;
        var point = target.position;
        if (targ.visuals.TryGetValue("vis_main", out var targetVisual) && targetVisual != null)
        {
            var body = targetVisual.transform;
            var head = body.Find("head");
            var legs = body.Find("legs");
            if (head != null && legs != null)
                point = (head.position + legs.position) * 0.5f;
            else
            {
                var renderer = body.GetComponentInChildren<Renderer>();
                point = renderer != null ? renderer.bounds.center : body.position;
            }
        }

        slotter.Strike(skl.dbObj.ID, target, point);
    }
}

public enum ExecReso
{
    NO_TARGETS = -1,
    NO_MANA = -2,
    OK = 0,
    NO_SIGHT = 3
}


