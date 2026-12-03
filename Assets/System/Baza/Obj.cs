using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Text;
using Newtonsoft.Json;
using OfficeOpenXml.FormulaParsing.Excel.Functions.Text;
using Unity.VisualScripting;
using UnityEngine;


public class RandomStringGenerator
{
    // Define the pool of allowed characters (alphanumeric in this case)
    private const string AllowedChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
    // Use a single static Random instance to avoid generating the same sequence repeatedly
    private static readonly System.Random random = new System.Random();

    public static string GenerateRandomString(int length)
    {
        // Use a StringBuilder for efficient string concatenation
        StringBuilder sb = new StringBuilder(length);
        for (int i = 0; i < length; i++)
        {
            // Select a random character from the pool
            int index = random.Next(0, AllowedChars.Length);
            sb.Append(AllowedChars[index]);
        }
        return sb.ToString();
    }
}

//[System.Serializable]
public class Obj
{
    //well basically a name
    public string ID = "";
    
    public Dictionary<string, float> pars = new Dictionary<string, float>();
    public Dictionary<string, string> parsStr = new Dictionary<string, string>();

    [NonSerialized]
    public List<string> labelis = new List<string>();
    [NonSerialized]
    public List<string> skills = new List<string>();
    [NonSerialized]
    //pas skills ?
    public List<string> traits = new List<string>();
    
    public string drop = "";
    public string onDeath = "";
    public string onDmg = "";
    public string onCrit = "";
    public List<Bon> onRoundStart = new List<Bon>();
    public List<Bon> onBattleStart = new List<Bon>();
    
    public string spawn = "";
    
    
    public string dropPerHit = "";
    public string dynamic = "";
    public string useSkill = "";
    
    public List<Bon> extraPars =  new List<Bon>();
    public List<Bon> buffsApplied = new List<Bon>();
    public List<Bon> alsoCast = new List<Bon>();

    public string second = "";
    public string refSkill = "";
    
    public int sizeX = 1;
    public int sizeY = 1;
    public List<Bon> price = new  List<Bon>();
    public List<Bon> upgradeCost = new  List<Bon>();
    public string dmgFormula = "";
}

//[System.Serializable]
public class RObj
{
    [NonSerialized] 
    public AddedObject fromRef;
    
    //?
    public string nm = "";
    
    [NonSerialized]
    public ItemType it;

    public string dbID = "";
    
    public string RID = "";
    public bool invertScale = false;
    // should be an id right ?
    [NonSerialized]
    public Obj dbObj;

    public string lastAction = "";

    public List<Bon> onBattleStart = new List<Bon>();
    public List<Bon> onRoundStart = new List<Bon>();
    
    
    public Dictionary<string, float> upgradePars = new Dictionary<string, float>();
    public Dictionary<string, float> curPars = new Dictionary<string, float>();
    public Dictionary<string, float> dltPars = new Dictionary<string, float>();
    public Dictionary<string, long> longPars = new Dictionary<string, long>();

    public long GetLongPar(string par)
    {
        if (!longPars.ContainsKey(par)) longPars.Add(par, 0);
        return longPars[par];
    }
    
    public void SetLongPar(string par, long val)
    {
        longPars[par] = val;
    }
    
    [OnDeserialized]
    private void OnDeserialized(StreamingContext context)
    {
        // Runs AFTER all JSON fields have been populated
        dbObj = DatabaseAll.instance.GetDBItemByID(dbID);
        it = DatabaseAll.instance.GetItemType(dbID,"");
        // Upgrade the saved legacy basic attack when the hero config selects the double variant.
        if (it == ItemType.monster && dbObj.skills.Count > 0 && dbObj.skills[0] == "basic_melee_double")
        {
            foreach (var skill in actSkills)
            {
                if (skill.dbID != "basic_melee") continue;
                skill.dbID = "basic_melee_double";
                skill.dbObj = DatabaseAll.instance.skills[skill.dbID];
                skill.owner = this;
                skill.RecalcPars();
            }
        }
    }
    
    //?????
    [SerializeReference]
    public List<string> tags = new List<string>();
    public List<string> allyTags = new List<string>();
    public List<string> enemyTags = new List<string>();
    
    [SerializeReference]
    public List<string> labels = new List<string>();
    
    public List<string> META_TAGS = new List<string>();
    
    public List<RObj> inventory = new List<RObj>();
    public List<RObj> buffs = new List<RObj>();
    public List<RObj> actSkills = new List<RObj>();
    public List<RObj> timedBuffs = new List<RObj>();
    
    public RObj usedBy;
    [NonSerialized]
    public RObj owner;
    [NonSerialized]
    //thats for adorns
    public RObj owner2;
    
    [NonSerialized]
    public RObj attachedOther;
    
    [JsonIgnore]
    public Dictionary<string, GameObject> visuals = new Dictionary<string, GameObject>();
    
    //
    public float pos_x = 0;
    public float pos_y = 0;
    public float pos_z = 0;
    
    public float ref_pos_x = -1;
    public float ref_pos_y = -1;
    
    [JsonConverter(typeof(SaveVector3Converter))]
    public Vector3 localPos = Vector3.zero;

    public Bon deathStat = new Bon();
    //
    [JsonIgnore]
    public Vector3 Position
    {
        set
        {
            pos_x = value.x;
            pos_y = value.y;
            pos_z = value.z;
        }

        get
        {
            return new Vector3(pos_x, pos_y, pos_z);
        }
    }

