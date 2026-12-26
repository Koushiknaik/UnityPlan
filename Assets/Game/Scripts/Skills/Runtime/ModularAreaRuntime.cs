using System.Collections.Generic;
using UnityEngine;
using Combat = ModularProjectileRuntime;

public sealed class ModularAreaRuntime : MonoBehaviour
{
    MonsterSkillData skill;
    MonsterSkillExecutor source;
    AreaSkillDeliveryData area;
    Transform anchor;
    Vector2 forward;
    float starts, nextTick;
    bool started;
    GameObject visual;
    readonly HashSet<Component> previous = new HashSet<Component>();
    readonly HashSet<Component> seen = new HashSet<Component>();
    readonly List<Component> candidates = new List<Component>();
    readonly List<Collider2D> hits = new List<Collider2D>(32);

    public static bool Valid(MonsterSkillData s)
    {
        if (!Combat.IsEnabled(s) || s.presentationProfile == null ||
            s.targetingProfile == null || !(s.deliveryProfile is AreaSkillDeliveryData a) ||
            a.origin == SkillAreaOrigin.GroundPoint ||
            s.targetingProfile.aimMode != SkillAimMode.Actor ||
            s.effectProfiles == null || s.effectProfiles.Length == 0) return false;

        var priority = s.targetingProfile.priority;
        if (priority != SkillTargetPriority.CurrentTarget && priority != SkillTargetPriority.Nearest &&
            priority != SkillTargetPriority.LowestHealthPercent &&
            priority != SkillTargetPriority.HighestHealthPercent) return false;
        bool friendly = s.targetingProfile.targetTeam == SkillTargetTeam.Allies;
        if (!friendly && s.targetingProfile.targetTeam != SkillTargetTeam.Enemies) return false;
        bool linear = a.shape == SkillAreaShape.Box || a.shape == SkillAreaShape.Line;
        if (linear ? a.length <= 0 || a.width <= 0 : a.radius <= 0) return false;
        if (a.shape == SkillAreaShape.Ring && a.innerRadius >= a.radius) return false;
        if (a.activation != SkillAreaActivation.Instant && a.duration <= 0) return false;
        if (a.expandOverTime && (linear || a.activation == SkillAreaActivation.Instant ||
            a.startRadius > a.radius)) return false;
        foreach (var b in s.effectProfiles)
        {
            if (b == null || b.recipient != SkillEffectRecipient.DeliveryTarget) return false;
            if (!CombatStatus.Matches(b.effect, friendly))
                return false;
            if (b.trigger != SkillEffectTrigger.Hit &&
                !(a.activation == SkillAreaActivation.Repeated && b.trigger == SkillEffectTrigger.Tick) &&
                !(a.activation == SkillAreaActivation.OnEnter && b.trigger == SkillEffectTrigger.Enter))
                return false;
        }
        return true;
    }

    static bool Clear(AreaSkillDeliveryData a, Vector2 from, Vector2 to)
    {
        if (a.obstacleLayers.value == 0 || (to-from).sqrMagnitude < 0.00001f) return true;
        foreach (var hit in Physics2D.LinecastAll(from, to, a.obstacleLayers))
            if (hit.collider != null && !hit.collider.isTrigger) return false;
        return true;
    }

    static float Reach(AreaSkillDeliveryData a)
    {
        if (a.shape == SkillAreaShape.Line || a.shape == SkillAreaShape.Box)
            return new Vector2(a.length, a.width * 0.5f).magnitude;
        return a.radius;
    }

    static bool Inside(AreaSkillDeliveryData a, Vector2 delta, Vector2 dir, float radius)
    {
        float d = delta.magnitude;
        float along = Vector2.Dot(delta, dir);
        float across = Mathf.Abs(delta.x * dir.y - delta.y * dir.x);
        switch (a.shape)
        {
            case SkillAreaShape.Line:
                return along >= 0 && along <= a.length && across <= a.width * 0.5f;
            case SkillAreaShape.Box:
                return Mathf.Abs(along) <= a.length * 0.5f && across <= a.width * 0.5f;
            case SkillAreaShape.Ring:
                return d >= a.innerRadius && d <= radius;
            case SkillAreaShape.Cone:
                return d <= radius && (d < 0.001f || Vector2.Angle(dir, delta) <= a.coneAngle * 0.5f);
            default: return d <= radius;
        }
    }

