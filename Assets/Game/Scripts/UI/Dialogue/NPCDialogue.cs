using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class NPCQuestDialogue
{
    public QuestData quest;

    [Min(0)]
    public int objectiveIndex;

    [TextArea(3, 6)]
    public string[] dialogueLines;

    public bool completeTalkObjective = true;
}

public class NPCDialogue : MonoBehaviour
{
    [Header("NPC Information")]
    [SerializeField] private string npcID;

    [SerializeField] private string npcName;

    [SerializeField] private Sprite npcPortrait;

    [Header("Default Dialogue")]
    [TextArea(3, 6)]
    [SerializeField] private string[] defaultDialogue;

    [Header("Quest Dialogue")]
    [SerializeField]
    private List<NPCQuestDialogue> questDialogues =
        new List<NPCQuestDialogue>();

    [Header("Completed Quest Dialogue")]
    [SerializeField] private QuestData completedQuest;

    [TextArea(3, 6)]
    [SerializeField] private string[] completedDialogue;

    public void Interact()
    {
        if (DialogueUI.Instance == null)
        {
            Debug.LogError("DialogueUI is missing!");
            return;
        }

        if (DialogueUI.Instance.IsOpen)
            return;

        QuestManager manager = QuestManager.Instance;

        if (manager != null)
        {
            if (manager.QuestCompleted &&
                manager.ActiveQuest == completedQuest &&
                completedDialogue != null &&
                completedDialogue.Length > 0)
            {
                DialogueUI.Instance.ShowDialogue(
                    npcName,
                    npcPortrait,
                    completedDialogue
                );

                return;
            }

            foreach (NPCQuestDialogue entry
                     in questDialogues)
            {
                if (entry == null ||
                    manager.QuestCompleted ||
                    entry.quest != manager.ActiveQuest ||
                    entry.objectiveIndex !=
                    manager.CurrentObjectiveIndex)
                {
                    continue;
                }

                if (entry.dialogueLines == null ||
                    entry.dialogueLines.Length == 0)
                {
                    continue;
                }

                QuestData expectedQuest =
                    manager.ActiveQuest;

                int expectedIndex =
                    manager.CurrentObjectiveIndex;

                DialogueUI.Instance.ShowDialogue(
                    npcName,
                    npcPortrait,
                    entry.dialogueLines,
                    () =>
                    {
                        if (!entry.completeTalkObjective)
                            return;

                        CompleteTalkObjective(
                            expectedQuest,
                            expectedIndex
                        );
                    }
                );

                return;
            }
        }

        DialogueUI.Instance.ShowDialogue(
            npcName,
            npcPortrait,
            defaultDialogue
        );
    }

    private void CompleteTalkObjective(
        QuestData expectedQuest,
        int expectedIndex)
    {
        QuestManager manager = QuestManager.Instance;

        if (manager == null ||
            manager.ActiveQuest != expectedQuest ||
            manager.CurrentObjectiveIndex != expectedIndex)
        {
            return;
        }

        manager.ReportProgress(
            QuestObjectiveType.TalkToNPC,
            npcID,
            1
        );
    }
}