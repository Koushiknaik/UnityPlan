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

    // Repair the tutorial after replacing its old building with a World Studio home.
    // Do this in Awake, before the save manager restores the current waypoint.
    private Transform labEnter, labExit, labInside, labOutside, labChamber;

    private NPCGuideRoute FindRoute(string id)
    {
        return Array.Find(questRoutes, r => r != null && r.routeID == id);
    }

    private static Transform LabPoint(Transform parent, string label, float x, float y)
    {
        var point = new GameObject(label).transform;
        point.SetParent(parent, false);
        point.localPosition = new Vector3(x, y, 0);
        return point;
    }

    private Era.TidevaleEdit.WorldHome researchHome;
    // This check also runs when a designer uses entirely manual routes.
    private void LocateResearchRoom()
    {
        if (researchHome || !guideQuest || guideQuest.questID != "first_evolution") return;
        foreach (var root in gameObject.scene.GetRootGameObjects())
        {
            foreach (var home in root.GetComponentsInChildren<Era.TidevaleEdit.WorldHome>())
            {
                if (home.name != "Research Home" || !home.room) continue;
                researchHome = home;
                return;
            }
        }
    }

    private bool InLab(Vector3 point)
    {
        if (!researchHome || !researchHome.room) return false;
        var local = researchHome.room.InverseTransformPoint(point);
        return Mathf.Abs(local.x) <= researchHome.width * .5f &&
            local.y >= 0 && local.y <= researchHome.depth;
    }

    private void BindResearchHome()
    {
        if (!guideQuest || guideQuest.questID != "first_evolution" ||
            questRoutes == null || visitLocations == null) return;

        var house = FindRoute("chief_to_house");
        var machine = FindRoute("chief_to_machine");
        var exit = FindRoute("chief_to_exit");
        var enterVisit = Array.Find(visitLocations, v => v != null && v.locationID == "research_center");
        var exitVisit = Array.Find(visitLocations, v => v != null && v.locationID == "research_house_exit");
        if (house == null || machine == null || exit == null || enterVisit == null || exitVisit == null) return;

        LocateResearchRoom();
        var lab = researchHome;
        ReconstructionChamber chamber = null;
        foreach (var root in gameObject.scene.GetRootGameObjects())
        {
            if (!chamber) chamber = root.GetComponentInChildren<ReconstructionChamber>();
        }
        if (!lab || !lab.exterior || !lab.room || !chamber)
        {
            Debug.LogError("[Chief] Missing Research Home or reconstruction chamber.", this);
            return;
        }

        labEnter = lab.exterior.Find("Enter");
        labExit = lab.room.Find("Exit 1");
        labInside = labEnter ? labEnter.GetComponent<BuildingEntrance>()?.Destination : null;
        labOutside = labExit ? labExit.GetComponent<BuildingEntrance>()?.Destination : null;
        if (!labInside || !labOutside)
        {
            Debug.LogError("[Chief] Check both Research Home doorway destinations.", lab);
            return;
        }

        // Stand beside the player's arrival point to keep the door clear.
        var outside = LabPoint(labOutside, "Chief outside lab", 1.2f, -.35f);
        var inside = LabPoint(labInside, "Chief inside lab", -1.25f, .1f);
        var road = LabPoint(lab.exterior, "Lab approach", .4f, -7.8f);
        var junction = LabPoint(lab.exterior, "Village junction", 4.1f, -7.8f);
        // Replace only the original village_sample route to the retired doorway.
        // Leave the serialized waypoint arrays intact even in Play Mode.
        var originalHouse = house.waypoints;
        bool retired = originalHouse != null && originalHouse.Length == 3 &&
            Near(originalHouse[0], 66.97f, 5.89f) && Near(originalHouse[1], 67.29f, -.16f) &&
            Near(originalHouse[2], 75.52f, .43f);
        if (retired) labRoad = new[] { junction, road, outside };
        if (house.teleportOnArrival && !house.teleportPoint) house.teleportPoint = inside;
        if (!enterVisit.arrivalPoint) enterVisit.arrivalPoint = labInside;
        if (!exitVisit.arrivalPoint) exitVisit.arrivalPoint = labOutside;

        // The functional chamber was left in the retired room. Keep the same
        // object, inventory, UI bindings and save data. Leave custom placements alone.
        labChamber = chamber.transform;
        if (Vector2.Distance(labChamber.position, new Vector2(129.58f, 7.71f)) < .25f)
            labChamber.position = lab.room.TransformPoint(new Vector3(-1.35f, lab.depth - 1.4f, 0));

        // Follow the open aisle between the two banks of consoles.
        var aisle = LabPoint(lab.room, "Lab aisle", -1.4f, 3.55f);
        var middle = LabPoint(lab.room, "Lab aisle middle", -1.4f, 5.1f);
        var end = LabPoint(lab.room, "Lab aisle end", -1.4f, 6.8f);
        var beside = LabPoint(lab.room, "Chief beside chamber", -2.8f, 7.65f);
        labAisle = new[] { aisle, middle, end, beside };
        labReturn = new[] { beside, end, middle, aisle, inside };
        if (exit.teleportOnArrival && !exit.teleportPoint) exit.teleportPoint = outside;

        var recovery = FindRoute("chief_to_recovery");
        if (retired && recovery != null && recovery.waypoints != null &&
            recovery.waypoints.Length >= 2 && recovery.waypoints[0] == originalHouse[1] &&
            recovery.waypoints[1] == originalHouse[0])
        {
            labRecovery = (Transform[])recovery.waypoints.Clone();
            labRecovery[0] = road;
            labRecovery[1] = junction;
        }
        Physics2D.SyncTransforms();
        Debug.Log("[Chief] Research Home routes connected to the current doors.", this);
    }

    private Transform[] labRoad, labAisle, labReturn, labRecovery;

    private static bool Near(Transform point, float x, float y)
    {
        return point && Vector2.Distance(point.position, new Vector2(x,y)) < .025f;
    }

    private NPCGuideRoute ResolveRoute(NPCGuideRoute route)
    {
        Transform[] fallback;
        switch (route.routeID)
        {
            case "chief_to_house": fallback = labRoad; break;
            case "chief_to_machine": fallback = labAisle; break;
            case "chief_to_exit": fallback = labReturn; break;
            case "chief_to_recovery": fallback = labRecovery; break;
            default: return route;
        }
        if (fallback == null) return route;
        Transform[] points = route.waypoints;
        if (points == null || points.Length == 0) points = fallback;
        else if (points.Length != fallback.Length) return route;
        else if (route.routeID == "chief_to_machine" || route.routeID == "chief_to_exit")
        {
            points = (Transform[])points.Clone();
            for (int i=0; i<points.Length; i++)
            {
                var point = points[i];
                if (!point || (point.name.StartsWith("Machine way point", StringComparison.Ordinal)
                    && !InLab(point.position) && Vector2.Distance(point.position, new Vector2(130,5)) < 8f))
                    points[i] = fallback[i];
            }
        }
        else points = fallback;
        return new NPCGuideRoute {
            routeID = route.routeID, waypoints = points,
            teleportOnArrival = route.teleportOnArrival, teleportPoint = route.teleportPoint
        };
    }

    public Transform TutorialTarget(QuestData quest, QuestObjective objective)
    {
        if (quest != guideQuest || objective == null || !labEnter) return null;
        switch (objective.targetID)
        {
            case "chief_to_house":
            case "chief_to_machine":
            case "chief_to_exit":
            case "chief_to_recovery": return transform;
            case "research_center": return labEnter;
            case "research_house_exit": return labExit;
        }
        if (objective.objectiveType == QuestObjectiveType.StartReconstruction ||
            objective.objectiveType == QuestObjectiveType.CompleteReconstruction)
            return labChamber;
        return null;
    }

    private void Awake()
    {
        BindResearchHome();
        if (animator == null)
            animator = GetComponentInChildren<Animator>();
    }

    private void Start()
    {
        LocateResearchRoom();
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
        // The door places the player in the room before the fade finishes.
        // Accept the whole room, including saves resumed away from the spawn.
        if (Manager.IsCurrentObjective(QuestObjectiveType.VisitLocation, "research_center")
            && InLab(player.position))
        {
            Manager.ReportProgress(QuestObjectiveType.VisitLocation, "research_center", 1);
            return;
        }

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
        route = ResolveRoute(route);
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
        // A player can enter the trigger just ahead of the guide. The distance
        // check would otherwise wait forever on opposite sides of the door.
        Transform arrived = activeRoute.routeID == "chief_to_house" ? labInside :
            activeRoute.routeID == "chief_to_exit" ? labOutside : null;
        if ((activeRoute.routeID == "chief_to_house" && InLab(player.position)) ||
            (arrived && Vector2.Distance(player.position, arrived.position) <= 1.5f))
        {
            CompleteRoute();
            return;
        }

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
                data.waypointIndex > activeRoute.waypoints.Length)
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
