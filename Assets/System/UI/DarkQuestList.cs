using System;
using TMPro;
using UnityEngine;

public sealed class DarkQuestList : MonoBehaviour
{
    public const string Recruit = "dark_quest_recruit";
    public const string Purchase = "dark_quest_purchase";
    public const string Upgrade = "dark_quest_upgrade";
    public const string Prison = "dark_quest_prison";
    public const string Raven = "dark_quest_raven";
    public const string Cultist = "dark_quest_cultist";

    private static readonly string[] QuestIds = { Recruit, Purchase, Upgrade, Prison, Raven, Cultist };
    private static event Action CompletionChanged;

    [SerializeField] private TMP_Text[] labels;
    [SerializeField] private GameObject[] checkmarks;
    [SerializeField] private Color textColor = new Color32(57, 42, 27, 255);

    public static bool Complete(string id)
    {
        var config = ConfigLoader.Instance;
        var statistics = ModelStatistics.instance;
        if (config == null || !config.allTasks.ContainsKey(id) || statistics == null ||
            MainStates.instance?.playerData == null || statistics.GetStatValue(id, false) >= 1)
            return false;

        statistics.SetStatValue(id, 1);
        CompletionChanged?.Invoke();
        return true;
    }

    private void OnEnable()
    {
        CompletionChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        CompletionChanged -= Refresh;
    }

    private void Refresh()
    {
        var config = ConfigLoader.Instance;
        var statistics = ModelStatistics.instance;
        if (config == null || statistics == null || MainStates.instance?.playerData == null) return;

        for (int i = 0; i < QuestIds.Length; i++)
        {
            if (!config.allTasks.TryGetValue(QuestIds[i], out var quest)) continue;
            var completed = statistics.IsReady(quest.reqFinish, 0, null, null);
            var label = labels[i];
            label.text = quest.description;
            label.color = textColor;
            label.fontStyle = completed ? label.fontStyle | FontStyles.Strikethrough
                                       : label.fontStyle & ~FontStyles.Strikethrough;
            checkmarks[i].SetActive(completed);
        }
    }
}
