using System.Collections.Generic;
using UnityEngine;
using Combat = ModularProjectileRuntime;

// One instance per controller. The controller owns cast state and cooldown.
public sealed class ModularMeleeRuntime
{
    public static bool Handles(MonsterSkillData s) =>
        s != null && s.useModularRuntime &&
        (s.deliveryProfile is MovementSkillDeliveryData ||
         s.deliveryProfile is DirectSkillDeliveryData);

    public static bool Valid(MonsterSkillData s)
    {
        if (!Handles(s) || s.targetingProfile == null || s.presentationProfile == null ||
            s.effectProfiles == null || s.effectProfiles.Length == 0 ||
            s.targetingProfile.targetTeam != SkillTargetTeam.Enemies ||
            s.targetingProfile.aimMode != SkillAimMode.Actor ||
            s.targetingProfile.castRange <= 0f) return false;
        if (s.deliveryProfile is MovementSkillDeliveryData m &&
            (m.distance <= 0 || m.hitRadius <= 0 ||
            (m.stopOnObstacles && m.obstacleLayers.value == 0))) return false;
        foreach (var b in s.effectProfiles)
        {
            if (b == null ||
                b.trigger != SkillEffectTrigger.Hit ||
                b.recipient != SkillEffectRecipient.DeliveryTarget ||
                !CombatStatus.Matches(b.effect, false))
                return false;
        }
        var p = s.targetingProfile.priority;
        return p == SkillTargetPriority.CurrentTarget || p == SkillTargetPriority.Nearest ||
            p == SkillTargetPriority.LowestHealthPercent || p == SkillTargetPriority.HighestHealthPercent;
    }

    static bool Clear(MonsterSkillData s, MonsterSkillExecutor source, Component victim)
    {
        if (!s.targetingProfile.requiresLineOfSight) return true;
        var motion = source.GetComponent<MonsterAttackMotion>();
        return motion != null && motion.HasClearHit(victim.transform);
    }

    public static bool TryPrepare(MonsterSkillData s, MonsterSkillExecutor source,
        Transform preferred, bool automatic, out Transform target)
    {
        target = null;
        if (!Valid(s) || source == null || !source.IsAlive) return false;
        var rules = s.targetingProfile;
        var m = s.deliveryProfile as MovementSkillDeliveryData;
        float range = rules.castRange;
        if (m != null)
        {
            if (source.GetComponent<Rigidbody2D>() == null) return false;
            range = Mathf.Min(range, m.distance +
                (m.pattern == SkillMovementPattern.DashThrough ? 0f : m.stopDistance) + m.hitRadius);
        }
        Vector2 origin = source.transform.position;
        var focus = Combat.Resolve(preferred);
        Component best = null;
        float score = float.PositiveInfinity;
        void Consider(Component actor)
        {
            if (!Combat.CanHit(s, source, actor) || !Combat.TryHealth(actor, out float hp, out float max))
                return;
            float d = Vector2.Distance(origin, actor.transform.position);
            if (d > range || !Clear(s, source, actor)) return;
            float value = d;
            switch (rules.priority)
            {
                case SkillTargetPriority.CurrentTarget: if (actor == focus) value = -1f; break;
                case SkillTargetPriority.LowestHealthPercent: value = hp / max; break;
                case SkillTargetPriority.HighestHealthPercent: value = -hp / max; break;
            }
            if (value < score) { best = actor; score = value; }
        }
        Consider(focus);
        if (!automatic)
            foreach (var col in Physics2D.OverlapCircleAll(origin, range))
                Consider(Combat.Resolve(col.transform));
        if (best != null) target = best.transform;
        return target != null || (!automatic && rules.allowCastWithoutTarget);
    }

    static void CastFX(MonsterSkillData s, Vector2 position)
    {
        var fx = s.presentationProfile;
        Combat.SpawnVFX(fx.castVFX, position, fx.castVFXDuration);
        if (fx.castSound != null) AudioSource.PlayClipAtPoint(fx.castSound, position);
        else AudioManager.Instance?.PlaySoundAtPosition(SoundType.SkillActivation, position);
    }

    static void Strike(MonsterSkillData s, MonsterSkillExecutor source, Component actor)
    {
        Vector2 at = actor.transform.position;
        foreach (var b in s.effectProfiles)
        {
            if (source == null || !source.IsAlive || actor == null) break;
            Combat.Apply(s, source, b.effect, actor);
        }
        var fx = s.presentationProfile;
        if (s.skillID == "slime_bodyslam")
        {
            SlimeWaterFX.Slam(s, at, source ? at - (Vector2)source.transform.position : Vector2.up);
            at += Vector2.up * .18f;
        }
        VillageMarketData.Impact(s, at);
        Combat.SpawnVFX(fx.hitVFX, at, fx.hitVFXDuration);
        if (fx.hitSound != null) AudioSource.PlayClipAtPoint(fx.hitSound, at);
    }

    public static bool Direct(MonsterSkillData s, MonsterSkillExecutor source, Transform target)
    {
        if (!Valid(s) || !(s.deliveryProfile is DirectSkillDeliveryData) ||
            source == null || !source.IsAlive) return false;
        CastFX(s, source.transform.position);
        var victim = Combat.Resolve(target);
        if (!Combat.CanHit(s, source, victim) ||
            Vector2.Distance(source.transform.position, victim.transform.position) >
            s.targetingProfile.castRange || !Clear(s, source, victim)) return false;
        Strike(s, source, victim);
        return true;
    }

