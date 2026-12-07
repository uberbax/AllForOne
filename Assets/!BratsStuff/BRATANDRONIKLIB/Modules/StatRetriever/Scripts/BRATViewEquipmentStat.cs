using System.Globalization;
using TMPro;
using UnityEngine;

namespace BRATANDRONIKLIB
{
    [RequireComponent(typeof(ObjHolder))]
    public sealed class BRATViewEquipmentStat : MonoBehaviour
    {
        public TMP_Text valueLabel;
        public string preferredStat;

        private ObjHolder holder;
        private RObj previousItem;
        private string previousStat;
        private float previousValue;
        private float nextRefresh;

        private void Awake() => holder = GetComponent<ObjHolder>();

        private void OnEnable()
        {
            previousStat = null;
            Refresh();
        }

        private void LateUpdate()
        {
            if (!ReferenceEquals(previousItem, holder.obj) || Time.unscaledTime >= nextRefresh)
                Refresh();
        }

        private void Refresh()
        {
            previousItem = holder.obj;
            nextRefresh = Time.unscaledTime + .2f;
            if (!valueLabel) return;

            ItemTooltipStats.TryGetEquipmentStat(previousItem, preferredStat, out var stat, out var format, out var value);
            if (stat == previousStat && value == previousValue) return;
            previousStat = stat;
            previousValue = value;
            valueLabel.text = stat.Length == 0
                ? "0"
                : value.ToString(format, CultureInfo.InvariantCulture) + "\n<size=65%>" + stat + "</size>";
        }
    }
}
