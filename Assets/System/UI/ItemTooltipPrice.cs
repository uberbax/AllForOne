using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class ItemTooltipPrice : MonoBehaviour
{
    [SerializeField] private RectTransform stats;
    [SerializeField] private RectTransform footer;
    [SerializeField] private RectTransform entryTemplate;

    private readonly List<(RectTransform Root, Image Icon, TMP_Text Amount)> entries = new();
    private RectTransform panel;
    private float panelHeight;
    private Vector2 statsPosition;
    private Sprite goldIcon;
    private ItemTooltipStats itemStats;
    private float previewFooterHeight;

    private void Awake()
    {
        panel = (RectTransform)transform;
        panelHeight = panel.rect.height;
        statsPosition = stats.anchoredPosition;
        itemStats = stats.GetComponent<ItemTooltipStats>();
        var icon = entryTemplate.GetComponentInChildren<Image>(true);
        goldIcon = icon.sprite;
        if (entryTemplate.parent == footer)
            entries.Add((entryTemplate, icon, entryTemplate.GetComponentInChildren<TMP_Text>(true)));
        if (itemStats && footer.gameObject.activeSelf)
            previewFooterHeight = footer.rect.height + 8f;
    }

    public void Bind(RObj item)
    {
        var price = item?.dbObj != null && item.dbObj.ID != "gold" && (item.it == ItemType.item || item.it == ItemType.gear)
            ? UpgradeSystem.instance?.GetPrice(item, "buy")
            : null;
        int count = price?.Count ?? 0;
        if (count > 0 && price.Exists(cost => cost == null || cost.Value < 0 || string.IsNullOrEmpty(cost.Key)))
            count = 0;

        for (int i = 0; i < count; i++)
        {
            if (i == entries.Count)
            {
                var root = Instantiate(entryTemplate, footer);
                entries.Add((root, root.GetComponentInChildren<Image>(true), root.GetComponentInChildren<TMP_Text>(true)));
            }

            var cost = price[i];
            var entry = entries[i];
            var sprite = cost.Key == "gold" ? goldIcon : ResourceHolder.instance?.GetIcon(cost.Key);
            entry.Icon.sprite = sprite;
            entry.Icon.enabled = sprite != null;
            entry.Amount.text = sprite != null ? cost.Value.ToString() : $"{cost.Value} {cost.Key}";
            entry.Root.gameObject.SetActive(true);
        }
        for (int i = count; i < entries.Count; i++) entries[i].Root.gameObject.SetActive(false);

        float rowHeightDelta = itemStats ? itemStats.Bind(item) : 0f;
        float footerHeight = count > 0 ? footer.rect.height + 8f : 0f;
        float extraHeight = rowHeightDelta + footerHeight - previewFooterHeight;
        panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, panelHeight + extraHeight);
        stats.anchoredPosition = statsPosition + Vector2.up * extraHeight;
        footer.gameObject.SetActive(count > 0);
    }
}
