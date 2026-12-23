using System.Collections.Generic;
using UnityEngine;

/// Destination-based navigation for an XY-plane 2D Rigidbody.
/// Keep the obstacle mask limited to solid scenery and walls.
[RequireComponent(typeof(Rigidbody2D))]
[DisallowMultipleComponent]
public class MonsterNavigation2D : MonoBehaviour
{
    [Header("Pathfinding")]
    [SerializeField, Min(0.15f)] private float cellSize = 0.5f;
    [SerializeField, Min(1f)] private float searchRadius = 12f;
    [SerializeField, Min(32)] private int maxExpandedNodes = 250;
    [SerializeField, Min(0.1f)] private float repathInterval = 0.35f;
    [SerializeField, Min(0.05f)] private float targetMoveThreshold = 0.4f;

    [Header("Optional Monster Separation")]
    [SerializeField] private LayerMask neighboringMonsters;
    [SerializeField, Min(0f)] private float separationRadius = 0.85f;
    [SerializeField, Range(0f, 1.5f)] private float separationStrength = 0.65f;

    private Rigidbody2D rb;
    private ContactFilter2D obstacleFilter;
    private ContactFilter2D neighborFilter;
    private float radius = 0.35f;
    private bool configured;
    private static int lastSearchFrame = -1;
    private bool hasPlan;
    private Vector2 plannedGoal;
    private float nextPlanTime;
    private int waypointIndex;
    private Vector2 gridOrigin;
    private float gridStep;

    private readonly List<Vector2> path = new List<Vector2>();
    private readonly List<Node> open = new List<Node>();
    private readonly Dictionary<Vector2Int, Node> nodes =
        new Dictionary<Vector2Int, Node>();

    private readonly RaycastHit2D[] castHits = new RaycastHit2D[32];
    private readonly Collider2D[] overlapHits = new Collider2D[32];

    private static readonly Vector2Int[] Neighbors =
    {
        new Vector2Int(1, 0), new Vector2Int(-1, 0),
        new Vector2Int(0, 1), new Vector2Int(0, -1),
        new Vector2Int(1, 1), new Vector2Int(-1, 1),
        new Vector2Int(1, -1), new Vector2Int(-1, -1)
    };

    private class Node
    {
        public Vector2Int cell;
        public float g;
        public float h;
        public Node parent;
        public bool closed;
        public float Score => g + h;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    public void Configure(LayerMask obstacles, float bodyRadius, float padding)
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        radius = Mathf.Max(0.05f, bodyRadius + Mathf.Max(0f, padding));

        obstacleFilter = new ContactFilter2D();
        obstacleFilter.SetLayerMask(obstacles);
        obstacleFilter.useTriggers = false;

        neighborFilter = new ContactFilter2D();
        neighborFilter.SetLayerMask(neighboringMonsters);
        neighborFilter.useTriggers = false;

        configured = rb != null;
        ResetPath();
    }

    public void ResetPath()
    {
        path.Clear();
        waypointIndex = 0;
        hasPlan = false;
        nextPlanTime = 0f;
    }

    // Patrol only to nearby points with a clear, walkable route.
    public bool TryChoosePatrolPoint(
        Vector2 center, float patrolRadius, out Vector2 destination)
    {
        destination = rb != null ? rb.position : center;

        if (!configured || patrolRadius <= 0.05f)
            return false;

        Vector2 start = rb.position;
        float minTravel = Mathf.Min(0.65f, patrolRadius * 0.5f);

        for (int attempt = 0; attempt < 14; attempt++)
        {
            Vector2 point = center + Random.insideUnitCircle * patrolRadius;

            if (Vector2.Distance(start, point) < minTravel)
                continue;

            if (!IsWalkable(point) || !CanTravel(start, point))
                continue;

            destination = point;
            return true;
        }

        return false;
    }

