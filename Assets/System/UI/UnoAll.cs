using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UnoAll : MonoBehaviour
{
    public string pref = "";
    public string param = "";
    public string param2 = "";
    public string NumberFormat { get; set; }
    
    public bool isStat;
    public bool isPar;
    public bool isMainPar = false;
    public bool hideEmpty;
    public bool hideEmptyAndBelow;
    public CanvasGroup slotBadge;
    
    
    public bool ignoreOnce = false;
    public bool addDlt = false;
    public int addVal = 0;
    
    public RObj mon;

    public bool isButton;
    public GameObject closeObj;
    private bool done = false;

    private ObjHolder o;
    public void Update()
    {
        if (true) //(mon == null || mon.RID == "" || mon.RID == null)
        {
            if (!o) o = GetComponentInParent<ObjHolder>();
            mon = o.obj;
            if (mon == null || mon.RID == "") return;
        }

        if (!done && isButton)
        {
            GetComponent<Button>().onClick.RemoveAllListeners();
            GetComponent<Button>().onClick.AddListener(() =>
            {
                if (mon != null)
                {
                    MainStates.instance.ClickedSome(mon, this, o);
                    if (closeObj != null)
                        closeObj.SetActive(false);

                    UIfiller.GlobalRefresh();
                }
            });
            done = true;

        }    
            
        if (done) return;
            
        ResourceHolder.instance.GetResult(this, mon);
    }

    private bool slotBadgeResolved;
    private CanvasGroup slotBadgeRoot;

    internal void SetSlotBadgeVisible(bool visible)
    {
        if (!slotBadgeResolved)
        {
            slotBadgeResolved = true;
            slotBadgeRoot = slotBadge;
            var type = transform.parent;
            var top = type != null ? type.parent : null;
            // Older unpacked slots have the same badge hierarchy without a binding.
            if (type != null && type.name == "type" && top != null &&
                (top.name == "top" || top.name == "top (1)") && top.TryGetComponent<Image>(out _))
            {
                if (!top.TryGetComponent(out slotBadgeRoot))
                    slotBadgeRoot = top.gameObject.AddComponent<CanvasGroup>();
            }
        }

        if (slotBadgeRoot == null) return;
        float alpha = visible ? 1f : 0f;
        if (slotBadgeRoot.alpha != alpha) slotBadgeRoot.alpha = alpha;
    }

    private void OnEnable()
    {
        Update();
    }
}
