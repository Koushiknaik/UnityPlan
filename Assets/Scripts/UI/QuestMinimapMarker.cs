using System;
using UnityEngine;

[DisallowMultipleComponent]
public class QuestMinimapMarker : MonoBehaviour
{
    [Serializable]
    public class QuestTarget
    {
        public QuestData quest;
        [Tooltip("Zero-based objective Element indices in this quest.")]
        public int[] objectiveIndices;
        public Transform target;
    }

    [Header("Minimap References")]
    [SerializeField] private Camera minimapCamera;
    [SerializeField] private RectTransform minimapRect;
    [SerializeField] private RectTransform questIcon;

    [Header("Marker Settings")]
    [SerializeField] private bool keepOnMapEdge = true;
    [SerializeField] private bool circularMinimap = false;
    [SerializeField, Min(0f)] private float edgePadding = 5f;

    [Header("Quest Destinations")]
    [SerializeField] private QuestTarget[] questTargets;

    [Header("Debug")]
    [SerializeField] private bool debugLogs = true;
    [SerializeField] private bool testIconAtCenter = false;

    private NPCQuestGuide guide;
    private bool configured;
    private string lastDebugMessage;

    private void Awake()
    {
        guide = FindFirstObjectByType<NPCQuestGuide>();
        if (minimapRect == null)
            minimapRect = transform as RectTransform;

        configured =
            minimapCamera != null &&
            minimapRect != null &&
            questIcon != null &&
            questIcon.parent == minimapRect;

        if (!configured)
        {
            Debug.LogWarning(
                "[QUEST MINIMAP] Setup invalid. Camera: " +
                (minimapCamera != null) +
                " | Minimap Rect: " + (minimapRect != null) +
                " | Quest Icon: " + (questIcon != null) +
                " | Icon is direct child: " +
                (questIcon != null && questIcon.parent == minimapRect),
                this
            );
            return;
        }

        questIcon.anchorMin = new Vector2(0.5f, 0.5f);
        questIcon.anchorMax = new Vector2(0.5f, 0.5f);
        questIcon.pivot = new Vector2(0.5f, 0.5f);
        SetVisible(false);
    }

    private void OnEnable()
    {
        lastDebugMessage = null;
    }

    private void LateUpdate()
    {
        if (!configured)
            return;

        if (testIconAtCenter)
        {
            questIcon.anchoredPosition = Vector2.zero;
            SetVisible(true);
            Trace("TEST MODE: Icon forced to minimap center.");
            return;
        }

        Transform target = GetCurrentTarget();

        if (target == null)
        {
            SetVisible(false);
            return;
        }

        if (!target.gameObject.activeInHierarchy)
        {
            Trace("Target GameObject is inactive: " + target.name);
            SetVisible(false);
            return;
        }

        Vector3 viewport =
            minimapCamera.WorldToViewportPoint(target.position);

        if (viewport.z <= 0f)
        {
            Trace("Target is behind the minimap camera: " + target.name);
            SetVisible(false);
            return;
        }

        Vector2 halfSize = minimapRect.rect.size * 0.5f;
        Vector2 iconHalfSize = Vector2.Scale(
            questIcon.rect.size * 0.5f,
            new Vector2(
                Mathf.Abs(questIcon.localScale.x),
                Mathf.Abs(questIcon.localScale.y)
            )
        );

        Vector2 edge = new Vector2(
            Mathf.Max(0.01f, halfSize.x - iconHalfSize.x - edgePadding),
            Mathf.Max(0.01f, halfSize.y - iconHalfSize.y - edgePadding)
        );

        Vector2 position = new Vector2(
            (viewport.x - 0.5f) * halfSize.x * 2f,
            (viewport.y - 0.5f) * halfSize.y * 2f
        );

        Vector2 normalized = new Vector2(
            position.x / edge.x,
            position.y / edge.y
        );

        float distance = circularMinimap
            ? normalized.magnitude
            : Mathf.Max(
                Mathf.Abs(normalized.x),
                Mathf.Abs(normalized.y)
            );

        if (distance > 1f)
        {
            if (!keepOnMapEdge)
            {
                Trace("Target is outside the minimap: " + target.name);
                SetVisible(false);
                return;
            }

            position /= distance;
        }

        questIcon.anchoredPosition = position;
        SetVisible(true);
        Trace("Marker visible for target: " + target.name);
    }

    private Transform GetCurrentTarget()
    {
        QuestManager manager = QuestManager.Instance;

        if (manager == null)
        {
            Trace("QuestManager.Instance is missing.");
            return null;
        }

        if (manager.ActiveQuest == null || manager.CurrentObjective == null)
        {
            Trace("No active quest objective. Quest may already be complete.");
            return null;
        }

        if (questTargets == null || questTargets.Length == 0)
        {
            Trace("Quest Targets array is empty.");
            return null;
        }

        int index = manager.CurrentObjectiveIndex;

        foreach (QuestTarget entry in questTargets)
        {
            if (entry == null ||
                entry.quest != manager.ActiveQuest ||
                entry.target == null ||
                entry.objectiveIndices == null)
            {
                continue;
            }

            foreach (int objectiveIndex in entry.objectiveIndices)
            {
                if (objectiveIndex == index)
                    return entry.target;
            }
        }

        if (guide)
        {
            var fallback = guide.TutorialTarget(manager.ActiveQuest, manager.CurrentObjective);
            if (fallback) return fallback;
        }

        Trace("No matching Quest Target. Check the Quest asset, " +
              "Objective Indices, and Target Transform in the Inspector.");
        return null;
    }

    private void Trace(string message)
    {
        if (!debugLogs)
            return;

        QuestManager manager = QuestManager.Instance;
        string context = "";

        if (manager != null && manager.ActiveQuest != null)
        {
            context = " | Quest: " + manager.ActiveQuest.questName +
                      " | Element: " + manager.CurrentObjectiveIndex +
                      " | Objective: " +
                      (manager.CurrentObjective == null
                          ? "None"
                          : manager.CurrentObjective.objectiveName);
        }

        string output = "[QUEST MINIMAP] " + message + context;

        if (output == lastDebugMessage)
            return;

        lastDebugMessage = output;
        Debug.Log(output, this);
    }

    private void SetVisible(bool visible)
    {
        if (questIcon != null &&
            questIcon.gameObject.activeSelf != visible)
        {
            questIcon.gameObject.SetActive(visible);
        }
    }

    private void OnDisable()
    {
        if (configured)
            SetVisible(false);
    }
}