    // Returns a safe movement DELTA, not a normalized direction.
    public Vector2 GetMoveDelta(Vector2 destination, float maxDistance)
    {
        if (!configured || maxDistance <= 0f)
            return Vector2.zero;

        Vector2 start = rb.position;

        if ((destination - start).sqrMagnitude < 0.0025f)
            return Vector2.zero;

        bool goalMoved = !hasPlan ||
            (destination - plannedGoal).sqrMagnitude >
            targetMoveThreshold * targetMoveThreshold;

        bool exhausted = waypointIndex >= path.Count;

        if (!hasPlan ||
            (Time.time >= nextPlanTime && (goalMoved || exhausted)))
        {
            Plan(start, destination);
        }

        // Skip only waypoints we have actually reached.
        while (waypointIndex < path.Count &&
               (path[waypointIndex] - start).sqrMagnitude < 0.0036f)
        {
            waypointIndex++;
        }

        if (waypointIndex >= path.Count)
            return Vector2.zero;

        Vector2 offset = path[waypointIndex] - start;
        float distance = offset.magnitude;

        if (distance < 0.001f)
            return Vector2.zero;

        Vector2 direction = offset / distance;
        float step = Mathf.Min(maxDistance, distance);

        // Optional local steering through crowds.
        if (distance > 0.15f + maxDistance)
        {
            Vector2 steered = ApplySeparation(start, direction);

            if (Vector2.Dot(steered, direction) > 0.35f &&
                CanTravel(start, start + steered * step))
            {
                direction = steered;
            }
        }

        Vector2 delta = direction * step;

        // Always verify the actual physics step before moving.
        if (!CanTravel(start, start + delta))
        {
            // Replan at the next permitted interval instead of spinning.
            waypointIndex = path.Count;
            return Vector2.zero;
        }

        return delta;
    }

    private void Plan(Vector2 start, Vector2 goal)
    {
        bool direct = CanTravel(start, goal);

        // At most one expensive A* search each frame, across all monsters.
        // While waiting, retain any previous route.
        if (!direct && lastSearchFrame == Time.frameCount)
        {
            hasPlan = true;
            nextPlanTime = Time.time + Random.Range(0.04f, 0.1f);
            return;
        }

        path.Clear();
        waypointIndex = 0;
        plannedGoal = goal;
        hasPlan = true;

        // Stagger expensive replans between enemies.
        nextPlanTime = Time.time +
            Mathf.Max(0.1f, repathInterval) + Random.Range(0f, 0.1f);

        if (direct)
        {
            path.Add(goal);
            return;
        }

        lastSearchFrame = Time.frameCount;

        gridOrigin = start;
        gridStep = Mathf.Max(0.15f, cellSize);

        nodes.Clear();
        open.Clear();

        Node first = new Node
        {
            cell = Vector2Int.zero,
            g = 0f,
            h = Vector2.Distance(start, goal)
        };

        nodes.Add(first.cell, first);
        open.Add(first);

        Node best = first;
        Node reached = null;
        int expanded = 0;
        int limit = Mathf.Max(32, maxExpandedNodes);
        float maxRadius = Mathf.Max(gridStep, searchRadius);

        while (open.Count > 0 && expanded < limit)
        {
            Node current = PopBest();
            current.closed = true;
            expanded++;

            Vector2 currentPosition = ToWorld(current.cell);

            if (current.h < best.h)
                best = current;

            // Connect directly to the goal as soon as a valid approach
            // is found. The final point remains the exact destination.
            if (current.h <= gridStep * 2.5f &&
                CanTravel(currentPosition, goal))
            {
                reached = current;
                break;
            }

            foreach (Vector2Int offset in Neighbors)
            {
                Vector2Int cell = current.cell + offset;

                if ((cell.x * gridStep) * (cell.x * gridStep) +
                    (cell.y * gridStep) * (cell.y * gridStep) >
                    maxRadius * maxRadius)
                {
                    continue;
                }

                Node next;
                bool exists = nodes.TryGetValue(cell, out next);

                if (exists && next.closed)
                    continue;

                Vector2 position = ToWorld(cell);

                float tentativeG = current.g +
                    Vector2.Distance(currentPosition, position);

                if (exists && tentativeG >= next.g - 0.0001f)
                    continue;

                // Swept-circle checks prevent corner cutting.
                if (!CanTravel(currentPosition, position))
                    continue;

                if (!exists)
                {
                    next = new Node
                    {
                        cell = cell,
                        g = tentativeG,
                        h = Vector2.Distance(position, goal),
                        parent = current
                    };

                    nodes.Add(cell, next);
                    open.Add(next);
                }
                else
                {
                    next.g = tentativeG;
                    next.parent = current;
                }
            }
        }

        // Bounded searches can still make progress toward distant targets.
        // If no closer safe node exists, wait and retry rather than walk
        // in an arbitrary direction.
        Node end = reached ?? best;

        if (end == first && reached == null)
            return;

        for (Node node = end; node.parent != null; node = node.parent)
            path.Add(ToWorld(node.cell));

        path.Reverse();

        if (reached != null)
            path.Add(goal);

        SmoothPath(start);
    }

