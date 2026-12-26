using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class MonsterAttackMotion : MonoBehaviour
{
    [Header("Obstacle Settings")]
    [SerializeField] private LayerMask obstacleLayer;
    [SerializeField] private float bodyRadius = 0.3f;
    [SerializeField] private float skin = 0.03f;

    private Rigidbody2D rb;
    private Animator animator;
    private MonsterData data;
    private Action hit;

    private Vector2 origin;
    private Vector2 destination;

    private float progress;
    private float wait;

    private bool entered;
    private bool hitDone;
    private bool finishing;
    private bool finishingImpact;

    public bool Active { get; private set; }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        if (obstacleLayer.value == 0)
            obstacleLayer = LayerMask.GetMask("Obstacle");
    }

    public void Begin(
        Animator a,
        MonsterData d,
        Transform target,
        Action onHit)
    {
        animator = a;
        data = d;
        hit = onHit;

        origin = rb.position;
        destination = origin;

        progress = 0f;
        wait = 0f;

        entered = false;
        hitDone = false;
        finishing = false;
        finishingImpact = false;

        Active = true;

        if (target != null &&
            data.attackStyle == MonsterAttackStyle.Lunge)
        {
            Vector2 delta =
                (Vector2)target.position - origin;

            float distance = Mathf.Min(
                Mathf.Max(0f, data.lungeDistance),
                Mathf.Max(
                    0f,
                    delta.magnitude - data.lungeStopDistance
                )
            );

            destination =
                origin + delta.normalized * distance;
        }
    }

    public bool Tick()
    {
        if (!Active)
            return true;

        if (finishing)
            return false;

        if (animator == null ||
            !animator.isActiveAndEnabled)
        {
            Debug.LogWarning(
                "Attack requires an active Animator.",
                this
            );

            Cancel();
            return true;
        }

        AnimatorStateInfo state =
            animator.GetCurrentAnimatorStateInfo(0);

        if (!state.IsTag("Attack"))
        {
            wait += Time.deltaTime;

            if (entered || wait > 2f)
            {
                Debug.LogWarning(
                    "Attack state missing or exited early. " +
                    "Check Attack tag and transitions.",
                    this
                );

                Cancel();
                return true;
            }

            return false;
        }

        entered = true;

        progress = Mathf.Clamp01(
            state.normalizedTime
        );

        return false;
    }

    public void PhysicsStep()
    {
        if (!Active || !entered)
            return;

        float impact = Mathf.Clamp(
            data.attackImpactProgress,
            0.05f,
            0.95f
        );

        float prep = Mathf.Clamp(
            data.attackPreparationProgress,
            0f,
            impact - 0.01f
        );

        bool lunge =
            data.attackStyle == MonsterAttackStyle.Lunge;

        // Apply damage after reaching impact position.
        if (!hitDone &&
            progress >= impact &&
            (!lunge || finishingImpact))
        {
            hitDone = true;

            hit?.Invoke();

            if (!Active)
                return;
        }

        if (finishing)
        {
            Cancel();
            return;
        }

        if (lunge)
        {
            Vector2 desired;

            if (!hitDone && progress >= impact)
            {
                desired = destination;
                finishingImpact = true;
            }
            else if (progress <= impact)
            {
                float t = Mathf.InverseLerp(
                    prep,
                    impact,
                    progress
                );

                desired = Vector2.Lerp(
                    origin,
                    destination,
                    Mathf.SmoothStep(0f, 1f, t)
                );
            }
            else
            {
                float t = Mathf.InverseLerp(
                    impact,
                    1f,
                    progress
                );

                desired = Vector2.Lerp(
                    destination,
                    origin,
                    Mathf.SmoothStep(0f, 1f, t)
                );
            }

            MoveSafely(desired);
        }

        if (progress >= 1f && hitDone)
            finishing = true;
    }

    public void MoveSafely(Vector2 desired)
    {
        Vector2 delta = desired - rb.position;

        float distance = delta.magnitude;

        if (distance < 0.001f)
            return;

        Vector2 direction = delta / distance;

        RaycastHit2D[] hits = Physics2D.CircleCastAll(
            rb.position,
            bodyRadius,
            direction,
            distance + skin,
            obstacleLayer
        );

        foreach (RaycastHit2D h in hits)
        {
            if (h.collider == null ||
                h.collider.isTrigger ||
                h.collider.attachedRigidbody == rb)
                continue;

            distance = Mathf.Min(
                distance,
                Mathf.Max(0f, h.distance - skin)
            );
        }

        rb.MovePosition(
            rb.position + direction * distance
        );
    }

    public bool HasClearHit(Transform target)
    {
        if (target == null)
            return false;

        Vector2 delta =
            (Vector2)target.position - rb.position;

        RaycastHit2D[] hits = Physics2D.RaycastAll(
            rb.position,
            delta.normalized,
            delta.magnitude,
            obstacleLayer
        );

        foreach (RaycastHit2D h in hits)
        {
            if (h.collider != null &&
                !h.collider.isTrigger &&
                h.collider.attachedRigidbody != rb)
                return false;
        }

        return true;
    }

    public void Cancel()
    {
        Active = false;
        finishingImpact = false;
        hit = null;

        if (rb != null && rb.simulated)
            rb.linearVelocity = Vector2.zero;
    }

    private void OnDisable()
    {
        Cancel();
    }
}