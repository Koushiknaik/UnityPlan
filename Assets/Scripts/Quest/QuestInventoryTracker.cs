using System;
using UnityEngine;

public class QuestInventoryTracker : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private QuestManager questManager;

    [SerializeField]
    private PlayerInventory playerInventory;

    private bool isChecking;
    private bool checkRequested;

    private void OnEnable()
    {
        ConnectReferences();
    }

    private void Start()
    {
        ConnectReferences();
    }

    private void ConnectReferences()
    {
        if (questManager == null)
        {
            questManager = QuestManager.Instance;
        }

        if (playerInventory == null)
        {
            playerInventory =
                FindFirstObjectByType<PlayerInventory>();
        }

        if (questManager == null ||
            playerInventory == null)
        {
            return;
        }

        // Prevent duplicate event subscriptions.
        questManager.OnQuestUpdated -= CheckInventory;
        questManager.OnQuestUpdated += CheckInventory;

        playerInventory.OnInventoryChanged -= CheckInventory;
        playerInventory.OnInventoryChanged += CheckInventory;

        CheckInventory();
    }

    private void OnDisable()
    {
        if (questManager != null)
        {
            questManager.OnQuestUpdated -= CheckInventory;
        }

        if (playerInventory != null)
        {
            playerInventory.OnInventoryChanged -= CheckInventory;
        }
    }

    public void CheckInventory()
    {
        if (SaveManager.Instance != null &&
            (SaveManager.Instance.IsLoading ||
             SaveManager.Instance.IsEvolutionRestorePending))
            return;

        if (questManager == null ||
            playerInventory == null)
        {
            return;
        }

        // Prevent recursive event calls.
        if (isChecking)
        {
            checkRequested = true;
            return;
        }

        isChecking = true;

        try
        {
            do
            {
                checkRequested = false;

                CheckCurrentObjective();
            }
            while (checkRequested);
        }
        finally
        {
            isChecking = false;
        }
    }

    private void CheckCurrentObjective()
    {
        QuestObjective objective =
            questManager.CurrentObjective;

        if (objective == null)
            return;

        if (objective.objectiveType !=
            QuestObjectiveType.CollectItem)
        {
            return;
        }

        if (string.IsNullOrEmpty(objective.targetID))
        {
            Debug.LogWarning(
                "CollectItem objective has no Target ID."
            );

            return;
        }

        int totalQuantity = 0;

        for (int i = 0;
             i < playerInventory.UnlockedSlots;
             i++)
        {
            PlayerInventory.InventorySlot slot =
                playerInventory.Items[i];

            if (slot == null ||
                slot.IsEmpty ||
                slot.quantity <= 0)
            {
                continue;
            }

            if (!string.Equals(
                slot.itemData.itemID,
                objective.targetID,
                StringComparison.Ordinal))
            {
                continue;
            }

            // Only count cards that have not expired.
            if (CardExpirationSystem.IsMonsterCard(
                slot.itemData))
            {
                if (slot.cardExpirationTicks == null)
                    continue;

                foreach (long ticks
                         in slot.cardExpirationTicks)
                {
                    if (!CardExpirationSystem.IsExpired(
                        ticks))
                    {
                        totalQuantity++;
                    }
                }
            }
            else
            {
                totalQuantity += slot.quantity;
            }
        }

        questManager.SetObjectiveProgress(
            QuestObjectiveType.CollectItem,
            objective.targetID,
            totalQuantity
        );
    }
}
