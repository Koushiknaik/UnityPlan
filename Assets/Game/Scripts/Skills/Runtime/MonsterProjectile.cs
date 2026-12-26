using System;
using UnityEngine;

[DisallowMultipleComponent]
public class MonsterProjectile : MonoBehaviour
{
    [Header("Collision")]
    [SerializeField] private LayerMask enemyLayers;
    [SerializeField] private LayerMask obstacleLayers;
    [SerializeField, Min(0.01f)] private float collisionRadius = 0.15f;

    [Header("Visual Settings")]
    [SerializeField] private bool rotateTowardsDirection = false;

    // Movement
    private Vector2 moveDirection;
    private float moveSpeed;
    private float maxDistance;
    private float travelledDistance;

    // State
    private Transform owner;
    private bool isWildProjectile;
    private bool initialized;
    private bool finished;

    // Callbacks
    private Action<MonsterHealth, Vector2> onEnemyHit;
    private Action<Transform, Vector2> onWildEnemyHit;
    private Action<Vector2> onObstacleHit;

    // ---------- Unity Messages ----------

    private void FixedUpdate()
    {
        if (!initialized || finished)
            return;

        // Cancel the projectile if its caster is removed.
        if (IsOwnerUnavailable())
        {
            FinishProjectile();
            return;
        }

        float step = Mathf.Min(
            moveSpeed * Time.fixedDeltaTime,
            maxDistance - travelledDistance);

        if (step <= 0f)
        {
            FinishProjectile();
            return;
        }

        Vector2 origin = transform.position;

        if (CheckHits(origin, step))
            return;

        transform.position = origin + moveDirection * step;
        travelledDistance += step;

        if (travelledDistance >= maxDistance)
            FinishProjectile();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, collisionRadius);
    }

    // ---------- Initialization ----------

    public void Initialize(
        Transform projectileOwner,
        Vector2 direction,
        float speed,
        float distance,
        Action<MonsterHealth, Vector2> enemyHitCallback = null,
        Action<Vector2> obstacleHitCallback = null)
    {
        owner = projectileOwner;

        moveDirection = direction.sqrMagnitude > 0.001f
            ? direction.normalized
            : Vector2.down;

        moveSpeed = Mathf.Max(0.01f, speed);
        maxDistance = Mathf.Max(0.01f, distance);
        travelledDistance = 0f;

        isWildProjectile = false;
        onEnemyHit = enemyHitCallback;
        onWildEnemyHit = null;
        onObstacleHit = obstacleHitCallback;

        if (rotateTowardsDirection)
            RotateToDirection();

        initialized = true;
        finished = false;
    }

    public void InitializeWild(
        Transform projectileOwner,
        Vector2 direction,
        float speed,
        float distance,
        Action<Transform, Vector2> enemyHitCallback,
        Action<Vector2> obstacleHitCallback)
    {
        Initialize(
            projectileOwner,
            direction,
            speed,
            distance,
            null,
            obstacleHitCallback);

        isWildProjectile = true;
        onWildEnemyHit = enemyHitCallback;
    }

    private void RotateToDirection()
    {
        float angle = Mathf.Atan2(moveDirection.y, moveDirection.x)
            * Mathf.Rad2Deg - 90f;

        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    // ---------- Collision ----------

    // Returns true if the projectile hit something and was destroyed.
    private bool CheckHits(Vector2 origin, float step)
    {
        int collisionMask = isWildProjectile
            ? Physics2D.AllLayers
            : enemyLayers.value | obstacleLayers.value;

        RaycastHit2D[] hits = Physics2D.CircleCastAll(
            origin,
            collisionRadius,
            moveDirection,
            step,
            collisionMask);

        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null || IsPartOfOwner(hit.collider.transform))
                continue;

            if (TryHitObstacle(hit))
                return true;

            bool hitTarget = isWildProjectile
                ? TryHitWildTarget(hit)
                : TryHitEnemy(hit);

            if (hitTarget)
                return true;
        }

        return false;
    }

    private bool TryHitObstacle(RaycastHit2D hit)
    {
        if (!IsInLayerMask(hit.collider, obstacleLayers) || hit.collider.isTrigger)
            return false;

        StopAt(hit);
        onObstacleHit?.Invoke(hit.point);
        Destroy(gameObject);
        return true;
    }

    private bool TryHitWildTarget(RaycastHit2D hit)
    {
        Transform target = FindWildTarget(hit.collider);

        if (target == null)
            return false;

        StopAt(hit);
        onWildEnemyHit?.Invoke(target, hit.point);
        Destroy(gameObject);
        return true;
    }

    private bool TryHitEnemy(RaycastHit2D hit)
    {
        if (!IsInLayerMask(hit.collider, enemyLayers))
            return false;

        MonsterHealth enemy =
            hit.collider.GetComponentInParent<MonsterHealth>();

        if (enemy == null || enemy.IsDead || enemy.CurrentHealth <= 0f)
            return false;

        StopAt(hit);
        onEnemyHit?.Invoke(enemy, hit.point);
        Destroy(gameObject);
        return true;
    }

    // Companions are checked first, then the player.
    private static Transform FindWildTarget(Collider2D hitCollider)
    {
        CompanionHealth companion =
            hitCollider.GetComponentInParent<CompanionHealth>();

        if (companion != null && !companion.IsDead)
            return companion.transform;

        PlayerStats player = hitCollider.GetComponentInParent<PlayerStats>();

        if (player != null && !player.IsDead)
            return player.transform;

        return null;
    }

    // ---------- Helpers ----------

    private bool IsOwnerUnavailable()
    {
        if (owner == null || !owner.gameObject.activeInHierarchy)
            return true;

        CompanionController companion =
            owner.GetComponent<CompanionController>();

        return companion != null && !companion.isActiveAndEnabled;
    }

    private bool IsPartOfOwner(Transform target)
    {
        return owner != null && (target == owner || target.IsChildOf(owner));
    }

    private static bool IsInLayerMask(Collider2D target, LayerMask mask)
    {
        return (mask.value & (1 << target.gameObject.layer)) != 0;
    }

    private void StopAt(RaycastHit2D hit)
    {
        transform.position = hit.centroid;
        finished = true;
    }

    private void FinishProjectile()
    {
        if (finished)
            return;

        finished = true;
        Destroy(gameObject);
    }
}