using System;
using System.Collections.Generic;
using UnityEngine;

public class QuestManager : MonoBehaviour
{
    public static QuestManager Instance
    {
        get;
        private set;
    }
    [Header("Tutorial Settings")]
    [SerializeField] private QuestData tutorialQuest;

    [SerializeField] private MonsterCollection monsterCollection;
    [SerializeField] private MonsterParty monsterParty;
    [SerializeField] private MonsterSummoner monsterSummoner;

    private string tutorialMonsterUniqueID;
    [Header("Starting Quest")]
    [SerializeField] private QuestData startingQuest;
    [Tooltip("Register any future quest assets here. The starting quest is registered automatically.")]
    [SerializeField] private QuestData[] additionalQuests;

    [Header("Reward Settings")]
    [SerializeField] private PlayerInventory playerInventory;
    [SerializeField]
    private bool startQuestAutomatically = true;

    private QuestData activeQuest;

    private int currentObjectiveIndex;

    private int currentProgress;

    private bool questCompleted;
    private bool hasRestoredQuestState;
    private readonly HashSet<string> completedQuestIDs =
        new HashSet<string>(StringComparer.Ordinal);

    private bool IsProgressBlocked =>
        SaveManager.Instance != null &&
        (SaveManager.Instance.IsLoading ||
         SaveManager.Instance.IsEvolutionRestorePending);

    public event Action OnQuestUpdated;

    public event Action<QuestData> OnQuestCompleted;

    public QuestData ActiveQuest => activeQuest;

    public int CurrentObjectiveIndex =>
        currentObjectiveIndex;

    public int CurrentProgress => currentProgress;

    public bool QuestCompleted => questCompleted;