    readonly List<RaycastHit2D> walls = new List<RaycastHit2D>(8);
    readonly List<RaycastHit2D> sweep = new List<RaycastHit2D>(16);
    readonly HashSet<Component> struck = new HashSet<Component>();
    bool active, impacted, blocked;
    float elapsed, duration, arrival;
    Vector2 start, destination, endpoint, last;
    Transform art;
    Vector3 rest;

    public void Reset()
    {
        if (art != null) art.localPosition = rest;
        art = null;
        active = impacted = blocked = false;
        elapsed = 0;
        struck.Clear();
        walls.Clear();
        sweep.Clear();
    }

    Vector2 Limit(Rigidbody2D body, MovementSkillDeliveryData m, Vector2 goal)
    {
        Vector2 delta = goal - body.position;
        float distance = delta.magnitude;
        if (!m.stopOnObstacles || distance < 0.00001f) return goal;
        var filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(m.obstacleLayers);
        walls.Clear();
        body.Cast(delta.normalized, filter, walls, distance + 0.015f);
        float safe = distance;
        foreach (var h in walls)
        {
            if (h.collider == null || h.rigidbody == body) continue;
            safe = Mathf.Min(safe, Mathf.Max(0f, h.distance - 0.015f));
        }
        if (safe < distance - 0.0001f) blocked = true;
        return body.position + delta.normalized * safe;
    }

    void Sweep(MonsterSkillData s, MonsterSkillExecutor source, Vector2 from, Vector2 to, float radius)
    {
        Vector2 delta = to - from;
        if (delta.sqrMagnitude < 0.0000001f) return;
        sweep.Clear();
        Physics2D.CircleCast(from, radius, delta.normalized,
            new ContactFilter2D { useTriggers = true }, sweep, delta.magnitude);
        foreach (var hit in sweep)
        {
            if (source == null || !source.IsAlive || !active) return;
            if (hit.collider == null) continue;
            var victim = Combat.Resolve(hit.collider.transform);
            if (Combat.CanHit(s, source, victim) && Clear(s, source, victim) && struck.Add(victim))
                Strike(s, source, victim);
            if (!active) return;
        }
    }

    // Call only from the casting branch of FixedUpdate. True ends the cast.
    public bool Step(MonsterSkillData s, MonsterSkillExecutor source, Rigidbody2D body,
        Transform selected, Vector2 facing, Transform leapVisual = null)
    {
        if (body == null || source == null || !source.IsAlive || !Handles(s) ||
            !(s.deliveryProfile is MovementSkillDeliveryData m)) { Reset(); return true; }
        bool dash = m.pattern == SkillMovementPattern.DashThrough;
        bool blink = m.pattern == SkillMovementPattern.Teleport;
        bool back = m.pattern == SkillMovementPattern.LungeReturn;
        body.linearVelocity = Vector2.zero;
        if (!active)
        {
            if (!Valid(s)) return true;
            active = true;
            start = last = body.position;
            duration = Mathf.Max(0.1f, s.RuntimeCastDuration);
            arrival = duration * Mathf.Clamp(s.RuntimeImpactProgress, 0.05f, 0.95f);
            Vector2 offset = selected != null ? (Vector2)selected.position - start : facing;
            Vector2 dir = offset.sqrMagnitude > 0.00001f ? offset.normalized :
                (facing.sqrMagnitude > 0.00001f ? facing.normalized : Vector2.down);
            float distance = selected == null || dash ? m.distance :
                Mathf.Clamp(offset.magnitude - m.stopDistance, 0f, m.distance);
            destination = start + dir * distance;
            if (m.pattern == SkillMovementPattern.Leap && leapVisual != null &&
                leapVisual != body.transform && leapVisual.IsChildOf(body.transform))
            { art = leapVisual; rest = art.localPosition; }
            CastFX(s, start);
            SlimeWaterFX.Wake(s, body.transform, duration);
        }

        if (!impacted)
        {
            if (dash) Sweep(s, source, last, body.position, m.hitRadius);
            if (!active || source == null || !source.IsAlive) { Reset(); return true; }
            last = body.position;
            if (elapsed < arrival)
            {
                elapsed = Mathf.Min(arrival, elapsed + Time.fixedDeltaTime);
                float t = elapsed / arrival;
                if (art != null) art.localPosition = rest + Vector3.up * (4f * m.leapHeight * t * (1f-t));
                if (!blocked && (!blink || elapsed >= arrival))
                {
                    Vector2 desired = Vector2.Lerp(start, destination, Mathf.SmoothStep(0f,1f,t));
                    Vector2 safe = Limit(body, m, desired);
                    if (blink) body.position = safe;
                    else body.MovePosition(safe);
                }
                return false;
            }
            impacted = true;
            endpoint = body.position;
            blocked = false;
            var victim = Combat.Resolve(selected);
            if (!dash && Combat.CanHit(s, source, victim) &&
                Vector2.Distance(endpoint, victim.transform.position) <= m.stopDistance + m.hitRadius &&
                Clear(s, source, victim))
                Strike(s, source, victim);
            if (!active || source == null || !source.IsAlive) { Reset(); return true; }
        }
        if (elapsed >= duration) { Reset(); return true; }
        elapsed = Mathf.Min(duration, elapsed + Time.fixedDeltaTime);
        if (back && !blocked)
        {
            float t = Mathf.InverseLerp(arrival, duration, elapsed);
            body.MovePosition(Limit(body, m, Vector2.Lerp(endpoint, start, Mathf.SmoothStep(0f,1f,t))));
        }
        return false;
    }
}
