using System;
using TMPro;
using UnityEngine;

public sealed class CorvusDialogue : MonoBehaviour
{
    [SerializeField] private MainCycleDark town;
    [SerializeField] private GameObject modal;
    [SerializeField] private PrisonDialogue view;
    [SerializeField] private TMP_Text speaker;
    [SerializeField] private GameObject advanceButton;
    [SerializeField] private GameObject topicOptions;
    [SerializeField] private GameObject[] townWindows;
    [SerializeField] private AudioClip crowCall;

    private string currentLine;
    private string previousLine;
    private string playerReply;

    private RectTransform leaveButton;
    private Vector2 leavePosition;
    private Vector2 topicLeavePosition;
    private float leaveWidth;
    private float topicButtonWidth;

    private void Awake()
    {
        var tavern = GetComponentInChildren<TavernDialogue>(true);
        var tavernView = tavern != null ? tavern.GetComponentInChildren<PrisonDialogue>(true) : null;
        if (tavernView == null) return;

        var source = (RectTransform)tavernView.transform;
        var target = (RectTransform)view.transform;
        MatchLayout(source, target, preservePlacement: true);

        // The tavern parent adds scale before the shared dialogue reaches the town canvas.
        var targetScale = source.lossyScale;
        var parentScale = target.parent.lossyScale;
        target.localScale = new Vector3(targetScale.x / parentScale.x,
            targetScale.y / parentScale.y, targetScale.z / parentScale.z);

        var rightButton = (RectTransform)advanceButton.transform;
        var options = (RectTransform)rightButton.parent;
        leaveButton = (RectTransform)options.Find("but (1)");
        leavePosition = leaveButton.anchoredPosition;
        leaveWidth = leaveButton.rect.width;

        const float columnGap = 8f;
        var rowHeight = Mathf.Max(rightButton.rect.height, leaveButton.rect.height) + 4f;
        topicButtonWidth = (options.rect.width - 2f * columnGap) / 3f;
        var columnStep = topicButtonWidth + columnGap;
        for (int i = 0; i < topicOptions.transform.childCount; i++)
        {
            var button = (RectTransform)topicOptions.transform.GetChild(i);
            var template = i % 2 == 0 ? leaveButton : rightButton;
            MatchLayout(template, button);
            if (i < 2) continue;

            button.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, topicButtonWidth);
            button.anchoredPosition = new Vector2((i - 3) * columnStep, -rowHeight);
        }
        topicLeavePosition = new Vector2(columnStep, -rowHeight);
    }

    private static void MatchLayout(RectTransform source, RectTransform target, bool preservePlacement = false)
    {
        if (!preservePlacement)
        {
            target.anchorMin = source.anchorMin;
            target.anchorMax = source.anchorMax;
            target.pivot = source.pivot;
            target.anchoredPosition3D = source.anchoredPosition3D;
            target.localRotation = source.localRotation;
        }

        target.sizeDelta = source.sizeDelta;
        target.localScale = source.localScale;

        foreach (RectTransform child in source)
            if (target.Find(child.name) is RectTransform counterpart)
                MatchLayout(child, counterpart, preservePlacement && child.name == "dialogueMain");
    }

    public void Talk()
    {
        if (modal.activeSelf) return;

        if (town.cages.activeSelf) town.ClosePrisonCages();
        foreach (var window in townWindows)
            window.SetActive(false);

        speaker.text = "Corvus";
        previousLine = playerReply = string.Empty;
        modal.transform.SetAsLastSibling();
        Show("If you're about to toss a coin into my well, aim a little to the left.",
            "Wait. You can talk?", ExplainSpeech);
        modal.SetActive(true);
        SoundManager.instance?.PlayEffect(crowCall);
    }

    private void ExplainSpeech()
    {
        Show("Corvus, at your service. The old bellkeeper taught me the words to test his speaking charm. It worked on me. Never did work on the bell.",
            "Do you speak to everyone?", ExplainCompany);
    }

    private void ExplainCompany()
    {
        Show("Adventurers, mostly. They bring news from the road. If I take a liking to one, I might point out a safe path or warn them what's waiting around the bend.",
            "Tell me about this town.", ShowTopics);
    }

    private void ShowTopics()
    {
        Show("This is The Redhock Estate. The old family's name is still on the gates. These days, it's the folk inside who keep the place going. What would you like to know?",
            string.Empty, null);
    }

    public void AskAboutTavern() => Answer("The tavern",
        "Anna keeps a warm room upstairs. If you're looking for company on the road, try Roland or Wilmer. Roland will ask for a promise. Wilmer will ask what it's worth.");

    public void AskAboutPrison() => Answer("The prison",
        "Ask Morden for a look downstairs. They feed and train the creatures they've captured. Earn a creature's trust and it may fight beside you. Start by finding out what it likes to eat.");

    public void AskAboutShop() => Answer("The shop",
        "You can buy supplies there or sell what you bring back. Try the buckles before you pay. I watched a man lose his trousers halfway to the gate.");

    public void AskAboutForge() => Answer("The forge",
        "Bring the smith a piece of gear and enough to cover the work. A better edge or a sturdier plate can make all the difference out on the road.");

    private void Answer(string choice, string answer)
    {
        RememberReply(choice);
        Show(answer, "Ask another question", ShowTopics);
    }

    private void Show(string line, string choice, Action next)
    {
        currentLine = line;
        bool showingTopics = next == null;
        topicOptions.SetActive(showingTopics);
        advanceButton.SetActive(!showingTopics);
        if (leaveButton != null)
        {
            leaveButton.anchoredPosition = showingTopics ? topicLeavePosition : leavePosition;
            leaveButton.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, showingTopics ? topicButtonWidth : leaveWidth);
        }
        view.ShowExternalPage(line, choice, "Leave", previousLine, playerReply, () =>
        {
            if (next == null) return;
            RememberReply(choice);
            next();
        }, Leave);
    }

    private void RememberReply(string choice)
    {
        previousLine = currentLine;
        playerReply = choice;
    }

    private void Leave()
    {
        SoundManager.instance?.PlayEffect(crowCall);
        Close();
    }

    private void OnDisable() => Close();

    private void Close()
    {
        modal.SetActive(false);
        view.gameObject.SetActive(false);
    }
}
