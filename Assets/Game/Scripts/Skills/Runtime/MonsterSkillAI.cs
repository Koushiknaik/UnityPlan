using System.Collections.Generic;
using UnityEngine;
using Combat = ModularProjectileRuntime;

// One selector per monster. Delivery runtimes still own cast validation and effects.
public sealed class MonsterSkillAI
{
    struct Candidate
    {
        public MonsterSkillData skill;
        public Transform target;
        public float score;
    }

    readonly List<Candidate> options = new List<Candidate>(8);
    readonly HashSet<MonsterSkillData> visited = new HashSet<MonsterSkillData>();
    readonly HashSet<Component> counted = new HashSet<Component>();
    readonly List<Collider2D> colliders = new List<Collider2D>(32);
    readonly List<RaycastHit2D> rays = new List<RaycastHit2D>(8);

    MonsterSkillExecutor source;
    MonsterAttackMotion motion;
    Transform enemy, protectedAlly;
    bool allowOffense, inCombat;
    float normalRange;
    MonsterSkillData lastUsed;

    public void Begin(MonsterSkillExecutor executor, Transform combatTarget,
        bool canAttack, bool combatContext, float normalAttackRange,
        Transform allyToProtect = null)
    {
        options.Clear();
        visited.Clear();
        source = executor;
        motion = executor != null ? executor.GetComponent<MonsterAttackMotion>() : null;
        enemy = combatTarget;
        allowOffense = canAttack;
        inCombat = combatContext;
        normalRange = Mathf.Max(0.1f, normalAttackRange);
        protectedAlly = allyToProtect;
    }

    public static bool IsSupport(MonsterSkillData skill) =>
        skill != null && (skill.useModularRuntime
            ? Combat.IsSupport(skill)
            : skill.skillEffect == MonsterSkillEffect.Heal);

    public void Consider(MonsterSkillData skill)
    {
        if (source == null || !source.IsAlive || CombatStatus.BlockSkill(source) ||
            skill == null || skill.skillType != MonsterSkillType.Active ||
            !skill.allowAutomaticCast || skill.autoSkillPriority <= 0f ||
            (skill.autoOnlyDuringCombat && !inCombat) || !visited.Add(skill)) return;

        bool support = IsSupport(skill);
        if (!support && !allowOffense) return;

        Transform preferred = support && protectedAlly != null ? protectedAlly : enemy;
        Transform target;
        if (skill.useModularRuntime)
        {
            if (!source.CanPrepareModularProjectile(skill, preferred, true, out target))
                return;
        }
        else if (support)
        {
            if (!source.CanStartHealing(skill, true))
                return;
            target = FindLegacyHealTarget(skill);
        }
        else
        {
            target = enemy;
            if (!ValidateLegacyAttack(skill, target)) return;
        }

        Component actor = Combat.Resolve(target);
        if (!Combat.TryHealth(actor, out float hp, out float maximum)) return;
        float hpFraction = Mathf.Clamp01(hp / maximum);
        if (hpFraction * 100f > skill.autoMaxTargetHealthPercent + 0.0001f) return;

        int count = EstimateTargets(skill, actor, support);
        if (count < Mathf.Max(1, skill.autoMinimumTargets)) return;
        float distance = Vector2.Distance(source.transform.position, target.position);
        float score = Evaluate(skill, support, hpFraction, distance, count, normalRange, inCombat);

        // Prioritize support aimed at the monster undergoing evolution.
        if (support && protectedAlly != null &&
            Combat.Resolve(protectedAlly) == actor)
            score += 14f;

        score *= skill.autoSkillPriority;
        if (skill == lastUsed)
            score *= Mathf.Clamp(skill.autoRepeatMultiplier, 0.05f, 1f);

        // A small variation prevents identical choices in equally good situations.
        score *= Random.Range(0.94f, 1.06f);
        options.Add(new Candidate { skill = skill, target = target, score = score });
    }

    // Removes the best option, allowing a controller to try another option
    // if the target changed before the cast began.
    public bool TryTakeNext(out MonsterSkillData skill, out Transform target)
    {
        skill = null;
        target = null;
        if (options.Count == 0) return false;
        int best = 0;
        for (int i = 1; i < options.Count; ++i)
            if (options[i].score > options[best].score) best = i;
        var candidate = options[best];
        options.RemoveAt(best);
        skill = candidate.skill;
        target = candidate.target;
        return skill != null;
    }

    public void Remember(MonsterSkillData skill)
    {
        lastUsed = skill;
        options.Clear();
    }

