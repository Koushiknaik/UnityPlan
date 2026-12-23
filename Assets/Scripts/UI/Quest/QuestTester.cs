using UnityEngine;
using UnityEngine.InputSystem;

public class QuestTester : MonoBehaviour
{
    private void Update()
    {
        if (Keyboard.current == null ||
            QuestManager.Instance == null)
            return;

        if (Keyboard.current.f8Key.wasPressedThisFrame)
        {
            QuestObjective objective =
                QuestManager.Instance.CurrentObjective;

            if (objective == null)
                return;

            QuestManager.Instance.ReportProgress(
                objective.objectiveType,
                objective.targetID,
                1
            );
        }
    }
}