    public List<string> GetNonZeroPars(List<string> pars)
    {
        List<string> res = new List<string>();
        foreach (var v in pars)
        {
            if (v == "amount" || v == "level" || v == "used_slot") continue;
            //if (!pars.Contains(v.Key)) continue;

            var j = GetPar(v);
            if (j != 0)
            {
                res.Add(v);
            }
        }
        return res;
    }

    [JsonIgnore]
    public GameObject main
    {
        get { return _main; }
        set
        {
            _main = value;
            if (value)
                _cachedMain = value.transform;
            else _cachedMain = null;
        }
        
    }
    [NonSerialized] 
    private GameObject _main;
    [NonSerialized] 
    public Transform _cachedMain;
    
    [JsonIgnore]
    public GameObject visMain => visuals["vis_main"];
    
    public bool HasVisMain()
    {
        return visuals.TryGetValue("vis_main", out GameObject visMainObj);
    }

    public float angle = 0;
    
    [NonSerialized] 
    public GameObject effect;
    
    [NonSerialized] 
    public GameObject selfEffect;

    [NonSerialized]
    public RObj exact;

    [NonSerialized] 
    public FormatDynamic dynamic;

    public string decreaseStatOnDeath = "";

    public string shardID = "";
    
    [NonSerialized]
    public RObj weaponSKill;

    [NonSerialized] 
    public RObj lastDmgFrom;

    public int index = -1;

    [NonSerialized]
    public Vector3 trg = Vector3.zero;

    //on creation
    public List<string> addToWhom = new List<string>();
    public List<Bon> addWhat = new List<Bon>();
    
    public List<Transform> attachables = new List<Transform>();
    
    public List<RObj> adorments = new List<RObj>();
    
    [NonSerialized]
    public List<string> extraBuffs = new List<string>();
    
    public List<Bon> extraMonsters = new List<Bon>();
    public List<Bon> addedPars = new List<Bon>();

    [NonSerialized] 
    public List<RObj> reqKill = new List<RObj>();

    public RObj GetBasicSkill()
    {
        foreach (var v in actSkills)
        {
            if (v.dbObj.ID == "basic_melee" || v.dbObj.ID == "basic_melee_double" ||
                v.dbObj.ID == "basic_range" || v.dbObj.ID == "basic_magic" || v.dbObj.ID == SkillExecutor.CultistChainWheelSkill)
                return v;
        }

        return null;
    }
    
    public RObj GetWeapon()
    {
        var a = inventory.Find(x => x.GetPar("used_slot") == MainStates.slots["weapon"]);
        return a;
    }

    public RObj GetNextWeapon()
    {
        var tt = GetWeapon();
        int ee = 0;
        if (tt != null)
            ee = inventory.IndexOf(tt);
        
        RObj find = null;
        for (int i = ee + 1; i < inventory.Count; i++)
            if (inventory[i].GetPar("slot") == MainStates.slots["weapon"])
                return  inventory[i];

        return inventory.Find(x => x.GetPar("used_slot") == MainStates.slots["weapon"]);

    }
    

