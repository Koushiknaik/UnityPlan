using UnityEngine;
using TMPro;

public class QuestTrackerUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private QuestManager questManager;

    [SerializeField] private GameObject trackerPanel;

    [Header("Texts")]
    [SerializeField] private TMP_Text questNameText;
    [SerializeField] private TMP_Text objectiveText;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private TMP_Text tutorialText;
    [SerializeField] private TMP_Text stageText;

    private void Start()
    {
        ConnectQuestManager();
    }

    private void OnEnable()
    {
        ConnectQuestManager();
    }

    private void ConnectQuestManager()
    {
        if (questManager == null)
            questManager = QuestManager.Instance;

        if (questManager != null)
        {
            questManager.OnQuestUpdated -= RefreshUI;
            questManager.OnQuestUpdated += RefreshUI;
        }

        RefreshUI();
    }

    private void OnDisable()
    {
        if (questManager != null)
        {
            questManager.OnQuestUpdated -= RefreshUI;
        }
    }

    public void RefreshUI()
    {
        if (trackerPanel == null)
            return;

        if (!Era.Hud.TamerPreferences.Tracker ||
            questManager == null ||
            questManager.ActiveQuest == null ||
            questManager.QuestCompleted ||
            questManager.CurrentObjective == null)
        {
            trackerPanel.SetActive(false);
            return;
        }

        QuestData quest = questManager.ActiveQuest;
        QuestObjective objective = questManager.CurrentObjective;

        trackerPanel.SetActive(true);

        questNameText.text = quest.questName;

        objectiveText.text = objective.objectiveName;

        progressText.text =
            questManager.CurrentProgress + "/" +
            objective.requiredAmount;

        tutorialText.text =
            objective.tutorialInstruction;

        stageText.text =
            "Objective " +
            (questManager.CurrentObjectiveIndex + 1) +
            "/" + quest.objectives.Count;
    }
}