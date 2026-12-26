using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ModularProjectileFlight : MonoBehaviour
{
    private MonsterSkillData skill;
    private ProjectileSkillDeliveryData profile;
    private MonsterSkillExecutor source;
    private Transform selectedTarget;
    private Transform trackingTarget;
    private Vector2 direction;
    private float travelled;
    private float returnBudget;
    private int redirects;
    private bool initialized;
    private bool finished;
    private bool returning;

    private readonly List<RaycastHit2D> hits = new List<RaycastHit2D>(16);
    private readonly Dictionary<Component, int> hitCounts =
        new Dictionary<Component, int>();
    private readonly Dictionary<Component, float> lastHit =
        new Dictionary<Component, float>();
    private readonly HashSet<Component> visited = new HashSet<Component>();
    private readonly HashSet<Component> hitThisStep = new HashSet<Component>();

    public void Initialize(MonsterSkillData definition,
        MonsterSkillExecutor caster, Transform selected, Vector2 initialDirection)
    {
        skill = definition;
        profile = (ProjectileSkillDeliveryData)definition.deliveryProfile;
        source = caster;
        selectedTarget = selected;
        trackingTarget = selected;
        direction = initialDirection.normalized;
        if (direction.sqrMagnitude < 0.001f)
            direction = Vector2.down;

        initialized = true;
        SlimeWaterFX.Flight(skill, transform);
        GolemCrystalFX.Launch(skill, transform, direction);
        FoxFireFX.Projectile(skill, transform);
        UpdateRotation();
    }

    private void FixedUpdate()
    {
        if (!initialized || finished)
            return;

        // Never continue dealing damage for a recalled or dead caster.
        if (source == null || !source.IsAlive || !source.gameObject.activeInHierarchy)
        {
            Finish();
            return;
        }

        float speed = profile.speed;
        float step;
        Vector2 origin = transform.position;

        if (returning)
        {
            Vector2 back = (Vector2)source.transform.position - origin;
            speed *= Mathf.Max(0.01f, profile.returnSpeedMultiplier);
            if (back.magnitude <= 0.15f)
            {
                Arrive();
                return;
            }

            direction = back.normalized;
            step = Mathf.Min(speed * Time.fixedDeltaTime,
                back.magnitude, returnBudget);
            if (step <= 0f)
            {
                Finish();
                return;
            }
        }
        else
        {
            if (travelled >= profile.travelDistance)
            {
                ReachRangeEnd();
                return;
            }

            if (profile.trajectory == SkillProjectileTrajectory.Homing &&
                ModularProjectileRuntime.CanHit(skill, source,
                    ModularProjectileRuntime.Resolve(trackingTarget)))
            {
                Vector2 wanted = (Vector2)trackingTarget.position - origin;
                if (wanted.sqrMagnitude > 0.0001f)
                {
                    float deltaAngle = Vector2.SignedAngle(direction, wanted);
                    float turn = Mathf.Clamp(deltaAngle,
                        -profile.turnSpeed * Time.fixedDeltaTime,
                         profile.turnSpeed * Time.fixedDeltaTime);
                    direction = Quaternion.Euler(0f, 0f, turn) * direction;
                }
            }

            step = Mathf.Min(speed * Time.fixedDeltaTime,
                profile.travelDistance - travelled);
        }

        UpdateRotation();

        float radius = profile.hitRadius > 0f ? profile.hitRadius : 0.15f;
        SkillRangeDebug.DrawProjectileSweep(
    this,
    transform.position,
    direction,
    step,
    radius
);
        ContactFilter2D filter = new ContactFilter2D { useTriggers = true };
        hits.Clear();
        Physics2D.CircleCast(origin, radius, direction, filter, hits, step);
        hits.Sort((a,b) => a.distance.CompareTo(b.distance));
        hitThisStep.Clear();

        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null)
                continue;

            Component actor = ModularProjectileRuntime.Resolve(hit.collider.transform);

            // Actor colliders are handled by faction rules, not obstacle layers.
            if (actor == null && IsObstacle(hit.collider))
            {
                MoveTo(origin + direction * hit.distance);
                Spend(hit.distance);
                Impact(null, hit.point);

                if (!returning &&
                    profile.hitPolicy == SkillProjectileHitPolicy.Ricochet &&
                    redirects < profile.maxRedirects &&
                    hit.normal.sqrMagnitude > 0.01f)
                {
                    redirects++;
                    direction = Vector2.Reflect(direction, hit.normal).normalized;
                    // Separate from the surface; charge this epsilon to range.
                    float epsilon = Mathf.Min(0.02f,
                        Mathf.Max(0f, profile.travelDistance - travelled));
                    MoveTo((Vector2)transform.position + direction * epsilon);
                    Spend(epsilon);
                    UpdateRotation();
                    return;
                }

                Finish();
                return;
            }

            if (!ModularProjectileRuntime.CanHit(skill, source, actor) ||
                !hitThisStep.Add(actor) || !MayHit(actor))
                continue;

            bool first = visited.Add(actor);
            int count = hitCounts.TryGetValue(actor, out int previous) ? previous : 0;
            hitCounts[actor] = count + 1;
            lastHit[actor] = Time.time;

            ModularProjectileRuntime.Dispatch(skill, source, SkillEffectTrigger.Hit,
                actor, selectedTarget, hit.point);
            Impact(actor, hit.point);

            bool capReached = profile.maxDistinctTargets > 0 &&
                visited.Count >= profile.maxDistinctTargets;

            if (!returning && profile.hitPolicy == SkillProjectileHitPolicy.Chain)
            {
                MoveTo(origin + direction * hit.distance);
                Spend(hit.distance);

                Component next = !capReached && redirects < profile.maxRedirects
                    ? ModularProjectileRuntime.FindRedirect(skill, source,
                        transform.position, profile.redirectRange, visited)
                    : null;

                if (next != null)
                {
                    redirects++;
                    trackingTarget = next.transform;
                    Vector2 nextDirection = (Vector2)trackingTarget.position -
                        (Vector2)transform.position;
                    if (nextDirection.sqrMagnitude > 0.0001f)
                        direction = nextDirection.normalized;
                    UpdateRotation();
                    return;
                }

                StopOrReturn();
                return;
            }

            if (!returning &&
                (profile.hitPolicy == SkillProjectileHitPolicy.StopOnFirstHit ||
                 (first && capReached)))
            {
                MoveTo(origin + direction * hit.distance);
                Spend(hit.distance);
                StopOrReturn();
                return;
            }
        }

        MoveTo(origin + direction * step);
        Spend(step);

        if (!returning && travelled >= profile.travelDistance - 0.0001f)
            ReachRangeEnd();
        else if (returning && Vector2.Distance(transform.position,
            source.transform.position) <= 0.15f)
            Arrive();
    }

    private bool IsObstacle(Collider2D collider)
    {
        return profile.stopOnObstacles && !collider.isTrigger &&
            (profile.obstacleLayers.value & (1 << collider.gameObject.layer)) != 0;
    }

    private bool MayHit(Component actor)
    {
        if (!visited.Contains(actor) && profile.maxDistinctTargets > 0 &&
            visited.Count >= profile.maxDistinctTargets)
            return false;

        if (hitCounts.TryGetValue(actor, out int count) &&
            count >= Mathf.Max(1, profile.maxHitsPerTarget))
            return false;

        if (lastHit.TryGetValue(actor, out float previousTime) &&
            Time.time - previousTime < profile.perTargetHitInterval)
            return false;

        // Chain targets may not be visited twice.
        if (!returning && profile.hitPolicy == SkillProjectileHitPolicy.Chain &&
            visited.Contains(actor))
            return false;

        return true;
    }

    private void Spend(float distance)
    {
        if (returning)
            returnBudget -= Mathf.Max(0f, distance);
        else
            travelled += Mathf.Max(0f, distance);
    }

    private void StopOrReturn()
    {
        if (profile.trajectory == SkillProjectileTrajectory.Returning)
            BeginReturn();
        else
            Finish();
    }

    private void ReachRangeEnd()
    {
        ModularProjectileRuntime.Dispatch(skill, source, SkillEffectTrigger.Expire,
            null, selectedTarget, transform.position);
        ModularProjectileRuntime.SpawnVFX(skill.presentationProfile.expireVFX,
            transform.position, skill.presentationProfile.hitVFXDuration);
        if (skill.presentationProfile.expireSound != null)
            AudioSource.PlayClipAtPoint(skill.presentationProfile.expireSound,
                transform.position);

        StopOrReturn();
    }

    private void BeginReturn()
    {
        if (returning)
        {
            Finish();
            return;
        }

        returning = true;
        returnBudget = Vector2.Distance(transform.position, source.transform.position) +
            Mathf.Max(0.5f, profile.travelDistance * 2f);
    }

    private void Arrive()
    {
        ModularProjectileRuntime.Dispatch(skill, source, SkillEffectTrigger.Return,
            ModularProjectileRuntime.Resolve(source.transform), selectedTarget,
            transform.position);
        Finish();
    }

    private void Impact(Component actor, Vector2 pos)
    {
        ModularProjectileRuntime.Dispatch(skill, source, SkillEffectTrigger.Impact,
            actor, selectedTarget, pos);
        VillageMarketData.Impact(skill, pos);
        SlimeWaterFX.Splash(skill, pos);
        GolemCrystalFX.Shatter(skill, pos);
        ModularProjectileRuntime.SpawnVFX(skill.presentationProfile.hitVFX,
            pos, skill.presentationProfile.hitVFXDuration);

        if (skill.presentationProfile.hitSound != null)
            AudioSource.PlayClipAtPoint(skill.presentationProfile.hitSound, pos);
    }

    private void MoveTo(Vector2 position)
    {
        transform.position = new Vector3(position.x, position.y, transform.position.z);
    }

    private void UpdateRotation()
    {
        if (!profile.rotateTowardsDirection)
            return;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        if (!profile.spriteFacesRight) angle -= 90f;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void Finish()
    {
        if (finished)
            return;
        finished = true;
        Destroy(gameObject);
    }
}
