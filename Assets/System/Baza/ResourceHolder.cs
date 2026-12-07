using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class ResourceHolder : MonoBehaviour
{
    [SerializeField] private Color battleMysticColor = Color.red;
    public Sprite defaultTaskIcon;
    public GameObject emptyProj;
    public GameObject effSelf;
    
    public static ResourceHolder instance;

    public StringObjectDictionary monsters;

    public StringSpriteDictionary misc;
    public StringSpriteDictionary avas;
    public StringSpriteDictionary skills;
    public StringSpriteDictionary pars;
    public StringSpriteDictionary diaAvas;
    public StringSpriteDictionary tasks;
    public StringSpriteDictionary dynamics;

    public IntColorDictionary rareColors;
    public IntStringDictionary rareString;
    public IntSpriteDictionary rareFrame;
    public IntSpriteDictionary slotFrame;
    public IntSpriteDictionary buildingIcons;
    
    public StringColorDictionary elemColors;
    
    public StringSpriteDictionary items;
    public StringSpriteDictionary buildings;
    
    public StringObjectDictionary itemsGO;
    public StringObjectDictionary buildingsGO;
    
    
    public List<SkillEtc> skillEffects = new List<SkillEtc>();
    
    public StringObjectDictionary XD;
    
    public StringObjectDictionary miscGO;
    public StringObjectDictionary uiGO;

    public StringObjectDictionary skillsWorld;
    public StringAudioclipDictionary sounds;
    
    [Header("HERO CLASSES")]
    public StringObjectDictionary heroClasses;   
    public StringSpriteDictionary heroClassesAvas;
    
    [Header("Dungeons")]
    public StringSpriteDictionary dungeons;
    [Header("Add resources")]
    public StringSpriteDictionary addResources;
    
    [Header("Default slashes")]
    public IntObjectDictionary defaultSlashes;
    
    [Header("Extra skills")]
    public StringObjectDictionary extraSkills;
    public Sprite GetDiaAva(string what)
    {
        if (what == "") return null;
        return diaAvas[what];
    }
    public Sprite GetAva(string str)
    {
        if (avas.ContainsKey(str)) return avas[str];
        return null;
    }
    public Sprite GetMisc(string str)
    {
        return null;
    }

    public GameObject toAct;
    public void Reenable(GameObject go)
    {
        toAct = go;
        //StartCoroutine(Reenable1(go));
    }

    private void LateUpdate()
    {
        if (toAct != null)
        {
            toAct.SetActive(true);
            toAct = null;
        }
    }

    public IEnumerator Reenable1(GameObject go)
    {
        go.SetActive(true);
        yield return null;
    }
    
    public void Init()
    {
        instance = this;
        monsters.AddRange(heroClasses);
        avas.AddRange(heroClassesAvas);
        items.AddRange(addResources);
    }
    
    public SkillEtc GetMeSkillEtc(Obj who, string sklName)
    {
        
        var tt = (who.ID + sklName).ToLower();
        //Debug.Log(tt);
        
        foreach (var v in skillEffects)
        {
            bool check = true;
            foreach (var b in v.conds)
            {
                if (tt.IndexOf(b.ToLower()) < 0)
                {
                    check = false;
                    break;
                }
            }

            if (check)
            {
                return v;
            }
        }
        
        tt = (who.ID + sklName + "_any").ToLower();
        
        foreach (var v in skillEffects)
        {
            bool check = true;
            foreach (var b in v.conds)
            {
                if (tt.IndexOf(b.ToLower()) < 0)
                {
                    check = false;
                    break;
                }
            }

            if (check)
            {
                return v;
            }
        }
        

        return null;
    }

    public GameObject GetGameobject(string id)
    {
        if (monsters.ContainsKey(id)) return  monsters[id];
        if (itemsGO.ContainsKey(id)) return  itemsGO[id];
        if (buildingsGO.ContainsKey(id)) return  buildingsGO[id];
        return null;
    }
    
    public Sprite GetIcon(string id)
    {
        if (monsters.ContainsKey(id)) return  avas[id];
        if (items.ContainsKey(id)) return items[id];
        //if (buildingsGO.ContainsKey(id)) return  buildingsGO[id];
        return null;
    }
    
    public bool TryGetSkillIcon(string skillId, out Sprite icon, string heroId = null)
    {
        // Shared skills can carry a hero-specific icon under heroId/skillId.
        if (!string.IsNullOrEmpty(heroId) &&
            skills.TryGetValue(heroId + "/" + skillId, out icon) && icon != null)
            return true;
        return skills.TryGetValue(skillId, out icon);
    }

    public Sprite GetIcon(RObj r, bool shard = false)
    {
        if (r.dynamic != null)
        {
            var g = UtilsControl.GetLowest(r.dynamic.id);
            if (dynamics.ContainsKey(g))
                return dynamics[g];
        }

        string ww = "";
        if (r.it != ItemType.task)
        {
            ww = r.dbObj.ID;
            if (shard && r.shardID != "") ww = r.shardID;
        }

        if (r.it == ItemType.item)
        {
            return items[ww];
        }
        else if (r.it == ItemType.monster)
        {
            return avas[ww];
        }
        else if (r.it == ItemType.projectile)
        {
            return TryGetSkillIcon(ww, out var icon, r.owner?.dbID) ? icon : skills[ww];
        }
        else if (r.it == ItemType.building)
        {
            return buildings[ww];
        }
        else if (r.it == ItemType.task)
        {
            if (!tasks.ContainsKey(r.RID)) return defaultTaskIcon;
            return tasks[r.RID];
        }

        return null;
    }
    public void GetResult(UnoAll a, RObj r)
    {
        float reso = 0;
        if (a.param == "cd")
        {
            int h = 0;
        }
        //prices ?
        if (a.param == "sell")
        {
            var gg = UpgradeSystem.instance.GetPrice(r, a.param);
            var oo = a.GetComponent<GBind>();
            var ff = (int)r.GetPar("count_sell");
            if (ff == 0) ff = 1;
            oo.GetImage("icon").sprite = items[gg[0].Key];
            oo.GetText("price").text = (gg[0].Value * ff).ToString();
            
            
            //a.transform.Find("icon").GetComponent<Image>().sprite = items[gg[0].Key];
            //a.transform.Find("icon/price").GetComponent<TextMeshProUGUI>().text = gg[0].Value.ToString();
            return;
        }
        else if (a.param == "upgrade" || a.param == "buy" || a.param == "unlock")
        {
            var oo = a.GetComponent<GBind>();
            var gg = UpgradeSystem.instance.GetPrice(r, a.param);
            var o1 = oo.GetComponent<CanvasGroup>();
            if (o1 == null) oo.AddComponent<CanvasGroup>();
            
            if (r.GetPar("max") == 1 || gg[0].Value < 0)
            {
                oo.GetComponent<CanvasGroup>().alpha = 0;
                oo.GetComponent<Button>().interactable = false;
                return;
            }
            else
            {
                oo.GetComponent<CanvasGroup>().alpha = 1;
                oo.GetComponent<Button>().interactable = true;
            }
            
            
            //red color should be only exact items
            for (int i = 0; i < 3; i++)
            {
                var ss = (i == 0 ? "" : i.ToString());
                oo.GetImage("icon" + ss)?.gameObject.SetActive(false);
                oo.GetText("price"  + ss)?.gameObject.SetActive(false);
            }
            
            for (int i = 0; i < gg.Count; i++)
            {
                var bb = MainStates.instance.HaveAmount(new List<Bon>{gg[i]});
                var ss = (i == 0 ? "" : i.ToString());
                var dd = oo.GetImage("icon" + ss);
                if (dd != null)
                {
                    dd.gameObject.SetActive(true);
                    oo.GetText("price" + ss).gameObject.SetActive(true);

                    dd.sprite = items[gg[i].Key];
                    oo.GetText("price" + ss).text = (bb ? "" : "<color=red>") + gg[i].Value + (bb ? "" : "</color>");
                }
            }
            
            return;
        }

        if (a.param == "real_name" && r.dbObj != null &&
            r.dbObj.parsStr.TryGetValue("realName", out var realName) && !string.IsNullOrWhiteSpace(realName))
        {
            a.GetComponent<TextMeshProUGUI>().text = realName;
            return;
        }
        
        if (a.param == "real_job")
        {
            a.GetComponent<TextMeshProUGUI>().text = r.dbObj.parsStr["realJob"];
            return;
        }
        
        if (a.param == "battle_job1")
        {
            var label = a.GetComponent<TextMeshProUGUI>();
            string job = r.dbObj.parsStr["job1"];
            bool isMystic = string.Equals(job, "Mystic", StringComparison.OrdinalIgnoreCase) ||
                (job != null && job.IndexOf("Mystic", StringComparison.OrdinalIgnoreCase) >= 0 &&
                 System.Text.RegularExpressions.Regex.IsMatch(job, @"^\s*<color=[^>]+>\s*Mystic\s*</color>\s*$",
                     System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant));
            label.text = isMystic ? "Mystic" : job;
            label.color = isMystic ? battleMysticColor : Color.white;
            return;
        }

        if (a.param == "job1")
        {
            a.GetComponent<TextMeshProUGUI>().text = r.dbObj.parsStr["job1"];
            return;
        }
        
        if (a.param == "job2")
        {
            a.GetComponent<TextMeshProUGUI>().text = r.dbObj.parsStr["job2"];
            return;
        }
        
        if (a.isPar)
        {
            //fillstat
            var g = a.GetComponent<GBind>();
            if (g)
            {
                float rr = 0;
                if (a.isMainPar) rr = r.GetMainPar(a.param);
                else rr = r.GetPar(a.param);
                if (g.HasKey("icon"))  g.GetImage("icon").sprite = pars[a.param];

                reso = rr;
                string extra = "";
                if (a.addDlt)
                {
                    if (r.dltPars.ContainsKey(a.param))
                    {
                        var val = (int)r.dltPars[a.param];
                        if (val < 0) extra = "<color=red>(" + val + ")</color>";
                        else if (val > 0) extra = "<color=green>(+" + val + ")</color>";
                    }
                }
                
                g.GetText("value").text = ((int)rr).ToString() + extra;
                //
                if (a.hideEmpty)
                {
                    if (rr == 0)
                    {
                        a.GetComponent<CanvasGroup>().alpha = 0;
                        a.GetComponent<LayoutElement>().ignoreLayout = true;
                    }
                    else
                    {
                        a.GetComponent<CanvasGroup>().alpha = 1;
                        a.GetComponent<LayoutElement>().ignoreLayout = false;
                    }
                }
                //
                if (a.hideEmptyAndBelow)
                {
                    if (rr <= 0)
                    {
                        a.GetComponent<CanvasGroup>().alpha = 0;
                        a.GetComponent<LayoutElement>().ignoreLayout = true;
                    }
                    else
                    {
                        a.GetComponent<CanvasGroup>().alpha = 1;
                        a.GetComponent<LayoutElement>().ignoreLayout = false;
                    }
                }
                //
            }

            if (a.param == "health" || a.param == "mana" || a.param == "c_exp")
            {
                reso = r.GetPar(a.param);
                if (g)
                {
                    if (g.HasKey("fill"))
                    {
                        g.GetImage("fill").fillAmount = r.GetPar(a.param) / r.GetPar("max_" + a.param);
                    }
                        
                }
                else
                {
                    a.GetComponent<Image>().fillAmount = r.GetPar(a.param) / r.GetPar("max_" + a.param);
                }
            }
            return;
        }
        
        if (a.param == "exp" && a.TryGetComponent(out Slider expBar))
        {
            MainStates.instance.GetMeExpPars(r, out float progress, out _, out _, out _);
            expBar.SetValueWithoutNotify(Mathf.Lerp(expBar.minValue, expBar.maxValue, progress));
            return;
        }

        if (a.GetComponent<Image>() != null)
        {
            var img = a.GetComponent<Image>();
            if (a.param == "id")
            {
                img.sprite = GetIcon(r);
            }
            if (a.param == "shard_id")
            {
                img.sprite = GetIcon(r, true);
                img.enabled = true;
            }
            else if (a.param == "cd")
            {
                var s1 = r.GetPar("cd");
                var s2 = r.GetPar("cooldown");
                img.fillAmount = s1 / s2;
                reso = s1;
                //Debug.Log(r.RID + " " + s1 + " " + s2);
            }
            else if (a.param == "tier")
            {
                reso = (int)r.GetPar("tier");
                img.color = rareColors[(int)reso];
            }
            else if (a.param == "rarity")
            {
                reso = (int)r.GetPar("rarity");
                img.color = rareColors[(int)reso];
            }
            else if (a.param == "rarity_frame")
            {
                reso = (int)r.GetPar("rarity");
                img.sprite = rareFrame[(int)reso];
            }
            else if (a.param == "slot")
            {
                Sprite icon = null;
                if (r.dbObj.pars.TryGetValue("slot", out var slot) && slot >= 0)
                    slotFrame.TryGetValue((int)slot, out icon);

                img.sprite = icon;
                img.color = icon != null ? Color.white : Color.clear;
                a.SetSlotBadgeVisible(icon != null);
            }
            else if (a.param == "exp")
            {
                MainStates.instance.GetMeExpPars(r, out float rat,out float cr, out float cm, out float lvl);
                img.fillAmount = rat;
            }
            else if (a.param2 != "")
            {
                img.fillAmount = r.GetPar(a.param) / r.GetPar(a.param2);
            }

            if (a.param2 == "is_met")
            {
                var ff = ModelStatistics.instance.Codex_IsMonsterMet(r.dbObj.ID);
                if (!ff) img.color = Color.black;
                else img.color = Color.white;
            }
        }
        else if (a.GetComponent<TextMeshProUGUI>() != null)
        {
            var txt = a.GetComponent<TextMeshProUGUI>();
            if (a.param == "id" || a.param == "real_name")
            {
                if (r.dynamic != null)
                {
                    txt.text = ConfigLoader.Instance.GetMeLocale(r.dynamic.id);
                }
                else if (r.dbObj != null)
                    txt.text = a.pref + ConfigLoader.Instance.GetMeLocale(r.dbObj.ID);
                else
                    txt.text = a.pref + ConfigLoader.Instance.GetMeLocale(r.RID);
            }
            else if (a.param.IndexOf("str_") >= 0)
            {
                var cc = a.param.Substring(4);
                txt.text = r.dbObj.parsStr[cc];
            }
            else if (a.param == "label")
            {
                txt.text = ConfigLoader.Instance.GetMeLocale(r.dbObj.labelis[0]);
            }
            else if (a.param == "description")
            {
                if (r.dynamic != null)
                {
                    txt.text = ConfigLoader.Instance.GetMeLocale(r.dynamic.id + "_descr", null, r);
                }
                else if (r.dbObj != null)
                {
                    txt.text = ConfigLoader.Instance.GetMeLocale(r.dbObj.ID + "_descr", null, r);
                }
                else
                    txt.text = ConfigLoader.Instance.GetMeLocale(r.RID + "_descr",null, r);
            }
            else if (a.param == "rarity")
            {
                txt.text = rareString[(int)r.GetPar("rarity")];
                txt.color = rareColors[(int)r.GetPar("rarity")];
            }
            else if (a.param == "rarity_num")
            {
               txt.text = ((int)r.GetPar("rarity")).ToString();
            }
            else if (a.isStat)
            {
                if (a.param2 != "")
                {
                    txt.text = ModelStatistics.instance.GetStatValue(a.param) + "/" +
                               ModelStatistics.instance.GetStatValue(a.param2);
                }
                else
                    txt.text = ModelStatistics.instance.GetStatValue(a.param).ToString();
            }
            else if (a.param2 != "")
            {
                txt.text = a.pref + r.GetPar(a.param).ToString(a.NumberFormat) + "/" + r.GetPar(a.param2).ToString(a.NumberFormat);
            }
            else
            {
                var e = r.GetPar(a.param) + a.addVal;
                if (!a.ignoreOnce && e == 1 && a.param == "amount") txt.text = "";
                else txt.text = a.pref + e.ToString(a.NumberFormat);

                if (a.hideEmpty) a.GetComponent<CanvasGroup>().alpha = e != 0 ? 1 : 0;
                if (a.hideEmptyAndBelow) a.GetComponent<CanvasGroup>().alpha = e > 0 ? 1 : 0;
            }
            
            if (a.param2 == "is_met")
            {
                var ff = ModelStatistics.instance.Codex_IsMonsterMet(r.dbObj.ID);
                if (!ff) txt.text = "???";
                //else txt.text = "???";
            }
        }

    }
}

[System.Serializable]
public class SkillEtc
{
    public GameObject effSelf;
    public List<string> conds = new List<string>();
    public GameObject projHit;
    [Tooltip("Draw the impact at the projectile's position when it collides.")]
    public bool hitEffectAtProjectile;
    public GameObject proj;
    [Min(0), Tooltip("Delay in seconds before releasing projectiles. With naprig, counted from arrival and the start of the attack animation.")]
    public float projDelay;
    [Tooltip("Measure Proj Delay from the first attack clip frame using the video clock.")]
    public bool syncProjectileToAttackVideo;
    [Tooltip("Optional projectile origin in attack video UV coordinates (bottom-left origin). Zero keeps the default spawn point.")]
    public Vector2 projectileOriginUV;
    public string projHitMark = "";

    public float angle = 0;
    //1 is above
    public int projSpawnType = 0;

    //public GameObject 
}
