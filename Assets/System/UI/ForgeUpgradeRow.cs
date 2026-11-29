using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class ForgeUpgradeRow : MonoBehaviour
{
    [SerializeField] private ForgeController controller;
    [SerializeField] private string parameter;
    [SerializeField] private float increment;
    [SerializeField] private float displayScale = 1;
    [SerializeField] private float displayOffset;
    [SerializeField] private string suffix;
    [SerializeField] private string currency = "gold";
    [SerializeField, Min(1)] private int cost;
    [SerializeField] private Button upgradeButton;
    [SerializeField] private TMP_Text valuePreview;
    [SerializeField] private TMP_Text costAmount;
    [SerializeField] private Image currencyIcon;

    private const float UpgradeEffectLifetime = 2.6f;
    private const float FlareWidth = 20f;
    private const float FlareHeight = 10f;
    private GameObject upgradeEffect;
    private Coroutine effectExpiry;

    public string Parameter => parameter;
    public float Increment => increment;
    public string Currency => currency;
    public int Cost => cost;
    public bool CanUpgrade => controller != null && controller.HasSelection && increment > 0 && cost > 0 &&
        !string.IsNullOrEmpty(parameter) && !string.IsNullOrEmpty(currency) &&
        MainStates.instance.GetItemsCount(currency) >= cost;

    public void Upgrade() => controller.Upgrade(this);

    public void Refresh()
    {
        costAmount.text = cost.ToString(CultureInfo.InvariantCulture);
        if (ResourceHolder.instance != null)
            currencyIcon.sprite = ResourceHolder.instance.GetIcon(currency);

        bool hasItem = controller != null && controller.HasSelection;
        valuePreview.text = hasItem
            ? Format(controller.Selected.GetPar(parameter)) + " > <color=green>" +
                Format(controller.Selected.GetPar(parameter) + increment) + "</color>"
            : "—";
        upgradeButton.interactable = CanUpgrade;
    }

    internal void PlayUpgradeEffect(GameObject prefab)
    {
        if (prefab == null || !isActiveAndEnabled || !(transform is RectTransform slot)) return;
        ClearUpgradeEffect();
        upgradeEffect = new GameObject("Upgrade Effect", typeof(RectTransform), typeof(RectMask2D));
        var clip = (RectTransform)upgradeEffect.transform;
        clip.SetParent(slot, false);
        clip.anchorMin = Vector2.zero;
        clip.anchorMax = Vector2.one;
        clip.offsetMin = clip.offsetMax = Vector2.zero;

        var effectTransform = Instantiate(prefab, clip, false).transform;
        effectTransform.localPosition = Vector3.zero;
        // The horizontal flare uses only the middle of its particle texture.
        effectTransform.localScale = new Vector3(slot.rect.width / FlareWidth, slot.rect.height / FlareHeight, 1f) * 2;
        effectExpiry = StartCoroutine(ExpireUpgradeEffect());
    }

    private IEnumerator ExpireUpgradeEffect()
    {
        yield return new WaitForSecondsRealtime(UpgradeEffectLifetime);
        effectExpiry = null;
        ClearUpgradeEffect();
    }

    private void OnDisable() => ClearUpgradeEffect();

    private void ClearUpgradeEffect()
    {
        if (effectExpiry != null) StopCoroutine(effectExpiry);
        effectExpiry = null;
        if (upgradeEffect != null)
        {
            upgradeEffect.SetActive(false);
            Destroy(upgradeEffect);
        }
        upgradeEffect = null;
    }

    private string Format(float value) =>
        (value * displayScale + displayOffset).ToString("0.##", CultureInfo.InvariantCulture) + suffix;
}