    bool Clear(Transform target)
    {
        return target != null &&
            (target == source.transform || motion == null || motion.HasClearHit(target));
    }

    bool ValidateLegacyAttack(MonsterSkillData skill, Transform target)
    {
        if (skill.skillEffect != MonsterSkillEffect.Damage ||
            !Combat.IsEnemy(source, Combat.Resolve(target)) ||
            !Combat.TryHealth(Combat.Resolve(target), out _, out _) || !Clear(target) ||
            !source.IsSkillReady(skill)) return false;

        if (source.IsCompanion && !source.CanCastManualSkill(skill)) return false;

        float distance = Vector2.Distance(source.transform.position, target.position);
        if (distance > skill.attackRange) return false;
        if (skill.attackStyle == MonsterSkillAttackStyle.Area)
            return skill.targetType == MonsterSkillTarget.MultipleEnemies &&
                skill.areaRadius > 0f && distance <= skill.areaRadius;

        if (skill.targetType != MonsterSkillTarget.SingleEnemy) return false;
        if (!source.IsCompanion && !source.CanUseSkill(skill, target)) return false;
        if (skill.attackStyle == MonsterSkillAttackStyle.Projectile)
            return skill.projectilePrefab != null &&
                skill.projectilePrefab.GetComponent<MonsterProjectile>() != null &&
                distance <= skill.projectileTravelDistance;
        if (skill.attackStyle == MonsterSkillAttackStyle.Lunge)
            return !CombatStatus.Immobile(source) &&
                distance <= skill.lungeDistance + skill.lungeStopDistance + 0.25f;
        return skill.attackStyle == MonsterSkillAttackStyle.Stationary;
    }

    bool EligibleLegacyHeal(MonsterSkillData s, Component actor)
    {
        if (!Combat.IsAlly(source, actor) ||
            !Combat.TryHealth(actor, out float hp, out float max) ||
            hp >= max || hp / max * 100f > s.autoHealThresholdPercent) return false;
        if (s.targetType == MonsterSkillTarget.Self) return actor.transform == source.transform;
        if (s.targetType != MonsterSkillTarget.SingleAlly &&
            s.targetType != MonsterSkillTarget.AllAllies) return false;
        float radius = s.targetType == MonsterSkillTarget.AllAllies ? s.areaRadius : s.attackRange;
        return Vector2.Distance(source.transform.position, actor.transform.position) <= radius &&
            Clear(actor.transform);
    }

    Transform FindLegacyHealTarget(MonsterSkillData skill)
    {
        Component best = null;
        float bestRatio = 2f;
        void ConsiderActor(Component actor)
        {
            if (!EligibleLegacyHeal(skill, actor) ||
                !Combat.TryHealth(actor, out float hp, out float max)) return;
            float ratio = hp / max;
            if (ratio < bestRatio) { best = actor; bestRatio = ratio; }
        }

        ConsiderActor(Combat.Resolve(source.transform));
        if (source.IsCompanion)
        {
            var controller = source.GetComponent<CompanionController>();
            if (controller != null && controller.OwnerPlayer != null)
                ConsiderActor(Combat.Resolve(controller.OwnerPlayer));
        }
        if (skill.targetType != MonsterSkillTarget.Self)
        {
            float radius = Mathf.Max(0f, skill.targetType == MonsterSkillTarget.AllAllies
                ? skill.areaRadius : skill.attackRange);
            colliders.Clear();
            Physics2D.OverlapCircle(source.transform.position, radius,
                new ContactFilter2D { useTriggers = true }, colliders);
            foreach (var col in colliders)
                if (col != null) ConsiderActor(Combat.Resolve(col.transform));
        }
        return best != null ? best.transform : null;
    }

    static bool AreaContains(AreaSkillDeliveryData a, Vector2 delta, Vector2 dir)
    {
        float d = delta.magnitude;
        float along = Vector2.Dot(delta, dir);
        float across = Mathf.Abs(delta.x * dir.y - delta.y * dir.x);
        switch (a.shape)
        {
            case SkillAreaShape.Ring: return d >= a.innerRadius && d <= a.radius;
            case SkillAreaShape.Cone: return d <= a.radius &&
                (d < 0.001f || Vector2.Angle(dir, delta) <= a.coneAngle * 0.5f);
            case SkillAreaShape.Line: return along >= 0f && along <= a.length &&
                across <= a.width * 0.5f;
            case SkillAreaShape.Box: return Mathf.Abs(along) <= a.length * 0.5f &&
                across <= a.width * 0.5f;
            default: return d <= a.radius;
        }
    }

