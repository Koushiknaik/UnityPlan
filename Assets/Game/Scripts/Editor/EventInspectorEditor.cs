using UnityEditor;
using UnityEngine;

// Requires GameInspectors.cs (for SectionedEditor) in an "Editor" folder.

[CustomEditor(typeof(BedRecovery)), CanEditMultipleObjects]
public class BedRecoveryEditor : SectionedEditor
{
    protected override void DrawSections()
    {
        Section("Player References", "player");
        Section("Recovery Settings",
            "restDuration", "recoverPlayerHealth",
            "recoverPlayerStamina", "recoverPartyMonsters");

        if (targets.Length == 1 && !IsWiredToInteraction((BedRecovery)target))
        {
            EditorGUILayout.HelpBox(
                "To rest by interacting, add BedRecovery.StartRest to On Interact " +
                "on the Interactable Object.",
                MessageType.Info);
        }
    }

    private static bool IsWiredToInteraction(BedRecovery bed)
    {
        InteractableObject interactable = bed.GetComponent<InteractableObject>();

        if (interactable == null)
            return false;

        using (var serialized = new SerializedObject(interactable))
        {
            SerializedProperty calls =
                serialized.FindProperty("onInteract.m_PersistentCalls.m_Calls");

            for (int i = 0; i < calls.arraySize; i++)
            {
                SerializedProperty call = calls.GetArrayElementAtIndex(i);

                if (call.FindPropertyRelative("m_Target").objectReferenceValue == bed &&
                    call.FindPropertyRelative("m_MethodName").stringValue == "StartRest")
                    return true;
            }
        }

        return false;
    }
}

[CustomEditor(typeof(BuildingEntrance)), CanEditMultipleObjects]
public class BuildingEntranceEditor : SectionedEditor
{
    protected override void DrawSections()
    {
        Section("Building Information", "buildingName");
        Section("Teleport Destination", "destination");
        Require("destination", "Assign a destination, or the entrance does nothing.");
        Section("Settings", "teleportCooldown");

        if (targets.Length == 1)
        {
            Collider2D area = ((BuildingEntrance)target).GetComponent<Collider2D>();
            Warn(area != null && !area.isTrigger,
                "Turn on Is Trigger on the Collider 2D so the player can walk in.");
        }
    }
}

[CustomEditor(typeof(Checkpoint)), CanEditMultipleObjects]
public class CheckpointEditor : SectionedEditor
{
    protected override void DrawSections()
    {
        Section("Checkpoint Settings", "checkpointName", "respawnPosition");

        if (Property("respawnPosition").objectReferenceValue == null)
        {
            EditorGUILayout.HelpBox(
                "No respawn point set, so this object's position is used.",
                MessageType.Info);
        }

        if (targets.Length == 1)
        {
            Collider2D area = ((Checkpoint)target).GetComponent<Collider2D>();
            Warn(area != null && !area.isTrigger,
                "Turn on Is Trigger on the Collider 2D so the player can walk through.");
        }
    }
}

[CustomEditor(typeof(InteractableObject)), CanEditMultipleObjects]
public class InteractableObjectEditor : SectionedEditor
{
    protected override void DrawSections()
    {
        Section("Interaction Settings", "interactionName", "interactionRange");
        Warn(Property("interactionRange").floatValue <= 0f,
            "Interaction Range should be greater than 0.");

        Section("Interaction Sprite", "interactionSprite");

        SerializedProperty requireQuest = Property("requireQuestProgress");

        // Only show the quest fields when they are used.
        if (requireQuest.boolValue || requireQuest.hasMultipleDifferentValues)
        {
            Section("Quest Requirement",
                "requireQuestProgress", "requiredQuest",
                "minimumObjectiveIndex", "allowAfterQuestCompletion");
            Require("requiredQuest",
                "Assign a quest, or this object can never be used.");
        }
        else
        {
            Section("Quest Requirement", "requireQuestProgress");
        }

        Section("Interaction Event", "onInteract");
    }
}