    public QuestObjective CurrentObjective
    {
        get
        {
            if (activeQuest == null ||
                questCompleted ||
                currentObjectiveIndex < 0 ||
                currentObjectiveIndex >=
                activeQuest.objectives.Count)
            {
                return null;
            }

            return activeQuest.objectives[
                currentObjectiveIndex
            ];
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        if (!hasRestoredQuestState &&
            startQuestAutomatically &&
            startingQuest != null &&
            activeQuest == null)
        {
            StartQuest(startingQuest);
        }
    }
    public bool IsTutorialEvolution(MonsterEvolutionData evolution)
    {
        if (tutorialQuest == null ||
            activeQuest != tutorialQuest ||
            questCompleted ||
            evolution == null ||
            evolution.originalMonster == null)
        {
            return false;
        }

        string monsterID = evolution.originalMonster.monsterID;

        return IsCurrentObjective(
            QuestObjectiveType.StartEvolution,
            monsterID
        ) ||
        IsCurrentObjective(
            QuestObjectiveType.CompleteEvolution,
            monsterID
        );
    }

    public void RememberTutorialMonster(
        OwnedMonster monster,
        MonsterEvolutionData evolution)
    {
        if (monster == null ||
            !IsTutorialEvolution(evolution))
        {
            return;
        }

        tutorialMonsterUniqueID = monster.uniqueID;

        Debug.Log(
            "[TUTORIAL MONSTER] " +
            tutorialMonsterUniqueID
        );

        SaveManager.Instance?.RequestSave();
    }
    public bool StartQuest(QuestData quest)
    {
        if (quest == null ||
            quest.objectives == null ||
            quest.objectives.Count == 0)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(quest.questID))
        {
            Debug.LogError("Quest ID must not be empty: " + quest.name);
            return false;
        }

        if (IsQuestCompleted(quest))
            return false;

        if (activeQuest != null && !questCompleted)
            return false;

        for (int i = 0; i < quest.objectives.Count; i++)
        {
            QuestObjective objective = quest.objectives[i];

            if (objective == null)
            {
                Debug.LogError(
                    $"Quest objective Element {i} is NULL!"
                );

                return false;
            }

            if (objective.requiredAmount <= 0)
            {
                Debug.LogError(
                    $"Invalid quest objective Element {i}: " +
                    $"{objective.objectiveName} | " +
                    $"Required Amount: {objective.requiredAmount}"
                );

                return false;
            }
        }
        activeQuest = quest;

        currentObjectiveIndex = 0;

        currentProgress = 0;

        questCompleted = false;

        Debug.Log(
            "[QUEST STARTED] " + quest.questName
        );

        OnQuestUpdated?.Invoke();

        return true;
    }
    public void SetObjectiveProgress(
    QuestObjectiveType objectiveType,
    string targetID,
    int amount)
    {
        if (IsProgressBlocked)
            return;

        QuestObjective objective = CurrentObjective;

        if (objective == null)
            return;

        if (!IsCurrentObjective(
            objectiveType,
            targetID))
        {
            return;
        }

        int newProgress = Mathf.Clamp(
            amount,
            0,
            objective.requiredAmount
        );

        if (currentProgress == newProgress)
            return;

        currentProgress = newProgress;

        Debug.Log(
            "[QUEST PROGRESS] " +
            objective.objectiveName + " | " +
            currentProgress + "/" +
            objective.requiredAmount
        );

        if (currentProgress >=
            objective.requiredAmount)
        {
            CompleteCurrentObjective();
        }
        else
        {
            OnQuestUpdated?.Invoke();
        }
    }
    public void ReportProgress(
        QuestObjectiveType objectiveType,
        string targetID,
        int amount = 1)
    {
        if (IsProgressBlocked)
            return;

        QuestObjective objective = CurrentObjective;
        Debug.Log(
    "[QUEST REPORT DEBUG] " +
    "Received Type: " + objectiveType +
    " | Expected Type: " + objective?.objectiveType +
    " | Received ID: '" + targetID + "'" +
    " | Expected ID: '" + objective?.targetID + "'" +
    " | ID Match: " +
    string.Equals(
        objective?.targetID,
        targetID,
        StringComparison.Ordinal
    ) +
    " | Progress: " + currentProgress +
    " | Required: " + objective?.requiredAmount +
    " | Amount: " + amount
);
        if (objective == null || amount <= 0)
            return;

        if (objective.objectiveType != objectiveType)
            return;

        if (!string.IsNullOrEmpty(objective.targetID) &&
            !string.Equals(
                objective.targetID,
                targetID,
                StringComparison.Ordinal))
        {
            return;
        }

        currentProgress += Mathf.Min(
            amount,
            objective.requiredAmount - currentProgress
        );

        Debug.Log(
            "[QUEST PROGRESS] " +
            objective.objectiveName + " | " +
            currentProgress + "/" +
            objective.requiredAmount
        );

        if (currentProgress >=
            objective.requiredAmount)
        {
            CompleteCurrentObjective();
        }
        else
        {
            OnQuestUpdated?.Invoke();
        }
    }
    private bool GiveObjectiveRewards(
     QuestObjective objective)
    {
        if (objective.rewards == null ||
            objective.rewards.Length == 0)
        {
            return TryReturnTutorialCompanion();
        }

        if (playerInventory == null)
        {
            playerInventory =
                FindFirstObjectByType<PlayerInventory>();
        }

        if (playerInventory == null)
        {
            Debug.LogError(
                "Quest reward failed: Inventory missing!"
            );

            return false;
        }

        // Validate rewards before removing the companion.
        foreach (QuestItemReward reward in objective.rewards)
        {
            if (reward == null ||
                reward.item == null ||
                reward.quantity <= 0 ||
                (reward.item.itemType != ItemType.Material &&
                 reward.item.itemType != ItemType.Consumable))
            {
                Debug.LogError(
                    "Invalid reward in objective: " +
                    objective.objectiveName
                );

                return false;
            }
        }

        // Return the training companion if this is
        // the final tutorial objective.
        if (!TryReturnTutorialCompanion())
            return false;

        foreach (QuestItemReward reward in objective.rewards)
        {
            playerInventory.GiveQuestMaterialReward(
                reward.item,
                reward.quantity
            );
        }

        return true;
    }
    private void CompleteCurrentObjective()
    {
        QuestObjective objective = CurrentObjective;

        if (objective == null)
            return;

        if (!GiveObjectiveRewards(objective))
        {
            currentProgress = 0;
            OnQuestUpdated?.Invoke();
            return;
        }

        currentObjectiveIndex++;

        currentProgress = 0;

        if (currentObjectiveIndex >=
            activeQuest.objectives.Count)
        {
            CompleteQuest();
            return;
        }

        AudioManager.Instance?.PlaySound(SoundType.Objective);
        Debug.Log(
            "[NEXT OBJECTIVE] " +
            CurrentObjective.objectiveName
        );

        OnQuestUpdated?.Invoke();
    }