    bool ClearMask(Vector2 from, Vector2 to, LayerMask mask)
    {
        Vector2 delta = to - from;
        if (delta.sqrMagnitude < 0.000001f || mask.value == 0) return true;
        var filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(mask);
        rays.Clear();
        Physics2D.Raycast(from, delta.normalized, filter, rays, delta.magnitude);
        foreach (var hit in rays)
            if (hit.collider != null) return false;
        return true;
    }

    // Approximate group opportunity using actor centres, not their collider count.
    // The actual delivery always rechecks its hit geometry and collision rules.
    int EstimateTargets(MonsterSkillData skill, Component selected, bool support)
    {
        Vector2 origin = source.transform.position;
        Vector2 aim = selected.transform.position;
        Vector2 dir = (aim - origin).normalized;
        if (dir.sqrMagnitude < 0.000001f) dir = Vector2.down;
        Vector2 center = origin;
        float radius = 0f;
        int cap = 0;
        AreaSkillDeliveryData area = null;
        bool piercingLine = false;
        if (!skill.useModularRuntime)
        {
            if ((support && skill.targetType == MonsterSkillTarget.AllAllies) ||
                (!support && skill.attackStyle == MonsterSkillAttackStyle.Area))
                radius = skill.areaRadius;
            else return 1;
        }
        else if (skill.deliveryProfile is AreaSkillDeliveryData a)
        {
            area = a;
            center = a.origin == SkillAreaOrigin.SelectedTarget ? aim : origin;
            radius = a.shape == SkillAreaShape.Line || a.shape == SkillAreaShape.Box
                ? new Vector2(a.length, a.width * 0.5f).magnitude : a.radius;
            cap = a.maxTargets;
        }
        else if (skill.deliveryProfile is BeamSkillDeliveryData b && b.pierceTargets)
        {
            radius = b.range;
        }
        else if (skill.deliveryProfile is SummonSkillDeliveryData summon)
        {
            radius = summon.spawnRadius + summon.pulseRange;
            // Number of summons is not a hard cap on distinct targets over time.
        }
        else if (skill.deliveryProfile is MovementSkillDeliveryData move &&
            move.pattern == SkillMovementPattern.DashThrough)
        {
            radius = move.distance + move.hitRadius;
        }
        else if (skill.deliveryProfile is ProjectileSkillDeliveryData projectile)
        {
            // Direct splash estimate around the intended impact point.
            float splash = 0;
            foreach (var effect in skill.effectProfiles)
            {
                if (effect == null || (effect.trigger != SkillEffectTrigger.Impact &&
                    effect.trigger != SkillEffectTrigger.Hit)) continue;
                if ((!support && effect.recipient == SkillEffectRecipient.EnemiesAroundEvent) ||
                    (support && effect.recipient == SkillEffectRecipient.AlliesAroundEvent))
                    splash = Mathf.Max(splash, effect.radius);
            }
            if (splash > 0f) { center = aim; radius = splash; }
            else if (projectile.hitPolicy == SkillProjectileHitPolicy.Pierce &&
                     projectile.maxDistinctTargets != 1)
            { radius = projectile.travelDistance; cap = projectile.maxDistinctTargets; piercingLine = true; }
            else if (projectile.hitPolicy == SkillProjectileHitPolicy.Chain &&
                     projectile.maxDistinctTargets != 1 && projectile.maxRedirects > 0)
            {
                center = aim; radius = projectile.redirectRange;
                cap = projectile.maxRedirects + 1;
                if (projectile.maxDistinctTargets > 0) cap = Mathf.Min(cap, projectile.maxDistinctTargets);
            }
            else return 1;
        }
        else return 1;

        counted.Clear();
        counted.Add(selected);
        if (radius <= 0f || cap == 1) return 1;
        void ConsiderActor(Component actor)
        {
            if (actor == null || counted.Contains(actor) ||
                !Combat.TryHealth(actor, out _, out _)) return;
            if (skill.useModularRuntime)
            {
                // Splash recipients have team rules of their own; the aiming team
                // still determines what counts as a useful opportunity here.
                if (!Combat.CanHit(skill, source, actor) ||
                    (support && !CombatStatus.CanSupport(skill, actor, true))) return;
            }
            else if (support ? !EligibleLegacyHeal(skill, actor) :
                !Combat.IsEnemy(source, actor) || !Clear(actor.transform)) return;

            Vector2 p = actor.transform.position;
            Vector2 delta = p - center;
            if (delta.magnitude > radius) return;
            if (area != null)
            {
                if (!AreaContains(area, delta, dir) ||
                    (area.requireClearPath && !ClearMask(center, p, area.obstacleLayers))) return;
            }
            else if (skill.useModularRuntime)
            {
                float along = Vector2.Dot(p - origin, dir);
                float across = Mathf.Abs((p.x-origin.x)*dir.y - (p.y-origin.y)*dir.x);
                if (skill.deliveryProfile is BeamSkillDeliveryData beam)
                {
                    if (along < 0 || along > beam.range || across > beam.width*0.5f ||
                        ((beam.stopOnObstacles || skill.targetingProfile.requiresLineOfSight) &&
                        !ClearMask(origin,p,beam.obstacleLayers))) return;
                }
                else if (skill.deliveryProfile is MovementSkillDeliveryData movement)
                {
                    if (along < 0 || along > movement.distance || across > movement.hitRadius ||
                        (movement.stopOnObstacles && !ClearMask(origin,p,movement.obstacleLayers))) return;
                }
                else if (skill.deliveryProfile is ProjectileSkillDeliveryData projectileProfile)
                {
                    if (piercingLine &&
                        (along < 0 || along > projectileProfile.travelDistance ||
                        across > (projectileProfile.hitRadius > 0f ? projectileProfile.hitRadius : 0.15f))) return;
                    if ((projectileProfile.stopOnObstacles || skill.targetingProfile.requiresLineOfSight) &&
                        !ClearMask(center,p,projectileProfile.obstacleLayers)) return;
                }
                else if (skill.deliveryProfile is SummonSkillDeliveryData summonProfile &&
                    skill.targetingProfile.requiresLineOfSight &&
                    !ClearMask(origin,p,summonProfile.obstacleLayers)) return;
            }
            counted.Add(actor);
        }

        ConsiderActor(Combat.Resolve(source.transform));
        if (source.IsCompanion)
        {
            var owner = source.GetComponent<CompanionController>();
            if (owner != null && owner.OwnerPlayer != null)
                ConsiderActor(Combat.Resolve(owner.OwnerPlayer));
        }
        colliders.Clear();
        Physics2D.OverlapCircle(center, radius,
            new ContactFilter2D { useTriggers = true }, colliders);
        foreach (var col in colliders)
            if (col != null) ConsiderActor(Combat.Resolve(col.transform));
        return cap > 0 ? Mathf.Min(counted.Count, cap) : counted.Count;
    }

