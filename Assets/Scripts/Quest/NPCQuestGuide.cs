using System;
using UnityEngine;

[Serializable]
public class NPCGuideRoute
{
    public string routeID;
    public Transform[] waypoints;

    [Header("Teleport Settings")]
    public bool teleportOnArrival;
    public Transform teleportPoint;
}
[Serializable]
public class NPCQuestTeleport
{
    public string locationID;

    [Header("Arrival Points")]
    public Transform playerArrivalPoint;
    public Transform npcArrivalPoint;
    public Transform companionArrivalPoint;
}
[Serializable]
public class NPCVisitLocation
{
    public string locationID;
    public Transform arrivalPoint;
    public float arrivalRadius = 2f;
}

public class NPCQuestGuide : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private QuestData guideQuest;
    [SerializeField] private Transform player;
    [SerializeField] private Animator animator;

    [SerializeField]
    private EvolutionResultUI evolutionResultUI;
    [Header("Movement Settings")]
    [SerializeField] private float walkSpeed = 2f;
    [SerializeField] private float waitDistance = 4f;
    [SerializeField] private float resumeDistance = 2.5f;
    [SerializeField] private float arrivalDistance = 0.05f;

    [Header("Quest Routes")]
    [SerializeField] private NPCGuideRoute[] questRoutes;

    [Header("Visit Locations")]
    [SerializeField] private NPCVisitLocation[] visitLocations;

    private NPCGuideRoute activeRoute;
    private int waypointIndex;

    private bool isGuiding;
    private bool isWaitingForPlayer;

    private Vector2 lastDirection = Vector2.down;

    [Header("Quest Teleports")]
    [SerializeField]
    private NPCQuestTeleport[] questTeleports;

    private bool isQuestTeleporting;
    private QuestManager Manager => QuestManager.Instance;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();
    }

    private void Start()
    {
        if (player == null)
        {
            PlayerController controller =
                FindFirstObjectByType<PlayerController>();

            if (controller != null)
                player = controller.transform;
        }

        UpdateAnimation(Vector2.zero);
    }

    private void Update()
    {
        if (SaveManager.Instance != null &&
            (SaveManager.Instance.IsLoading ||
             SaveManager.Instance.IsEvolutionRestorePending))
            return;

        if (Manager == null ||
            player == null ||
            Manager.ActiveQuest != guideQuest ||
            Manager.QuestCompleted)
        {
            StopRoute();
            return;
        }

        if (DialogueUI.Instance != null &&
     DialogueUI.Instance.IsOpen)
        {
            FacePlayer();
            return;
        }

        if (ScreenTransition.Instance != null &&
            ScreenTransition.Instance.IsTransitioning)
        {
            UpdateAnimation(Vector2.zero);
            return;
        }

        if (isGuiding)
        {
            if (activeRoute == null ||
                !Manager.IsCurrentObjective(
                    QuestObjectiveType.FollowNPC,
                    activeRoute.routeID))
            {
                StopRoute();
                return;
            }

            UpdateMovement();
            return;
        }
        if (isQuestTeleporting &&
    ScreenTransition.Instance != null &&
    !ScreenTransition.Instance.IsTransitioning)
        {
            isQuestTeleporting = false;
        }
        CheckQuestObjective();
    }

    private void CheckQuestObjective()
    {
        if (CheckQuestTeleport())
            return;
        if (questRoutes != null)
        {
            foreach (NPCGuideRoute route in questRoutes)
            {
                if (route == null ||
                    string.IsNullOrEmpty(route.routeID))
                    continue;

                if (Manager.IsCurrentObjective(
                    QuestObjectiveType.FollowNPC,
                    route.routeID))
                {
                    StartRoute(route);
                    return;
                }
            }
        }

        if (visitLocations != null)
        {
            foreach (NPCVisitLocation location in visitLocations)
            {
                if (location == null ||
                    string.IsNullOrEmpty(location.locationID))
                    continue;

                if (Manager.IsCurrentObjective(
                    QuestObjectiveType.VisitLocation,
                    location.locationID))
                {
                    CheckVisitLocation(location);
                    return;
                }
            }
        }

        FaceDown();
    }
    private void FaceDown()
    {
        lastDirection = Vector2.down;
        UpdateAnimation(Vector2.zero);
    }
    private void StartRoute(NPCGuideRoute route)
    {
        if (route.waypoints == null ||
            route.waypoints.Length == 0)
        {
            return;
        }

        foreach (Transform point in route.waypoints)
        {
            if (point == null)
                return;
        }

        if (route.teleportOnArrival &&
            route.teleportPoint == null)
        {
            return;
        }

        activeRoute = route;
        waypointIndex = 0;

        isGuiding = true;
        isWaitingForPlayer = false;

        Debug.Log("Chief started route: " + route.routeID);
    }

    private void UpdateMovement()
    {
        float playerDistance = Vector2.Distance(
            transform.position,
            player.position
        );

        if (playerDistance > waitDistance)
            isWaitingForPlayer = true;

        if (isWaitingForPlayer)
        {
            if (playerDistance > resumeDistance)
            {
                FaceDown();
                return;
            }

            isWaitingForPlayer = false;
        }

        if (waypointIndex >= activeRoute.waypoints.Length)
        {
            if (playerDistance > resumeDistance)
            {
                FaceDown();
                return;
            }

            CompleteRoute();
            return;
        }

        Transform target =
            activeRoute.waypoints[waypointIndex];

        if (target == null)
        {
            StopRoute();
            return;
        }

        Vector2 direction =
            target.position - transform.position;

        if (direction.magnitude <= arrivalDistance)
        {
            waypointIndex++;
            SaveManager.Instance?.RequestSave();
            UpdateAnimation(Vector2.zero);
            return;
        }

        direction.Normalize();

        Vector3 targetPosition = new Vector3(
            target.position.x,
            target.position.y,
            transform.position.z
        );

        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            walkSpeed * Time.deltaTime
        );

        UpdateAnimation(direction);
    }

    private void CompleteRoute()
    {
        NPCGuideRoute completedRoute = activeRoute;

        if (completedRoute == null)
            return;

        if (completedRoute.teleportOnArrival)
        {
            if (completedRoute.teleportPoint == null)
            {
                StopRoute();
                return;
            }

            transform.position =
                completedRoute.teleportPoint.position;
        }

        StopRoute();

        Manager.ReportProgress(
            QuestObjectiveType.FollowNPC,
            completedRoute.routeID,
            1
        );

        Debug.Log(
            "Chief completed route: " +
            completedRoute.routeID
        );
    }
    private bool CheckQuestTeleport()
    {
        if (questTeleports == null)
            return false;

        foreach (NPCQuestTeleport teleport in questTeleports)
        {
            if (teleport == null ||
                string.IsNullOrEmpty(teleport.locationID))
                continue;

            if (!Manager.IsCurrentObjective(
                QuestObjectiveType.VisitLocation,
                teleport.locationID))
                continue;

            if (isQuestTeleporting)
                return true;
            if (evolutionResultUI != null &&
    evolutionResultUI.IsShowing)
            {
                return true;
            }
            if (teleport.playerArrivalPoint == null ||
                teleport.npcArrivalPoint == null ||
                teleport.companionArrivalPoint == null)
            {
                Debug.LogError(
                    "Quest teleport arrival points missing!"
                );

                return true;
            }

            if (ScreenTransition.Instance == null ||
                ScreenTransition.Instance.IsTransitioning)
                return true;

            PlayerController controller =
                player.GetComponent<PlayerController>();

            if (controller == null)
                return true;

            PlayerStats stats =
                player.GetComponent<PlayerStats>();

            if (stats != null && stats.IsDead)
                return true;

            MonsterSummoner summoner =
                player.GetComponent<MonsterSummoner>();

            if (summoner == null ||
                summoner.HasEvolvingMonster())
                return true;

            isQuestTeleporting = true;

            QuestData expectedQuest = Manager.ActiveQuest;
            int expectedIndex = Manager.CurrentObjectiveIndex;

            ScreenTransition.Instance.Transition(
                controller,
                teleport.playerArrivalPoint,

                // Execute while the screen is black.
                () =>
                {
                    transform.position =
                        teleport.npcArrivalPoint.position;

                    FaceDown();

                    summoner.TeleportSummonedCompanions(
                        teleport.companionArrivalPoint
                    );

                    Physics2D.SyncTransforms();
                },

                // Execute after fade-in.
                () =>
                {
                    isQuestTeleporting = false;

                    if (Manager != null &&
                        Manager.ActiveQuest == expectedQuest &&
                        Manager.CurrentObjectiveIndex ==
                            expectedIndex)
                    {
                        Manager.ReportProgress(
                            QuestObjectiveType.VisitLocation,
                            teleport.locationID,
                            1
                        );
                    }
                }
            );

            return true;
        }

        return false;
    }
    private void CheckVisitLocation(
        NPCVisitLocation location)
    {
        FaceDown();
        if (location.arrivalPoint == null)
            return;

        float distance = Vector2.Distance(
            player.position,
            location.arrivalPoint.position
        );

        if (distance > location.arrivalRadius)
            return;

        Manager.ReportProgress(
            QuestObjectiveType.VisitLocation,
            location.locationID,
            1
        );
    }

    private void StopRoute()
    {
        isGuiding = false;
        isWaitingForPlayer = false;

        activeRoute = null;
        waypointIndex = 0;

        FaceDown();
    }

    private void FacePlayer()
    {
        Vector2 direction =
            player.position - transform.position;

        if (direction.sqrMagnitude > 0.001f)
        {
            lastDirection =
                GetEightDirection(direction);
        }

        UpdateAnimation(Vector2.zero);
    }

    private Vector2 GetEightDirection(Vector2 direction)
    {
        if (direction.sqrMagnitude < 0.001f)
            return lastDirection;

        float angle = Mathf.Atan2(
            direction.y,
            direction.x
        ) * Mathf.Rad2Deg;

        int index = Mathf.RoundToInt(angle / 45f);

        index = (index % 8 + 8) % 8;

        switch (index)
        {
            case 0: return Vector2.right;
            case 1: return new Vector2(1, 1);
            case 2: return Vector2.up;
            case 3: return new Vector2(-1, 1);
            case 4: return Vector2.left;
            case 5: return new Vector2(-1, -1);
            case 6: return Vector2.down;
            case 7: return new Vector2(1, -1);
        }

        return lastDirection;
    }

    private void UpdateAnimation(Vector2 movement)
    {
        if (animator == null)
            return;

        bool isMoving =
            movement.sqrMagnitude > 0.001f;

        if (isMoving)
        {
            lastDirection =
                GetEightDirection(movement);
        }

        animator.SetFloat("MoveX", lastDirection.x);
        animator.SetFloat("MoveY", lastDirection.y);
        animator.SetBool("IsMoving", isMoving);
    }

    public NPCGuideSaveData CaptureSaveData()
    {
        bool resumeRoute = isGuiding && activeRoute != null &&
            Manager != null && Manager.ActiveQuest == guideQuest &&
            Manager.IsCurrentObjective(
                QuestObjectiveType.FollowNPC, activeRoute.routeID);

        return new NPCGuideSaveData
        {
            hasData = true,
            position = transform.position,
            isGuiding = resumeRoute,
            routeID = resumeRoute ? activeRoute.routeID : "",
            waypointIndex = resumeRoute ? waypointIndex : 0,
            isWaitingForPlayer = resumeRoute && isWaitingForPlayer
        };
    }

    public void LoadSaveData(NPCGuideSaveData data)
    {
        if (data == null || !data.hasData)
            return;

        if (float.IsNaN(data.position.x) || float.IsInfinity(data.position.x) ||
            float.IsNaN(data.position.y) || float.IsInfinity(data.position.y) ||
            float.IsNaN(data.position.z) || float.IsInfinity(data.position.z))
        {
            throw new Exception("Invalid saved village chief position.");
        }

        StopRoute();
        isQuestTeleporting = false;
        transform.position = data.position;

        if (data.isGuiding)
        {
            if (Manager == null || Manager.ActiveQuest != guideQuest ||
                !Manager.IsCurrentObjective(
                    QuestObjectiveType.FollowNPC, data.routeID))
            {
                throw new Exception(
                    "Saved NPC route does not match the current quest.");
            }

            NPCGuideRoute restoredRoute = null;
            if (questRoutes != null)
            {
                foreach (NPCGuideRoute route in questRoutes)
                {
                    if (route != null && route.routeID == data.routeID)
                    {
                        restoredRoute = route;
                        break;
                    }
                }
            }

            if (restoredRoute == null)
                throw new Exception("Saved NPC route not found: " + data.routeID);

            StartRoute(restoredRoute);

            if (!isGuiding || data.waypointIndex < 0 ||
                data.waypointIndex > restoredRoute.waypoints.Length)
            {
                throw new Exception("Invalid saved NPC waypoint.");
            }

            waypointIndex = data.waypointIndex;
            isWaitingForPlayer = data.isWaitingForPlayer;
        }

        FaceDown();
        Physics2D.SyncTransforms();

        Debug.Log("[CHIEF LOADED] Position: " + transform.position +
            " | Route: " + data.routeID +
            " | Waypoint: " + waypointIndex);
    }

    private void OnDisable()
    {
        UpdateAnimation(Vector2.zero);
    }

    private void OnDrawGizmosSelected()
    {
        if (questRoutes != null)
        {
            for (int i = 0; i < questRoutes.Length; i++)
            {
                NPCGuideRoute route = questRoutes[i];

                if (route == null)
                    continue;

                Color routeColor = Color.HSVToRGB(
                    (i * 0.23f) % 1f,
                    0.8f,
                    1f
                );

                DrawRoute(route.waypoints, routeColor);

                if (route.teleportOnArrival &&
                    route.teleportPoint != null)
                {
                    Gizmos.color = routeColor;

                    Gizmos.DrawWireCube(
                        route.teleportPoint.position,
                        Vector3.one * 0.4f
                    );
                }
            }
        }

        if (visitLocations != null)
        {
            foreach (NPCVisitLocation location in visitLocations)
            {
                if (location == null ||
                    location.arrivalPoint == null)
                    continue;

                Gizmos.color = Color.green;

                Gizmos.DrawWireSphere(
                    location.arrivalPoint.position,
                    location.arrivalRadius
                );
            }
        }
    }

    private void DrawRoute(Transform[] points, Color color)
    {
        if (points == null)
            return;

        Gizmos.color = color;

        for (int i = 0; i < points.Length; i++)
        {
            if (points[i] == null)
                continue;

            Gizmos.DrawWireSphere(
                points[i].position,
                0.15f
            );

            if (i > 0 && points[i - 1] != null)
            {
                Gizmos.DrawLine(
                    points[i - 1].position,
                    points[i].position
                );
            }
        }
    }
}
