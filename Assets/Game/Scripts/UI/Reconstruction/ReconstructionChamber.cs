
using UnityEngine;
using System;

public class ReconstructionChamber : MonoBehaviour
{
    [Header("Player References")]
    [SerializeField] private PlayerInventory playerInventory;
    [SerializeField] private MonsterCollection monsterCollection;

    [Header("Current Reconstruction")]
    [SerializeField] private ItemData activeCard;

    [SerializeField] private long startTimeTicks;

    [SerializeField] private long finishTimeTicks;

    public ItemData ActiveCard => activeCard;

    public bool HasActiveJob => activeCard != null;

    public bool IsReady =>
        HasActiveJob && RemainingSeconds <= 0;

    public event Action OnChamberChanged;

    public double RemainingSeconds
    {
        get
        {
            if (!HasActiveJob)
                return 0;

            long remainingTicks =
                finishTimeTicks - DateTime.UtcNow.Ticks;

            return Math.Max(
                0,
                TimeSpan.FromTicks(remainingTicks)
                    .TotalSeconds
            );
        }
    }

    public float Progress
    {
        get
        {
            if (!HasActiveJob)
                return 0f;

            double totalSeconds =
                TimeSpan.FromTicks(
                    finishTimeTicks - startTimeTicks
                ).TotalSeconds;

            if (totalSeconds <= 0)
                return 1f;

            return Mathf.Clamp01(
                1f - (float)(
                    RemainingSeconds / totalSeconds
                )
            );
        }
    }

 

    public bool StartReconstruction(ItemData card)
    {
        if (HasActiveJob)
            return false;

        if (card == null ||
            card.itemType != ItemType.MonsterCard ||
            card.monsterData == null)
            return false;

        if (!monsterCollection.HasSpace)
        {
            Debug.Log("Monster collection is full!");
            return false;
        }

        if (playerInventory.GetItemCount(card) < 1)
            return false;

        DateTime now = DateTime.UtcNow;

        activeCard = card;

        startTimeTicks = now.Ticks;

        finishTimeTicks = now.AddSeconds(
            Mathf.Max(1f, card.reconstructionTime)
        ).Ticks;

        if (!playerInventory.RemoveItem(card, 1))
        {
            ClearJob();
            return false;
        }

        AudioManager.Instance?.PlaySound(SoundType.ReconstructionStart);
        OnChamberChanged?.Invoke();

        Debug.Log(
    "Reconstruction started: " +
    card.monsterData.monsterName
);

        if (QuestManager.Instance != null)
        {
            Debug.Log(
                "[RECONSTRUCTION QUEST CHECK] " +
                "Monster: " + card.monsterData.monsterName +
                " | Objective Index: " +
                QuestManager.Instance.CurrentObjectiveIndex +
                " | Objective Type: " +
                QuestManager.Instance.CurrentObjective?.objectiveType +
                " | Target ID: " +
                QuestManager.Instance.CurrentObjective?.targetID
            );

            QuestManager.Instance.ReportProgress(
                QuestObjectiveType.StartReconstruction,
                card.monsterData.monsterName,
                1
            );
            Debug.Log(
    "[AFTER RECONSTRUCTION REPORT] " +
    "[AFTER RECONSTRUCTION REPORT] " +
    "Objective Index: " +
    QuestManager.Instance.CurrentObjectiveIndex +
    " | Progress: " +
    QuestManager.Instance.CurrentProgress +
    " | Quest Completed: " +
    QuestManager.Instance.QuestCompleted
);
        }

        return true;

    }

    public bool CollectMonster()
    {
        if (!IsReady || !monsterCollection.HasSpace)
            return false;

        MonsterData data = activeCard.monsterData;

        if (data == null)
            return false;

        if (!monsterCollection.AddMonster(data))
            return false;

        ClearJob();

        AudioManager.Instance?.PlaySound(SoundType.ReconstructionComplete);
        OnChamberChanged?.Invoke();

        // Report quest progress
        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.ReportProgress(
                QuestObjectiveType.CompleteReconstruction,
                data.monsterName,
                1
            );
        }

        return true;
    }

    private void ClearJob()
    {
        activeCard = null;

        startTimeTicks = 0;

        finishTimeTicks = 0;
    }
    public ReconstructionSaveData CaptureSaveData(
    ItemDatabase database)
    {
        return new ReconstructionSaveData
        {
            hasData = true,

            hasActiveJob = HasActiveJob,

            cardItemID = HasActiveJob
                ? database.GetItemID(activeCard)
                : "",

            startTimeTicks = startTimeTicks,

            finishTimeTicks = finishTimeTicks
        };
    }
    public void LoadSaveData(
    ReconstructionSaveData data,
    ItemDatabase database)
    {
        // Compatibility with older saves.
        if (data == null || !data.hasData)
            return;

        if (!data.hasActiveJob)
        {
            ClearJob();

            OnChamberChanged?.Invoke();

            return;
        }

        ItemData card =
            database.GetItem(data.cardItemID);

        if (card == null ||
            card.itemType != ItemType.MonsterCard ||
            card.monsterData == null)
        {
            throw new Exception(
                "Saved reconstruction card not found: " +
                data.cardItemID
            );
        }

        if (data.startTimeTicks <= 0 ||
            data.finishTimeTicks <= data.startTimeTicks ||
            data.finishTimeTicks > DateTime.MaxValue.Ticks)
        {
            throw new Exception(
                "Invalid reconstruction timestamps."
            );
        }

        // Restore without consuming another card.
        activeCard = card;

        startTimeTicks = data.startTimeTicks;

        finishTimeTicks = data.finishTimeTicks;

        OnChamberChanged?.Invoke();

        Debug.Log(
            IsReady
            ? "Reconstruction completed offline."
            : "Reconstruction progress restored."
        );
    }
}
