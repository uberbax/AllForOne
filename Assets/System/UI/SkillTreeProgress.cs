using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class SkillTreeProgress : MonoBehaviour
{
    [SerializeField] private ScrollRect scroll;
    [SerializeField] private Slider experience;
    [SerializeField] private TMP_Text level;
    [SerializeField] private TMP_Text experienceText;
    [SerializeField] private TMP_Text skillRunes;

    private RObj hero;

    public void SetHero(RObj selectedHero)
    {
        hero = selectedHero;
    }

    private void OnEnable()
    {
        scroll.StopMovement();
        scroll.content.anchoredPosition = Vector2.zero;
        Refresh();
    }

    private void LateUpdate() => Refresh();

    private void Refresh()
    {
        var state = MainStates.instance;
        if (state == null || !state.HasMain()) return;

        if (hero == null) state.curObjs.TryGetValue("cur_hero", out hero);
        if (hero != null)
        {
            state.GetMeExpPars(hero, out float progress, out float currentExp, out float requiredExp, out _);
            experience.SetValueWithoutNotify(Mathf.Lerp(experience.minValue, experience.maxValue, progress));
            level.SetText("{0:0}", hero.GetPar("level"));
            experienceText.SetText("{0:0}/{1:0}", currentExp, requiredExp);
        }
        skillRunes.SetText("{0:0}", state.GetItemsCount("skill_rune"));
    }
}