    private void CompleteQuest()
    {
        questCompleted = true;
        completedQuestIDs.Add(activeQuest.questID);

        Debug.Log(
            "[QUEST COMPLETED] " +
            activeQuest.questName
        );

        OnQuestUpdated?.Invoke();

        AudioManager.Instance?.PlaySound(SoundType.QuestFinished);
        OnQuestCompleted?.Invoke(activeQuest);
    }

    public bool IsCurrentObjective(
        QuestObjectiveType objectiveType,
        string targetID)
    {
        QuestObjective objective = CurrentObjective;

        if (objective == null)
            return false;

        if (objective.objectiveType != objectiveType)
            return false;

        return string.IsNullOrEmpty(objective.targetID)
            || string.Equals(
                objective.targetID,
                targetID,
                StringComparison.Ordinal
            );
    }

    public bool IsQuestCompleted(QuestData quest)
    {
        return quest != null &&
            !string.IsNullOrWhiteSpace(quest.questID) &&
            completedQuestIDs.Contains(quest.questID);
    }

    public IEnumerable<QuestData> CompletedQuests()
    {
        if (IsQuestCompleted(startingQuest)) yield return startingQuest;
        if (additionalQuests == null) yield break;
        var seen = new HashSet<QuestData> { startingQuest };
        foreach (var quest in additionalQuests)
            if (IsQuestCompleted(quest) && seen.Add(quest)) yield return quest;
    }

    private QuestData ResolveQuest(string questID)
    {
        QuestData result = null;

        if (startingQuest != null &&
            string.Equals(startingQuest.questID, questID,
                StringComparison.Ordinal))
        {
            result = startingQuest;
        }

        if (additionalQuests != null)
        {
            foreach (QuestData quest in additionalQuests)
            {
                if (quest == null ||
                    !string.Equals(quest.questID, questID,
                        StringComparison.Ordinal))
                    continue;

                if (result != null && result != quest)
                    throw new Exception("Duplicate quest ID: " + questID);

                result = quest;
            }
        }

        return result;
    }

    public QuestSystemSaveData CaptureSaveData()
    {
        if (activeQuest != null &&
            (string.IsNullOrWhiteSpace(activeQuest.questID) ||
             ResolveQuest(activeQuest.questID) != activeQuest))
        {
            throw new Exception(
                "Active quest is not registered in QuestManager: " +
                activeQuest.name);
        }

        return new QuestSystemSaveData
        {
            hasData = true,
            tutorialMonsterUniqueID = tutorialMonsterUniqueID,
            activeQuestID = activeQuest != null ? activeQuest.questID : "",
            objectiveIndex = currentObjectiveIndex,
            currentProgress = currentProgress,
            questCompleted = questCompleted,
            completedQuestIDs = new List<string>(completedQuestIDs)
        };
    }