    public static bool TryPrepare(MonsterSkillData s, MonsterSkillExecutor caster,
        Transform preferred, bool automatic, out Transform target)
    {
        target = null;
        if (!Valid(s) || caster == null || !caster.IsAlive) return false;
        var a = (AreaSkillDeliveryData)s.deliveryProfile;
        var rules = s.targetingProfile;
        bool ally = Combat.IsSupport(s);
        bool centered = a.origin == SkillAreaOrigin.Caster;
        Vector2 origin = caster.transform.position;
        float range = centered ? Reach(a) : rules.castRange;
        Component focus = Combat.Resolve(preferred);
   

        Component chosen = null;
        float best = float.PositiveInfinity;
        void Consider(Component actor)
        {
            if (!Combat.CanHit(s, caster, actor) ||
                !Combat.TryHealth(actor, out float hp, out float max)) return;
            Vector2 point = actor.transform.position;
            Vector2 delta = point - origin;
            float distance = delta.magnitude;
            if (distance > range)
                return;

            if (ally &&
                !CombatStatus.CanSupport(
                    s,
                    actor,
                    automatic))
                return;
            if (centered && !Inside(a, delta, distance > 0 ? delta.normalized : Vector2.up, a.radius))
                return;
            if ((rules.requiresLineOfSight || (centered && a.requireClearPath)) &&
                !Clear(a, origin, point)) return;
            float score = distance;
            if (rules.priority == SkillTargetPriority.LowestHealthPercent) score = hp / max;
            if (rules.priority == SkillTargetPriority.HighestHealthPercent) score = -hp / max;
            if (rules.priority == SkillTargetPriority.CurrentTarget && actor == focus) score = -1;
            if (score < best) { best = score; chosen = actor; }
        }
        if (automatic && !ally) Consider(focus);
        else
        {
            Consider(focus);
            if (rules.includeCaster) Consider(Combat.Resolve(caster.transform));
            foreach (var col in Physics2D.OverlapCircleAll(origin, range))
                Consider(Combat.Resolve(col.transform));
        }
        if (chosen != null) target = chosen.transform;
        return target != null || (!automatic && centered && rules.allowCastWithoutTarget);
    }

    public static bool Launch(MonsterSkillData s, MonsterSkillExecutor caster,
        Transform selected, Vector2 facing)
    {
        if (!Valid(s) || caster == null || !caster.IsAlive) return false;
        var a = (AreaSkillDeliveryData)s.deliveryProfile;
        Transform center = a.origin == SkillAreaOrigin.Caster ? caster.transform : selected;
        if (center == null) return false;
        if (a.origin == SkillAreaOrigin.SelectedTarget &&
            (!Combat.TryHealth(Combat.Resolve(center), out _, out _) ||
            Vector2.Distance(center.position, caster.transform.position) > s.targetingProfile.castRange ||
            (s.targetingProfile.requiresLineOfSight && !Clear(a, caster.transform.position, center.position))))
            return false;
        var zone = new GameObject("Area - " + s.skillName).AddComponent<ModularAreaRuntime>();
        zone.skill = s;
        zone.source = caster;
        zone.area = a;
        zone.anchor = center;
        zone.transform.position = center.position;
        Vector2 aim = selected != null ? (Vector2)(selected.position - caster.transform.position) : facing;
        zone.forward = aim.sqrMagnitude > 0.0001f ? aim.normalized :
            (facing.sqrMagnitude > 0.0001f ? facing.normalized : Vector2.down);
        zone.starts = Time.time + Mathf.Max(0, a.delay);
        GolemCrystalFX.Mark(s, zone.transform, zone.forward, a);
        FoxFireFX.Zone(s, zone.transform, zone.forward, a, caster.transform);
        var fx = s.presentationProfile;
        Combat.SpawnVFX(fx.castVFX, caster.transform.position, fx.castVFXDuration);
        if (fx.castSound != null) AudioSource.PlayClipAtPoint(fx.castSound, caster.transform.position);
        else AudioManager.Instance?.PlaySoundAtPosition(SoundType.SkillActivation, caster.transform.position);
        if (a.delay <= 0) zone.Advance();
        return true;
    }