    public bool IsIntersected(int index, int sizeX, int sizeY, RObj who)
    {
        int szx = -1;
        int szy = -1;
        if (this.RID == "main_player" && ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.use_inv_any) > 0)
        {
            szx = (int)ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.main_size_x);
            szy = (int)ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.main_size_y);
        }
        else if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.use_inv_any) > 0)
        {
            szx = (int)ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.loot_size_x);
            szy = (int)ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.loot_size_y);
        }

        if (szx < 0) return false;

        int x = index / szy;
        int y = index % szy;
        
        //basically its not intersection, its out of bounds
        if (x - sizeX + 1 < 0 || y - sizeY + 1 < 0)
            return true;
        
        bool ii = true;
        foreach (var v in inventory)
        {
            if (v == who) continue;
            //thwbbb
            if (v.GetPar("used_slot") >= 0) continue;
            int x1 = v.index / szy;
            int y1 = v.index % szy;
            var inter = !(
                x <= x1 - v.dbObj.sizeX ||
                x1 <= x - sizeX ||
                y <= y1 - v.dbObj.sizeY ||
                y1 <= y - sizeY
            );
            if (inter)
            {
                return true;
                ii = false;
                break;
            }
        }

        return false;
    }
    public int GetFreeIndex(int sizeX, int sizeY)
    {
        int find = -1;
        //int[,] takenInvSpace = new int[10, 10];
        //RecalcInvSpace(takenInvSpace);
        int szx = -1;
        int szy = -1;
        if (this.RID == "main_player" && ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.use_inv_any) > 0)
        {
            szx = (int)ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.main_size_x);
            szy = (int)ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.main_size_y);
        }
        else if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.use_inv_any) > 0)
        {
            szx = (int)ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.loot_size_x);
            szy = (int)ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.loot_size_y);
        }

        int mx = 10000;
        if (szx >= 0)
            mx = szx * szy;
        
        for (int i = 0; i < mx; i++)
        {
            if (szx < 0)
            {
                var b = inventory.Find(x => x.index == i);
                if (b == null) return i;                
            }
            else
            {
                int x = i / szy;
                int y = i % szy;
                //we need to check bounding boxes
                if (x - sizeX + 1 < 0 || y - sizeY + 1 < 0)
                    continue;

                bool ii = true;
                foreach (var v in inventory)
                {
                    int x1 = v.index / szy;
                    int y1 = v.index % szy;
                    var inter = !(
                                  x <= x1 - v.dbObj.sizeX ||
                                  x1 <= x - sizeX ||
                                  y <= y1 - v.dbObj.sizeY ||
                                  y1 <= y - sizeY
                                  );
                    if (inter)
                    {
                        ii = false;
                        break;
                    }
                }

                if (ii) return i;
            }

        }

        return find;
    }

    public int GetFreeIndexFrom(int start, int hi)
    {
        int l = -1;
        for (int i = start; i <= hi; i++)
        {
            var a = inventory.Find(x => x.curPars["used_slot"] == i);
            if (a == null) return i;
        }

        return l;
    }
    
    public void RecalcInvSpace(int[,] space)
    {
        int szx = 10;
        int szy = 10;
        if (this.RID == "main_player" && ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.use_inv_any) > 0)
        {
            
        }
        else if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.use_inv_any) > 0)
        {
            
        }
        
        foreach (var v in inventory)
        {
            
        }
    }
    
    
    public RObj GetSKillReplace(RObj skl)
    {
        if (skl.dbObj.ID == "basic_melee" || skl.dbObj.ID == "basic_range")
        {
            var f = inventory.Find(x => x.GetPar("used_slot") == MainStates.slots["weapon"]);
            if (f != null && f.dbObj.refSkill != "")
            {
                if (weaponSKill == null)
                    weaponSKill = DatabaseAll.instance.CreateProjectile(this, f.dbObj.refSkill, Vector3.zero, false, false);
                if (skl.GetPar("action_req") > 0) weaponSKill.SetPar("action_req", 1);
                return weaponSKill;
            }
            else return skl;
        }
        
        return skl;
    }
    
    public void RecreateMain(Vector3 pos)
    {
        
    }
    
    public void AdjustPosition()
    {
        if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.mode_isometric) > 0 ||
            ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.mode_manhattan) > 0 ||
            ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.mode_hex) > 0
           )
        {
            var v = PositionSetter.instance.GetClosestPos(Position);
            main.transform.position = v.Item3;
            Position = v.Item3;

            ref_pos_x = v.Item1;
            ref_pos_y = v.Item2;
        }
    }
    
    public void ResetCDs()
    {
        foreach (var v in actSkills)
        {
            v.upgradePars["cd"] = 0;
            v.curPars["cd"] = 0;
        }
    }

    public static List<string> scalablePars = new List<string>
    {
        "attack","health","max_health","def","attack_prc","max_health_prc","health_prc","magic","magic_prc","res","mana","max_mana"
    };
        
    
    [NonSerialized] private int dmgTrackChangeDepth;
    [NonSerialized] private XDdmgTrack dmgTrackReceiver;
    [NonSerialized] private XDflash hpFlashReceiver;
    [NonSerialized] private XDanimator hpAnimatorReceiver;
    [NonSerialized] private UiDamageSplash hpSplashReceiver;
    [NonSerialized] private XDdeath hpDeathReceiver;
    [NonSerialized] private XDdrop hpDropReceiver;
    [NonSerialized] private DmgTrackValues dmgTrackBefore;
    [NonSerialized] private Vector3 dmgTrackDirection;

    private struct DmgTrackValues
    {
        public float hp, mana, shield, message;
    }

    private DmgTrackValues ReadDmgTrackValues(bool includeResources)
    {
        // Initial/rebuilt objects may not have a registered_damage entry yet.
        float hp;
        if (curPars.TryGetValue("health", out hp))
        {
            curPars.TryGetValue("registered_damage", out float damage);
            hp -= damage;
        }
        else hp = GetPar("health");
        if (!includeResources) return new DmgTrackValues { hp = hp };
        return new DmgTrackValues { hp = hp, mana = GetPar("mana"), shield = GetPar("shield"), message = GetPar("show_message") };
    }

    private T GetActiveHpReceiver<T>(string key) where T : ComponentBehavior
    {
        if (visuals.TryGetValue(key, out var visual) && visual != null &&
            visual.TryGetComponent(out T receiver) && receiver.isActiveAndEnabled)
            return receiver;
        return null;
    }

    /// <summary>Groups nested mutations into one notification with actual before/after deltas.</summary>
    public DmgTrackChange BeginDmgTrackChange(bool observe = true, Vector3 damageDirection = default, bool showVitalNumbers = true)
    {
        if (!observe) return default;
        if (dmgTrackChangeDepth++ == 0)
        {
            dmgTrackDirection = damageDirection;
            dmgTrackReceiver = GetActiveHpReceiver<XDdmgTrack>("dmg_track");
            hpFlashReceiver = GetActiveHpReceiver<XDflash>("flash");
            hpAnimatorReceiver = GetActiveHpReceiver<XDanimator>("animator");
            hpSplashReceiver = visuals.TryGetValue("vis_main", out var splashVisual) && splashVisual != null
                ? splashVisual.GetComponent<UiDamageSplash>() : null;
            hpDeathReceiver = GetActiveHpReceiver<XDdeath>("death");
            hpDropReceiver = GetActiveHpReceiver<XDdrop>("drop");
            if (dmgTrackReceiver != null) dmgTrackReceiver.Bind(this);
            if (hpDeathReceiver != null) hpDeathReceiver.Bind(this);
            if (hpDropReceiver != null) hpDropReceiver.Bind(this);
            if (dmgTrackReceiver != null || hpFlashReceiver != null || hpAnimatorReceiver != null || hpSplashReceiver != null || hpDeathReceiver != null || hpDropReceiver != null)
                dmgTrackBefore = ReadDmgTrackValues(dmgTrackReceiver != null);
        }
        return new DmgTrackChange(this, showVitalNumbers);
    }

    private void EndDmgTrackChange(bool showVitalNumbers)
    {
        if (--dmgTrackChangeDepth != 0) return;
        var receiver = dmgTrackReceiver;
        Vector3 direction = dmgTrackDirection;
        var flash = hpFlashReceiver;
        var animator = hpAnimatorReceiver;
        var splash = hpSplashReceiver;
        hpSplashReceiver = null;
        var death = hpDeathReceiver;
        var drop = hpDropReceiver;
        dmgTrackReceiver = null; hpFlashReceiver = null; hpAnimatorReceiver = null; hpDeathReceiver = null; hpDropReceiver = null;
        if (receiver == null && flash == null && animator == null && splash == null && death == null && drop == null) return;
        var before = dmgTrackBefore;
        var after = ReadDmgTrackValues(receiver != null);
        float hp = after.hp - before.hp, mana = after.mana - before.mana;
        float shield = after.shield - before.shield, message = after.message - before.message;
        try
        {
            if (hp < 0 && splash != null) splash.Changed(hp);
            float numberHp = showVitalNumbers ? hp : 0f;
            float numberMana = showVitalNumbers ? mana : 0f;
            if (receiver != null && receiver.isActiveAndEnabled && (numberHp != 0 || numberMana != 0 || shield != 0 || message > 0))
                receiver.Changed(numberHp, numberMana, shield, message, direction);
            if (hp != 0 && flash != null && flash.isActiveAndEnabled)
                flash.Changed(hp);
            if (hp < 0 && animator != null && animator.isActiveAndEnabled)
                animator.PlayHit();
        }
        finally
        {
            try
            {
                if (hp != 0 && drop != null && drop.isActiveAndEnabled)
                    drop.Changed(hp);
            }
            finally
            {
                // Per-hit loot runs before death can destroy the source object.
                if (hp != 0 && death != null && death.isActiveAndEnabled)
                    death.Changed(hp);
            }
        }
    }

    public readonly struct DmgTrackChange : IDisposable
    {
        private readonly RObj owner;
        private readonly bool showVitalNumbers;

        internal DmgTrackChange(RObj owner, bool showVitalNumbers)
        {
            this.owner = owner;
            this.showVitalNumbers = showVitalNumbers;
        }

        public void Dispose() { if (owner != null) owner.EndDmgTrackChange(showVitalNumbers); }
    }

    private static bool IsDmgTrackParameter(string key)
    {
        return key == "health" || key == "mana" || key == "shield" ||
            key == "registered_damage" || key == "show_message";
    }

    public void RecalcPars(bool showVitalNumbers = true)
    {
        using var dmgTrackChange = BeginDmgTrackChange(showVitalNumbers: showVitalNumbers);

        curPars.Clear();
        
        onRoundStart.Clear();
        onBattleStart.Clear();
        
        if (dbObj != null)
        {
            curPars.Add("level", dbObj.pars["level"] + upgradePars["level"]);
        }
        else
        {
            curPars.Add("level", 1 + upgradePars["level"]);
        }

        if (dbObj != null)
        {
            var lvl = GetPar("level");
            if (lvl == 0) lvl = 1;
            var rar = GetPar("rarity");
            //if (rar == 0) rar = 1;
            
            foreach (var v in dbObj.pars)
            {
                if (v.Key == "level") continue;
                float vv = v.Value;
                if (scalablePars.Contains(v.Key))
                {
                    vv = vv * MathF.Pow(1.1f, lvl + rar - 1);
                }
                AddFinal(v.Key, vv);
            }
        }

        foreach (var v in upgradePars)
        {
            if (v.Key != "level")
                AddFinal(v.Key, v.Value);
        }   

        foreach (var v in inventory)
        {
            if (!v.upgradePars.ContainsKey("used_slot"))
            {
                v.upgradePars.Add("used_slot", -1);    
            }
            
            //thwbbb
            if (v.upgradePars["used_slot"] < 0 || v.it == ItemType.projectile || v.it == ItemType.monster) continue;
            
            onBattleStart.AddRange(v.dbObj.onBattleStart);
            onRoundStart.AddRange(v.dbObj.onRoundStart);     
                
            foreach (var a in  v.curPars)//v.dbObj.pars)
            {
                if (a.Key == "amount") continue;
                if (a.Key == "rarity") continue;
                if (a.Key == "level") continue;
                if (a.Key == "exp") continue;
                if (a.Key == "max_stack") continue;
                if (a.Key == "subtype") continue;
                if (a.Key == "adorn_count") continue;
                

                
                AddFinal(a.Key, v.GetPar(a.Key));
            }
        }
        
        //
        foreach (var v in adorments)
        {
            if (!v.upgradePars.ContainsKey("used_slot"))
            {
                v.upgradePars.Add("used_slot", -1);    
            }
            
            onBattleStart.AddRange(v.dbObj.onBattleStart);
            onRoundStart.AddRange(v.dbObj.onRoundStart);  
            
            //thwbbb
            //if (v.upgradePars["used_slot"] < 0 || v.it == ItemType.projectile) continue;
            
            foreach (var a in v.dbObj.pars)
            {
                if (a.Key == "amount") continue;
                if (a.Key == "rarity") continue;
                if (a.Key == "level") continue;
                
                AddFinal(a.Key, v.GetPar(a.Key));
            }
        }
        
        foreach (var v in buffs)
        {
            onBattleStart.AddRange(v.dbObj.onBattleStart);
            onRoundStart.AddRange(v.dbObj.onRoundStart);
            
            //if (v.upgradePars["used_slot"] < 0) continue;
            foreach (var a in v.dbObj.pars)
            {
                if (a.Key == "amount") continue;
                if (a.Key == "level") continue;
                if (a.Key == "rarity") continue;
                
                AddFinal(a.Key, v.GetPar(a.Key));
            }
        }
        //debuffs
        foreach (var v in timedBuffs)
        {
            if (v.GetPar("instant") == 1) continue;
            
            onBattleStart.AddRange(v.onBattleStart);
            onRoundStart.AddRange(v.onRoundStart);
            
            foreach (var a in v.dbObj.pars)
            {
                if (a.Key == "amount") continue;
                if (a.Key == "rarity") continue;
                if (a.Key == "level") continue;
                
                AddFinal(a.Key, v.GetPar(a.Key));
            }
        }
        
        //global buffs from main player
        if (RID != "main_player" && tags.Count > 0 && tags[0] == "player")
        {
            //apply global buffs from player
            foreach (var v in MainStates.instance.mainPlayer.buffs)
            {
                if (v.dbObj.ID.IndexOf("global") >= 0)
                {
                    if (v.dbObj.labelis.Count > 0 && !v.dbObj.labelis.Contains(dbObj.ID)) continue;
                    
                    onBattleStart.AddRange(v.onBattleStart);
                    onRoundStart.AddRange(v.onRoundStart);
                    
                    foreach (var v1 in  v.dbObj.pars)
                    {
                        if (v1.Key == "amount") continue;
                        if (v1.Key == "level") continue;
                        if (v1.Key == "rarity") continue;
                        
                        AddFinal(v1.Key, v.GetPar(v1.Key));
                    }
                    
                }
            }
        }
        
        if (upgradePars.ContainsKey("registered_damage"))
            curPars.TryAdd("registered_damage", upgradePars["registered_damage"]);
        
        //maybe here ?
        if (it == ItemType.projectile && dbObj.pars["instant"] == 1)
        {
            if (owner == null)
            {
                Debug.LogError("NO OWNER");
                owner = MainStates.instance.mainPlayer;
            }
            //naverno ne sovsem tak, thwbbb
            //curPars.TryAdd("attack", owner.GetPar("attack") * GetPar("attack_prc") + GetPar("attack"));
            
            //curPars.TryAdd("level", dbObj.pars["level"] + upgradePars["level"]);
            
            upgradePars.TryAdd("cd", 0);
            return;
        }
    }

    public float GetMainPar(string val)
    {
        if (val == "battle_power")
        {
            return GetMainPar("attack") + GetMainPar("max_health") + GetMainPar("def");
        }
        
        if (val == "attack")
        {
            if (it == ItemType.projectile)
            {
                if (owner != null)
                {
                    var f1 = owner.GetMainPar("attack");
                    var f2 = GetPar("attack_prc");
                    var f3 = GetPar("attack");
                    return f1*f2 + f3;
                }
            }
            
            return GetPar("attack") * (1 + GetPar("attack_prc"));
        }
        
        if (val == "magic")
        {
            if (it == ItemType.projectile)
            {
                if (owner != null)
                {
                    var f1 = owner.GetMainPar("magic");
                    var f2 = GetPar("magic_prc");
                    var f3 = GetPar("magic");
                    return f1*f2 + f3;
                }
            }
            
            return GetPar("magic") * (1 + GetPar("magic_prc"));
        }
        
        if (val == "health")
        {
            return GetPar("health") * (1 + GetPar("health_prc"));
        }
        
        if (val == "max_health")
        {
            return GetPar("max_health") * (1 + GetPar("max_health_prc"));
        }
        
        if (val == "def")
        {
            return GetPar("def") * (1 + GetPar("def_prc"));
        }

        return GetPar(val);


    }
    
    public float GetPar(string val)
    {
        var current = curPars;
        if (val == "battle_power")
        {
            float power = current["attack"] + current["health"] + current["def"];
            current["battle_power"] = power;
            return power;
        }

        if (current.TryGetValue(val, out float value))
            return val == "health" ? value - current["registered_damage"] : value;

        if (upgradePars.TryGetValue(val, out value)) return value;
        var definition = dbObj;
        return definition != null && definition.pars.TryGetValue(val, out value) ? value : 0;
    }

    public void SetPar(string key, float val)
    {
        using var dmgTrackChange = BeginDmgTrackChange();
        if (upgradePars.ContainsKey(key))
        {
            upgradePars[key] = val;
        }
        else
        {
            upgradePars.Add(key, val);
        }
        RecalcPars();
    }

    public void AddFinal(string key, float val)
    {
        if (curPars.ContainsKey(key))
        {
            curPars[key] += val;
        }
        else
        {
            curPars.Add(key, val);
        }
    }
    public void ChangePar(string key, float val, bool doRecalc = true)
    {
        using var dmgTrackChange = BeginDmgTrackChange(doRecalc || IsDmgTrackParameter(key));
        if (upgradePars.ContainsKey(key))
        {
            upgradePars[key] += val;
        }
        else
        {
            upgradePars.Add(key, val);
        }
        
        //we always redo cd ? thwbbb
        if (key == "cd") curPars[key] = upgradePars[key];
        

        if (key == "exp")
        {
            float l0 = GetPar("level");
            MainStates.instance.GetMeExpPars(this, out float rat, out float cr, out float cm, out float lvl);
            upgradePars["c_exp"] = cr;
            upgradePars["max_c_exp"] = cm;

            if (lvl != l0)
            {
                EventManager.INV("lvlup", new ArgPass{who = this});
                upgradePars["level"] = lvl-1;
            }
            
        }
        
        if (doRecalc)
            RecalcPars();
    }
    

    public void AddViz(string what)
    {
        string other = "";
        string change = "";
        if (what.IndexOf('#') >= 0)
        {
            other = what.Substring(what.IndexOf('#') + 1);
            what = what.Substring(0, what.IndexOf('#'));
        }
        
        if (visuals.ContainsKey(what)) return;

        if (ConfigLoader.GetMetaParamValue(ConfigLoader.MetaParam.coord_mode_xz) > 0)
        {
            if (what == "coll") change = "coll3D";
            if (what == "select") change = "select3D";
            if (what == "pick") change = "pick3D";
            if (what == "receive") change = "receive3D";
            if (what == "blood") change = "blood3D";
            if (what == "range") change = "range3D";
        }
        
        if (!ResourceHolder.instance.XD.ContainsKey(what))
        {
            visuals.Add(what, null);
            return;
        }
        
        //Debug.Log(what + " " + main);
        GameObject nn = null;
        if (what == "buyable")
        {
            nn = GameObject.Instantiate(ResourceHolder.instance.XD[change != "" ? change : what]);
            nn.transform.parent = main.transform;
            nn.transform.localPosition = Vector3.zero;
        }
        else
        {
            nn = GameObject.Instantiate(ResourceHolder.instance.XD[change != "" ? change : what], main.transform);
            nn.transform.localPosition = Vector3.zero;
        }


        visuals.Add(what, nn);

        if (other != "")
        {
            nn.GetComponent<ComponentBehavior>().Set(other);
            nn.SendMessage("AfterSet", other, SendMessageOptions.DontRequireReceiver);
        }
    }

    public void RemoveViz(string what)
    {
        if (visuals.ContainsKey(what))
        {
            GameObject.Destroy(visuals[what]);
            visuals.Remove(what);
        }

    }

    public bool HasVis(string what)
    {
        return visuals.ContainsKey(what) && visuals[what] != null;
    }


    public RObj Clone()
    {
        var str = JsonConvert.SerializeObject(this);
        var y = JsonConvert.DeserializeObject<RObj>(str);
        y.dbObj = dbObj;
        y.it = it;
        //var g = (RObj)JsonConvert.DeserializeObject(str);
        for (int i = 0; i < y.actSkills.Count; i++)
        {
            y.actSkills[i].it = actSkills[i].it;
            y.actSkills[i].dbObj = y.actSkills[i].dbID == actSkills[i].dbID
                ? actSkills[i].dbObj : DatabaseAll.instance.GetDBItemByID(y.actSkills[i].dbID);
            y.actSkills[i].owner = y;
        }
        for (int i = 0; i < y.buffs.Count; i++)
        {
            y.buffs[i].it = buffs[i].it;
            y.buffs[i].dbObj = buffs[i].dbObj;
            y.buffs[i].owner = y;
        }
        for (int i = 0; i < y.timedBuffs.Count; i++)
        {
            y.timedBuffs[i].it = timedBuffs[i].it;
            y.timedBuffs[i].dbObj = timedBuffs[i].dbObj;
            y.timedBuffs[i].owner = y;
        }
        for (int i = 0; i < y.inventory.Count; i++)
        {
            y.inventory[i].it = inventory[i].it;
            y.inventory[i].dbObj = inventory[i].dbObj;
            y.inventory[i].owner = y;
        }
        
        for (int i = 0; i < y.adorments.Count; i++)
        {
            y.adorments[i].it = adorments[i].it;
            y.adorments[i].dbObj = adorments[i].dbObj;
            y.adorments[i].owner = y;//?
            y.adorments[i].owner2 = y;
        }

        y.dynamic = dynamic;
        
        return y;
        //return Cloner.Clone(this);
    }

    public RObj()
    {
        
    }
    public RObj(string id, ItemType tp)
    {
        RID = id;
        it = tp;

        //thwbbb
        if (tp == ItemType.task)
        {
            upgradePars.Add("level", 0);
        }
    }
    
    public RObj(string id, int amount, int level, bool withEmpty, Vector3 position, bool withVisual, ItemType tp, string overID = "", RObj own = null, 
        bool isEnemy = false, GameObject overVis = null, GameObject asMainViz = null, int rarity = 0, Dictionary<string, float> addPars = null)
    {
        owner = own;
        it = tp;
        dbID = id;
        
        if (tp == ItemType.monster)
            dbObj = DatabaseAll.instance.heroes[id];
        else if (tp == ItemType.projectile)
            dbObj = DatabaseAll.instance.skills[id];
        else if (tp == ItemType.item)
            dbObj = DatabaseAll.instance.items[id];
        else if (tp == ItemType.building)
            dbObj = DatabaseAll.instance.buildings[id];


        if (dbObj != null && dbObj.dynamic != "")
        {
            dynamic = ConfigLoader.Instance.allDynamic[dbObj.dynamic];
        }

        upgradePars.Add("amount", amount);
        upgradePars.Add("level", level > 0 ? level-1 : 0);
        upgradePars.Add("registered_damage", 0);
        upgradePars.Add("registered_mana", 0);
        upgradePars.Add("used_slot", -1);
        upgradePars.Add("exp", 0);
        upgradePars.Add("rarity", rarity);

        if (addPars != null)
        {
            foreach (var p in addPars)
            {
                ChangePar(p.Key, p.Value, false);
            }
        }
        
        if (overID == "")
        {
            RID = id + "_" + RandomStringGenerator.GenerateRandomString(5);
        }
        else
        {
            RID = overID;
        }
        
        if (tp == ItemType.monster)
        {
            foreach (var v in dbObj.skills)
            {
                var g = DatabaseAll.instance.CreateProjectile(this, v, Vector3.zero, false, false);
                actSkills.Add(g);
            }
            
            foreach (var v in dbObj.traits)
            {
                var g = DatabaseAll.instance.CreateProjectile(this, v, Vector3.zero, false, false);
                buffs.Add(g);
            }
            
            if (isEnemy)
            {
                tags.Add("enemy");
                allyTags.Add("enemy");
                enemyTags.Add("player");
            }
            else
            {
                tags.Add("player");
                allyTags.Add("player");
                enemyTags.Add("enemy");
                
            }
        }
        
        
        RecalcPars();        
        
        if (withEmpty)
        {
            if (asMainViz != null)
            {
                var uр = asMainViz.AddComponent<ObjHolder>();
                uр.obj = this;
                main = asMainViz;
            }
            else
            {
                var rr = new GameObject();
                rr.name = dbObj != null ? dbObj.ID : id;
                rr.transform.parent = MainStates.instance.root;
                main = rr;

                var u = main.AddComponent<ObjHolder>();
                u.obj = this;
                rr.transform.position = position;
                if (overVis != null && overVis.transform.parent != null)
                {
                    rr.transform.SetParent(overVis.transform.parent);
                }                
            }


        }

        if (withVisual)
        {
            if (tp == ItemType.projectile)
            {
                var c = ResourceHolder.instance.GetMeSkillEtc(owner.dbObj, id);
                GameObject proj = ResourceHolder.instance.emptyProj;
                GameObject projHit = ResourceHolder.instance.emptyProj;
                if (c != null && c.proj != null) proj = c.proj;
                var bb = GameObject.Instantiate(proj, main.transform);
                visuals.Add("vis_main", bb);   
                effect = c == null ? projHit : c.projHit;
                selfEffect = c == null ? null : c.effSelf;
                angle = c == null ? 0 : c.angle;
            }
            else if (tp == ItemType.monster)
            {
                if (overVis != null)
                {
                    if (overVis != asMainViz)
                    {
                        overVis.transform.parent = main.transform;
                        visuals.Add("vis_main", overVis);
                    }
                    else
                    {
                        visuals.Add("vis_main", overVis);
                    }
                }
                else
                {
                    var g = ResourceHolder.instance.monsters[dbObj.ID];
                    var bb = GameObject.Instantiate(g, main.transform);
                    var hh = bb.GetComponent<VizRedirect>();
                    if (hh != null && hh.visMain != null)
                        visuals.Add("vis_main", hh.visMain);
                    else visuals.Add("vis_main", bb);                    
                }
                
                if (!MainStates.instance.allMons.ContainsKey(RID))
                    MainStates.instance.allMons.Add(RID, this);
                
            }
            else if (tp == ItemType.item)
            {
                if (overVis != null)
                {
                    overVis.transform.parent = main.transform;
                    visuals.Add("vis_main", overVis); 
                }
                else
                {
                    GameObject g = null;
                    if (ResourceHolder.instance.itemsGO.ContainsKey(dbObj.ID))
                    {
                        g = ResourceHolder.instance.itemsGO[dbObj.ID];                    
                        
                        var bb = GameObject.Instantiate(g, main.transform);
                                                                                          
                        visuals.Add("vis_main", bb);
                    }
                    else
                    {
                        g = new GameObject();
                        var h = g.AddComponent<SpriteRenderer>();
                        h.sprite = ResourceHolder.instance.items[dbObj.ID];
                        
                        g.transform.SetParent(main.transform);
                        g.transform.localPosition = Vector3.zero;
                        visuals.Add("vis_main", g);
                    }

                }
            }

            
        }

        if (tp == ItemType.projectile)
        {
            upgradePars.TryAdd("cd", 0);
        }
        

        
        this.Position = position;
        //Debug.Log(RID);
        MainStates.instance.all.Add(RID, this);
        
        if (tp == ItemType.monster)
        {
            upgradePars.TryAdd("regenEvery", 1);
            MainStates.instance.CheckDynamicsCreate(this);
        }

        if (tp == ItemType.projectile)
        {
            //add on creation
            List<string> adds = new List<string>();
            List<Bon> parsToAdd = new List<Bon>();
            bool isWeaponSkill = false;
            
            //thwbbb
            if (owner == null)
                owner = MainStates.instance.mainPlayer;
            
            if (owner.weaponSKill != null && dbObj.ID == owner.weaponSKill.dbObj.ID)
                isWeaponSkill = true;
            
            foreach (var v in owner.buffs)
            {
                foreach (var v1 in v.addToWhom)
                {
                    if (v1 == "weapon_skill" && isWeaponSkill)
                    {
                        //norm
                    }
                    else if (v1 != dbObj.ID) continue;
                
                    foreach (var v2 in v.addWhat)
                    {
                        if (v2.Key != "")
                            adds.Add(v2.Key);
                        else
                            parsToAdd.Add(v2);
                    }
                }
            }

            foreach (var v in parsToAdd)
            {
                ChangePar(v.Val2, v.Value);
            }
            
            extraBuffs.AddRange(adds);
        }

        if (tp == ItemType.projectile && withEmpty)
        {
            if (GetPar("ricochet") > 0)
            {
                var kk = main.AddComponent<CircleCollider2D>();
                var ll = main.AddComponent<XDricocol>();
                var rigidbody = main.AddComponent<Rigidbody2D>();
                rigidbody.gravityScale = 0;
                main.layer = LayerMask.NameToLayer("Bounce");

                kk.radius /= 3;
            }
        }
    }

    public void AddMeta(string newMeta)
    {
        if (newMeta == MainStates.metaCreateLevel)
        {
            if (!META_TAGS.Contains(newMeta))
            {
                META_TAGS.Add(newMeta);
                MainStates.instance.allMetas.Add(RID, this);
            }
        }
        else
        {
            META_TAGS.Add(newMeta);
        }
    }
    
    public void Destroy()
    {
        MainStates.instance.all.Remove(RID);
        //we destroy its skills and passives
        /*
        foreach (var v in actSkills)
        {
            MainStates.instance.all.Remove(RID);
        }
        */
        
        GameObject.Destroy(this.main);
    }


    public void SetScale(bool right)
    {
        var cc = visMain.transform.localScale;
        if (invertScale) right = !right;
        if (right)
        {
            visMain.transform.localScale = new Vector3(-Mathf.Abs(cc.x), cc.y, cc.z);
        }
        else
        {
            visMain.transform.localScale = new Vector3(Mathf.Abs(cc.x), cc.y, cc.z);
        }
    }

    public float GetScale()
    {
        var cc = visMain.transform.localScale;
        if (invertScale) cc.x *= -1;
        return Mathf.Sign(cc.x);
    }
    
}