    public void LoadSaveData(QuestSystemSaveData data)
    {
        // Older saves did not store quest state.
        if (data == null || !data.hasData)
            return;

        QuestData restoredQuest = null;
        if (!string.IsNullOrEmpty(data.activeQuestID))
        {
            restoredQuest = ResolveQuest(data.activeQuestID);

            if (restoredQuest == null ||
                restoredQuest.objectives == null ||
                restoredQuest.objectives.Count == 0)
            {
                throw new Exception(
                    "Saved quest is not registered: " + data.activeQuestID);
            }

            int count = restoredQuest.objectives.Count;
            if (data.questCompleted)
            {
                if (data.objectiveIndex != count || data.currentProgress != 0)
                    throw new Exception("Invalid completed quest state.");
            }
            else
            {
                if (data.objectiveIndex < 0 || data.objectiveIndex >= count)
                    throw new Exception("Invalid saved quest objective index.");

                QuestObjective objective =
                    restoredQuest.objectives[data.objectiveIndex];

                if (objective == null ||
                    objective.requiredAmount <= 0 ||
                    data.currentProgress < 0 ||
                    data.currentProgress >= objective.requiredAmount)
                {
                    throw new Exception("Invalid saved quest progress.");
                }
            }
        }
        else if (data.questCompleted ||
                 data.objectiveIndex != 0 ||
                 data.currentProgress != 0)
        {
            throw new Exception("Invalid empty quest state.");
        }

        HashSet<string> restoredCompleted =
            new HashSet<string>(StringComparer.Ordinal);

        if (data.completedQuestIDs != null)
        {
            foreach (string id in data.completedQuestIDs)
            {
                if (!string.IsNullOrWhiteSpace(id))
                    restoredCompleted.Add(id);
            }
        }

        if (restoredQuest != null)
        {
            if (data.questCompleted)
                restoredCompleted.Add(restoredQuest.questID);
            else if (restoredCompleted.Contains(restoredQuest.questID))
                throw new Exception("Active quest is already marked completed.");
        }

        completedQuestIDs.Clear();
        completedQuestIDs.UnionWith(restoredCompleted);

        // Restore directly. Never replay objectives or grant rewards here.
        activeQuest = restoredQuest;
        currentObjectiveIndex = data.objectiveIndex;
        currentProgress = data.currentProgress;
        questCompleted = data.questCompleted;
        hasRestoredQuestState = true;
        tutorialMonsterUniqueID = data.tutorialMonsterUniqueID;
        Debug.Log(
            "[QUEST LOADED] " + data.activeQuestID +
            " | Objective: " + currentObjectiveIndex +
            " | Progress: " + currentProgress +
            " | Completed: " + questCompleted);
    }
    private bool TryReturnTutorialCompanion()
    {
        // Only execute on the final tutorial objective.
        if (tutorialQuest == null ||
            activeQuest != tutorialQuest ||
            currentObjectiveIndex !=
            tutorialQuest.objectives.Count - 1 ||
            CurrentObjective == null ||
            CurrentObjective.objectiveType !=
            QuestObjectiveType.TalkToNPC)
        {
            return true;
        }

        if (string.IsNullOrEmpty(tutorialMonsterUniqueID))
        {
            Debug.LogWarning(
                "No training companion recorded."
            );

            return true;
        }

        if (monsterCollection == null ||
            monsterParty == null ||
            monsterSummoner == null)
        {
            Debug.LogError(
                "Tutorial monster references missing!"
            );

            return false;
        }

        OwnedMonster monster =
            monsterCollection.GetMonsterByID(
                tutorialMonsterUniqueID
            );

        // The training monster is already absent.
        if (monster == null)
        {
            tutorialMonsterUniqueID = "";
            return true;
        }

        if (monsterSummoner.IsMonsterEvolving(monster))
            return false;

        int partyIndex =
            monsterParty.GetPartyIndex(monster);

        if (partyIndex >= 0)
        {
            monsterSummoner.RecallMonster(partyIndex);

            monsterParty.RemoveMonster(partyIndex);

            if (monsterParty.IsEquipped(monster))
                return false;
        }

        if (monsterSummoner.GetCompanion(monster) != null)
            return false;

        if (!monsterCollection.RemoveMonster(monster))
            return false;

        tutorialMonsterUniqueID = "";

        monsterSummoner.RefreshSummonUI();

        Debug.Log(
            "[TUTORIAL] Training companion returned to Village Chief."
        );

        return true;
    }
    public void NotifyQuestRestored()
    {
        // Update UI and reconcile inventory only after loading is complete.
        OnQuestUpdated?.Invoke();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
