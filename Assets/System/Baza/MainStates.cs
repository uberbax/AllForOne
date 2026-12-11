using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using GameDevWare.Dynamic.Expressions.CSharp;
using Newtonsoft.Json;
using NUnit.Framework;
using RPGCharacterAnims.Lookups;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Diagnostics;
using Random = UnityEngine.Random;

public class MainStates : MonoBehaviour
{
    public List<GameObject> commonWindows = new List<GameObject>();
    
    
    public float visDistCheck = 10;
    public float vampDistCheck = 5;

    public MobileJoystick joystick;

    public static bool whenMoveMinionsMove = false;
    public static bool isMovingByControl = false;
    public static bool isCameraFace = false;
    public static bool is3D = false;
    public static bool castAndMove = true;
    
    [Header("Use Save")] 
    public bool useSave;
    
    [Header("Other")]
    public TextAsset rndNamesTxt;
    public string[] rndNames;
    public TMP_InputField nameField;
    
    public GameObject monthlyRewards;
    
    public int actSkillsLoIndex = 50;
    public int actSkillsHiIndex = 66;
    
    public int pasSkillsLoIndex = 70;
    public int pasSkillsHiIndex = 86;
    
    public int petsLoIndex = 100;
    public int petsHiIndex = 116;
    
    public int curSp = 0;
    public GameObject wall;
    public string tgBattle = "battle";
    public float SCENE_Z = -3;
    public float LIFT_PROJ = 0;
    public Camera otherCamera;
    public Transform cancelLine;
    public Transform lastCard;
    
    public GameObject UI_skillsAssign;
    
    public GameObject UI_inventory;
    public GameObject UI_inventorySell;
    public GameObject UI_descr;
    public GameObject UI_second;
    public GameObject UI_secondBuy;
    public GameObject UI_noMoney;
    public GameObject UI_skilChose;
    public GameObject UI_infoMon;
    public GameObject UI_infoItem;
    public GameObject UI_smalls;
    public GameObject UI_buildings;
    public GameObject UI_skills;
    public GameObject UI_charEq;
    public GameObject UI_heroRender;
    public GameObject UI_dynamikPrice;
    public GameObject UI_battleSelect;
    public GameObject UI_squadList;
    public GameObject UI_unitsPlaced;
    public GameObject UI_buildingInterface;
    public GameObject UI_win;
    
    public StringObjectDictionary GLOBAL_OBJECTS;
    public GameObject MAIN_GAME;
    
    public Transform dragLo;
    public Transform dragHi;
    public Transform dragZone;

    public GameObject highlight;
    public Transform availableMeRoot;
    public Transform availableEnemyRoot;
    public Transform enemySyncRoot;
    
    public Transform dropContainer;

    public RObj lastTooltip;
    public RObj curClick;
    public RObj curLoot;
    public RObj lastAllySelected;
    public RObj lastTargetSelected;
    public List<RObj> lastSkillsUsed = new List<RObj>();
    public int maxQuickSkills = 4;
    public GameObject lastBattleTrigger;
    
    public List<RObj> curSmalls;
    public Transform posClick;
    public bool isPaused;
    public bool inBattle;
    public int roundNum = 0;
        
    public List<WaveSpawner> spawners = new List<WaveSpawner>();
    public RObj mainPlayer => all["main_player"];

    public Dictionary<string, UnoQueTime> queTimes = new Dictionary<string, UnoQueTime>();
    
    public static Dictionary<string, float> slots = new Dictionary<string, float>()
    {
        { "none", -1},
        { "body", 0},
        { "weapon", 1},
        { "helmet", 2},
        { "boots", 3},
        { "amulet", 4},
        { "ring", 5},
        { "offhand", 6},
        { "trinket", 7},
        { "pet", 8},
        { "adorn", 9},
        { "belt", 10},
        
    };
    
    public static Dictionary<string, float> rarity = new Dictionary<string, float>()
    {
        { "common", 0},
        { "uncommon", 1},
        { "rare", 2},
        { "epic", 3},
        { "legendary", 4},
        { "mythic", 5}
    };
    
    public static Dictionary<string, float> subtypes = new Dictionary<string, float>()
    {
        { "weapon", 0},
        { "boots", 1},
        { "offhand", 2},
        { "shield", 3},
        { "head", 4},
        { "body", 5},
        { "ring", 6},
        { "amulet", 7},
        { "currency", 8},
        { "usable", 9},
        { "trinket", 10},
        { "adorn", 11},
        { "potion", 12},
        { "pet", 13},
        
        { "skill", 14},
        { "hero", 15},
        { "belt", 16},
        
        
        { "none", 100},
        
    };

    public static Dictionary<float, string> reverseDmgTypes = new Dictionary<float, string>();
    
    public static Dictionary<string, float> dmgTypes = new Dictionary<string, float>()
    {
        { "phys", 0},
        { "mag", 1},
        { "fire", 2},
        { "water", 3},
        { "earth", 4},
        { "light", 5},
        { "dark", 6},
        
        { "stun", 7},
        { "sleep", 8},
        { "holy", 9},
        
        
        
    };
    
    public static List<int> rarityShards = new List<int>
    {
        { 20},
        { 30},
        { 40},
        { 50},
        { 60},
        { 70}
    };

    public Dictionary<string, RObj> all = new Dictionary<string, RObj>();
    public Dictionary<string, RObj> allMons = new Dictionary<string, RObj>();
    //here we place meta
    public Dictionary<string, RObj> allMetas = new Dictionary<string, RObj>();
    
    
    public Dictionary<string, RObj> empties = new Dictionary<string, RObj>();
    public List<RObj> chests = new  List<RObj>();
    
    
    public List<RObj> combats = new List<RObj>();

    public static MainStates instance;
    public Transform root;
    public Transform respawnPoint;
    
    public PlayerData playerData;

    public Vector3 dlt = Vector3.zero;

    public GameObject[,] map;
    public Transform[,] mappingPositions;

    private List<float> expCurve = new List<float>{0,100,200,300,400,500,600,700,1000};

    public string curState = "none";


    //for shoot ?
    public bool freeTargeting = false;

    public long lastAutoRewardTime = 0;
    
    //params !!!
    public static bool lootTakeShowReward = false;
    public static bool disappearLootOnTake = false;
    public static bool allowAutoIterate = true;
    public static string metaCreateLevel = "";
    public static int maxMove = 1;
    public static Bon anyPickAdd = null;
    public static bool pickOverHead = false;
    public static bool skillBuyingBuff = true;

    public static bool manualDt = false;
    public static float manualTick = 1;
    public static bool summonNextPos = false;
    public static bool handleCDInNoBattle = true;
    
    public static List<(string, string)> overridesViz = null;

    internal bool GrantKillProgressionCurrencies { get; set; } = true;

    //battle_reward
    public Dictionary<string, List<Bon>> dropTables = new Dictionary<string, List<Bon>>();
    //last_boss
    //last_leg (last legendary item)
    public Dictionary<string, RObj> curObjs =  new Dictionary<string, RObj>();
    public Dictionary<string, List<RObj>> curObjsMany =  new Dictionary<string, List<RObj>>();
    //
    public Transform trashRoot;
    public static float inBattleScale = 1.0f;

    public void DoOpen(GameObject go)
    {
        var b = commonWindows.Find(x => x == go);
        GameObject rel = null;
        if (go.name.IndexOf("INVENTORY") >= 0) rel = commonWindows.Find(x => x.name.IndexOf("HERO_PAN") >= 0);
        
        if (b != null)
        {
            if (b.activeSelf)
            {
                b.SetActive(false);
                if (rel) rel.SetActive(false);
            }
            else
            {
                commonWindows.ForEach(x => x.SetActive(false));
                go.SetActive(true);
                if (rel) rel.SetActive(true);
            }
        }
        else
        {
            go.SetActive(true);
        }
    }
    
    public bool HasMain()
    {
        if (all.ContainsKey("main_player")) return true;
        return false;
    }

    public string ConvertPars(List<Bon> bons)
    {
        string res = "";
        for (int i = 0; i < bons.Count; i++)
        {
            res += bons[i].Key + ":" + bons[i].Value;
            if (i != bons.Count - 1) res += ",";
        }
        return res;
    }
    