    bool done;
    void Update() { if (!done) Advance(); }
    void End() { done = true; Destroy(gameObject); }

    void Advance()
    {
        if (source == null || !source.isActiveAndEnabled || !source.IsAlive ||
            (area.followOrigin && (anchor == null || !anchor.gameObject.activeInHierarchy)))
        { End(); return; }
        if (area.followOrigin) transform.position = anchor.position;
        float elapsed = Time.time - starts;
        if (elapsed < 0) return;
        bool instant = area.activation == SkillAreaActivation.Instant;
        bool entering = area.activation == SkillAreaActivation.OnEnter;
        var fx = skill.presentationProfile;
        if (!started)
        {
            started = true;
            if (fx.hitSound != null) AudioSource.PlayClipAtPoint(fx.hitSound, transform.position);
            VillageMarketData.Impact(skill, transform.position);
            SlimeWaterFX.Zone(skill, transform, area);
            if (instant) Combat.SpawnVFX(fx.hitVFX, transform.position, fx.hitVFXDuration);
            else if (fx.hitVFX != null)
                visual = Instantiate(fx.hitVFX, transform.position, Quaternion.identity, transform);
        }
        float radius = area.expandOverTime ?
            Mathf.Lerp(area.startRadius, area.radius, Mathf.Clamp01(elapsed / area.duration)) : area.radius;
        SkillRangeDebug.DrawArea(
      this,
      area,
      transform.position,
      forward,
      radius,
      ModularProjectileRuntime.IsSupport(skill),
      instant
  );
        if (visual != null && area.expandOverTime)
            visual.transform.localScale = fx.hitVFX.transform.localScale * (radius / area.radius);
        if (instant || entering || (elapsed < area.duration && elapsed >= nextTick))
        {
            Pulse(radius, entering);
            float interval = Mathf.Max(0.05f, area.tickInterval);
            nextTick = (Mathf.Floor(elapsed / interval) + 1) * interval;
        }
        if (instant || elapsed >= area.duration)
        {
            Combat.SpawnVFX(fx.expireVFX, transform.position, fx.hitVFXDuration);
            if (fx.expireSound != null) AudioSource.PlayClipAtPoint(fx.expireSound, transform.position);
            End();
        }
    }

    void Pulse(float radius, bool entering)
    {
        GolemCrystalFX.Strike(skill, transform.position, forward, area);
        Vector2 center = transform.position;
        seen.Clear();
        candidates.Clear();
        hits.Clear();
        Physics2D.OverlapCircle(center, Reach(area), new ContactFilter2D { useTriggers = true }, hits);
        void Add(Component actor)
        {
            if (!Combat.TryHealth(actor, out _, out _) || seen.Contains(actor)) return;
            if (actor.transform == source.transform && !skill.targetingProfile.includeCaster) return;
            if (Combat.IsSupport(skill) ? !Combat.IsAlly(source, actor) : !Combat.IsEnemy(source, actor)) return;
            Vector2 pos = actor.transform.position;
            if (!Inside(area, pos-center, forward, radius) ||
                (area.requireClearPath && !Clear(area, center, pos))) return;
            seen.Add(actor);
            if ((!entering || !previous.Contains(actor)) && Combat.CanHit(skill, source, actor))
                candidates.Add(actor);
        }
        if (skill.targetingProfile.includeCaster) Add(Combat.Resolve(source.transform));
        foreach (var hit in hits) if (hit != null) Add(Combat.Resolve(hit.transform));
        if (entering) { previous.Clear(); previous.UnionWith(seen); }
        if (area.maxTargets > 0 && candidates.Count > area.maxTargets)
            candidates.Sort((x,y) => ((Vector2)x.transform.position-center).sqrMagnitude.CompareTo(
                ((Vector2)y.transform.position-center).sqrMagnitude));
        int n = area.maxTargets > 0 ? Mathf.Min(area.maxTargets, candidates.Count) : candidates.Count;
        for (int i=0; i<n; i++)
            foreach (var b in skill.effectProfiles)
            {
                if (source == null || !source.IsAlive) return;
                Combat.Apply(skill, source, b.effect, candidates[i]);
            }
    }
}
