using UnityEngine;
using UnityEngine.EventSystems;

public sealed class BattleEnemySkillTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private RObj skill;
    private bool hovered;

    public void Bind(RObj value)
    {
        if (skill == value) return;
        skill = value;
        if (!hovered) return;

        var popups = PopupoManager.instance;
        if (popups == null) return;
        popups.HideSkillTooltip(transform);
        popups.ShowSkillTooltip(transform, skill);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovered = true;
        PopupoManager.instance?.ShowSkillTooltip(transform, skill);
    }

    public void OnPointerExit(PointerEventData eventData) => Hide();

    private void OnDisable() => Hide();

    private void Hide()
    {
        hovered = false;
        PopupoManager.instance?.HideSkillTooltip(transform);
    }
}