    public Vector3 GetRndFree(Vector3 pos, float range)
    {
        if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.mode_manhattan) > 0)
        {
            var free = PositionSetter.instance.GetAllFreeSquares(pos, (int)range);
            var g = free[Random.Range(0, free.Count)];
            return PositionSetter.instance.floors[g.Item1, g.Item2].transform.position;
        }
        else
        {
            float r = Random.Range(0.5f, range);
            float al = Random.Range(0, 2 * Mathf.PI);
            Vector3 ans = pos;

            for (int i = 0; i < 10; i++)
            {
                if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.coord_mode_xy) > 0)
                {
                    ans = pos + new Vector3(r * MathF.Sin(al), r * Mathf.Cos(al), 0);
                }

                if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.coord_mode_xz) > 0)
                {
                    ans = pos + new Vector3(r * MathF.Sin(al), 0, r * Mathf.Cos(al));
                }
                
                bool isTouching = Physics2D.OverlapCircle(ans, 0.3f, 1 <<  LayerMask.NameToLayer("Nopass"));
                if (!isTouching) {
                    // The circle is NOT inside or touching any colliders in that layer
                    break;
                }
            }

            return ans;
        }
    }


    public void RandomizeName()
    {
        if (nameField != null)
            nameField.text = rndNames[Random.Range(0, rndNames.Length)];
    }

    public void AcceptName()
    {
        mainPlayer.nm = nameField.text;
    }

    public RObj FindClosestObj(RObj from, string id, bool isEnemy, bool isNeutral)
    {
        float dst = 1000;
        RObj ans = null;
        foreach (var v in combats)
        {
            if (v.dbObj.ID != id) continue;
            if (isNeutral && !v.tags.Contains("neutral")) continue;
            else
            {
                var g = CompareTags(v, from);
                if (g && isEnemy || !g && !isEnemy)
                {
                    continue;                
                }                
            }
            
            var h = GetDistance(from, v, out float d1);
            if (h < dst)
            {
                dst = h;
                ans = v;
            }

        }
        
        return ans;
    }
    
    public void PickDrop(RObj item)
    {
        LootRarityBeam.Remove(item);
        UtilsControl.Instance.MoveTo(item.main.transform, 20, dropContainer.position, () =>
        {
            AddItem(mainPlayer, item);
        }, null);
        
    }
    public void GetMeExpPars(RObj obj, out float rat, out float cr, out float cm, out float level)
    {
        float cur = obj.upgradePars.TryGetValue("exp", out float totalExp) ? Mathf.Max(0f, totalExp) : 0f;
        int l = -1;
        for (int i = 0; i < expCurve.Count; i++)
        {
            if (cur < expCurve[i])
            {
                l = i;
                break;
            }
        }

        if (l < 0)
        {
            level = expCurve.Count;
            rat = 1;
            cr = expCurve[(int)level-1];
            cm = expCurve[(int)level-1];
        }
        else
        {
            level = l;
            
            cr = cur - expCurve[l-1];
            cm = expCurve[l] - expCurve[l-1];
            
            rat = cr / cm;            
        }

    }
    private void Awake()
    {
        instance = this;
        EventManager.SUB("PARSE_ENDED", B);
        DragObject.onEndDragGlobal = OnEndDrag;
        EventManager.SUB("next_hero", NextHero);
        EventManager.SUB("battle_start", BattleStarted);
        EventManager.SUB("evt_adorn", EventAdorn);
        EventManager.SUB("switch_class", SwitchMainClass);
        EventManager.SUB("evt_unlock_class", UnlockClass);
        EventManager.SUB("manual_cast", SkillCasted);
        EventManager.SUB("chose_class", ChoseClass);
        EventManager.SUB("buy_fog", BuyFog);
        EventManager.SUB("join_unit", JoinUnit);
        
        
        
        if (rndNamesTxt != null)
            rndNames = rndNamesTxt.text.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
        

        if (trashRoot == null)
        {
            var g = new GameObject();
            g.name = "TrahsRoot";
            g.transform.parent = transform;
            g.transform.localPosition = Vector3.zero;
            trashRoot = g.transform;
        }
        
        EventManager.SUB("do_exchange", (x) =>
        {
            DelItems(u2.selfReward);
            AddItems(u1.selfReward);
        });
        
        dropTables.Add("battle_reward", new List<Bon>());
        
        //
        reverseDmgTypes.Clear();
        foreach (var v in dmgTypes)
        {
            reverseDmgTypes.Add(v.Value, v.Key);
        }
        
        RandomizeName();
        //
        for (int i = expCurve.Count; i < 200; i++)
        {
            expCurve.Add(i*1000);
        }
        
    }

    private void JoinUnit(ArgPass obj)
    {
        Debug.Log(obj.who);
        obj.who.SetPar("no_move", 0);
        PartyController.instance.party.Add(obj.who);

        AddItem(mainPlayer, obj.who);
        EquipSkills(mainPlayer, obj.who);
        
        obj.who.AddViz("follow2");
        obj.who.AddViz("hp");
        obj.who.AddMeta(metaCreateLevel);
        
        Destroy(obj.who.main);
    }

    [Header("Fog payment visuals")]
    [SerializeField, Min(.1f)] private float fogPaymentFlightDuration = .75f;
    [SerializeField, Min(0)] private float fogPaymentArcHeight = 1.5f;
    [SerializeField, Min(.01f)] private float fogPaymentIconSize = .6f;
    [SerializeField, Min(0)] private float fogPaymentLaunchInterval = .045f;
    [SerializeField, UnityEngine.Range(1, 100)] private int fogPaymentMaxIconsPerPrice = 24;

    private struct FogPaymentFlight
    {
        public SpriteRenderer visual;
        public Vector3 start;
        public float launchTime;
        public bool launched;
    }

    private void BuyFog(ArgPass obj)
    {
        if (!isActiveAndEnabled || obj == null || obj.go == null || obj.price == null ||
            mainPlayer == null || mainPlayer.main == null || ResourceHolder.instance == null) return;

        // These are payment visuals, not inventory objects or collectible drops.
        var icons = new List<Sprite>();
        foreach (var price in obj.price)
        {
            if (price == null || price.Value <= 0 || string.IsNullOrEmpty(price.Key)) continue;
            var icon = ResourceHolder.instance.GetIcon(price.Key);
            if (icon == null) continue;
            // Large costs are represented by a bounded stream, rather than thousands of objects.
            int count = Mathf.Min(price.Value, Mathf.Clamp(fogPaymentMaxIconsPerPrice, 1, 100));
            for (int i = 0; i < count; i++) icons.Add(icon);
        }
        if (icons.Count > 0)
            StartCoroutine(AnimateFogPayment(mainPlayer.main.transform, obj.go.transform, icons));
    }

    private IEnumerator AnimateFogPayment(Transform source, Transform target, List<Sprite> icons)
    {
        float duration = Mathf.Max(.1f, fogPaymentFlightDuration);
        float interval = Mathf.Max(0, fogPaymentLaunchInterval);
        float height = Mathf.Max(0, fogPaymentArcHeight);
        float size = Mathf.Max(.01f, fogPaymentIconSize);
        var root = new GameObject("Fog payment visuals");
        var flights = new FogPaymentFlight[icons.Count];
        var camera = Camera.main;
        // Also clean up if this host is disabled and Unity stops its coroutine.
        Destroy(root, duration + interval * (icons.Count - 1) + 1f);
        try
        {
            for (int i = 0; i < flights.Length; i++)
            {
                var visual = new GameObject("Fog payment " + i).AddComponent<SpriteRenderer>();
                visual.transform.SetParent(root.transform, false);
                visual.sprite = icons[i];
                visual.sortingOrder = 3100;
                float extent = Mathf.Max(icons[i].bounds.size.x, icons[i].bounds.size.y);
                visual.transform.localScale = Vector3.one * (size / Mathf.Max(.001f, extent));
                visual.enabled = false;
                flights[i] = new FogPaymentFlight { visual = visual, launchTime = interval * i };
            }

            float elapsed = 0;
            while (elapsed < duration + interval * (flights.Length - 1))
            {
                if (!isActiveAndEnabled || source == null || target == null || root == null) yield break;
                if (camera == null) camera = Camera.main;
                Vector3 up = camera != null ? camera.transform.up : Vector3.up;
                for (int i = 0; i < flights.Length; i++)
                {
                    var flight = flights[i];
                    if (flight.visual == null || elapsed < flight.launchTime) continue;
                    if (!flight.launched)
                    {
                        flight.start = source.position;
                        flight.launched = true;
                        flights[i] = flight;
                    }
                    float t = Mathf.Clamp01((elapsed - flight.launchTime) / duration);
                    flight.visual.enabled = t < 1;
                    var visualTransform = flight.visual.transform;
                    visualTransform.position = Vector3.Lerp(flight.start, target.position, t) +
                        up * (4f * height * t * (1f - t));
                    if (camera != null) visualTransform.rotation = camera.transform.rotation;
                }
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }
        finally
        {
            if (root != null) Destroy(root);
        }
    }

    private void ChoseClass(ArgPass e)
    {
        curObjs["cur_chosen"] = e.who;
    }

    private void SkillCasted(ArgPass obj)
    {
        //var g0 = obj.who.RID;
        //if (g0 != "second_main") return;
        
        var h = lastSkillsUsed.Find(x => x.dbObj.ID == obj.who.dbObj.ID);
        if (h != null)
        {
            if (h.RID != obj.who.RID)
            {
                lastSkillsUsed[lastSkillsUsed.IndexOf(h)] = obj.who;
            }
            return;
        }

        if (lastSkillsUsed.Count < maxQuickSkills)
        {
            lastSkillsUsed.Add(obj.who);
        }
        else
        {
            if (lastSkillsUsed[0].dbID == "basic_melee" || lastSkillsUsed[0].dbID == "basic_range" || lastSkillsUsed[0].dbID == "basic_magic")
                lastSkillsUsed.RemoveAt(1);
            else lastSkillsUsed.RemoveAt(0);
            lastSkillsUsed.Add(obj.who);
        }
        
    }

    private void EventAdorn(ArgPass obj)
    {
        //refill global
        var item = curObjsMany["last_item_info"][0];
        Adorn(item, obj.who);
        UIfiller.GlobalRefresh();
    }

    public void Adorn(RObj item, RObj adorn)
    {
        //it can be too many adorns ?
        item.adorments.Add(adorn);
        adorn.owner2 = item;
        adorn.owner2.RecalcPars();
    }

    private void BattleStarted(ArgPass obj)
    {
        TimeManager.instance.tm = 0;
        for (int i = 0; i < curSp; i++)
        {
            var v = spawners[i];
            v.spawnByCommand = false;
            v.IsDone = false;
            v.spawnAsBattle = true;
        }
        //lastSkills of SECOND_MAIN ?
        var y = GetCommandResult("GET_SKILLS_SELECT", "second_main");
        if (lastSkillsUsed.Count == 0)
        {
            for (int i = 0; i < maxQuickSkills; i++)
            {
                if (i >= y.Count) continue;
                lastSkillsUsed.Add(y[i]);
            }
        }
        else
        {
            var gk = all["second_main"];
            foreach (var v in lastSkillsUsed)
            {
                v.owner = gk;
            }
        }
    }

    public void NextHero(ArgPass b)
    {
        RObj kk = lastAllySelected == null ? mainPlayer : lastAllySelected;
        int l = -1;
        var cc1 = combats.FindAll(x => x.tags.Contains("player"));
        for (int i = 0; i < cc1.Count; i++)
            if (cc1[i] == kk)
                l = i;
        
        l = (l+1)%cc1.Count;
        lastAllySelected = cc1[l];
        UI_charEq.GetComponent<UIfiller>().OnEnable();
        UI_heroRender.GetComponent<UIfiller>().OnEnable();
        UI_inventory.GetComponent<UIfiller>().OnEnable();
        UI_skills.GetComponent<UIfiller>().OnEnable();
        
    }

    public void OnEndDrag(Transform t, Vector3 dlt)
    {
        if (TryMarketDrop(t, dlt)) return;

        UIfiller gf = null;
        Transform gs = null;
        float dst = 1e+10f;
        foreach (var v in UIfiller.instances)
        {
            if (!v.gameObject.activeInHierarchy) continue;
            
            if (v.slots.Count > 0)
            {
                for (int i = 0; i < v.slots.Count; i++)
                {
                    var kk = v.slots[i].position - t.position - dlt;
                    kk.z = 0;
                    if (kk.magnitude < dst)
                    {
                        dst = kk.magnitude;
                        gf = v;
                        gs = v.slots[i];
                    }
                }    
            }

            //if (gf != null) break;

            if (v.root != null)
            {
                for (int i = 0; i < v.root.childCount; i++)
                {
                    var kk = v.root.GetChild(i).position - t.position - dlt;
                    kk.z = 0;
                    if (kk.magnitude < dst)
                    {
                        dst = kk.magnitude;
                        gf = v;
                        gs = v.root.GetChild(i);
                    }
                }
            }
            
            //if (gf != null) break;

        }
        
        //Debug.Log(dst + gs.name);
        if (dst > 70) return;
        //filler is compatible
        var tf = t.GetComponent<ObjHolder>().filler;
        var ti = t.GetComponent<ObjHolder>().obj;
        int iver = gs.GetSiblingIndex();
        if (tf == gf && (ti == null || iver == ti.index))
        {
            tf.OnEnable();
            return;
        }
        if (tf.compatibility != gf.compatibility) return;
        if (gf.from != null && gf.fillFunc.Split(',').Contains("buy")) return;


        var d = gs.GetComponent<UnoSlot>();
        if (ti == null || (d != null && !MatchesEquipmentSlot(ti, d))) return;

        // The destination inventory can replace ti.owner during the move.
        bool fromEquipment = tf.command == "GET_ITEMS_BY_SLOTS";
        var sourceOwner = fromEquipment ? GetEquipmentOwner(tf) : ti.owner;
        var previousWearer = ti.upgradePars.TryGetValue("used_slot", out float usedSlot) && usedSlot >= 0
            ? sourceOwner
            : null;

        if (fromEquipment)
        {
            if (!sourceOwner.inventory.Remove(ti)) return;
        }
        else
        {
            GetCommandResult(tf.command, tf.param, tf.transform, "del", ti);
        }

        if (d != null)
        {
            var wearer = GetEquipmentOwner(gf);

            if (previousWearer != wearer)
                previousWearer?.RecalcPars();

            if (gf.command != "GET_ITEMS_BY_SLOTS")
                GetCommandResult(gf.command, gf.param, gf.transform, "add", ti);

            Equip(wearer, ti);
        }
        else
        {
            ti.index = iver;
            GetCommandResult(gf.command, gf.param, gf.transform, "add", ti, !tf.ignoreInvAny);
            ti.SetPar("used_slot", -1);

            if (previousWearer != null)
            {
                previousWearer.RecalcPars();
                EventManager.INV("equip_change", new ArgPass{});
            }
        }

        UI_skills.GetComponent<UIfiller>().OnEnable();

        
        tf.OnEnable();
        if (tf != gf) gf.OnEnable();

        if (UI_inventory.activeSelf)
        {
            UI_inventory.GetComponent<UIfiller>().OnEnable();
        }
    }

    private bool TryMarketDrop(Transform dragged, Vector3 offset)
    {
        var holder = dragged.GetComponent<ObjHolder>();
        var source = holder != null ? holder.filler : null;
        if (source == null || holder.obj == null) return false;

        var market = FindMarketRoot(source.transform);
        if (market == null) return false;

        bool fromShop = IsMarketShop(source);
        foreach (var target in UIfiller.instances)
        {
            if (target == source || !target.isActiveAndEnabled || !target.transform.IsChildOf(market))
                continue;

            bool toShop = IsMarketShop(target);
            if (fromShop == toShop || target.command != "GET_ITEMS" ||
                (!toShop && (target.from != null || target.findRobj)))
                continue;

            var scroll = target.GetComponentInParent<UnityEngine.UI.ScrollRect>();
            var rect = scroll != null && scroll.viewport != null ? scroll.viewport : target.transform as RectTransform;
            var canvas = target.GetComponentInParent<Canvas>();
            var camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            if (rect == null || !RectTransformUtility.RectangleContainsScreenPoint(rect, dragged.position + offset, camera))
                continue;

            if (source.compatibility == target.compatibility)
                TradeMarketSlot(holder.obj, fromShop ? source : target, fromShop);

            source.OnEnable();
            target.OnEnable();
            return true;
        }

        // Shop goods must never fall through to the unpaid inventory transfer.
        return fromShop;
    }

    private static Transform FindMarketRoot(Transform current)
    {
        while (current != null && current.name != "MARKET")
            current = current.parent;
        return current;
    }

    private static bool IsMarketShop(UIfiller filler) =>
        filler.from != null && filler.fillFunc.Split(',').Contains("buy");

    private void TradeMarketClick(RObj item, UIfiller source)
    {
        if (item?.dbObj == null || !source.isActiveAndEnabled || source.command != "GET_ITEMS") return;
        var market = FindMarketRoot(source.transform);
        if (market == null) return;

        bool buying = IsMarketShop(source);
        if (!buying && (source.from != null || source.findRobj)) return;
        var shop = buying ? source : UIfiller.instances.FirstOrDefault(filler =>
            filler.isActiveAndEnabled && filler.transform.IsChildOf(market) &&
            filler.command == "GET_ITEMS" && filler.compatibility == source.compatibility && IsMarketShop(filler));
        if (shop != null)
            TradeMarketSlot(item, shop, buying);
    }

    private void TradeMarketSlot(RObj item, UIfiller shop, bool buying)
    {
        var merchant = shop.from.spawnedUnit;
        var player = lastAllySelected ?? mainPlayer;
        if (merchant == null || player == null || player == merchant) return;
        TradeMarketItem(item, buying ? merchant : player, buying ? player : merchant, buying);
    }

    private bool TradeMarketItem(RObj item, RObj seller, RObj buyer, bool buying)
    {
        if (!buying && item.dbObj?.ID == "gold") return false;

        int amount = (int)item.GetPar("amount");
        int count = Mathf.Max(1, (int)item.GetPar("count_sell"));
        if (!seller.inventory.Contains(item) || amount < count) return false;

        var price = UpgradeSystem.instance.GetPrice(item, buying ? "buy" : "sell");
        if (price == null || price.Any(cost => cost.Value < 0)) return false;
        if (buying && !HaveAmount(price))
        {
            if (UI_noMoney != null) UI_noMoney.SetActive(true);
            return false;
        }

        // Prepare a split before changing currency or stock. Equipment keeps its instance.
        var moved = item;
        if (count < amount)
        {
            moved = item.Clone();
            moved.RID = item.dbObj.ID + "_" + Guid.NewGuid().ToString("N");
            moved.SetPar("amount", count);
        }

        if (buying) DelItems(price);
        if (count == amount)
            seller.inventory.Remove(item);
        else
            item.ChangePar("amount", -count);

        bool wasEquipped = moved.GetPar("used_slot") >= 0;
        moved.SetPar("used_slot", -1);
        AddItem(buyer, moved);
        if (!buying) AddItems(price);
        if (wasEquipped)
        {
            seller.RecalcPars();
            EventManager.INV("equip_change", new ArgPass{});
        }

        if (buying)
        {
            OnBuy(moved);
            DarkQuestList.Complete(DarkQuestList.Purchase);
        }
        Save();
        SoundManager.instance?.PlayAny("shop_buy");
        return true;
    }


    internal static bool MatchesEquipmentSlot(RObj item, UnoSlot slot)
    {
        return item?.dbObj != null && item.dbObj.pars.TryGetValue("slot", out var slotNumber) &&
               slot.eqNum == slotNumber;
    }

    private RObj GetEquipmentOwner(UIfiller filler)
    {
        if (curObjs.TryGetValue("cur_hero", out var hero) && hero != null)
            return hero;

        if (filler != null && filler.from != null) return filler.from.spawnedUnit;
        return (filler != null && filler.findRobj ? filler.GetComponentInParent<ObjHolder>()?.obj : null)
            ?? lastAllySelected ?? mainPlayer;
    }

    public void B(ArgPass evt)
    {
        foreach (var v in ConfigLoader.Instance.allDynamic)
        {
            if (v.Value.subscribe != "x" && v.Value.subscribe != "")
            {
                EventManager.SUB(v.Value.subscribe, (x) =>
                {
                    if (v.Value.filterNum == -1 || v.Value.filterNum != -1 && x.num == v.Value.filterNum)
                        ExecuteDone(v.Value);
                });
            }
        }
    }

    public void CreateLevelAtPos(int x, int y, string level)
    {
        PositionSetter.instance.ClearWalls();
        var a = ConfigLoader.Instance.levels[level];
        int curSp = 0;
        int u = 0;
        for (int i = 0; i < a.n; i++)
        {
            for (int j = 0; j < a.m; j++)
            {
                if (a.map[i][j].pars[0] == "x") continue;
                
                if (a.map[i][j].pars[0] == "1")
                {
                    var e = Instantiate(wall, PositionSetter.instance.wallRoot);
                    e.transform.position = PositionSetter.instance.floors[x + a.n - i - 1,y + j].transform.position;
                    PositionSetter.instance.walls[x + a.n - i - 1, y + j] = e.transform;
                }
                else if (a.map[i][j].pars[0] == "s")
                {
                    spawners[curSp].AssignBattle(a.map[i][j].pars[1]);
                    spawners[curSp].transform.position = PositionSetter.instance.floors[x + a.n - i - 1,y + j].transform.position;
                    curSp++;
                    
                }
                else
                {
                    var jj = PositionSetter.instance.floors[x + a.n - i - 1, y + j].transform;
                    var gg = a.map[i][j].pars;
                    var ll = WaveSpawner.instance.DoSpawnAny(new List<Bon> { new Bon { Key = gg[0], Value = 1 } }, "enemy",
                        null, null, false, jj.position, jj.position);

                    if (metaCreateLevel != "")
                    {
                        for (int h = 0; h < ll.Count; h++)
                        {
                            ll[h].AddMeta(metaCreateLevel);
                        }
                    }
                }
                
            }
        }
        
        this.curSp = curSp;
    }
    
    public void ReplaceObj(RObj who, string newId)
    {
        if (who.dbObj.ID == newId) return;
        who.RemoveViz("vis_main");
        var f = DatabaseAll.instance.heroes[newId];
        who.dbObj = f;
        var ee = Instantiate(ResourceHolder.instance.monsters[newId], who.main.transform);
        who.visuals.Add("vis_main", ee);
    }

    public bool HaveAmount(List<Bon> what)
    {
        bool res = true;
        foreach (var v in what)
        {
            var g = GetItemsCount(v.Key);
            if (g < v.Value)
            {
                return false;
            }
        }

        return res;
    }

    public List<Bon> GetDiffItems(List<Bon> what)
    {
        List<Bon> res = new List<Bon>();
        foreach (var v in what)
        {
            var g = new Bon();
            g.Key = v.Key;
            g.Value = v.Value;
            var h = GetItemsCount(g.Key);
            g.Value -= h;
            res.Add(g);
        }

        return res;
    }

    public static int[] RandomPermutation(int n)
    {
        int[] result = new int[n];

        for (int i = 0; i < n; i++)
            result[i] = i;

        for (int i = n - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);

            (result[i], result[j]) = (result[j], result[i]);
        }

        return result;
    }
    
    public bool HaveDynamic(string id)
    {
        return (playerData.dynTaken.Contains(id));
    }

    public void DelItems(List<Bon> what, RObj who = null)
    {
        List<RObj> a = new List<RObj>();
        if (who == null)
            a = all["main_player"].inventory;
        else
            a = who.inventory;
        
        List<RObj> toDelete = new List<RObj>();
        foreach (var v in what)
        {
            var hh = a.Find(x => x.dbObj.ID == v.Key);
            if (hh != null)
            {
                hh.ChangePar("amount", -v.Value, true);
                if (hh.GetPar("amount") <= 0)
                    toDelete.Add(hh);
            }
        }
        
        foreach (var v in toDelete)
            a.Remove(v);
    }

    public void Buy(List<Bon> reqs, Action onFail, Action onSuccess)
    {
        if (HaveAmount(reqs))
        {
            DelItems(reqs);
            if (onSuccess != null) onSuccess();
        }
        else
        {
            if (onFail != null) onFail();
        }
    }

    public string CalculateValue(string dynamicID)
    {
        string calculated = dynamicID;
        var c1 = dynamicID.IndexOf("{");
        var c2 = dynamicID.IndexOf("}");
        string other = dynamicID.Substring(c2 + 1);
        if (c1 >= 0)
        {
            var str  = dynamicID.Substring(c1+1, c2 - c1 - 1);
            //it can be also not a stat
            var c3 = str.IndexOf(".");
            if (c3 >= 0)
            {
                var  str2 = str.Substring(0, c3);
                str = str.Substring(c3 + 1);
                if (str2 == "meta")
                {
                    str = ConfigLoader.GetMetaParamValue(str).ToString();
                }
                
                calculated = dynamicID.Substring(0, c1) + str + other;
            }
            else
            {
                var p = ModelStatistics.instance.GetStatValue(str);
                calculated = dynamicID.Substring(0, c1) + p + other;
            }
        }
        
        c1 = calculated.IndexOf("{");
        if (c1 >= 0) calculated = CalculateValue(calculated);
        
        return calculated;
    }

    public float CalculateValueFloat(string dynamicID)
    {
        var ss = CalculateValue(dynamicID);
        var f = CSharpExpression.Evaluate<float>(ss);

        return f;
    }

    public void AcquireAnySkill(RObj who, string sklName, bool passive = false)
    {
        if (sklName.IndexOf("pass_") >= 0 || passive)
        {
            AcquirePasSkill(who, sklName);
        }
        else
        {
            AcquireActSkill(who, sklName);
        }
    }

    public UIfiller u1;
    public UIfiller u2;
    public GameObject UI_exchange;
    public void TryExchange(List<Bon> price)
    {
        var f = GetDiffItems(price);
        u1.selfReward = f;
        var f1 = GetConvertPrice(f);
        u2.selfReward = f1;
        UI_exchange.SetActive(true);
    }

    public List<Bon> GetConvertPrice(List<Bon> what)
    {
        List<Bon> res = new List<Bon>();
        foreach (var v in what)
        {
            var d = DatabaseAll.instance.GetDBItemByID(v.Key);
            foreach (var v1 in d.price)
            {
                res.Add(new Bon{Key = v1.Key, Value = v1.Value * Mathf.Abs(v.Value)});
            }
        }
        
        return res;
    }
    
    public void AcquireActSkill(RObj who, string sklName)
    {
        var tt = sklName[sklName.Length - 1];
        if (tt >= '0' && tt <= '9')
        {
            var sklName1 = UtilsControl.GetPrev(sklName);
            var g = who.actSkills.Find(x => x.dbObj.ID == sklName1);
            if (g != null)
            {
                who.actSkills.Remove(g);
            }
        }
        //
        var h0 = DatabaseAll.instance.CreateProjectile(who, sklName, Vector3.zero, false, false); 
        who.actSkills.Add(h0);
    }
    
    public void AcquirePasSkill(RObj who, string sklName)
    {
        var tt = sklName[sklName.Length - 1];
        if (tt >= '0' && tt <= '9')
        {
            var sklName1 = sklName.Substring(0, sklName.Length - 1);
            var g = who.buffs.Find(x => x.dbObj.ID == sklName1);
            if (g != null)
            {
                who.buffs.Remove(g);
            }
        }
        //
        var h0 = DatabaseAll.instance.CreateProjectile(who, sklName, Vector3.zero, false, false); 
        who.buffs.Add(h0);
    }

    public void CheckDynamicsCreate(RObj who)
    {
        //something is completely wrong
        //for (int i = 0; i < playerData.dynTaken.Count; i++)
        foreach (var vv in playerData.dynTaken)
        {
            //thwbbb ???
            if (vv == "") continue;
            if (!ConfigLoader.Instance.allDynamic.ContainsKey(vv)) continue;
            
            var s = ConfigLoader.Instance.allDynamic[vv];
            if (s.create.IndexOf("create") < 0) continue;

            var ss = s.create.Substring(7);
            if (who.dbObj != null && ss == who.dbObj.ID)
            {
                ExecuteDone(s, true, who);
            }
            else if (ss == who.RID)
            {
                ExecuteDone(s, true, who);
            }
        }
    }

    public List<Bon> GetInventoryBon(RObj mon)
    {
        List<Bon> res = new List<Bon>();
        foreach (var v in mon.inventory)
        {
            if (v.shardID != "")
            {
                res.Add(new Bon{Key = "shard_" + v.shardID, Value = (int)v.GetPar("amount")});
            }
            else res.Add(new Bon{Key = v.dbObj.ID, Value = (int)v.GetPar("amount"), Val3 = (int)v.GetPar("rarity")});
        }

        return res;
    }

    public List<Bon> GetMeMonsters(List<string> pool, int cnt)
    {
        List<string> allowed = new List<string>{"obj_arisen","obj_berserk","is_boss"};
        
        List<Bon> res = new List<Bon>();

        for (int i = 0; i < cnt; i++)
        {
            var f = pool[Random.Range(0, pool.Count)];
            var r = Random.Range(0, 10);
            if (r < 1)
            {
                var p = allowed[Random.Range(0, allowed.Count)];
                res.Add(new Bon{Key = f, Value = 1, Val2 = p + ":1"});
            }
            else
            {
                res.Add(new Bon{Key = f, Value = 1});
            }
        }


        return res;

    }
    
    public void ExecuteDone(string id)
    {
        ExecuteDone(ConfigLoader.Instance.allDynamic[id]);
    }
    public void ExecuteDone(FormatDynamic res, bool force = false, RObj who = null, GameObject whoActivate = null, Transform par = null)
    {
        //prabably shouldnt be in update thwbbb
        //Debug.Log("Executing Resolve");
        if (res.create != "" && !force) return;
        
        
        //for (int i = 0; i < res.disabledObjects.Count; i++)
        //    res.disabledObjects[i].SetActive(false);
        
        //for (int i = 0; i < res.enabledObjects.Count; i++)
        //    res.disabledObjects[i].SetActive(true);

        List<Bon> reso = new List<Bon>();
        
        //recals items get
        for (int i = 0; i < res.itemsGet.Count; i++)
        {
            if (res.itemsGet[i].Val2 != "")
            {
                res.itemsGet[i].Value = (int)CalculateValueFloat(res.itemsGet[i].Val2);
            }
            reso.Add(res.itemsGet[i]);
        }
        
        for (int i = 0; i < res.parUpgrade.Count; i++)
        {
            if (res.parUpgrade[i].Val2 != "")
            {
                res.parUpgrade[i].Value = (int)CalculateValueFloat(res.parUpgrade[i].Val2);
            }
        }
        
        for (int i = 0; i < res.parentUpgrade.Count; i++)
        {
            if (res.parentUpgrade[i].Val2 != "")
            {
                res.parentUpgrade[i].Value = (int)CalculateValueFloat(res.parentUpgrade[i].Val2);
            }
        }
        
        for (int i = 0; i < res.statsInc.Count; i++)
        {
            if (res.statsInc[i].Val2 != "")
            {
                res.statsInc[i].Value = (int)CalculateValueFloat(res.statsInc[i].Val2);
            }
        }
        
        for (int i = 0; i < res.statsExact.Count; i++)
        {
            if (res.statsExact[i].Val2 != "")
            {
                res.statsExact[i].Value = (int)CalculateValueFloat(res.statsExact[i].Val2);
            }
        }
        
        
        if (res.itemsGet.Count > 0)
            AddItems(res.itemsGet, who);

        if (res.statsInc.Count > 0)
        {
            IncStats(res.statsInc, mainPlayer);
        }
        
        if (res.statsExact.Count > 0)
        {
            SetStats(res.statsExact, mainPlayer);
        }
        
        if (res.parUpgrade.Count > 0)
        {
            IncPars(res.parUpgrade, who == null ? mainPlayer : who);
        }
        
        if (res.parentUpgrade.Count > 0)
        {
            var x = par.GetComponent<ObjHolder>().obj;
            IncPars(res.parentUpgrade, x);
        }

        if (res.eventTrigger != "")
        {
            EventManager.INV(res.eventTrigger, new ArgPass{what = res.eventVal, what1 = res.id, num = res.eventNum});
        }

        if (res.skillUnlock.Count > 0)
        {
            foreach (var v in res.skillUnlock)
            {
                AcquireActSkill(mainPlayer, v);
            }

        }
        //
        if (res.skillPasUnlock.Count > 0)
        {
            foreach (var v in res.skillPasUnlock)
            {
                AcquirePasSkill(mainPlayer, v);
            }

        }
        
        //
        if (res.reward == "reward")
        {
            PopupoManager.instance.ShowRewards(reso, new List<RObj>());
        }
        else if (res.reward != "")
        {
            PopupoManager.instance.ShowRewardsInside(reso, res.reward);
        }

        foreach (var v in res.toActivate)
        {
            v.gameObject.SetActive(true);
            v.gameObject.SendMessage("Activate", res.param, SendMessageOptions.DontRequireReceiver);
        }
        foreach (var v in res.toDeactivate)
        {
            v.gameObject.SetActive(false);
        }

        foreach (var v in res.objActivate)
        {
            GLOBAL_OBJECTS[v].SendMessage("Activate", res.param, SendMessageOptions.DontRequireReceiver);
        }

        if (res.call != "")
        {
            MAIN_GAME.SendMessage(res.call, res.param, SendMessageOptions.DontRequireReceiver);
        }

        if (res.dialog != "")
        {
            var gg = ModelStatistics.instance.GetStatStrValue(res.id + "_dialog");
            if (!string.IsNullOrEmpty(gg))
                Dialoguer.instance.ShowDialogue(gg, whoActivate);
            else 
                Dialoguer.instance.ShowDialogue(res.dialog, whoActivate);
        }

        if (res.tutors.Count > 0)
        {
            TutorControl.instance.DoTutor(res.tutors, res.tutorStat, 0);
        }
        
    }
    
    public int GetItemsCount(string param)
    {
        if (!HasMain()) return 0;
        var a = all["main_player"].inventory.Find(x => x.dbObj.ID == param);
        if (a == null) return 0;
        else return (int)a.upgradePars["amount"];
    }

    public float GetLowestDistanceSkills(RObj who)
    {
        float d = 0;
        foreach (var v in who.actSkills)
        {
            if (v.dbObj.ID.IndexOf("basic") >= 0)
            {
                d = v.GetPar("range");
                break;
            }
            
            if (v.GetPar("range") > d)
            {
                d = v.GetPar("range");
            }
        }
        return d;
    }

    public List<RObj> GetAlliesInRange(RObj who, float range)
    {
        List<RObj> allies = new List<RObj>();

        foreach (var v in combats)
        {
            var f = CompareTags(who, v);
            if (!f) continue;
            var d = GetDistance(who, v, out float dd);
            if (d > range) continue;
            allies.Add(v);
        }
        
        return allies;
    }
    
    public RObj GetClosestEnemy(RObj who, out float dst, string reqViz = "", string reqTag = "", Vector3 fromPos = default)
    {
        var hl = who.timedBuffs.Find(x => x.dbObj.ID == "taunt");
        if (hl != null)
        {
            dst = GetDistance(who, hl.owner, out float dd);
            return hl.owner;
        }
        
        dst = 1e+10f;
        RObj ans = null;
        foreach (var v1 in allMetas)
        {
            var v = v1.Value;
            if (v == null || v.tags.Count == 0) continue;
            if (v.tags[0] == who.tags[0]) continue;
            if (v.GetPar("health") <= 0) continue;
            if (reqViz != "" && !v.HasVis(reqViz)) continue;
            if (reqTag != "" && !v.META_TAGS.Contains(reqTag)) continue;
            if (v.GetPar("immortal") > 0) continue;
            
            float dMain = 100;
            if (v.dbID == "tree")
            {
                dMain = GetDistance(mainPlayer, v, out float dd);
                if (dd > 4) continue;
            }
            
            float d = 0;
            if (fromPos == default) d = GetDistance(who, v, out float dd);
            else d = GetDistance(fromPos, v, out float dd);
            
            if (d < dst)
            {
                dst = d;
                ans = v;
            }
        }
        
        return ans;
    }

    public float GetDistance(RObj who, RObj v, out float st)
    {
         var vec = v.Position - who.Position;
         st = vec.magnitude;
         
         if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.coord_mode_xy) > 0) vec.z = 0;
         if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.coord_mode_xz) > 0) vec.y = 0;

         if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.mode_manhattan) > 0)
         {
             if (who.ref_pos_x < 0) who.AdjustPosition();
             if (v.ref_pos_x < 0) v.AdjustPosition();
             return Mathf.Max(Mathf.Abs(v.ref_pos_x - who.ref_pos_x), Mathf.Abs(v.ref_pos_y - who.ref_pos_y));
         }
         else
         {
             return vec.magnitude;
         }
    }

    public static bool CompareTags(RObj a, RObj b)
    {
        if (a == null || b == null) return false;
        if (a.tags.Contains("player") && b.tags.Contains("player")) return true;
        if (a.tags.Contains("enemy") && b.tags.Contains("enemy")) return true;
        return false;
    }

    public float GetDistance(int x0, int y0, int x1, int y1)
    {
        if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.mode_manhattan) > 0)
        {
            return Mathf.Max(Mathf.Abs(x0 - x1), Mathf.Abs(y0 - y1));
        }
        else if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.mode_isometric) > 0)
        {
            //Debug.Log(x0 +" " +y0+" "+x1+" "+y1);
            int x2 = Mathf.Abs(x0 - x1);
            int y2 = Mathf.Abs(y0 - y1);
            int ans = 0;
            while (true)
            {
                if (x2 == 0)
                {
                    ans = ans + y2;
                    break;
                }

                if (y2 == 0)
                {
                    ans = ans + (x2 / 2 + x2 % 2);
                    break;
                }

                if (x2 % 2 == 0)
                {
                    x2--;
                    y2--;
                    ans++;
                }
                else
                {
                    x2--;
                    ans++;
                }
            }

            //Debug.Log(ans);
            return ans;
        }
        else if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.mode_hex) > 0)
        {
            //Debug.Log(x0 +" " +y0+" "+x1+" "+y1);
            int x2 = Mathf.Abs(x0 - x1);
            int y2 = Mathf.Abs(y0 - y1);
            int ans = 0;
            while (true)
            {
                if (x2 == 0)
                {
                    ans = ans + y2;
                    break;
                }

                if (y2 == 0)
                {
                    ans = ans + x2;
                    break;
                }

                if (x2 % 2 == 0)
                {
                    x2--;
                    ans++;
                }
                else
                {
                    x2--;
                    y2--;
                    ans++;
                }
            }

            //Debug.Log(ans);
            return ans;
        }
        else
        {
            return MathF.Sqrt(Mathf.Pow(x1 - x0, 2) + Mathf.Pow(y1 - y0, 2));
        }
    }
    
    public float GetDistance(Vector3 who, RObj v, out float dst)
    {
        var vec = v.Position - who;
         
        if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.coord_mode_xy) > 0) vec.z = 0;
        if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.coord_mode_xz) > 0) vec.y = 0;
         dst = vec.magnitude;
        if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.mode_manhattan) > 0)
        {
            var jj = PositionSetter.instance.GetClosestPos(who);
            if (v.ref_pos_x < 0) v.AdjustPosition();
            return Mathf.Max(Mathf.Abs(v.ref_pos_x - jj.Item1), Mathf.Abs(v.ref_pos_y - jj.Item2));
        }
        else if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.mode_isometric) > 0 || ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.mode_hex) > 0)
        {
            var jj = PositionSetter.instance.GetClosestPos(who);
            if (v.ref_pos_x < 0) v.AdjustPosition();
            return GetDistance((int)v.ref_pos_x, (int)v.ref_pos_y, jj.Item1, jj.Item2);
        }
        else
        {
            return vec.magnitude;
        }
    }
    
    public List<RObj> GetCommandResult(string command, string param, Transform t = null, string extra = "", RObj rr = null, bool overIndex = false, string param2 = "")
    {
        if (command == "BY_PARENT_TASK")
        {
            var n = t.GetComponentInParent<AbsHolder>();
            var b = DatabaseAll.instance.allTasks[n.id];
            var h = CreateItems(b.rewards);
            return h;
        }
        if (command == "BY_SELF")
        {
            var n = t.GetComponentInParent<UIfiller>(true);

            List<RObj> h = new List<RObj>();
            if (n.selfReward.Count > 0)
            {
                var b = n.selfReward;
                h = CreateItems(b);
            }
            else h = n.selfRewardObj;

            return h;
        }
        if (command == "BY_DROP_TABLE")
        {
            var n = t.GetComponentInParent<UIfiller>(true);
            var b = dropTables[param];
            var h = CreateItems(b);
            return h;
        }
        if (command == "BY_ID")
        {
            return new List<RObj>{all[param]};
        }
        if (command == "LAST_SELECTED")
        {
            return new List<RObj>{lastAllySelected == null ? mainPlayer : lastAllySelected};
        }
        if (command == "GET_SKILLS")
        {
            List<RObj> res = all[param].actSkills;
            if (param2 == "no_basic")
            {
                res = res.FindAll(x => x.dbObj.ID != "basic_melee" && x.dbObj.ID != "basic_range");
            }

            return res;
        }
        if (command == "GET_BUFFS")
        {
            return all[param].buffs;
        }
        if (command == "GET_SKILLS_SELECT")
        {
            RObj wha = lastAllySelected == null ? mainPlayer : lastAllySelected;
            if (param != "") wha = all[param];

                var g = wha.actSkills;
                List<RObj> res = new List<RObj>();
                foreach (var item in g)
                    res.Add(wha.GetSKillReplace(item));

                return res;

        }
        if (command == "GET_LAST_SKILLS")
        {
            return lastSkillsUsed;

        }
        if (command == "GET_ALLY_SQUAD")
        {
            //and not is summon ?
            var v = combats.FindAll(x => x.tags.Contains("player") && !x.META_TAGS.Contains("npc"));
            return v;
        }
        if (command == "GET_ADORNS")
        {
            //and not is summon ?
            return rr.adorments;//.FindAll(x => x.owner == null);
        }
        if (command == "GET_SKILLS_NO_BASIC")
        {
            return all[param].actSkills.FindAll(x => x.dbObj.ID.IndexOf("basic") < 0 && x.GetPar("action_req") > 0);
        }
        else if (command == "GET_ITEMS_COUNT")
        {
            var a = all["main_player"].inventory.Find(x => x.dbObj.ID == param);
            //bad one
            if (a == null)
            {
                if (!empties.ContainsKey(param))
                {
                    var g = DatabaseAll.instance.CreateItem(param, 0);
                    empties.Add(param, g);
                    a = g;
                }
                else
                {
                    a = empties[param];
                }
                
            }
            
            return new List<RObj> { a};
        }
        else if (command == "GET_ITEMS_CODEX")
        {
            List<RObj> res = new List<RObj>();
            var v1 = DatabaseAll.instance.heroes;
            foreach (var v in v1)
            {
                if (v.Value.pars["used"] < 1) continue;
                var b = DatabaseAll.instance.CreateMonster(v.Key, 1);
                res.Add(b);
            }
            return res;
        }
        else if (command == "GET_ITEMS")
        {
            if (extra == "add")
            {
                var hh = lastAllySelected;
                if (hh == null) hh = mainPlayer;
                
                if (rr.dbObj.pars["max_stack"] > 1)
                {
                    AddItem(hh, rr, overIndex);
                }
                else
                {
                    AddItem(hh, rr, overIndex);
                    rr.owner = hh;
                }

                return null;
            }

            if (extra == "del")
            {
                var hh = lastAllySelected;
                if (hh == null) hh = mainPlayer;
                hh.inventory.Remove(rr);
                rr.owner = null;
                return null;
            }
            
            RObj hh1 = lastAllySelected == null ? mainPlayer : lastAllySelected;
            if (rr != null) hh1 = rr;
            
            var res = hh1.inventory.FindAll(x => x.GetPar("amount") > 0);
            var gk = param.Split(',');

            for (int l = 0; l < gk.Length; l++)
            {
                var nan = (gk[l][0] == '!');
                if (nan) gk[l] = gk[l].Substring(1);
                
                if (gk[l] == "can_equip")
                {
                    res = res.FindAll(x => nan ? x.dbObj.pars["slot"] < 0 : x.dbObj.pars["slot"] >= 0);
                }                
                
                if (gk[l] == "not_equiped")
                {
                    res = res.FindAll(x => x.GetPar("amount") > 0 && x.GetPar("used_slot") < 0);
                    res = res.FindAll(x => x.dbObj.pars["subtype"] != subtypes["adorn"] ||
                                           x.dbObj.pars["subtype"] == subtypes["adorn"] && x.owner2 == null);
                }

                if (gk[l] == "has_slot")
                {
                    res = res.FindAll(x => nan ? x.GetPar("slot") < 0 : x.GetPar("slot") >= 0);
                }
                
                if (gk[l] == "weapon")
                {
                    //res = res.FindAll(x => x.it == ItemType.wea);
                }
                
                if (gk[l] == "items")
                {
                    res = res.FindAll(x => nan ? x.it != ItemType.item : x.it == ItemType.item);
                }
                
                

                if (gk[l] == "weapon" || gk[l] == "offhand" || gk[l] == "boots" || gk[l] == "head" ||
                    gk[l] == "ring" || gk[l] == "amulet" || gk[l] == "body" || gk[l] == "trinket" ||
                    gk[l] == "adorn" || gk[l] == "potion" || gk[l] == "pet")
                {
                    var c = subtypes[gk[l]];
                    res = res.FindAll(x => x.dbObj.pars["subtype"] == c);
                }

                if (gk[l] == "other")
                {
                    res = res.FindAll(x => x.dbObj.pars["subtype"] == subtypes["none"] || x.dbObj.pars["subtype"] == subtypes["potion"]);
                }
                
                if (gk[l] == "dynamic")
                {
                    res = res.FindAll(x => x.dynamic != null);
                }
                

                if (gk[l] == "monsters")
                {
                    res = nan ? res.FindAll(x => x.it != ItemType.monster) : res.FindAll(x => x.it == ItemType.monster);
                }
                
                if (gk[l] == "skills")
                {
                    res = nan ? res.FindAll(x => x.it != ItemType.projectile) : res.FindAll(x => x.it == ItemType.projectile);
                }
                
                if (gk[l] == "act_skills")
                {
                    res = res.FindAll(x => x.it == ItemType.projectile && x.dbObj.ID.IndexOf("pass_") < 0);
                }
                
                if (gk[l] == "pas_skills")
                {
                    res = res.FindAll(x => x.it == ItemType.projectile && x.dbObj.ID.IndexOf("pass_") >= 0);
                }
                
                if (gk[l] == "not_skills")
                {
                    res.RemoveAll(x => x.it == ItemType.projectile);
                }
                
                if (gk[l] == "not_gold")
                {
                    res.RemoveAll(x => x.dbID == "gold");
                }

                if (gk[l] == "not_shard")
                {
                    res.RemoveAll(x => x.dbObj.ID == "shard");
                }
                
            }
            //ok but now (!) if the inventory is SPARSE, we need to do something
            var flr = t.GetComponent<UIfiller>();
            if (!flr.ignoreInvAny && ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.use_inv_any) > 0)
            {
                var sparsed = new List<RObj>();
                res.Sort((x,y) => x.index.CompareTo(y.index));
                int prevInd = 0;
                foreach (var item in res)
                {
                    for (int i = prevInd; i < item.index; i++)
                        sparsed.Add(null);
                    prevInd = item.index + 1;
                    sparsed.Add(item);
                }
                return sparsed;
            }
            
            //
            var n = t.GetComponentInParent<UIfiller>(true);
            if (n != null && n.lo >= 0)
            {
                int last = n.perPage;
                if (n.lo + last > res.Count)
                {
                    last = res.Count - n.lo;
                }
                
                res = res.GetRange(n.lo, last);
            }

            return res;            
            
        }
        else if (command == "GET_TASKS")
        {
            var n = t.GetComponentInParent<UIfiller>(true);
            List<RObj> res = new List<RObj>();
            for (int i = 0; i < playerData.playerTasks.Count; i++)
            {
                var a = playerData.playerTasks[i];
                if (a.started < 1) continue;
                var b1 = DatabaseAll.instance.allTasks[a.id];
                if (param == "non_daily" && b1.category == ElTasko.Category.daily) continue;
                if (param == "daily" && b1.category != ElTasko.Category.daily) continue;
                
               // if (!all.ContainsKey(a.id))
               //{
               //     Debug.Log("No Task: " + a.id);
               //     continue;
               //}
                var b = new RObj(a.id, ItemType.task);
                res.Add(b);
            }
            return res;
        }
        else if (command == "GET_ITEMS_OTHER")
        {
            var n = t.GetComponentInParent<UIfiller>(true);
            RObj ww = curLoot;
            if (n.nm != "CHEST")
            {
                ww = all[n.nm];
            }
            
            if (extra == "add")
            {
                AddItem(ww, rr, overIndex);
                return null;
            }

            if (extra == "del")
            {
                ww.inventory.Remove(rr);
                rr.owner = null;
                return null;
            }
            
            
            var res = ww.inventory.FindAll(x => x.GetPar("amount") > 0);
            var gk = param.Split(',');

            for (int l = 0; l < gk.Length; l++)
            {
                
                if (gk[l] == "not_equiped")
                {
                    res = res.FindAll(x => x.GetPar("amount") > 0 && x.GetPar("used_slot") < 0);
                }
                
                if (gk[l] == "has_slot")
                {
                    res = res.FindAll(x => x.GetPar("slot") >= 0);
                }

                if (gk[l] == "can_equip")
                {
                    res = res.FindAll(x => x.dbObj.pars["slot"] >= 0);
                }

            }
            
            //ok but now (!) if the inventory is SPARSE, we need to do something
            var flr = t.GetComponent<UIfiller>();
            if (!flr.ignoreInvAny && ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.use_inv_any) > 0)
            {
                var sparsed = new List<RObj>();
                res.Sort((x,y) => x.index.CompareTo(y.index));
                int prevInd = 0;
                foreach (var item in res)
                {
                    for (int i = prevInd; i < item.index; i++)
                        sparsed.Add(null);
                    prevInd = item.index + 1;
                    sparsed.Add(item);
                }
                return sparsed;
            }
            
            return res;            
            
        }
        else if (command == "GET_UNITS_PLACED")
        {
            var res = mainPlayer.inventory.FindAll(x => x.it == ItemType.monster);
            var gk = param.Split(',');

            for (int l = 0; l < gk.Length; l++)
            {
                
                if (gk[l] == "not_equiped")
                {
                    res = res.FindAll(x => x.GetPar("amount") > 0 && x.GetPar("used_slot") < 0);
                }
                
                if (gk[l] == "has_slot")
                {
                    res = res.FindAll(x => x.GetPar("slot") >= 0);
                }

                if (gk[l] == "can_equip")
                {
                    res = res.FindAll(x => x.dbObj.pars["slot"] >= 0);
                }

            }
            
            //ok but now (!) if the inventory is SPARSE, we need to do something
            var flr = t.GetComponent<UIfiller>();
            if (!flr.ignoreInvAny && ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.use_inv_any) > 0)
            {
                var sparsed = new List<RObj>();
                res.Sort((x,y) => x.index.CompareTo(y.index));
                int prevInd = 0;
                foreach (var item in res)
                {
                    for (int i = prevInd; i < item.index; i++)
                        sparsed.Add(null);
                    prevInd = item.index + 1;
                    sparsed.Add(item);
                }
                return sparsed;
            }
            
            return res;            
            
        }
        else if (command == "GET_ITEM_INFO")
        {
            return new List<RObj> {curClick};
        }
        else if (command == "GET_ITEM_TOOLTIP")
        {
            return new List<RObj> {lastTooltip};
        }
        else if (command == "GET_ITEMS_BY_SLOTS")
        {
            if (extra == "add")
            {
                RObj hh =  lastAllySelected == null ? mainPlayer : lastAllySelected;
                hh.inventory.Add(rr);
                return null;
            }

            if (extra == "del")
            {
                RObj hh =  lastAllySelected == null ? mainPlayer : lastAllySelected;
                hh.inventory.Remove(rr);
                return null;
            }
            
            var cc = param.Split(',');

            List<RObj> res = new List<RObj>();
            for (int i = 0; i < cc.Length; i++)
            {
                var h = float.Parse(cc[i]);
                RObj wha = lastAllySelected;
                if (rr != null) wha = rr;
                if (wha == null) wha = mainPlayer;
                var g = wha.inventory.Find(x => x.GetPar("used_slot") == h);
                res.Add(g);
            }

            return res;
        }
        else if (command == "GET_SKILL_ROLL")
        {
            var res = GetSkillsRoll();
            return res;
        }
        else if (command == "GET_BUILDING_ROLL")
        {
            var res = GetBuildingsRoll();
            return res;
        }
        
        return null;
    }

    public RObj GenerateUpgrade(RObj who)
    {
        RObj res = who.Clone();
        res.ChangePar("level",1);
        //res.RecalcPars();
        return res;
    }
    
    public RObj GenerateAscend(RObj who)
    {
        RObj res = who.Clone();
        res.ChangePar("ascend",1);
        //res.RecalcPars();
        return res;
    }

    public List<RObj> GetSkillsRoll()
    {

        var h0 = DatabaseAll.instance.CreateProjectile(all["main_player"], "pass_atk", Vector3.zero, false, false);
        var h1 = DatabaseAll.instance.CreateProjectile(all["main_player"], "pass_hp", Vector3.zero, false, false);
        var h2 = DatabaseAll.instance.CreateProjectile(all["main_player"], "pass_hp", Vector3.zero, false, false);


        return new List<RObj> {h0, h1, h2};
    }
    public List<RObj> GetBuildingsRoll()
    {

        var h0 = DatabaseAll.instance.CreateBuilding(all["main_player"], "barracks1", Vector3.zero, false, false);
        var h1 = DatabaseAll.instance.CreateBuilding(all["main_player"], "garden1", Vector3.zero, false, false);
        var h2 = DatabaseAll.instance.CreateBuilding(all["main_player"], "alchemy1", Vector3.zero, false, false);


        return new List<RObj> {h0, h1, h2};
    }

    public void EquipSkills(RObj a1, RObj o)
    {
            if (o.it == ItemType.monster)
            {
                for (int i = petsLoIndex; i < petsHiIndex; i++)
                {
                    var b1 = a1.inventory.Find(x => x.upgradePars["used_slot"] == i);
                    if (b1 == null)
                    {
                        o.SetPar("used_slot", i);
                        break;
                    }

                }
            }
            else if (o.dbObj.ID.IndexOf("pass") < 0)
            {
                for (int i = actSkillsLoIndex; i < actSkillsHiIndex; i++)
                {
                    var b1 = a1.inventory.Find(x => x.upgradePars["used_slot"] == i);
                    if (b1 == null)
                    {
                        o.SetPar("used_slot", i);
                        break;
                    }

                }
            }
            else
            {
                for (int i = pasSkillsLoIndex; i < pasSkillsHiIndex; i++)
                {
                    var b1 = a1.inventory.Find(x => x.upgradePars["used_slot"] == i);
                    if (b1 == null)
                    {
                        o.SetPar("used_slot", i);
                        break;
                    }

                }
            }        
    }

    public void ClickedSome(RObj o, UnoAll u, ObjHolder h, bool parsed = false)
    {
        if (h.filler?.ItemClicksDisabled == true) return;
        if (h.filler?.replaceClick == "market_trade")
        {
            TradeMarketClick(h.obj, h.filler);
            return;
        }
        

        if (h.filler != null && h.filler.replaceClick.Length > 1)
        {
            u.param = h.filler.replaceClick;
        }
        
        
        Debug.Log("BOM");        
        //okok here

        if (h.filler != null)
        {
            curClick = o;
            EventManager.INV("clicked", new ArgPass { what = h.filler.nm, what1 = u.param });
        }
        
        var SVA = u.param.Split(',');
        for (int i = 0; i < SVA.Length; i++)
        {
            var SV = SVA[i];
            //changed
            if (SV.IndexOf("evt_") >= 0)
            {
                //var g = SV.Substring(4);
                var g = SV;
                
                //время костылей ?
                if (g == "evt_codex_click")
                {
                    var d = ModelStatistics.instance.Codex_IsMonsterMet(o.dbObj.ID);
                    if (!d) return;
                }
                EventManager.INV(g, new ArgPass{who = o});
            }
            if (SV.IndexOf("set_as_") >= 0)
            {
                var se = SV.Substring(7);
                curObjs[se] = o;
                FunctionTimer.Create(() => UIfiller.GlobalRefresh(), 0.1f);
            }
            else if (SV == "click")
            {
                UI_descr.GetComponent<UIfiller>().otherContext = h.filler;
                UI_descr.SetActive(true);
            }
            else if (SV == "use")
            {
                Debug.Log("USE USE USE ");
                if (o.dbObj.useSkill != "")
                {
                    var b = DatabaseAll.instance.CreateProjectile(all["second_main"], o.dbObj.useSkill,
                        Vector3.zero);
                    SkillExecutor.instance.ExecuteSkill(all["second_main"], b);
                    DelItems(new List<Bon>{new Bon{ Key  = o.dbObj.ID, Value = 1} });
                    EventManager.INV("potion_used", new ArgPass{who = o});
                }
            }
            else if (SV == "equip_exp")
            {
                //bad shit
                if (o.dynamic != null)
                {
                    var h1 = UtilsControl.GetLowest(o.dynamic.id);
                    if (h1 == o.dynamic.id) return;
                }

                var a1 = all["main_player"];
                var b1 = a1.inventory.Find(x => x.upgradePars["used_slot"] == 20);
                if (b1 == null) o.SetPar("used_slot", 20);
                var b2 = a1.inventory.Find(x => x.upgradePars["used_slot"] == 21);
                if (b2 == null) o.SetPar("used_slot", 21);
                var b3 = a1.inventory.Find(x => x.upgradePars["used_slot"] == 22);
                if (b3 == null) o.SetPar("used_slot", 22);
                var b4 = a1.inventory.Find(x => x.upgradePars["used_slot"] == 23);
                if (b4 == null) o.SetPar("used_slot", 23);

            }
            else if (SV == "equip_skills")
            {
                //bad shit
                if (o.dynamic != null)
                {
                    var h1 = UtilsControl.GetLowest(o.dynamic.id);
                    if (h1 == o.dynamic.id) return;
                }

                var a1 = all["main_player"];
                EquipSkills(a1, o);
            }
            else if (SV == "placing")
            {
                Debug.Log("---Placing---");
                //we clone it ?
                PlacerSystem.instance.Attach(h.obj);
            }
            else if (SV == "placing_one")
            {
                Debug.Log("---Placing---");
                //we clone it ?
                if (h.obj.attachedOther != null)
                {
                    h.obj.attachedOther.Destroy();
                    h.obj.attachedOther = null;
                }
                else
                    PlacerSystem.instance.Attach(h.obj);
            }
            else if (SV == "unequip_exp")
            {
                o.SetPar("used_slot", -1);
            }
            else if (SV == "buy")
            {
                var gg = UpgradeSystem.instance.GetPrice(o, u.param);
                var q = HaveAmount(gg);
                if (q)
                {
                    DelItems(gg);
                    if (o.it == ItemType.projectile && skillBuyingBuff) AddBuff(all["main_player"], o);
                    else
                    {
                        var cnt = (int)o.GetPar("count_sell");
                        if (cnt == 0) cnt = 1;
                        AddItems(new List<Bon>{new Bon{Key = o.dbObj.ID, Value = cnt}});
                        DelItems(new List<Bon>{new Bon{Key = o.dbObj.ID, Value = cnt}}, o.owner);
                        
                        //AddItem(all["main_player"], o);
                    }

                    all["main_player"].RecalcPars();
                    OnBuy(o);
                    Save();
                }
                else
                {
                    UI_noMoney.SetActive(true);
                }
            }
            else if (SV == "upgrade")
            {
                var gg = UpgradeSystem.instance.GetPrice(o, u.param, u.param2);
                var q = HaveAmount(gg);

                var str = "level";
                if (u.param2 != "") str = u.param2;

                if (q)
                {
                    if (o.dynamic != null)
                    {
                        var g0 = UtilsControl.GetNext(o.dynamic.id);
                        if (ConfigLoader.Instance.allDynamic.ContainsKey(o.dynamic.id))
                        {
                            DelItems(gg);
                            ExecuteDone(o.dynamic);
                            if (!ConfigLoader.Instance.allDynamic.ContainsKey(g0))
                            {
                                o.SetPar("max", 1);
                                return;
                            }

                            o.dynamic = ConfigLoader.Instance.allDynamic[g0];
                        }

                    }
                    else
                    {
                        DelItems(gg);
                        o.ChangePar(str, 1);
                        EventManager.INV("evt_full_upgrade", new ArgPass{who = o});
                    }
                    Save();
                }
                else
                {
                    UI_noMoney.SetActive(true);
                }
            }
            else if (SV == "sell")
            {
                if (o.dbObj?.ID == "gold") return;

                var gg = UpgradeSystem.instance.GetPrice(o, u.param);
                AddItems(gg);
                //?
                if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.buyback) > 0)
                    AddItems(new List<Bon> { new Bon { Key = o.dbObj.ID, Value = (int)o.upgradePars["amount"] } },
                        curLoot);

                var cnt = (int)o.GetPar("count_sell");
                if (cnt < 1) cnt = 1;
                
                DelItems(new List<Bon> { new Bon { Key = o.dbObj.ID, Value = cnt/*(int)o.upgradePars["amount"]*/ } });
                Save();
            }
            else if (SV == "take_skill")
            {
                AddBuff(all["main_player"], o);
            }
            else if (SV == "equip")
            {
                Equip(GetEquipmentOwner(h != null ? h.filler : null), o);
            }
            else if (SV == "cast")
            {
                //target
                RObj trg = null;
                if (o.dbObj.pars["target"] == 0) trg = lastTargetSelected;
                SkillExecutor.instance.CastSkill(  o.owner != null ? o.owner : lastAllySelected == null ? mainPlayer : lastAllySelected, o, target:trg);
                EventManager.INV("manual_cast", new ArgPass{who = o});
            }
            else if (SV == "select")
            {
                XDselect.Select(o);
            }
            else if (SV == "close")
            {
                h.gameObject.SetActive(false);
            }
            else if (SV == "close_par")
            {
                h.transform.parent.gameObject.SetActive(false);
            }
            else if (SV == "close_par2")
            {
                h.transform.parent.parent.gameObject.SetActive(false);
            }
            else
            {
                EventManager.INV(u.param, new ArgPass
                {
                    who = o
                });
            }

        }
    }

    public string GetGeneratedDynamicDescr(string id)
    {
        string res = "GEN:" + id + " ";
        var f = ConfigLoader.Instance.allDynamic[id];

        foreach (var v in f.statsInc)
        {
            res += v.Key + "," + v.Value + "#";
        }

        foreach (var v in f.itemsGet)
        {
            res += v.Key + "," + v.Value + "#";
        }
        
        return res;
    }
    
    public void OnBuy(RObj o)
    {
        if (o.it == ItemType.building)
        {
            UI_buildings.SetActive(false);
            PlacerSystem.instance.Attach(o);
        }
    }

    public void AddItems(List<RObj> items)
    {
        foreach (var v in items)
        {
            if (v == null) continue;
            AddItem(all["main_player"],v);
        }
    }

    public RObj GetSkill(string id, RObj who = null)
    {
        if (who == null) who = all["main_player"];
        var a = who.actSkills.Find(x => x.dbObj.ID == id);
        return a;
    }
    
    public RObj GetBuff(string id, RObj who = null)
    {
        if (who == null) who = all["main_player"];
        var a = who.buffs.Find(x => x.dbObj.ID == id);
        return a;
    }
    public void AddItems(List<Bon> rewards, RObj who = null)
    {
        //who ?
        foreach (var v in rewards)
        {
            var ii = DatabaseAll.instance.CreateItem(v.Key, v.Value);
            
            if (v.Val3 > 0)
            {
                ii.SetPar("rarity", v.Val3);    
            }
            
            if (v.ValLvl > 1)
            {
                ii.SetPar("level", v.ValLvl);    
            }

            if (v.Val3 == 4)
            {
                //leg found
                curObjs["last_leg"] = ii;
            }
            
            if (who != null)
                AddItem(who, ii);
            else
            {
                AddItem(all["main_player"], ii);
            }
        }
    }

    public List<RObj> CreateItems(List<Bon> rewards)
    {
        List<RObj> res = new List<RObj>();
        foreach (var v in rewards)
        {
            var ii = DatabaseAll.instance.CreateItem(v.Key, v.Value);
            res.Add(ii);
        }

        return res;
    }

    public RObj AddItem(RObj who, string what, int amount, bool randomizeStats = false, int rarity = 0)
    {
        if (what == "exp")
        {
            who.ChangePar("exp", amount, true);
            return null;
        }
        
        var f = DatabaseAll.instance.CreateItem(what, amount, rarity:rarity);
        if (f.it == ItemType.item && f.GetPar("slot") >= 0 && randomizeStats)
        {
            RandomizeItemStats(f);
        }
        
        AddItem(who, f);
        return f;
    }
    
    public event Action<RObj, RObj, float> ItemReceived;
    public event Action<RObj, float> NaprigApproachMoved;

    public void AddItem(RObj who, RObj what, bool overIndex = false)
    {
        LootRarityBeam.Remove(what);
        if (what.dbObj.ID == "exp")
        {
            who.ChangePar("exp", what.GetPar("amount"), true);
            return;
        }
        
        float receivedAmount = ItemReceived != null ? what.GetPar("amount") : 0f;
        while (true)
        {
            var a = who.inventory.Find(x =>
                x.dbObj.ID == what.dbObj.ID && x.shardID == what.shardID && x.upgradePars["amount"] < x.dbObj.pars["max_stack"]);

            if (a == null)
            {
                if (!overIndex)
                {
                    var hi = who.GetFreeIndex(what.dbObj.sizeX, what.dbObj.sizeY);
                    what.index = hi;
                }
                else
                {
                    //it may be oversect
                    var cc = who.IsIntersected(what.index, what.dbObj.sizeX, what.dbObj.sizeY, what);
                    if (cc)
                    {
                        var hi = who.GetFreeIndex(what.dbObj.sizeX, what.dbObj.sizeY);
                        what.index = hi;
                    }
                }

                who.inventory.Add(what);
                //ne nravitsya chast c projectile thwbbb
                if (what.owner != null && what.owner != who) //&& what.it != ItemType.projectile)
                {
                    what.owner.inventory.Remove(what);
                }
                what.owner = who;
                break;
            }
            else
            {
                var dlt = -a.upgradePars["amount"] + a.dbObj.pars["max_stack"];
                
                if (dlt >= what.upgradePars["amount"])
                {
                    a.ChangePar("amount", what.upgradePars["amount"]);
                    what.ChangePar("amount", -what.upgradePars["amount"]);
                    break;
                }
                
                a.ChangePar("amount", dlt);
                what.ChangePar("amount", -dlt);
            }
        }

        if (receivedAmount > 0f) ItemReceived?.Invoke(who, what, receivedAmount);
    }

    public void ReplaceVisual(RObj who, GameObject what)
    {
        if (who.visMain != null)
        {
            Destroy(who.visMain);
            var g = Instantiate(what, who.main.transform);
            who.visuals["vis_main"] = g;
        }
    }
    
    public void AddBuff(RObj who, RObj what)
    {
        who.buffs.Add(what);
        who.RecalcPars();

        if (what.dbObj.ID.IndexOf("global") >= 0)
        {
            
        }
        
    }

    public void UnequipBasicSkill()
    {
        var skl = mainPlayer.inventory.Find(x => x.dbObj.ID == "basic_melee");
        if (skl == null)
        {
            skl = mainPlayer.inventory.Find(x => x.dbObj.ID == "basic_range");
        }
        if (skl == null)
        {
            skl = mainPlayer.inventory.Find(x => x.dbObj.ID == "basic_magic");
        }
        skl.SetPar("used_slot", -1);
        mainPlayer.inventory.Remove(skl);
    }

    public void UnEquipAllSkills()
    {
        List<RObj> allSkills = new List<RObj>();
        foreach (var skl in mainPlayer.inventory)
        {
            if (skl.it == ItemType.projectile)
            {
                skl.SetPar("used_slot", -1);
                allSkills.Add(skl);
            }
        }

        foreach (var v in allSkills)
        {
            mainPlayer.inventory.Remove(v);
        }
    }
    
    
    public void Equip(RObj who, RObj what, int overSlot = -1)
    {
        if (!who.inventory.Contains(what))
        {
            var previousOwner = what.owner;
            bool transferred = previousOwner != null && previousOwner != who && previousOwner.inventory.Remove(what);
            who.inventory.Add(what);
            what.owner = who;
            what.upgradePars["used_slot"] = -1;
            what.RecalcPars();
            if (transferred) previousOwner.RecalcPars();
        }

        var b = who.inventory.Find(
            x => x.curPars.ContainsKey("used_slot") && x.curPars["used_slot"] >= 0 && x.curPars["used_slot"] == what.dbObj.pars["slot"]);

        if (b != null)
        {
            b.upgradePars["used_slot"] = -1;
            b.RecalcPars();
        }

        if (b == what)
        {
            who.RecalcPars();
            Save();
            return;
        }

        if (what.it == ItemType.projectile)
        {
            EquipSkills(who, what);
            UIfiller.GlobalRefresh();
        }
        else
        {
            what.SetPar("used_slot", overSlot < 0 ? what.dbObj.pars["slot"] : overSlot);            
        }
        

        what.RecalcPars();
        who.RecalcPars();
        
        EventManager.INV("equip_change", new ArgPass{});
        Save();
    }

    List<UnoSub> allSubs  = new List<UnoSub>();
    public void SubPar(RObj who, string what, Action<RObj, string, float, float> act)
    {
        allSubs.Add(new UnoSub{who = who, what = what, act = act});
    }
    
    public Transform minT;
    public Transform maxT;
    
    public GameObject GetBinome(float x1, float y1)
    {
        if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.runtime_mapping) > 0)
        {
            var ps = GetClosestPos(new Vector3(x1, y1, 0));
            return map[(int)ps.x, (int)ps.y];
        }
        else
        {
            return map[(int)x1, (int)y1];
        }
    }

    private Vector2 vecMin = new Vector2(0, 0);
    private Vector2 vecMax = new Vector2(10, 10);
    private int nh = 10;
    private int mh = 10;
    
    public Vector2 GetClosestPos(Vector3 vec, bool zetZero = true, List<Transform> overs = null)
    {
        if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.coord_mode_xz) > 0)
            zetZero = false;
        
        
        Vector2 ans = new Vector2(vec.x, vec.y);
        float min = 1e+10f;

        if (overs != null && overs.Count > 0)
        {
            int u = -1;
            for (int i = 0; i < overs.Count; i++)
            {
                var vec1 = vec - overs[i].position;
                if (zetZero) vec1.z = 0;
                float dst = vec1.magnitude;
                if (dst < min)
                {
                    min = dst;
                    u = i;
                }
            }
            
            return GetClosestPos(overs[u].position, zetZero);
        }

        if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.use_dist_heur) > 0)
        {

            var xx = new Vector2(vec.x - minT.position.x, vec.y - minT.position.y);
            if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.coord_mode_xz) > 0)
                xx = new Vector2(vec.x - minT.position.x, vec.z - minT.position.z);

            xx.x /= (maxT.position.x - minT.position.x);

            if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.coord_mode_xz) > 0)
                xx.y /= (maxT.position.z - minT.position.z);
            else xx.y /= (maxT.position.y - minT.position.y);

            xx.x = vecMin.x + (vecMax.x - vecMin.x) * xx.x;
            xx.y = vecMin.y + (vecMax.y - vecMin.y) * xx.y;


            if (xx.x % 1 < 0.5f) xx.x = MathF.Floor(xx.x);
            else xx.x = MathF.Ceiling(xx.x);
            if (xx.y % 1 < 0.5f) xx.y = MathF.Floor(xx.y);
            else xx.y = MathF.Ceiling(xx.y);

            for (int i0 = -2; i0 < 3; i0++)
            for (int j0 = -2; j0 < 3; j0++)
            {
                int i = (int) (xx.x + i0);
                int j = (int) (xx.y + j0);
                if (i < 0 || i >= nh || j < 0 || j >= mh) continue;

                if (mappingPositions[i, j] == null) continue;
                var vec1 = vec - mappingPositions[i, j].position;
                if (zetZero) vec1.z = 0;

                float dst = vec1.magnitude;
                if (dst < min)
                {
                    min = dst;
                    ans.x = i;
                    ans.y = j;
                }
            }

            return ans;
        }


        
        for (int i = 0; i < nh; i++)
            for (int j = 0; j < mh; j++)
            {
                if (mappingPositions[i, j] == null) continue;
                var vec1 = vec - mappingPositions[i, j].position;
                if (zetZero) vec1.z = 0;
                
                float dst = vec1.magnitude;
                if (dst < min)
                {
                    min = dst;
                    ans.x = i;
                    ans.y = j;
                }
            }
            
          
        //Debug.Log("ANS : " + ans + " " + min);
        
        return ans;
    }
    
    public int GetManLen(int x0, int y0, int x1, int y1)
    {
        return Mathf.Max(Mathf.Abs(x0 - x1), Mathf.Abs(y0 - y1));
    }

    public void ApplyPlayerConfigParams(RObj who)
    {
        AddItems(ConfigLoader.Instance.allPlayer[0].items, who);
        AddStats(ConfigLoader.Instance.allPlayer[0].stats, who);
        AddDynamice(ConfigLoader.Instance.allPlayer[0].dynTaken);
    }

    public void AddDynamice(List<string> dynamic)
    {
        foreach (var v in dynamic)
        {
            playerData.dynTaken.Add(v);
        }
    }
    
    
    public void AddStats(List<Bon> stats, RObj who)
    {
        foreach (var stat in stats)
        {
            ModelStatistics.instance.SetStatValue(stat.Key, stat.Value);
        }
    }

    public void IncStats(List<Bon> stats, RObj who)
    {
        foreach (var stat in stats)
        {
            ModelStatistics.instance.IncreaseStatValue(stat.Key, stat.Value);
        }
    }
    
    public void SetStats(List<Bon> stats, RObj who)
    {
        foreach (var stat in stats)
        {
            ModelStatistics.instance.SetStatValue(stat.Key, stat.Value);
        }
    }
    
    public void IncPars(List<Bon> pars, RObj who)
    {
        foreach (var stat in pars)
        {
            who.ChangePar(stat.Key, stat.Value);
        }
    }
    
    public void AddAsResource(GameObject b)
    {
        
    }

    public RObj SumRobj(RObj a, RObj b)
    {
        using var dmgTrackChange = a.BeginDmgTrackChange();
        foreach (var v in b.curPars)
        {
            //if (v.Key == "level") continue;
            //if (!a.curPars.ContainsKey("level")) a.curPars.Add("level", 0);
            if (!a.curPars.ContainsKey(v.Key)) a.curPars.Add(v.Key, 0);
            a.curPars[v.Key] += b.curPars[v.Key];
        }

        return a;
    }

    public Dictionary<string, float> dmgTimes = new Dictionary<string, float>();
    public Dictionary<string, int> awaitUnits = new Dictionary<string, int>();
    public void DealHeal(RObj who, float val)
    {
        var h = who.GetPar("registered_damage");
        h -= val;
        if (h < 0) h = 0;
        who.SetPar("registered_damage", h);
        //effect regen possibly
    }
    public void DealRegen(RObj who)
    {
        var a = who.GetPar("regen");
        if (a > 0)
        {
            var h = who.GetPar("registered_damage");
            h -= a;
            if (h < 0) h = 0;
            who.SetPar("registered_damage", h);
        }
        else
        {
            a = who.GetPar("regen_mp");
            AddMana(who, a);
        }
        //effect regen possibly
    }

    public Dictionary<string, float> GetDiff(RObj a1, RObj a2)
    {
        var res = new Dictionary<string, float>();
        foreach (var v in a1.curPars)
        {
            res.Add(v.Key, a2.curPars[v.Key] - v.Value);
        }

        return res;
    }

    public void HideRange()
    {
        rangeHolder.transform.position = new Vector3(1000, 1000, 1000);
    }
    
    public void ShowRange(LineRenderer range, Vector3 pos, float skl, float size)
    {
        var gg = PositionSetter.instance.GetClosestPos(pos);
        string calcStr = gg.Item1 + "x" + gg.Item2 + "x" + skl;
        
        if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.mode_manhattan) > 0)
        {

            if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.coord_mode_xy) > 0)
            {
                Vector3 l1 = new Vector3(gg.Item3.x - size * (skl + 0.5f), gg.Item3.y - size * (skl + 0.5f),
                    gg.Item3.z);
                Vector3 l2 = new Vector3(gg.Item3.x - size * (skl + 0.5f), gg.Item3.y + size * (skl + 0.5f),
                    gg.Item3.z);
                Vector3 l3 = new Vector3(gg.Item3.x + size * (skl + 0.5f), gg.Item3.y + size * (skl + 0.5f),
                    gg.Item3.z);
                Vector3 l4 = new Vector3(gg.Item3.x + size * (skl + 0.5f), gg.Item3.y - size * (skl + 0.5f),
                    gg.Item3.z);
                Vector3[] poses = new[] { l1, l2, l3, l4, l1 };
                range.positionCount = poses.Length;
                range.SetPositions(poses);
            }
            else
            {
                Vector3 l1 = new Vector3(gg.Item3.x - size * (skl + 0.5f), gg.Item3.y, gg.Item3.z - size * (skl + 0.5f));
                Vector3 l2 = new Vector3(gg.Item3.x - size * (skl + 0.5f), gg.Item3.y, gg.Item3.z + size * (skl + 0.5f));
                Vector3 l3 = new Vector3(gg.Item3.x + size * (skl + 0.5f), gg.Item3.y, gg.Item3.z + size * (skl + 0.5f));
                Vector3 l4 = new Vector3(gg.Item3.x + size * (skl + 0.5f), gg.Item3.y, gg.Item3.z - size * (skl + 0.5f));
                Vector3[] poses = new[] { l1, l2, l3, l4, l1 };
                range.positionCount = poses.Length;
                range.SetPositions(poses);
            }
        }
        else if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.mode_hex) > 0)
        {
            if (calcStr == lastR)
            {
                rangeHolder.transform.position = pos;
            }
            else
            {
                for (int i = 0; i < rangeHolder.transform.childCount; i++)
                {
                    rangeHolder.transform.GetChild(i).gameObject.SetActive(false);
                }                
                
                lastR = calcStr;
                var x = PositionSetter.instance.GetAllCellsInRange(pos, (int)skl);
                rangeHolder.transform.position = pos;
                for (int i = 0; i < x.Count; i++)
                {
                    GameObject b = null;
                    if (i >= rangeHolder.transform.childCount)
                    {
                        b = Instantiate(PositionSetter.instance.greenCell, rangeHolder.transform);
                    }
                    else
                    {
                        b = rangeHolder.transform.GetChild(i).gameObject;
                        b.SetActive(true);
                    }
                    b.transform.position = PositionSetter.instance.floors[x[i].Item1, x[i].Item2].transform.position;
                }
            }
            

        }
    }

    public string lastR = "";
    public GameObject rangeHolder;

    public void RandomizeItemStats(RObj who)
    {
        int u0 = Random.Range(0, 40);
        who.ChangePar("attack", u0);
        int u1 = Random.Range(0, 40);
        who.ChangePar("max_health", u1);
        who.ChangePar("health", u1);
        
    }

    public void UnlockClass(ArgPass e)
    {
        var gg = UpgradeSystem.instance.GetPrice(e.who, "unlock");
        var q = HaveAmount(gg);
        if (q)
        {
            DelItems(gg);
            ModelStatistics.instance.SetStatValue("unlocked_" + e.who.dbObj.ID, 1);
        }
        else
        {
            UI_noMoney.SetActive(true);
        }
    }
    
    public void SwitchMainClass(ArgPass e)
    {
        if (e.who == null)
        {
            e.who = DatabaseAll.instance.CreateAny("hero_warrior", false, 1, new GameObject());
        }
        
        string switchTo = e.who.dbObj.ID;
        Debug.Log("Switched to: " + switchTo);
        ReplaceVisual(mainPlayer, ResourceHolder.instance.monsters[switchTo]);
        mainPlayer.buffs.Clear();
        mainPlayer.actSkills.Clear();
        
        var dbObj = DatabaseAll.instance.heroes[switchTo];
        mainPlayer.dbObj = dbObj;
        
        UnequipBasicSkill();

        if (e.num == 1)
        {
            //unequip all skills
            UnEquipAllSkills();
            
        }
        
        foreach (var v in dbObj.skills)
        {
            //
            var v1 = mainPlayer.actSkills.Find(x => x.dbID == v);
            if (v1 != null) continue;
            var v2 = mainPlayer.inventory.Find(x => x.dbID == v);
            if (v2 != null) continue;
            //
            
            var g = DatabaseAll.instance.CreateProjectile(mainPlayer, v, Vector3.zero, false, false);
            var ii = mainPlayer.GetFreeIndexFrom(actSkillsLoIndex, actSkillsHiIndex);
            mainPlayer.actSkills.Add(g);
            if (ii >= 0)
            {
                AddItems(new List<Bon> { new Bon { Key = v, Value = 1 } });
                var skl = mainPlayer.inventory.Find(x => x.dbObj.ID == v);
                Equip(mainPlayer, skl, ii);
            }
        }
        
        foreach (var v in dbObj.traits)
        {
            //
            var v1 = mainPlayer.buffs.Find(x => x.dbID == v);
            if (v1 != null) continue;
            var v2 = mainPlayer.inventory.Find(x => x.dbID == v);
            if (v2 != null) continue;
            //
            
            var g = DatabaseAll.instance.CreateProjectile(mainPlayer, v, Vector3.zero, false, false);
            mainPlayer.buffs.Add(g);
            g.SetPar("passive",1);
        }
        
        mainPlayer.RecalcPars();
        ModelStatistics.instance.SetStatValueStr("current_class", switchTo);
        //animator ?
        mainPlayer.visuals["animator"].GetComponent<XDanimator>().Start();
        
        //
        Save();
        
        if (e.num == 0)
            EventManager.INV("class_changed", new ArgPass());
    }


    public void AddMana(RObj a, float mana)
    {
        float delta = Mathf.Min(mana, a.GetPar("max_mana") - a.GetPar("mana"));
        if (delta == 0) return;
        // Refresh curPars so both gameplay and Changed observe the new mana immediately.
        a.ChangePar("mana", delta);
    }

    public void PrecalcDmg(RObj skl, string dmgFromula, RObj other)
    {
        var dv = dmgFromula.Split(":");
        var clc = PrecalcValue(skl.owner, dv[1], other);
        skl.SetPar(dv[0], clc);
    }

    public float PrecalcValue(RObj who, string formula, RObj other)
    {
        string s = formula;
        int oth = s.IndexOf("other.");
        s = s.Replace("{def}", who.GetPar("def").ToString());
        s = s.Replace("{atk}", who.GetPar("attack").ToString());
        s = s.Replace("{health}", who.GetPar("health").ToString());
        s = s.Replace("{max_health}", who.GetPar("max_health").ToString());
        s = s.Replace("{res}", who.GetPar("res").ToString());
        s = s.Replace("{shield}", who.GetPar("shield").ToString());
        s = s.Replace("{magic}", who.GetPar("magic").ToString());
        s = s.Replace("{magic_prc}", who.GetPar("magic_prc").ToString());
        s = s.Replace("{attack_prc}", who.GetPar("attack_prc").ToString());
        
        if (oth >= 0)
        {
            s = s.Replace("{other.def}", other.GetPar("def").ToString());
            s = s.Replace("{other.atk}", other.GetPar("attack").ToString());
            s = s.Replace("{other.health}", other.GetPar("health").ToString());
            s = s.Replace("{other.max_health}", other.GetPar("max_health").ToString());
            s = s.Replace("{other.res}", other.GetPar("res").ToString());
            s = s.Replace("{other.shield}", other.GetPar("shield").ToString());
            s = s.Replace("{other.magic}", other.GetPar("magic").ToString());
            s = s.Replace("{other.magic_prc}", other.GetPar("magic_prc").ToString());
            s = s.Replace("{other.attack_prc}", other.GetPar("attack_prc").ToString());
        }
        
        var f = CSharpExpression.Evaluate<float>(s);
        
        return f;
    }
    
    public void DealDamage(RObj a, RObj skl) => DealDamage(a, skl, 1, 0f);

    internal void DealDamage(RObj a, RObj skl, int hits, float hitInterval, Action<RObj, int> onHit = null)
    {
        //when two chests collide ?
        if (skl.owner == null) return;
        Vector3 damageDirection = (a.main != null ? a.main.transform.position : a.Position) -
            (skl.owner.main != null ? skl.owner.main.transform.position : skl.owner.Position);
        if (skl.main != null && skl.main.TryGetComponent<MoveDir>(out var travel) && travel.dir.sqrMagnitude > .0001f)
            damageDirection = travel.dir;
        using var dmgTrackChange = a.BeginDmgTrackChange(damageDirection: damageDirection);
        
        Debug.Log("DAMAGE: " +skl.owner.RID + " " +skl.dbObj.ID + " " + a.RID + " " + a.dbObj.ID);
        //precalc dmg formula
        if (skl.dbObj.dmgFormula != "" && skl.dbObj.dmgFormula != null)
        {
            PrecalcDmg(skl, skl.dbObj.dmgFormula, a);
        }
        
        var magic = skl.GetMainPar("magic");
        var atk = skl.GetMainPar("attack");
        var sh = skl.GetPar("shield");
        
        var h = a.GetPar("registered_damage");
        var sha = a.GetPar("shield");

        var rh1 = a.GetPar("max_health");
        var rh2 = a.GetPar("health");
        var rm1 = a.GetPar("max_mana");
        var rm2 = a.GetPar("mana");
        
        var Mrh1 = skl.owner.GetPar("max_health");
        var Mrh2 = skl.owner.GetPar("health");
        var Mrm1 = skl.owner.GetPar("max_mana");
        var Mrm2 = skl.owner.GetPar("mana");

        var HM = skl.owner.GetPar("lowhp_mult");
        var MM = skl.owner.GetPar("lowmp_mult");
        
        if (HM > 0)
        {
            atk *=  (1 + (1 - Mrh2/Mrh1)*(HM / 100.0f));
        }
        if (MM > 0)
        {
            atk *=  (1 + (1 - Mrm2/Mrm1)*(MM / 100.0f));
        }
        
        dmgTimes[skl.owner.RID] = Time.time;

        if (magic > 0) atk = magic;

        if (skl.GetPar("empty_req") > 0)
        {
            if (skl.trg != Vector3.zero)
            {
                skl.main.transform.position = skl.trg;
                skl.Position = skl.trg; 
            }
            else
            {
                var kk = GetRndFree(a.Position, skl.GetPar("range"));
                skl.main.transform.position = kk;
                skl.Position = kk;                
            }
        }

        if (skl.dbObj.ID.IndexOf("summon") >= 0)
        {
            List<RObj> gg = new List<RObj>();
            List<int> occupied = new List<int>();
            if (summonNextPos)
            {
                foreach (var v in combats)
                {
                    if (!v.META_TAGS.Contains(metaCreateLevel)) continue;
                    if (!v.HasVis("combat")) continue;
                    if (v.GetPar("do_nothing") > 0) continue;
            
                    var ll = v.visuals["combat"].GetComponent<XDcombat>();
                    if (ll == null) continue;
                    if (v.tags[0] != skl.owner.tags[0]) continue;
                    if (v.GetPar("health") <= 0) continue;
                    occupied.Add((int)v.GetPar("spawn_pos"));
                }

                int min = 1;
                for (int i = 1; i < 10; i++)
                {
                    if (!occupied.Contains(i))
                    {
                        min = i;
                        break;
                    }
                }
                
                //find min empty
                gg = WaveSpawner.instance.DoSpawnAnyPos(skl.dbObj.extraPars,
                    skl.owner.tags[0], false, applyExtra:true, overridesViz:overridesViz, start:min, isSummon:true);
            }
            else
            {
                 gg = WaveSpawner.instance.DoSpawnAny(skl.dbObj.extraPars, skl.owner.tags[0], null,
                     null, a.visuals["combat"].GetComponent<XDcombat>().curTg == tgBattle,
                     skl.Position, skl.Position, true);
            }

            foreach (var v in gg)
            {
                v.AdjustPosition();
            }
        }
        
        if (skl.dbObj.ID.IndexOf("teleport") >= 0)
        {
            a.main.transform.position = skl.Position;
            a.Position = skl.Position;
            a.AdjustPosition();
            
        }
        //push ?
        if (skl.dbObj.ID.IndexOf("push") >= 0)
        {
            if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.mode_manhattan) >= 0)
            {
                var t = PositionSetter.instance.GetAllFreeSquares(a.Position, 1);
                var g = PositionSetter.instance.GetFarthestPosDot(a.Position - skl.Position,  a.Position, t, out float de);
                
                var vec = a.Position - skl.Position;
                if (vec.magnitude < de && g != default)
                {
                    UtilsControl.Instance.MoveTo(a.main.transform, 10, g, () =>
                    {
                        a.Position = g;
                        a.AdjustPosition();
                    }, null, useRight:false);
                }
            }
            else
            {
                var dir = a.Position - skl.Position;
                if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.coord_mode_xy) > 0) dir.z = 0;
                if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.coord_mode_xz) > 0) dir.y = 0;

                var ep = a.Position + dir * 5;
                UtilsControl.Instance.MoveTo(a.main.transform, 20, ep, null, null, useRight:false);

            }
        }
        
        
        //shield
        //self shield or 
        
        a.ChangePar("shield", sh);
        var crt = skl.owner.GetPar("crit_chance") + skl.GetPar("crit_chance");
        
        var rl = Random.Range(0, 1f);
        bool wasCrit = false;
        if (rl < crt)
        {
            wasCrit = true;
            atk *= (1 + 0.5f + (skl.owner.GetPar("crit_dmg") + skl.GetPar("crit_dmg"))/100.0f);
        }

        if (sh > 0 && a.RID == "main_player")
        {
            var gg = a.main.GetComponent<MainEffector>();
            if (gg != null && gg.effects.ContainsKey("shield"))
            {
                gg.effects["shield"].SetActive(true);
                FunctionTimer.Create(() =>
                {
                    gg.effects["shield"].SetActive(false);
                }, 1);
            }
        }

        var f1 = skl.GetPar("dmg_type");
        var mana = skl.GetPar("mana");
        var health = skl.GetPar("health");
        var heal_amplify = skl.GetPar("heal_amplify");
        
        var f2 = a.GetPar("res_" + reverseDmgTypes[f1]);
        if (f2 < 0)
        {
            atk *= 1.5f;
            ModelStatistics.instance.Codex_WeakMet(a.dbObj.ID, reverseDmgTypes[f1]);
        }
        else if (f2 > 0)
        {
            if (f2 >= 100)
            {
                atk = 0;
                ModelStatistics.instance.Codex_ImmuneMet(a.dbObj.ID, reverseDmgTypes[f1]);
            }
            else
            {
                atk *= 0.5f;    
                ModelStatistics.instance.Codex_ResMet(a.dbObj.ID, reverseDmgTypes[f1]);
            }

        }
        
        if (atk > 0)
        {
            //redirect ? 
            var tg = a.GetPar("guard");
            if (tg > 0)
            {
                var hh = a.timedBuffs.Find(x => x.dbObj.pars.ContainsKey("guard"));
                DealDamage(hh.owner, skl, hits, hitInterval, onHit);
                return;
            }
            
            var tr = a.GetPar("reflect_prc");
            if (tr > 0)
            {
                DealDamage(skl.owner, skl, hits, hitInterval);
            }
            
            
            if (skl.owner != a)
            {
                var kk = a.GetPar("dodge");
                var roll = Random.Range(0, 100);
                

                var kk1 = skl.owner.GetPar("accuracy");
                var roll1 = Random.Range(0, 100);
                
                if (roll < kk || (kk1 < 0 && roll1 < 50))
                {
                    a.SetPar("show_message", 1);
                    return;
                }
            }

            a.lastDmgFrom = skl.owner;
            //on dmg
            if (a.dbObj.onDmg != "")
            {
                var h0 = DatabaseAll.instance.CreateProjectile(a, a.dbObj.onDmg, Vector3.zero, false, false);
                SkillExecutor.instance.ExecuteSkill(a, h0);
            }
            
            foreach (var v in a.buffs)
            {
                if (v.dbObj.onDmg == "") continue;
                var h1 = DatabaseAll.instance.CreateProjectile(a, v.dbObj.onDmg, Vector3.zero, false, false);
                SkillExecutor.instance.ExecuteSkill(a, h1);
            }
            //

            if (a.GetPar("immortal") > 0)
            {
                return;
            }

            if (f1 == 0)
            {
                //its phys
                var def = a.GetPar("def");
                atk = (atk * 100) / (100 + def);
            }
            else
            {
                //its magic
                var res = a.GetPar("res");
                atk = (atk * 100) / (100 + res);
            }

            var db = a.GetPar("dmg_block");
            var k = Mathf.Min(atk, db);
            atk -= k;
            
            var md = a.GetPar("max_dmg_taken");
            if (md > 0 && atk > md) atk = md;
            
            
            k = Mathf.Min(atk, sha);
            atk -= k;
            a.ChangePar("shield", -k);
        }
        //we get through buffs and timed buffs to reduce shield
        AddMana(a, mana);

        if (health > 0)
        {
            if (heal_amplify != 0)
            {
                health *= (1 + heal_amplify / 100);
            }
            
            var m1 = a.GetPar("registered_damage");
            if (m1 < health) a.SetPar("registered_damage", 0);
            else a.ChangePar("registered_damage", -health);
        }

        if (skl.dbObj.ID == "cure")
        {
            //a.timedBuffs.FindAll();
            a.timedBuffs.RemoveAll(x => x.GetPar("positive") < 0);
        }
        
        for (int i = 0; i < a.buffs.Count; i++)
        {
            if (atk <= 0) break;
            var sh1 = a.buffs[i].GetPar("shield");
            var k = Mathf.Min(atk, sh1);
            atk -= k;
            a.buffs[i].ChangePar("shield", -k);
        }
        //
        for (int i = 0; i < a.timedBuffs.Count; i++)
        {
            if (atk <= 0) break;
            var sh1 = a.timedBuffs[i].GetPar("shield");
            var k = Mathf.Min(atk, sh1);
            atk -= k;
            a.timedBuffs[i].ChangePar("shield", -k);
        }
        //
        


        atk = (int)atk;
        
        if (heal_amplify != 0 && atk < 0)
        {
            atk *= (1 + heal_amplify / 100);
        }
        
        bool splitDamage = hits > 1 && atk > 0;
        if (splitDamage)
            StartCoroutine(ApplyDamageHits(a, skl.owner, (int)atk, hits, hitInterval, wasCrit, damageDirection, onHit));
        else
        {
            if (wasCrit) a.SetPar("was_crit", 1);
            a.ChangePar("registered_damage", atk);
        }
        //raid boss ?
        var rb = a.GetPar("raid_boss");
        if (rb > 0 && skl.owner != a)
        {
            MainStatesServer.instance.DealRaidDamage(a.RID, mainPlayer.dbObj.ID, mainPlayer.nm ,(int)atk);
        }
        //
        var dlt = a.GetPar("registered_damage");
        if (dlt < 0)
            a.SetPar("registered_damage", 0);
        
        //
        List<string> adds = new List<string>();
        foreach (var b in skl.dbObj.buffsApplied)
        {
            var roll = Random.Range(0, 100);
            if (roll <= b.Value)
                adds.Add(b.Key);
        }
        //var adds = new List<string>(skl.dbObj.buffsApplied);
        adds.AddRange(skl.extraBuffs);

        foreach (var v in adds)
        {
            //check for once ?
            var ee = ConfigLoader.Instance.skills.Find(x => x.skillName == v);
            var cc = a.timedBuffs.Find(x => x.dbObj.ID == v);
            if (cc != null && ee.unique > 0)
            {
                cc.SetPar("timeLeft", ee.time);
                continue;
            }

            if (v.IndexOf("exec_") >= 0)
            {
                var v1 = v.Substring(5);
                var h0 = DatabaseAll.instance.CreateProjectile(skl.owner, v1, Vector3.zero, false, false);
                h0.Position = skl.Position;
                DealDamage(a, h0);
            }
            else
            {
                var h0 = DatabaseAll.instance.CreateProjectile(skl.owner, v, Vector3.zero, false, false);
                h0.SetPar("timeLeft", h0.GetPar("time"));
                h0.SetPar("timeEvery", h0.GetPar("dmg_every"));
                
                a.timedBuffs.Add(h0);                
            }

        }
        //now time for adds
        
        //
        if (atk > 0)
        {
            var v1 = skl.GetPar("lifesteal_prc");
            var vv = atk * (skl.owner.GetPar("lifesteal_prc") + v1)/100.0f;
            if (heal_amplify != 0)
            {
                vv *= (1 + heal_amplify / 100);
            }
            
            if (vv > 0)
            {
                DealHeal(skl.owner, vv);
            }
            
            //manasteal
            v1 = skl.GetPar("manasteal_prc");
            vv = atk * (skl.owner.GetPar("manasteal_prc") + v1)/100.0f;
            if (vv > 0)
            {
                AddMana(skl.owner, vv);
            }
            
        }


        var gk = skl.dbObj.alsoCast;
        foreach (var l0 in gk)
        {
            var roll = Random.Range(0, 100);
            if (roll <= l0.Value)
            {
                SkillExecutor.instance.ExecuteSkill(skl.owner, l0.Key, null);
            }
        }
        
        if (!splitDamage) ApplyDamageGuts(a);

        if (wasCrit)
        {
            var g = skl.owner.timedBuffs.FindAll(x => x.dbObj.onCrit != "");
            foreach (var v in g)
            {
                SkillExecutor.instance.ExecuteSkill(skl.owner, v.dbObj.onCrit, null);
            }
        }
    }

    private IEnumerator ApplyDamageHits(RObj target, RObj source, int total, int hits, float interval,
        bool wasCrit, Vector3 direction, Action<RObj, int> onHit)
    {
        using var action = UnitActionTracker.Begin(source);
        int perHit = total / hits;
        int remainder = total % hits;
        float startedAt = Time.time;
        for (int i = 0; i < hits; i++)
        {
            float due = startedAt + i * interval;
            while (Time.time < due)
            {
                if (target.main == null || !target.main.activeInHierarchy || target.GetPar("health") <= 0) yield break;
                yield return null;
            }
            if (target.main == null || !target.main.activeInHierarchy || target.GetPar("health") <= 0) yield break;

            int amount = perHit + (i < remainder ? 1 : 0);
            if (amount == 0) continue;
            onHit?.Invoke(target, i);
            using var tracked = target.BeginDmgTrackChange(damageDirection: direction);
            if (wasCrit) target.SetPar("was_crit", 1);
            target.ChangePar("registered_damage", amount);
            ApplyDamageGuts(target);
        }
    }

    private static void ApplyDamageGuts(RObj target)
    {
        if (target.GetPar("health") > 0 || target.GetPar("guts") <= 0) return;
        target.SetPar("registered_damage", target.GetPar("max_health") - 1);
        target.ChangePar("guts", -1);
    }

    private void OnDestroy()
    {
        all.Clear();
        allVisuals.Clear();
    }

    public GameObject selected;
    public void ShowLastSelected()
    {
        if (!selected) return;
        if (lastAllySelected != null)
        {
            selected.transform.position = lastAllySelected.Position;
        }
        else
        {
            selected.transform.position = new Vector3(1000, 1000, 1000);
        }
    }

    public void DoNaprig(RObj who, RObj target, Action onArrived = null, string attackAnimation = "attack")
    {
        if (target == null) return;
        DoNaprig(who, target.Position, onArrived, attackAnimation);
    }

    public void MultiplyPars(RObj who, float mult)
    {
        List<string> pars = new List<string> {"max_health","health","attack","def","res","magic"};
        
        for (int i = 0; i < pars.Count; i++)
        {
            var h = who.GetPar(pars[i]) * (1 + mult);
            who.SetPar(pars[i], h);
        }
    }
    
    public void ApplyMonsterExtraParams(RObj who, RObj from)
    {
        List<string> pars = new List<string> {"max_health","health","attack","def","res","magic"};
        //
        float koef = 1;
        var f = from.GetPar("obj_berserk");
        if (f > 0)
        {
            koef = 2;
            who.SetPar("obj_berserk", f);
        }
        f = from.GetPar("obj_arisen");
        if (f > 0)
        {
            koef = 3;
            who.SetPar("obj_arisen", f);
        }
        
        f = from.GetPar("is_boss");
        if (f > 0)
        {
            koef = 10;
            who.SetPar("is_boss", f);
            who.visMain.transform.localScale *= 1.5f;
        }

        f = from.GetPar("raid_boss");
        if (f > 0)
        {
            koef = 100;
            who.SetPar("raid_boss", f);
            who.visMain.transform.localScale *= 2.2f;
        }
        
        
        if (koef > 1)
        {
            for (int i = 0; i < pars.Count; i++)
            {
                var h = who.GetPar(pars[i]) * (koef-1);
                who.SetPar(pars[i], h);
            }
        }
    }
    
    public void HandleMonsterKilled(RObj d1, bool addItems = true)
    {
        var d = d1.dbObj.drop;
        var aa = ModelSet.GetMeItemsBon(d);
        //mark loot as taken
        ModelStatistics.instance.Codex_LootMet(d1.dbObj.ID, aa);
        //gold
        //exp
        //orns
        int e0 = 0;
        if (d1.dbObj.ID != "tree")
        {
            int g0 = (int)d1.dbObj.pars["difficulty"] + 1;
            e0 = g0 * 100;
            aa.Add(new Bon { Key = "exp", Value = e0 });
            int gold = g0 * 101;
            int wilmerShare = ModelStatistics.instance.GetStatValue(TavernDialogue.WilmerContractStat, false);
            gold -= gold * Mathf.Clamp(wilmerShare, 0, 100) / 100;
            aa.Add(new Bon { Key = "gold", Value = gold });
            if (GrantKillProgressionCurrencies)
            {
                aa.Add(new Bon { Key = "res1", Value = g0 * 12 });
                aa.Add(new Bon { Key = "battlepass_point", Value = 50 });
            }
        }

        //if there was a levelup
        var l1 = mainPlayer.GetPar("level");
        GetMeExpPars(mainPlayer, out float rat, out float cr, out float cm, out float lvl);
        //Debug.Log(cr + " " + cm + " " + e0);
        if (cr + e0 >= cm)
        {
            UIlevelUp.wasLevelup = true;
            UIlevelUp.tmLevelUp = Time.time;
            UIlevelUp.levelWas = (int)l1;
        }

        dropTables["battle_reward"] = MergeRewards(dropTables["battle_reward"], aa);

        if (addItems)
            AddItems(aa);        
    }

    public List<Bon> MergeRewards(List<Bon> a1, List<Bon> a2)
    {
        List<Bon> res = new List<Bon>();

        foreach (var a in a2)
        {
            var g = a1.Find(x => x.Key == a.Key);
            if (g != null)
            {
                var h = DatabaseAll.instance.items[a.Key];
                if (h.pars["max_stack"] > 1)
                {
                    g.Value += a.Value;
                }
                else
                {
                    a1.Add(g);
                }
            }
            else
            {
                a1.Add(a);
            }
        }
        
        return a1;
    }


    [ContextMenu("Save Save Save")]
    public void Save()
    {
        Debug.Log("SAVED~~~");
        playerData.mainPlayer = mainPlayer;
        var gg = JsonConvert.SerializeObject(playerData);
        PlayerPrefs.SetString("player", gg);
        Debug.Log(gg);
    }

    public bool Load()
    {
        if (!PlayerPrefs.HasKey("player")) return false;
        var str = PlayerPrefs.GetString("player");
        var gg = JsonConvert.DeserializeObject<PlayerData>(str);
        playerData = gg;

        var ee = ModelStatistics.instance.GetStatStrValue("current_class");

        playerData.mainPlayer.it = ItemType.monster;
        if (ee != "")
        {
            playerData.mainPlayer.dbObj = DatabaseAll.instance.heroes[ee];
            //var main = new RObj(ee, 1, 1, true, Vector3.zero, true, ItemType.monster, "main_player");
        }
        else
        {
            playerData.mainPlayer.dbObj = DatabaseAll.instance.heroes["hero"];
            //var main = new RObj("hero", 1, 1, true, Vector3.zero, true, ItemType.monster, "main_player");
        }
        
        DatabaseAll.instance.CreateOnlyVizual(playerData.mainPlayer, playerData.mainPlayer.Position);
        //adorments ?
        foreach (var v in playerData.mainPlayer.inventory)
        {
            v.owner = playerData.mainPlayer;
            foreach (var v1 in v.adorments)
            {
                v1.owner2 = v;
            }
        }
        
        all.Add("main_player", playerData.mainPlayer);
        //mainPlayer.AdjustPosition();
        
        
        ModelStatistics.instance.SetStatValueForce("battle", 0);
        
        mainPlayer.RecalcPars();

        if (mainPlayer.META_TAGS.Contains(metaCreateLevel))
        {
            allMetas.TryAdd("main_player", mainPlayer);
        }
        //ok we recreate player
        return true;
    }
    
    
    public void DoNaprig(RObj who, Vector3 target, Action onArrived = null, string attackAnimation = "attack")
    {
        if (who?.main == null || !who.main.activeInHierarchy) return;
        Vector3 home = who.main.transform.position;
        Vector3 destination = home + (target - home) *
            ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.naprig_prc);
        var action = UnitActionTracker.Begin(who);
        StartCoroutine(ApproachNaprig(who, home, destination, onArrived, attackAnimation, action));
    }

    public static float NaprigMoveRate(string unitId) => unitId switch
    {
        "hero_thief" or "hero_warrior" or "zombie1" or "zombie3" => 2f,
        "cultist_boss" => 1.5f,
        _ => 1f
    };

    public static float NaprigApproachSpeed(string unitId) => 5f * NaprigMoveRate(unitId);

    private IEnumerator ApproachNaprig(RObj who, Vector3 home, Vector3 destination, Action onArrived,
        string attackAnimation, IDisposable action)
    {
        bool handedOff = false;
        try
        {
            var animator = who.visuals.TryGetValue("animator", out var visual) && visual != null
                ? visual.GetComponentInChildren<XDanimator>() : null;
            var video = who.visMain != null ? who.visMain.GetComponent<UiLoopVideo>() : null;
            string movement = video == null || video.HasAnimation("run") ? "run" :
                video.HasAnimation("walk") ? "walk" : null;
            if (movement != null)
            {
                if (animator != null) animator.SetState(movement);
                if (video != null)
                {
                    // Keep the previous decoded frame until run is ready, then move immediately.
                    video.Play(movement);
                    float deadline = Time.realtimeSinceStartup + 5f;
                    while (!video.IsAnimationVisible(movement) || video.IsReactionPlaying)
                    {
                        if (who.main == null || !who.main.activeInHierarchy || who.GetPar("health") <= 0 ||
                            !video.isActiveAndEnabled) yield break;
                        if (Time.realtimeSinceStartup >= deadline) yield break;
                        yield return null;
                    }
                }
            }
            if (who.main == null || !who.main.activeInHierarchy || who.GetPar("health") <= 0) yield break;
            float approachSpeed = NaprigApproachSpeed(who.dbID);
            float overrideSpeed = ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.over_proj_spd);
            float duration = Vector3.Distance(who.main.transform.position, destination) /
                             (overrideSpeed > 0f ? overrideSpeed : approachSpeed);
            UtilsControl.Instance.MoveTo(who.main.transform, approachSpeed, destination, () =>
            {
                if (who.main == null || !who.main.activeInHierarchy || who.GetPar("health") <= 0)
                {
                    CompleteNaprig(who, action);
                    return;
                }
                StartCoroutine(FinishNaprig(who, home, onArrived, attackAnimation, action));
            }, null, useRight: false, eachF: actor =>
            {
                if (NaprigApproachMoved != null && Time.deltaTime > 0f && actor != null &&
                    actor.gameObject.activeInHierarchy && who.GetPar("health") > 0f && actor.position != destination)
                    NaprigApproachMoved.Invoke(who, duration);
            }, ignoreFlip: true);
            handedOff = true;
        }
        finally { if (!handedOff) CompleteNaprig(who, action); }
    }

    private IEnumerator FinishNaprig(RObj who, Vector3 home, Action onArrived, string attackAnimation, IDisposable action)
    {
        bool returnScheduled = false;
        try
        {
            var animator = who.visuals.TryGetValue("animator", out var visual) && visual != null
                ? visual.GetComponentInChildren<XDanimator>() : null;
            var video = who.visMain != null ? who.visMain.GetComponent<UiLoopVideo>() : null;
            if (animator != null && (animator.prevState == "run" || animator.prevState == "walk"))
                animator.SetState("idle");
            if (onArrived != null) onArrived();
            else if (animator != null) animator.SetState(attackAnimation, autoIdle: false);

            bool waitForVideo = video != null && video.HasAnimation(attackAnimation) &&
                (animator != null ? animator.prevState == attackAnimation : attackAnimation == "ult");
            float duration = waitForVideo ? video.GetAnimationDuration(attackAnimation) + 10f :
                video != null ? 3f : Mathf.Max(0, ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.wait_naprig));
            float deadline = Time.realtimeSinceStartup + duration;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (who.main == null || !who.main.activeInHierarchy || who.GetPar("health") <= 0) yield break;
                if (waitForVideo && (video == null || !video.isActiveAndEnabled ||
                    (video.IsAnimationFinished(attackAnimation) && !video.IsReactionPlaying) ||
                    (animator != null && animator.prevState != attackAnimation))) break;
                yield return null;
            }

            if (who.main == null || !who.main.activeInHierarchy || who.GetPar("health") <= 0) yield break;
            StartCoroutine(PlayNaprigReturn(who, home, action));
            returnScheduled = true;
        }
        finally { if (!returnScheduled) CompleteNaprig(who, action); }
    }

    private IEnumerator PlayNaprigReturn(RObj who, Vector3 home, IDisposable action)
    {
        try
        {
            if (who?.main == null || !who.main.activeInHierarchy || who.GetPar("health") <= 0) yield break;
            var video = who.visMain != null ? who.visMain.GetComponent<UiLoopVideo>() : null;
            var animator = who.visuals.TryGetValue("animator", out var visual) && visual != null
                ? visual.GetComponentInChildren<XDanimator>() : null;
            bool playReturn = video != null && video.isActiveAndEnabled && video.HasAnimation("return");
            if (playReturn)
            {
                if (animator != null) animator.SetState("return", autoIdle: false);
                video.PlayReturn(NaprigMoveRate(who.dbID));
                // Keep anticipation planted; move only once the clip reaches its movement cue.
                float readyDeadline = Time.realtimeSinceStartup + 5f;
                while (!video.IsAnimationMovementReady("return") || video.IsReactionPlaying)
                {
                    if (who.main == null || !who.main.activeInHierarchy || who.GetPar("health") <= 0 ||
                        !video.isActiveAndEnabled) yield break;
                    if (Time.realtimeSinceStartup >= readyDeadline) yield break;
                    yield return null;
                }
            }
            else if (animator != null && (animator.prevState == "attack" || animator.prevState == "ult")) animator.SetState("idle");

            bool arrived = false;
            float progress = 0;
            if (playReturn && video.TryGetAnimationMovementProgress("return", out progress))
            {
                Vector3 from = who.main.transform.position;
                float movementDeadline = Time.realtimeSinceStartup + video.GetAnimationDuration("return") + 10f;
                while (true)
                {
                    if (who.main == null || !who.main.activeInHierarchy || who.GetPar("health") <= 0 ||
                        video == null || !video.isActiveAndEnabled) yield break;
                    if (animator != null && animator.prevState != "return") yield break;
                    if (!video.TryGetAnimationMovementProgress("return", out progress)) yield break;
                    // The clip supplies the airborne pose; translate only between takeoff and landing.
                    who.main.transform.position = Vector3.Lerp(from, home, Mathf.SmoothStep(0, 1, progress));
                    if (progress >= 1) break;
                    if (Time.realtimeSinceStartup >= movementDeadline) yield break;
                    yield return null;
                }
                arrived = true;
            }
            else
                UtilsControl.Instance.MoveTo(who.main.transform, NaprigApproachSpeed(who.dbID), home, () => arrived = true,
                    null, useRight: false, ignoreFlip: true);
            float deadline = Time.realtimeSinceStartup + (playReturn ? video.GetAnimationDuration("return") + 10f : 0);
            while (!arrived || (playReturn && video != null && video.isActiveAndEnabled &&
                (animator == null || animator.prevState == "return") &&
                (!video.IsAnimationFinished("return") || video.IsReactionPlaying) && Time.realtimeSinceStartup < deadline))
            {
                if (who.main == null || !who.main.activeInHierarchy || who.GetPar("health") <= 0) yield break;
                yield return null;
            }
            if (animator != null && animator.prevState == "return") animator.SetState("idle");
            else if (animator == null && playReturn && video != null) video.Play("idle");
        }
        finally { CompleteNaprig(who, action); }
    }

    private static void CompleteNaprig(RObj who, IDisposable action)
    {
        action?.Dispose();
        EventManager.INV("naprig_completed", new ArgPass { who = who });
    }

    public static List<Vizualo> allVisuals = new List<Vizualo>();

    private void Update()
    {
        if (!HasMain()) return;
        
        ShowLastSelected();
        
        foreach (var v in allVisuals)
        {
            if (!v) continue;
            v.Updateo();
        }

        var battleState = ModelStatistics.instance.GetStatValue("battle");
        bool zz = handleCDInNoBattle && battleState < 2;

        if (!manualDt)
        {
            if ((handleCDInNoBattle && battleState < 2) || battleState == 2)
                HandleCds();
        }

        for (int i = 0; i < allSubs.Count; i++)
        {
            if (allSubs[i].who == null) continue;
            var g = allSubs[i].who.GetPar(allSubs[i].what);
            if (g != allSubs[i].prev && allSubs[i].prev != -1)
            {
                allSubs[i].act(allSubs[i].who, allSubs[i].what, g, allSubs[i].prev);
            }

            allSubs[i].prev = g;
        }

        allSubs.RemoveAll(x => x.who == null);

        if (battleState < 2)
            HandleVisibility();
        
        //if (handleVampire)
        //    HandleVampireEnable();
        
        //handle cur_hero
        HandleCurHero();
    }

    public void HandleCurHero()
    {
        if (!curObjs.ContainsKey("cur_hero"))
        {
            var g = mainPlayer.inventory.Find(x => x.it == ItemType.monster);
            curObjs.Add("cur_hero", g);
        }
    }


    public void HandleVisibility()
    {
        Vector3 tm = mainPlayer.Position;
        int cnt = 0;
        
        foreach (var v in allMons)
        {
            //thwbbb checking == 
            //if (v.Value.main is null) continue;
            if (v.Value.main == null)
            {
                cnt++;
                continue;
            }


            var tt = tm - v.Value._cachedMain.position;
            if (tt.magnitude < visDistCheck)
            {
                v.Value.main.SetActive(true);
            }
            else
            {
                if (v.Value.main.activeInHierarchy)
                    v.Value.main.SetActive(false);
            }
        }
        
        //Debug.Log(cnt);
    }

    public void HandleVampireEnable()
    {
        Vector3 tm = mainPlayer.Position;
        int cnt = 0;
        
        foreach (var v in allMons)
        {
            //thwbbb checking == 
            //if (v.Value.main is null) continue;
            if (v.Value.main == null)
            {
                cnt++;
                continue;
            }


            var tt = tm - v.Value._cachedMain.position;
            if (v.Value.META_TAGS.Contains(metaCreateLevel)) continue;
            if (tt.magnitude < vampDistCheck)
            {
                v.Value.AddMeta("sword");
                v.Value.RemoveViz("rand_move");
                v.Value.RemoveViz("info");
            }
            else
            {
                
            }
        }
        
        //Debug.Log(cnt);
    }
    public void HandleCds(float dt = -1, RObj who = null)
    {
        if (dt >= 0)
        {
            TimeManager.LAST_DT = dt;
            //Debug.Log(TimeManager.LAST_DT);
        }
        //Debug.Log("TTTT: " + TimeManager.LAST_DT);

        if (!allMons.ContainsKey("main_player"))
        {
            allMons.Add("main_player", mainPlayer);
        }
        
        //decrease cds !    
        foreach (var v in allMetas)
        {
            if (who != null && v.Value != who) continue;
            
            //if (v.Value.it == ItemType.projectile && v.Value.upgradePars["cd"] >= 0)
            //    v.Value.ChangePar("cd", -TimeManager.LAST_DT, false);
            

            int cnt = 0;
            List<RObj> toDelete = new List<RObj>();
            foreach (var v1 in v.Value.timedBuffs)
            {
                if (v1.upgradePars["timeLeft"] == -1) continue;
                v1.upgradePars["timeLeft"] -=  TimeManager.LAST_DT;
                v1.upgradePars["timeEvery"] -=  TimeManager.LAST_DT;
                
                //its should be instant, is it ?
                if (v1.upgradePars["timeEvery"] <= 0 && v1.GetPar("instant") > 0)
                {
                    //deal damage
                    DealDamage(v.Value, v1);
                    v1.upgradePars["timeEvery"] = v1.dbObj.pars["dmg_every"];
                }

                if (v1.upgradePars["timeLeft"] <= 0)
                {
                    toDelete.Add(v1);
                    cnt++;
                }
                
            }

            if (v.Value.upgradePars.ContainsKey("regenEvery"))
            {
                v.Value.upgradePars["regenEvery"] -=  TimeManager.LAST_DT;
                if (v.Value.upgradePars["regenEvery"] < 0)
                {
                    //deal damage
                    DealRegen(v.Value);
                    v.Value.upgradePars["regenEvery"] = 1;
                }
            }

            //
            if (cnt > 0)
            {
                foreach (var v1 in toDelete)
                {
                    v.Value.timedBuffs.Remove(v1);
                    v.Value.RemoveViz(v1.dbObj.ID);
                }

                v.Value.RecalcPars();

            }

            foreach (var v1 in v.Value.timedBuffs)
                {
                    if (!v.Value.HasVis(v1.dbObj.ID))
                        v.Value.AddViz(v1.dbObj.ID);
                }
            //shield
            float sh = 0;
            sh += v.Value.GetPar("shield");
            foreach (var v1 in v.Value.timedBuffs)
                sh += v1.GetPar("shield");

            if (sh > 0 && v.Value.main != null && !v.Value.HasVis("shield"))
                v.Value.AddViz("shield");
            
            if (sh <= 0 && v.Value.main != null && v.Value.HasVis("shield"))
                v.Value.RemoveViz("shield");
            //

            //if (who != null)
            //{
                foreach (var v1 in v.Value.actSkills)
                {
                    v1.ChangePar("cd", -TimeManager.LAST_DT, false);
                }
            //}

        }        
    }

    public void NextWeapon()
    {
        var all = mainPlayer.inventory.FindAll(x => x.it == ItemType.item && x.GetPar("slot") == 1);
        var a = mainPlayer.inventory.Find(x => x.GetPar("used_slot") == 1);
        if (a == null)
        {
            if (all.Count > 0)
            {
                Equip(mainPlayer, all[0]);
            }
        }
        else
        {
            int l = -1;
            for (int i = 0; i < all.Count; i++)
                if (all[i] == a)
                {
                    l = i;
                }

            var b = all[(l + 1) % all.Count];
            Equip(mainPlayer, b);

        }
    }
    
    public bool InIteration = false;
    public string lastBattle;
    public int lastBattleResult = 0;
    public static bool handleVampire;
    public static float lastBattleTime;
    
    //
    
    public List<RObj> GetMines(string meta)
    {
        var cc = combats.FindAll(x => x.META_TAGS.Contains(meta) && x.tags.Contains("player"));
        return cc;
    }
    
    public IEnumerator OneIteration(bool exceptMain = false, float tm = 0.5f, string metaContain = "", bool awaitUnits = false, bool waitMove = true, int roundNum = 0)
    {
        int did = Random.Range(0, 10000);
        if (InIteration) yield break;
        InIteration = true;
        /*
        foreach (var v in all)
        {
            if (v.Value.META_TAGS.Contains("my_side") || v.Value.META_TAGS.Contains("wave")) acts.Add(v.Value);
        }
        */
        // Initiative follows the hero definition; speed on items/skills also serves their own movement.
        var combats = allMetas.Values.OrderByDescending(unit =>
            unit.dbObj != null && unit.dbObj.pars.TryGetValue("speed", out float speed)
                ? speed : unit.GetPar("speed")).ToList();
        
        //combats.RemoveAll(x => x.main == null || !x.HasVis("combat") || x.main.GetComponentInChildren<XDcombat>() == null);
        
        List<RObj> curComateers = new List<RObj>();

        for (int i = 0; i < combats.Count; i++)
        {
            if (exceptMain && combats[i].RID == "main_player") continue;
            if (metaContain != "" && !combats[i].META_TAGS.Contains(metaContain))
            {
                continue;
            }

            if (!combats[i].HasVis("combat")) continue;
            if (combats[i].GetPar("do_nothing") > 0) continue;
            
            var gg = combats[i].visuals["combat"].GetComponent<XDcombat>();
            if (gg == null) continue;
            
            curComateers.Add(combats[i]);

            var gl = combats[i].GetPar("is_boss");
            if (gl > 0 && (!curObjs.ContainsKey("last_boss") || curObjs["last_boss"] == null))
            {
                curObjs["last_boss"] = combats[i];
            }
        }
        //

        int kk = 0;
        for (int i = 0; i < curComateers.Count; i++)
        {
            for (int j = 0; j < curComateers[i].onRoundStart.Count; j++)
            {
                var roll = Random.Range(0, 100);
                if (roll < curComateers[i].onRoundStart[j].Value)
                {
                    kk++;
                    SkillExecutor.instance.ExecuteSkill(curComateers[i], curComateers[i].onRoundStart[j].Key, null);
                }
            }

            if (roundNum == 0)
            {
                for (int j = 0; j < curComateers[i].onBattleStart.Count; j++)
                {
                    var roll = Random.Range(0, 100);
                    if (roll < curComateers[i].onBattleStart[j].Value)
                    {
                        kk++;
                        SkillExecutor.instance.ExecuteSkill(curComateers[i], curComateers[i].onBattleStart[j].Key, null);
                    }
                }
            }
            var openingAction = UnitActionTracker.For(curComateers[i]);
            while (openingAction != null && openingAction.Busy) yield return null;
        }

        if (kk > 0)
        {
            //start buffs
            yield return new WaitForSeconds(0.6f);
        }

        if (manualDt)
        {
            HandleCds(0);
        }


        curComateers.AddRange(curComateers);
        curComateers.AddRange(curComateers);
        EventManager.INV("turn_order", new ArgPass{whats = curComateers});
        

        
        for (int i = 0; i < combats.Count; i++)
        {
            if (exceptMain && combats[i].RID == "main_player") continue;
            //if (combats[i].RID == "main_player") continue;
            
            if (metaContain != "" && !combats[i].META_TAGS.Contains(metaContain))
            {
                continue;
            }
            
            if (!combats[i].HasVis("combat")) continue;
            if (combats[i].GetPar("do_nothing") > 0) continue;

            if (combats[i].main == null || !combats[i].main.activeInHierarchy || combats[i].GetPar("health") <= 0) continue;
            var action = UnitActionTracker.For(combats[i]);
            while (action != null && action.Busy) yield return null;
            while (combats[i].main != null && combats[i].main.name.IndexOf("_move") >= 0)
            {
                yield return null;
            }
            
            var gg = combats[i].visuals["combat"].GetComponent<XDcombat>();
            if (gg == null) continue;

            
            //we possibly wait
            if (awaitUnits && this.awaitUnits.ContainsKey(combats[i].RID))
            {
                //vot zdes' can_cast = true cause its our turn
                combats[i].SetPar("can_cast", 1);
                while (this.awaitUnits.TryGetValue(combats[i].RID, out var waiting) && waiting > 0 &&
                    combats[i].main != null && combats[i].main.activeInHierarchy && combats[i].GetPar("health") > 0)
                {
                    yield return null;
                }
                combats[i].SetPar("can_cast", 0);
                while (action != null && action.Busy) yield return null;
                if (manualDt)
                {
                    HandleCds(manualTick, combats[i]);
                }

                if (tm > 0) yield return new WaitForSeconds(tm);
                this.awaitUnits[combats[i].RID] = 1;
                
                //collat damage
                //execute skill wit over pars ?
                var cl = combats[i].GetPar("col_chance");
                var cld = combats[i].GetPar("col_damage");
                
                if (cl > 0)
                {
                    var roll = Random.Range(0, 100);
                    if (roll < cl)
                    {
                        var gv = new Dictionary<string, float>();
                        gv.Add("attack_prc", cld/100.0f);
                        SkillExecutor.instance.ExecuteSkill(combats[i], "col_strike", null, gv);
                        
                        if (tm > 0) yield return new WaitForSeconds(tm);
                    }
                }
                
                
                while (action != null && action.Busy) yield return null;

                //case of extra turn
                var go = combats[i].GetPar("extra_turn");
                if (go > 0)
                {
                    var roll = Random.Range(0, 100);
                    if (roll < go)
                    {
                        //added log for extra turn
                        //this.awaitUnits[combats[i].RID] = 0;
                        combats[i].SetPar("can_cast", 1);
                        i--;
                        continue;
                    }
                }
                
                
                if (curComateers.Count > 0)
                {
                    curComateers.RemoveAt(0);
                    EventManager.INV("turn_order", new ArgPass { whats = curComateers });
                }

                continue;
            }
            
            //moving ? probably shoulf take from monster
            if (combats[i].tags[0] == "player" && isMovingByControl && !castAndMove)
            {
                
            }
            else
            {
                
                for (int j = 0; j < maxMove; j++)
                {
                    var h = gg.Iteration(true, reqTag: metaContain);
                    combats[i].lastAction = h;
                    if (h != "move") break;

                    if (waitMove)
                    {
                        while (combats[i].main != null && combats[i].main.name.IndexOf("_move") >= 0)
                        {
                            yield return null;
                        }
                    }
                }

            }


            while (action != null && action.Busy) yield return null;
            if (tm > 0)
                yield return new WaitForSeconds(tm);
            
            if (manualDt)
            {
                HandleCds( manualTick, combats[i]);
            }
            
            
            if (curComateers.Count > 0)
            {
                curComateers.RemoveAt(0);
                EventManager.INV("turn_order", new ArgPass { whats = curComateers });
            }
        }

        //for all player that have "no" will move

        
        InIteration = false;
    }

    public Vector3 MovePath(RObj mon, RObj c)
    {
        mon.SetScale(c.Position.x > mon.Position.x);
        
        var c0 = ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.mode_isometric);
        var c1 = ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.mode_manhattan);
        var c2 = ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.mode_hex);

        if (c0 < 1 && c2 < 1 && c1 < 1)
        {
            if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.use_2d_navmesh) > 0)
            {
                //thwbbb? мы вроде отказались от этого на навмеш+
                var g = mon.main.GetOrAddComponent<PathfindingMovement>();
                
                //g.target = c.main.transform;
                //g.FindNewPath();
                
                if (g.currentPath == null ||g.currentPath.Count == 0 || 
                    g.target != c.main.transform || g.CheckDistance() > 0.5f)
                {
                    g.SetTarget(c.main.transform);
                }
                
                
                int where = 0;
                float dp = mon.GetPar("speed") * ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.global_speed);
                
                //no path for some reason ?
                if (g.currentPath.Count <= g.currentWaypointIndex) return Vector3.zero;
                
                var f1 = new Vector3(g.currentPath[g.currentWaypointIndex].x, g.currentPath[g.currentWaypointIndex].y, g.currentPath[g.currentWaypointIndex].z) - mon.Position;
                
                if (f1.magnitude < dp * Time.deltaTime)
                {
                    g.currentWaypointIndex++;
                }
                else
                {
                    var vec = (new Vector3(g.currentPath[g.currentWaypointIndex].x, g.currentPath[g.currentWaypointIndex].y, g.currentPath[g.currentWaypointIndex].z) -
                               mon.Position).normalized;

                    mon.main.transform.position += vec * Time.deltaTime * dp;
                }

            }
            else if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.use_navmesh) > 0)
            {
                var mm1 = mon.GetBasicSkill();
                float range = 1;
                if (mm1 != null) range = mm1.GetPar("range");
                
                var vec = -c.main.transform.position + mon.Position;
                mon.main.GetComponent<NavMeshAgent>().SetDestination(c.main.transform.position + vec.normalized * (range - 0.5f));
            }
            else
            {
                var vec = (c.Position - mon.Position).normalized;
                float dp = mon.GetPar("speed") * ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.global_speed);
                mon.main.transform.position += vec * Time.deltaTime * dp;
            }

            mon.visuals["animator"].GetComponentInChildren<XDanimator>().SetState("walk");
        }
        else
        {
            var v = PositionSetter.instance.GetPath(mon.Position, c.Position, mon.dbObj.sizeX, mon.dbObj.sizeY, mon);
            if (v.Count > 0)
            {
                //move to first
                var ep = PositionSetter.instance.floors[v[0].Item1, v[0].Item2];
                mon.ref_pos_x = v[0].Item1;
                mon.ref_pos_y = v[0].Item2;
                
                UtilsControl.Instance.MoveTo(mon.main.transform, ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.global_move), ep.transform.position, () =>
                {
                    mon.ref_pos_x = v[0].Item1;
                    mon.ref_pos_y = v[0].Item2;
                    if (mon == mainPlayer)
                    {
                        EventManager.INV("main_move", new ArgPass{pos = mon.Position});
                    }
                }, null, useRight:false);
            }
        }
        
        return Vector3.zero;
    }

    public Weapon GetWeaponByString(string nm)
    {
        foreach(Weapon foo in Enum.GetValues(typeof(Weapon)))
        {
            if (foo.ToString().ToLower().IndexOf(nm) >= 0)
            {
                return foo;
            }
        }

        return Weapon.Unarmed;
    }

    public bool IsItemLevelapable(RObj item)
    {
        var g = UpgradeSystem.instance.GetPrice(item, "upgrade");
        return HaveAmount(g);
    }

    public bool IsItemMergable(RObj item)
    {
        return false;
    }

    public int HaveUncollectedMail()
    {
        int res = 0;
        foreach (var v in ConfigLoader.Instance.allMails)
        {
            var d0 = ModelStatistics.instance.GetStatValue("mail_" + v.id);
            if (d0 == 0) res = 1;
        }

        return res;
    }
}

public class UnoSub
{
    public RObj who = null;
    public string what = "";
    public float prev = -1;
    public Action<RObj, string, float, float> act = null;
}

public class UnoQueTime
{
    public float tm;
    public Action act = null;
}