[System.Serializable]
public class Bon
{
    public string Key = "";
    public int Value = 0;
    //also in addWhat it is a param
    public string Val2 = "";
    public int Val3 = 0;
    public int ValLvl = 0;
    public static Bon operator *(Bon bon, int k)
    {
        if (bon == null) throw new ArgumentNullException(nameof(bon));
        return new Bon
        {
            Key = bon.Key,
            Value = bon.Value * k,
            Val2 = bon.Val2,
            Val3 = bon.Val3,
            ValLvl = bon.ValLvl
        };
    }

    public static Bon operator *(int k, Bon bon) => bon * k;
    
    
}

[System.Serializable]
public class Bon1
{
    public string Key = "";
    public float Value = 0;
    public string Val2 = "";
}

[System.Serializable]
public class Dops
{
    public GameObject what;
    public float val1;
    public float val2;
}

[System.Serializable]
public class ArgPass
{
    public int num;
    public RObj who;
    public string what = "";
    public string what1 = "";
    public GameObject go;
    public Vector3 pos;
    public RObj who2;
    public List<RObj> whats = new List<RObj>();
    public List<Bon> price = new List<Bon>();
}

[System.Serializable]
public enum ItemType
{
    item,
    monster,
    other,
    building,
    gear,
    projectile,
    note,
    task,
    
