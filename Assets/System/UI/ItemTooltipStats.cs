using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(VerticalLayoutGroup))]
public sealed class ItemTooltipStats : MonoBehaviour
{
    // The item sheet stores CRIT in percentage points. Damage multipliers use fractions.
    private static readonly (string Key, string Label, string Format)[] Definitions =
    {
        ("attack", "DMG", "0.##"),
        ("atk_spd", "ATK SPD", "0.0#"),
        ("crit_chance", "CRIT", "0.##'%'"),
        ("crit_dmg", "CRIT DMG", "0.##'%'"),
        ("speed", "SPD", "0.##"),
        ("magic", "MAG", "0.##"),
        ("def", "DEF", "0.##"),
        ("res", "RES", "0.##"),
        ("health", "HP", "0.##"),
        ("max_health", "MAX HP", "0.##"),
        ("mana", "MP", "0.##"),
        ("max_mana", "MAX MP", "0.##"),
        ("dodge", "DODGE", "0.##'%'"),
        ("accuracy", "ACC", "0.##"),
        ("lifesteal_prc", "VAMP", "0.##'%'"),
        ("manasteal_prc", "MP DRAIN", "0.##'%'"),
        ("regen", "REGEN", "0.##"),
        ("pen_cnt", "PEN", "0.##"),
        ("extra_turn", "EX TURN", "0.##"),
        ("attack_prc", "DMG %", "0.##%"),
        ("magic_prc", "MAG %", "0.##%"),
        ("health_prc", "HP %", "0.##%"),
        ("max_health_prc", "MAX HP %", "0.##%"),
        ("def_prc", "DEF %", "0.##%"),
        ("res_prc", "RES %", "0.##%"),
        ("dodge_prc", "DODGE %", "0.##%"),
    };

    private readonly List<ViewPar> rows = new();
    private int previewRowCount;
    private float rowPitch;

    private void Awake()
    {
        foreach (Transform child in transform)
        {
            var row = child.GetComponent<ViewPar>();
            if (!row) continue;
            rows.Add(row);
            if (child.gameObject.activeSelf) previewRowCount++;
        }
        rowPitch = ((RectTransform)rows[0].transform).rect.height + GetComponent<VerticalLayoutGroup>().spacing;
    }

    internal float Bind(RObj item)
    {
        int count = 0;
        if (item != null && !IsPlainItem(item))
        {
            var icons = ResourceHolder.instance.pars;
            foreach (var stat in Definitions)
            {
                var value = ReadValue(item, stat.Key);
                if (value == 0f) continue;
                if (stat.Key == "max_health" && value == ReadValue(item, "health")) continue;
                if (stat.Key == "max_mana" && value == item.GetPar("mana")) continue;

                if (count == rows.Count) rows.Add(Instantiate(rows[0], transform));
                var row = rows[count++];
                row.parName = stat.Key;
                row.parNm.text = stat.Label;
                row.parText.text = value.ToString(stat.Format, CultureInfo.InvariantCulture);
                icons.TryGetValue(stat.Key, out var icon);
                row.parImg.sprite = icon;
                row.parImg.enabled = icon != null;
                row.gameObject.SetActive(true);
            }
        }
        for (int i = count; i < rows.Count; i++) rows[i].gameObject.SetActive(false);
        return (count - previewRowCount) * rowPitch;
    }

    public static bool TryGetEquipmentStat(RObj item, string preferred, out string label, out string format, out float value)
    {
        label = string.Empty;
        format = string.Empty;
        value = 0f;
        if (item == null) return false;
        foreach (var stat in Definitions)
        {
            if (label.Length != 0 && stat.Key != preferred) continue;
            float bonus = ReadValue(item, stat.Key);
            if (bonus == 0f) continue;
            label = stat.Label;
            format = stat.Format;
            value = bonus;
            if (stat.Key == preferred) break;
        }
        return label.Length != 0;
    }

    private static bool IsPlainItem(RObj item)
    {
        var pars = item.dbObj?.pars;
        return pars != null && pars.TryGetValue("subtype", out var subtype) && subtype == MainStates.subtypes["none"] &&
               (!pars.TryGetValue("slot", out var slot) || slot < 0);
    }

    private static float ReadValue(RObj item, string key)
    {
        // Health on an item is an equipment bonus, independent of damage taken by actors.
        if (key == "health" && item.curPars.TryGetValue(key, out float bonus)) return bonus;
        return item.GetPar(key);
    }
}