    static bool Heals(MonsterSkillData s)
    {
        if (s == null)
            return false;

        if (!s.useModularRuntime)
            return s.skillEffect == MonsterSkillEffect.Heal;

        if (s.effectProfiles == null)
            return false;

        if (SpawnAreaSkillEffectData.HasHealing(s))
            return true;

        foreach (var link in s.effectProfiles)
        {
            if (link != null &&
                (link.effect is HealSkillEffectData ||
                (link.effect is StatusSkillEffectData status &&
                 status.kind == SkillStatusKind.Regeneration)))
            {
                return true;
            }
        }

        return false;
    }

    static bool IsRanged(MonsterSkillData s)
    {
        if (!s.useModularRuntime) return s.attackStyle == MonsterSkillAttackStyle.Projectile;
        return s.deliveryProfile is ProjectileSkillDeliveryData ||
            s.deliveryProfile is BeamSkillDeliveryData ||
            s.deliveryProfile is SummonSkillDeliveryData ||
            (s.deliveryProfile is AreaSkillDeliveryData a &&
             a.origin == SkillAreaOrigin.SelectedTarget);
    }

    static float Evaluate(MonsterSkillData s, bool support, float hp,
        float distance, int count, float normalRange, bool inCombat)
    {
        float extra = Mathf.Min(4, Mathf.Max(0, count - 1));
        if (support)
        {
            if (Heals(s)) return 12f + (1f-hp)*38f + extra*5f;
            return 8f + (inCombat ? 6f : 0f) + (1f-hp)*12f + extra*4f;
        }

        float score = 10f + extra*7f;
        if (IsRanged(s) && distance > normalRange) score += 5f;
        if (s.RuntimeAttackStyle == MonsterSkillAttackStyle.Lunge && distance > normalRange)
            score += 3f;
        if (!IsRanged(s) && distance <= normalRange) score += 2f;
        return score;
    }
}
