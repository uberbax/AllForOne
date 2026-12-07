using System;
using System;
using System.Collections;
using System.Collections.Generic;
using Flexalon;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIfiller : MonoBehaviour
{
    public bool noAlpha = false;
    [Header("Count")] 
    public TextMeshProUGUI dopText;
    public string dopAdd = "";
    [SerializeField] private TextMeshProUGUI potionAmountTemplate;
    [SerializeField, Min(-1), Tooltip("Use -1 for the original count, 0 to count occupied fixed slots, or a positive number for a capacity label.")]
    private int countDisplayCapacity = -1;
    
    [Header("Next Prev")]
    public int lo = -1;
    public int hi = -1;
    public int perPage = 10;
    public Button next;
    public Button prev;
    
    [Header("Other")]
    public bool noScale = true;
    public bool ignoreInvAny = true;
    
    public string nm = "";
    // Start is called before the first frame update

    public string compatibility = "";
    public string command = "";
    public string param = "";
    public string param2 = "";
    
    public string clickFunc = "";
    public string fillFunc = "";
    public string replaceClick = "";
    internal bool ItemClicksDisabled => replaceClick == "none";
    

    public List<Transform> slots = new List<Transform>();
    public Transform root;
    public bool asGrid = false;

    [SerializeField, Tooltip("The fixed slots are children of row containers under Root.")]
    private bool fixedSlotsInRows;

    public int FixedSlotCount
    {
        get
        {
            if (!root) return 0;
            if (!fixedSlotsInRows) return root.childCount;

            int count = 0;
            for (int i = 0; i < root.childCount; i++)
                count += root.GetChild(i).childCount;
            return count;
        }
    }

    private Transform GetFixedSlot(int index)
    {
        if (!fixedSlotsInRows) return root.GetChild(index);

        for (int i = 0; i < root.childCount; i++)
        {
            var row = root.GetChild(i);
            if (index < row.childCount) return row.GetChild(index);
            index -= row.childCount;
        }
        throw new ArgumentOutOfRangeException(nameof(index));
    }
    
    public GameObject spawn;

    public static List<UIfiller> instances = new List<UIfiller>();

    public UIfiller otherContext;

    public StringObjectDictionary context;
    public Button take;

    public bool deactivateOverCnt = false;
    [Tooltip("Keep an empty fixed slot visible when its command returns a null item.")]
    public bool showEmptyFixedSlots;

    [Header("Subs for events")] 
    public string subParamChange = "";
    
    [Header("Layouts")]
    public List<FlexalonFlexibleLayout> layouts = new List<FlexalonFlexibleLayout>();
    
    [Header("Some Text")]
    public TextMeshProUGUI header;
    public TextMeshProUGUI description;
    public Button yes;
    public Button no;
    
    
    private void Awake()
    {
        instances.Add(this);
    }

    public static Action acts = null;
    public static void GlobalRefresh()
    {
        foreach (var v in instances)
        {
            if (v.gameObject.activeInHierarchy && v.enabled)
                v.OnEnable();
        }
        
        if (acts != null) acts.Invoke();
    }

    public string saveAsObj = "";
    private List<RObj> savedResult = new List<RObj>();
    public List<Bon> selfReward = new List<Bon>();
    public List<RObj> selfRewardObj = new List<RObj>();
    
    public bool findRobj = false;
    public AddedObject from;
    
    public bool doAdorns = false;
    
    public string asMainCur = "";
    private void Start()
    {
        if (subParamChange != "")
        {
            EventManager.SUB(subParamChange, (x) =>
            {
                if (x.what != "")
                {
                    param = x.what;
                    if (gameObject.activeInHierarchy)
                        OnEnable();
                }
            });
        }

        hi = lo + perPage;
        if (prev != null)
        {
            prev.onClick.AddListener(() =>
            {
                if (lo >= 0 && lo - perPage >= 0)
                {
                    lo -= perPage;
                    hi -= perPage;
                    //do
                    OnEnable();
                }
            });
        }
        
        if (next != null)
        {
            next.onClick.AddListener(() =>
            {
                if (lo >= 0 && savedResult.Count > perPage)
                {
                    lo += perPage;
                    hi += perPage;
                    //do
                    OnEnable();
                }
            });
        }
    }

    public void OnEnable()
    {
        if (!ConfigLoader.parseEnded || !MainStates.instance.all.ContainsKey("main_player"))
        {
            Invoke("OnEnable", 0.1f);
            return;
        }
        
        //Debug.Log("~~~~~~" +nm);
        RObj rr = null;
        int t0 = 0;
        if (findRobj)
        {
            //Debug.Log(gameObject.name);
            rr = GetComponentInParent<ObjHolder>().obj;

            if (doAdorns)
            {
                t0 = (int)rr.GetPar("adorn_count");
                for (int i = 0; i < root.childCount; i++)
                {
                    root.GetChild(i).gameObject.SetActive(i < t0);
                }
            }
        }

        if (from != null)
        {
            rr = from.spawnedUnit;
        }

        List<RObj> res = new List<RObj>();
        if (asMainCur != "")
            res = MainStates.instance.curObjsMany[asMainCur];
        else res = MainStates.instance.GetCommandResult(command, param, transform, rr:rr, param2:param2);
        
        
        if (saveAsObj != "")
        {
            MainStates.instance.curObjsMany[saveAsObj] = res;
        }

        if (dopText != null)
        {
            int count = res.Count;
            int capacity = t0;
            if (countDisplayCapacity >= 0)
            {
                capacity = countDisplayCapacity > 0 ? countDisplayCapacity : FixedSlotCount;
                int slotsToCount = countDisplayCapacity == 0 ? Mathf.Min(count, capacity) : count;
                count = 0;
                for (int i = 0; i < slotsToCount; i++)
                    if (res[i] != null) count++;
            }
            dopText.text = dopAdd + count + "/" + capacity;
        }
        
        savedResult = res;
        if (slots.Count > 0)
        {
            for (int i = 0; i < slots.Count; i++)
            {
                var f = slots[i].GetComponentInChildren<ObjHolder>();
                if (i >= res.Count)
                {
                    f.gameObject.SetActive(false);
                    continue;
                }
                else
                {
                    f.gameObject.SetActive(true);
                }
                
                if (f != null)
                {
                    f.obj = res[i];
                    //zdes
                    var cc = f.GetComponentsInChildren<UnoAll>();
                    for (int l = 0; l < cc.Length; l++) cc[l].mon = null;

                }
            }
        }

        if (root != null)
        {
            if (asGrid)
            {
                for (int i = res.Count; i < root.childCount; i++)
                {
                    root.GetChild(i).gameObject.SetActive(false);
                }

                var d = res.Count - root.childCount;
                for (int i = 0; i < d; i++)
                {
                    var a = GameObject.Instantiate(spawn, root);
                }
                
                for (int i = 0; i < res.Count; i++)
                {
                    var a = root.GetChild(i).gameObject;
                    var b1 = a.GetComponent<AbsHolder>();
                    if (b1 != null)
                    {
                        b1.id = res[i].RID;
                        a.transform.SetAsLastSibling();
                        continue;
                    }
                    
                    if (res[i] == null)
                        a.GetComponentInChildren<CanvasGroup>().alpha = 0;
                    else a.gameObject.SetActive(true);                    
                        
                    a.GetComponent<ObjHolder>().obj = res[i];
                    a.GetComponent<ObjHolder>().noTrack = true;
                    a.GetComponent<ObjHolder>().filler = this;
                    a.GetComponent<ObjHolder>().OnEnable();

                    //a.transform.SetAsLastSibling();
                }
            }
            else
            {
                int slotCount = FixedSlotCount;
                for (int i = 0; i < slotCount; i++)
            {
                var jj = GetFixedSlot(i);
                if (deactivateOverCnt)
                {
                    jj.gameObject.SetActive(i < res.Count);
                }                
                
                if (i >= res.Count)
                {
                    var g = jj.GetComponentInChildren<ObjHolder>();
                    var g1 = jj.GetComponentInChildren<AbsHolder>();
                    if (g1 != null)
                    {
                        //g1.id = res[i].RID;
                        //g1.Start();
                        g1.GetComponent<CanvasGroup>().alpha = 0;
                        g1.GetComponent<CanvasGroup>().blocksRaycasts = false;
                        continue;
                    }
                    
                    if (g != null)
                    {
                        g.filler = this;
                        g.obj = null;
                        if (!noAlpha)
                        {
                            g.GetComponent<CanvasGroup>().alpha = 0;
                            g.GetComponent<CanvasGroup>().blocksRaycasts = false;
                        }
                        //var kk = g.GetComponent<DragObject>();
                        //if (kk != null) kk.enabled = false;
                    }
                }
                else
                {
                    var g = jj.GetComponentInChildren<ObjHolder>();
                    var g1 = jj.GetComponentInChildren<AbsHolder>();
                    if (g1 != null)
                    {
                        var em = g1.GetComponent<CanvasGroup>();
                        if (em == null) em = g1.gameObject.AddComponent<CanvasGroup>();
                        em.alpha = res[i] != null ? 1 : 0;
                        em.blocksRaycasts = res[i] != null;
                        
                        g1.id = res[i].RID;
                        g1.Start();
                        continue;
                    }
                    
                    if (g != null)
                    {
                        g.filler = this;
                        var em = g.GetComponent<CanvasGroup>();
                        if (em == null) em = g.gameObject.AddComponent<CanvasGroup>();
                        em.alpha = res[i] != null || showEmptyFixedSlots ? 1 : 0;
                        em.blocksRaycasts = res[i] != null;
                        g.obj = res[i];
                        //zdes
                        var cc = g.GetComponentsInChildren<UnoAll>();
                        for (int l = 0; l < cc.Length; l++) cc[l].mon = null;  
                        g.OnEnable();
                    }
                    else
                    {
                        var a = GameObject.Instantiate(spawn, jj);

                        var b1 = a.GetComponent<AbsHolder>();
                        if (b1 != null)
                        {
                            b1.id = res[i].RID;
                            a.transform.SetAsLastSibling();
                            continue;
                        }
                        
                        a.GetComponent<ObjHolder>().obj = res[i];
                        a.GetComponent<ObjHolder>().noTrack = true;
                        a.GetComponent<ObjHolder>().filler = this;
                        a.GetComponent<ObjHolder>().OnEnable();
                        if (res[i] == null)
                            a.GetComponentInChildren<CanvasGroup>().alpha = 0;
                        a.transform.SetAsLastSibling();

                    }
                }
            }                
            }

        }

        if (take != null)
        {
            take.onClick.AddListener(() =>
            {
                MainStates.instance.AddItems(savedResult);
            });
        }
        ActivateContext();
        UISystem.instance.Fill(this);
        if (potionAmountTemplate != null) RefreshPotionAmounts();

        for (int i = 0; i < layouts.Count; i++)
        {
            if (layouts[i]) layouts[i].ForceUpdate();
        }
    }

    private void RefreshPotionAmounts()
    {
        foreach (var holder in root.GetComponentsInChildren<ObjHolder>(true))
        {
            if (holder.filler != this) continue;
            var item = holder.obj;
            int amount = item?.dbID is "heal_potion" or "mana_potion" ? (int)item.GetPar("amount") : 0;
            var label = holder.transform.Find(potionAmountTemplate.name)?.GetComponent<TextMeshProUGUI>();
            if (amount <= 0)
            {
                if (label != null) label.gameObject.SetActive(false);
                continue;
            }

            if (label == null)
            {
                label = Instantiate(potionAmountTemplate, holder.transform, false);
                label.name = potionAmountTemplate.name;
            }
            label.text = $"x{amount}";
            label.gameObject.SetActive(true);
        }
    }

    public void ActivateContext()
    {
        
        if (otherContext == null) return;        
        
        foreach (var v in context)
        {
            v.Value.SetActive(false);
        }

        var g = otherContext.clickFunc.Split(',');
        for (int i = 0; i < g.Length; i++)
        {
            if (context.ContainsKey(g[i]))
                context[g[i]].SetActive(true);
        }

    }

    private void OnDestroy()
    {
        instances.Remove(this);
    }
}
