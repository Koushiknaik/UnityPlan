using UnityEngine;
using UnityEngine.Events;

public class InteractableObject : MonoBehaviour
{
    [Header("Interaction Settings")]
    [SerializeField] private string interactionName = "Interact";
    [SerializeField] private float interactionRange = 1.5f;

    [Header("Interaction Sprite")]
    [SerializeField] private Sprite interactionSprite;

    [Header("Quest Requirement")]
    [SerializeField] private bool requireQuestProgress;
    [SerializeField] private QuestData requiredQuest;
    [SerializeField, Min(0)] private int minimumObjectiveIndex;
    [SerializeField] private bool allowAfterQuestCompletion = true;

    [Header("Interaction Event")]
    [SerializeField] private UnityEvent onInteract;

    public string InteractionName => interactionName;
    public float InteractionRange => interactionRange;
    public Sprite InteractionSprite => interactionSprite;

    // ---------- Unity Messages ----------

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactionRange);
    }

    // ---------- Public Methods ----------

    public bool CanInteract()
    {
        if (!requireQuestProgress)
            return true;

        QuestManager manager = QuestManager.Instance;

        if (manager == null || requiredQuest == null || IsSaveBusy())
            return false;

        // Previous quests remain unlocked after a new quest begins.
        if (manager.IsQuestCompleted(requiredQuest))
            return allowAfterQuestCompletion;

        return manager.ActiveQuest == requiredQuest &&
               manager.CurrentObjectiveIndex >= minimumObjectiveIndex;
    }

    public void Interact()
    {
        if (!CanInteract())
            return;

        Debug.Log("Interacting with: " + interactionName);
        onInteract?.Invoke();
    }

    // ---------- Private Methods ----------

    private static bool IsSaveBusy()
    {
        return SaveManager.Instance != null &&
               (SaveManager.Instance.IsLoading ||
                SaveManager.Instance.IsEvolutionRestorePending);
    }
}