    unknown
}

[System.Serializable]
public enum SubType
{
    weapon,
    boots,
    offhand,
    shield,
    head,
    ring,
    amulet,
    
    currency,
    
    usable,
    
    none,
    
    unknown
}



[System.Serializable]
public enum RarityType
{
    common = 0,
    uncommon = 1,
    rare = 2,
    epic = 3,
    legendary = 4,
    mythic = 5
}

[System.Serializable]
public enum ItemSlot
{
    none,
    other,        
    body,
    head,
    weapon,
    boots,
    shield,
    gloves,
    ring,
    offhand,
        
    upgrade,
    tempItem,
    amulet,
    secondary,
    all,
        
    slot1,
    slot2,
    slot3

}

[System.Serializable]
public class Seto
{
    public string name = string.Empty;
    public int group = 0;
    public float weight = 1;
    public int amount1 = 1;
    public int amount2 = 1;
    public int shard = 0;
    public string item;
}

[System.Serializable]
public class OneLoot
{
    public string what;
    public int amount;
    public int tier;
    public string lootSet;
    public string lootCond = "death";
}

public enum ElementType
{
    physical,
    magic,
    pure,

    water,
    fire,
    wood,
    light,
    dark,
    electro,
    ice
}

public enum TravelType
{
    linear = 0,
    parabolik = 1,
    from_above = 2,
    center_spawn = 3,
    custom = 4
}