    private Node PopBest()
    {
        int bestIndex = 0;

        for (int i = 1; i < open.Count; i++)
        {
            if (open[i].Score < open[bestIndex].Score ||
                (Mathf.Abs(open[i].Score - open[bestIndex].Score) < 0.001f &&
                 open[i].h < open[bestIndex].h))
            {
                bestIndex = i;
            }
        }

        Node node = open[bestIndex];
        int last = open.Count - 1;

        open[bestIndex] = open[last];
        open.RemoveAt(last);

        return node;
    }

    private Vector2 ToWorld(Vector2Int cell)
    {
        return gridOrigin + new Vector2(cell.x, cell.y) * gridStep;
    }

    // Remove unnecessary waypoints when the entire shortcut is clear.
    private void SmoothPath(Vector2 start)
    {
        Vector2 from = start;
        int index = 0;

        while (index < path.Count)
        {
            int farthest = index;

            for (int i = path.Count - 1; i > index; i--)
            {
                if (!CanTravel(from, path[i]))
                    continue;

                farthest = i;
                break;
            }

            if (farthest > index)
                path.RemoveRange(index, farthest - index);

            from = path[index];
            index++;
        }
    }

    private bool IsWalkable(Vector2 point)
    {
        int count = Physics2D.OverlapCircle(
            point, radius, obstacleFilter, overlapHits);

        for (int i = 0; i < count; i++)
        {
            if (IsObstacle(overlapHits[i]))
                return false;
        }

        return true;
    }

    private bool CanTravel(Vector2 start, Vector2 end)
    {
        Vector2 difference = end - start;
        float distance = difference.magnitude;

        if (distance < 0.001f)
            return true;

        Vector2 direction = difference / distance;

        int count = Physics2D.CircleCast(
            start, radius, direction, obstacleFilter, castHits, distance);

        for (int i = 0; i < count; i++)
        {
            RaycastHit2D hit = castHits[i];

            if (!IsObstacle(hit.collider))
                continue;

            // Permit escape from an existing surface contact.
            if (hit.distance <= 0.001f &&
                Vector2.Dot(direction, hit.normal) > 0.01f)
            {
                continue;
            }

            return false;
        }

        return true;
    }

    private bool IsObstacle(Collider2D collider)
    {
        return collider != null &&
               !collider.isTrigger &&
               collider.attachedRigidbody != rb &&
               !collider.transform.IsChildOf(transform);
    }

    private Vector2 ApplySeparation(Vector2 position, Vector2 direction)
    {
        if (neighboringMonsters.value == 0 ||
            separationStrength <= 0f || separationRadius <= 0f)
        {
            return direction;
        }

        // Allow the layer to be adjusted on individual prefabs.
        neighborFilter.SetLayerMask(neighboringMonsters);

        int count = Physics2D.OverlapCircle(
            position, separationRadius, neighborFilter, overlapHits);

        Vector2 steering = Vector2.zero;
        Vector2 sideways = new Vector2(-direction.y, direction.x);

        for (int i = 0; i < count; i++)
        {
            Collider2D other = overlapHits[i];

            if (other == null || other.isTrigger ||
                other.attachedRigidbody == rb ||
                other.transform.IsChildOf(transform))
            {
                continue;
            }

            Vector2 relative = (Vector2)other.bounds.center - position;
            float distance = relative.magnitude;

            if (distance < 0.001f || distance >= separationRadius)
                continue;

            float weight = 1f - distance / separationRadius;
            Vector2 toward = relative / distance;

            steering -= toward * weight;

            // Prefer going around monsters directly in front.
            if (Vector2.Dot(toward, direction) > 0.3f)
            {
                float side = Vector2.Dot(toward, sideways);
                steering += sideways * (side >= 0f ? -1f : 1f) * weight;
            }
        }

        Vector2 result = direction + steering * separationStrength;

        return result.sqrMagnitude > 0.001f
            ? result.normalized
            : direction;
    }
}
