using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class PopupoManager : MonoBehaviour
{
    public static PopupoManager instance;
    
    public GameObject battleWin;
    public GameObject battleLose;
    
    public UIfiller rewards;

    public StringObjectDictionary insiders;

    public GameObject tooltip;
    [SerializeField] private GameObject skillTooltip;
    [SerializeField] private TMP_Text skillTooltipManaCost;
    private ObjHolder skillTooltipHolder;
    private Transform skillTooltipSource;
    public GameObject alert;
    public TextMeshProUGUI alertTxt;
    
    private void Awake()
    {
        instance = this;
        EventManager.SUB("battle_ended", ShowBattleResult);
        EventManager.SUB("show_alert", ShowAlert);
        EventManager.SUB("show_message", (x) =>
        {
            ShowRewards(null,null, "INFO", descr:x.what);
        });
        
    }

    private void ShowAlert(ArgPass obj)
    {
        alertTxt.text = obj.what1;
    }

    public void ShowBattleResult(ArgPass argPass)
    {
        if (argPass.num == 0)
        {
            battleWin.SetActive(true);
            var a =battleWin.GetComponent<GBind>();
        }
        else
        {
            battleLose.SetActive(true);
        }
    }

    Vector2 savedDlt = Vector2.zero;
    public void ShowRewards(List<Bon> rew, List<RObj> rewObj, 
        string header = "Rewards", string descr = "You've found",
        Action onYes = null)
    {
        if (rew == null)
            rew = new List<Bon>();
        if (rewObj == null)
            rewObj = new List<RObj>();
        
        rewards.selfReward = rew;
        rewards.selfRewardObj = rewObj;
        rewards.gameObject.SetActive(true);

        if (savedDlt == Vector2.zero)
        {
            savedDlt = rewards.GetComponent<RectTransform>().sizeDelta;
        }

        if (rew.Count == 0 && rewObj.Count == 0)
        {
            rewards.GetComponent<RectTransform>().sizeDelta = new Vector2(savedDlt.x, savedDlt.y - 200);
        }
        else
        {
            rewards.GetComponent<RectTransform>().sizeDelta = savedDlt;
        }
        
        rewards.header.text = header;
        rewards.description.text = descr;

        if (onYes == null)
        {
            rewards.yes.gameObject.SetActive(false);
            rewards.no.GetComponentInChildren<TextMeshProUGUI>().text = "OK";
        }
        else
        {
            rewards.yes.gameObject.SetActive(true);
            rewards.yes.onClick.RemoveAllListeners();
            rewards.yes.onClick.AddListener(() =>
            {
                onYes();
                rewards.gameObject.SetActive(false);
            });
            rewards.no.GetComponentInChildren<TextMeshProUGUI>().text = "NO";
        }
    }

    public void ShowRewardsInside(List<Bon> rew, string what)
    {
        var f0 = insiders[what].GetComponent<UIfiller>();
        f0.selfReward = rew;
        f0.OnEnable();

        if (insiders.ContainsKey(what + "1"))
        {
            f0 = insiders[what + "1"].GetComponent<UIfiller>();
            f0.selfReward = rew;
            f0.OnEnable();
        }
    }

    public void ShowTooltip(Transform b)
    {
        var ff = b.GetComponentInParent<ObjHolder>();
        if (ff == null || ff.obj == null)
        {
            MainStates.instance.lastTooltip = null;
            return;
        }
        MainStates.instance.lastTooltip = null;
        if (ff) MainStates.instance.lastTooltip = ff.obj;
        if (MainStates.instance.lastTooltip == null)
        {
            var c = b.GetComponentInParent<Buyable>().curDynamic;
            var itm = DatabaseAll.instance.CreateItem("empty", 1);
            itm.dynamic = c;
            MainStates.instance.lastTooltip = itm;
        }

        if (tooltip.activeInHierarchy)
            tooltip.GetComponent<UIfiller>()?.OnEnable();
        else
            tooltip.SetActive(true);
        tooltip.GetComponent<ItemTooltipPrice>()?.Bind(MainStates.instance.lastTooltip);
        PlaceBottomLeftToSourceTopRight(b, tooltip.GetComponent<RectTransform>());
    }

    public void HideTooltip()
    {
        tooltip.SetActive(false);
    }

    public void ShowSkillTooltip(Transform source, RObj skill)
    {
        if (skillTooltip == null || skill == null || Tooltip.noTooltip || DragObject.inDrag) return;
        if (skillTooltipHolder == null) skillTooltipHolder = skillTooltip.GetComponentInChildren<ObjHolder>(true);
        if (skillTooltipHolder == null) return;

        HideTooltip();
        skillTooltipHolder.noTrack = true;
        skillTooltipHolder.obj = skill;
        skillTooltipSource = source;
        if (skillTooltipManaCost != null)
        {
            float manaCost = skill.GetPar("manacost");
            skillTooltipManaCost.gameObject.SetActive(manaCost > 0);
            if (manaCost > 0) skillTooltipManaCost.text = $"Mana Cost: {manaCost:0.##}";
        }
        skillTooltip.SetActive(true);
        PlaceBottomLeftToSourceTopRight(source, (RectTransform)skillTooltip.transform);
    }

    public void HideSkillTooltip(Transform source)
    {
        if (skillTooltipSource != source || skillTooltip == null) return;
        skillTooltipSource = null;
        skillTooltip.SetActive(false);
        if (skillTooltipHolder != null) skillTooltipHolder.obj = null;
    }

    private float dx = 20;
    public void PlaceBottomLeftToSourceTopRight(Transform sourceTransform, RectTransform target, int ind = 2)
    {
        if (sourceTransform == null || target == null)
            return;

        RectTransform source = sourceTransform.GetComponent<RectTransform>();
        if (source == null)
            return;

        RectTransform targetParent = target.parent as RectTransform;
        if (targetParent == null)
            return;

        Vector3[] sourceCorners = new Vector3[4];
        source.GetWorldCorners(sourceCorners);

        Canvas canvas0 = sourceTransform.GetComponentInParent<Canvas>();
        
        Canvas canvas = target.GetComponentInParent<Canvas>();
        if (canvas == null)
            return;

        Vector3 sourceTopRightWorld = sourceCorners[ind];
        Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (canvas0 != null && canvas0.renderMode == RenderMode.WorldSpace)
            cam = Camera.main;
        
        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(cam, sourceTopRightWorld);
        cam = null;//huynya
        
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(targetParent, screenPoint, cam, out Vector2 localPoint))
        {
            Vector2 pivotOffset = new Vector2(
                target.rect.width * target.pivot.x,
                target.rect.height * target.pivot.y
            );

            target.localPosition = new Vector3(
                localPoint.x + (ind == 2 ? 1 : -1) * (pivotOffset.x + dx),
                localPoint.y + pivotOffset.y,
                target.localPosition.z
            );
        }
        
        Vector3[] endCorners = new Vector3[4];
        target.GetWorldCorners(endCorners);
        //Debug.Log("hh");
        //for (int i = 0; i < endCorners.Length; i++) Debug.Log(endCorners[i]);
        
        if (endCorners[1].y > Screen.height)
        {
            target.localPosition -= new Vector3(0, endCorners[1].y - Screen.height, 0);
        }
        
        if (endCorners[0].y < 0)
        {
            target.localPosition -= new Vector3(0, -endCorners[0].y, 0);
        }

        
        if (endCorners[3].x > Screen.width)
        {
            PlaceBottomLeftToSourceTopRight(sourceTransform, target, 1);
        }
        
        
    }

    public bool IsAnyActive()
    {
        return false;
    }
}
