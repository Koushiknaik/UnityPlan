using System.Collections.Generic;
using UnityEngine;

// Shared entry point used by both wild and summoned monsters.
public static class ModularProjectileRuntime
{
    public static bool IsEnabled(MonsterSkillData skill) =>
        skill != null && skill.useModularRuntime;

    public static bool IsSupport(MonsterSkillData skill)
    {
        if (skill == null || skill.targetingProfile == null ||
            skill.effectProfiles == null)
            return false;

        if (skill.targetingProfile.targetTeam != SkillTargetTeam.Allies &&
            skill.targetingProfile.aimMode != SkillAimMode.Owner)
            return false;

        foreach (SkillEffectBinding link in skill.effectProfiles)
            if (link != null && link.effect is DamageSkillEffectData)
                return false;

        return true;
    }

    public static bool IsConfigurationSupported(MonsterSkillData skill)
    {
        if (ModularBeamSummonRuntime.Handles(skill))
            return ModularBeamSummonRuntime.Valid(skill);

        if (ModularMeleeRuntime.Handles(skill))
            return ModularMeleeRuntime.Valid(skill);

        if (skill != null &&
            skill.deliveryProfile is AreaSkillDeliveryData)
            return ModularAreaRuntime.Valid(skill);

        if (!IsEnabled(skill) ||
            skill.targetingProfile == null ||
            skill.presentationProfile == null ||
            !(skill.deliveryProfile is ProjectileSkillDeliveryData p) ||
            p.projectilePrefab == null ||
            p.speed <= 0f ||
            p.travelDistance <= 0f ||
            p.projectileCount < 1 ||
            p.projectileCount > 16 ||
            p.trajectory == SkillProjectileTrajectory.Arc ||
            skill.effectProfiles == null ||
            skill.effectProfiles.Length == 0)
            return false;

        SkillTargetingData t = skill.targetingProfile;

        if (t.aimMode == SkillAimMode.GroundPoint ||
            t.aimMode == SkillAimMode.Self ||
            t.targetTeam == SkillTargetTeam.SelfOnly)
            return false;

        foreach (SkillEffectBinding link in skill.effectProfiles)
        {
            // Validate null and trigger first.
            if (link == null ||
                link.effect == null ||
                link.trigger == SkillEffectTrigger.Tick ||
                link.trigger == SkillEffectTrigger.Enter ||
                link.trigger == SkillEffectTrigger.Exit)
                return false;

            if (link.trigger == SkillEffectTrigger.Return &&
                p.trajectory != SkillProjectileTrajectory.Returning)
                return false;

            // NEW: Persistent area effect.
            if (link.effect is SpawnAreaSkillEffectData)
            {
                if (!SpawnAreaSkillEffectData.IsBindingSupported(
                    skill, link))
                    return false;

                continue;
            }

            // Existing damage validation.
            if (link.effect is DamageSkillEffectData damage)
            {
                if (damage.ignoreDefense)
                    return false;
            }
            // Existing status validation.
            else if (link.effect is StatusSkillEffectData status)
            {
                if (!CombatStatus.Supported(status))
                    return false;
            }
            // Existing healing validation.
            else if (!(link.effect is HealSkillEffectData))
            {
                return false;
            }
        }

        return true;
    }

    public static bool TryPrepare(MonsterSkillData skill,
        MonsterSkillExecutor source, Transform preferred, bool automatic,
        out Transform target)
    {
        target = null;
        if (ModularBeamSummonRuntime.Handles(skill))
        {
            return ModularBeamSummonRuntime.TryPrepare(
                skill,
                source,
                preferred,
                automatic,
                out target
            );
        }
        if (ModularMeleeRuntime.Handles(skill))
        {
            return ModularMeleeRuntime.TryPrepare(
                skill,
                source,
                preferred,
                automatic,
                out target
            );
        }
        if (skill != null &&
    skill.deliveryProfile is AreaSkillDeliveryData)
        {
            return ModularAreaRuntime.TryPrepare(
                skill,
                source,
                preferred,
                automatic,
                out target
            );
        }
        if (source == null || !source.IsAlive ||
            !IsConfigurationSupported(skill))
            return false;

        SkillTargetingData rules = skill.targetingProfile;
        bool support = IsSupport(skill);
        if (rules.aimMode == SkillAimMode.Direction && !automatic)
            return true;

        if (rules.aimMode == SkillAimMode.Owner)
        {
            CompanionController companion =
                source.GetComponent<CompanionController>();
            if (companion == null || companion.OwnerPlayer == null)
                return false;

            Component actor = Resolve(companion.OwnerPlayer);
            if (!CanAim(skill, source, actor, automatic))
                return false;

            target = actor.transform;
            return true;
        }

        Component preferredActor = Resolve(preferred);
        // Offensive automatic casts obey the existing AI's chosen opponent.
        if (automatic && !support)
        {
            if (preferredActor == null || !IsEnemy(source, preferredActor))
                return false;

            if (rules.targetTeam == SkillTargetTeam.Allies)
            {
                target = FindTarget(skill, source, automatic);
                return target != null;
            }

            if (!CanAim(skill, source, preferredActor, automatic))
                return false;

            target = preferredActor.transform;
            return true;
        }

        if (rules.priority == SkillTargetPriority.CurrentTarget &&
            CanAim(skill, source, preferredActor, automatic))
        {
            target = preferredActor.transform;
            return true;
        }

        target = FindTarget(skill, source, automatic);
        if (target != null)
            return true;

        // Manual casts can fire in the facing direction, if explicitly allowed.
        return !automatic && rules.allowCastWithoutTarget;
    }

    private static Transform FindTarget(MonsterSkillData skill,
        MonsterSkillExecutor source, bool automatic)
    {
        SkillTargetingData rules = skill.targetingProfile;
        float range = Mathf.Min(rules.castRange,
            ((ProjectileSkillDeliveryData)skill.deliveryProfile).travelDistance);

        List<Component> actors = new List<Component>(8);
        CollectActors(source.transform.position, range, actors);

        // Include the owner and caster even if their colliders are not present.
        CompanionController companion = source.GetComponent<CompanionController>();
        if (companion != null && companion.OwnerPlayer != null)
            AddUnique(actors, Resolve(companion.OwnerPlayer));
        AddUnique(actors, Resolve(source.transform));

        Component best = null;
        float bestScore = float.PositiveInfinity;

        foreach (Component actor in actors)
        {
            if (!CanAim(skill, source, actor, automatic))
                continue;

            TryHealth(actor, out float current, out float max);
            float score;
            switch (rules.priority)
            {
                case SkillTargetPriority.LowestHealthPercent:
                    score = current / max; break;
                case SkillTargetPriority.HighestHealthPercent:
                    score = -current / max; break;
                case SkillTargetPriority.HighestAttack:
                    score = -AttackOf(actor); break;
                case SkillTargetPriority.LowestAttack:
                    score = AttackOf(actor); break;
                case SkillTargetPriority.Random:
                    score = Random.value; break;
                default:
                    score = Vector2.Distance(source.transform.position, actor.transform.position);
                    break;
            }

            if (score < bestScore)
            {
                best = actor;
                bestScore = score;
            }
        }

        return best != null ? best.transform : null;
    }

    private static bool CanAim(MonsterSkillData skill,
        MonsterSkillExecutor source, Component actor, bool automatic)
    {
        if (!CanHit(skill, source, actor))
            return false;

        float max = Mathf.Min(skill.targetingProfile.castRange,
            ((ProjectileSkillDeliveryData)skill.deliveryProfile).travelDistance);
        if (Vector2.Distance(source.transform.position, actor.transform.position) > max)
            return false;

        MonsterAttackMotion motion = source.GetComponent<MonsterAttackMotion>();
        if (skill.targetingProfile.requiresLineOfSight && motion != null &&
            actor.transform != source.transform &&
            !motion.HasClearHit(actor.transform))
            return false;

        if (IsSupport(skill) &&
        !CombatStatus.CanSupport(
         skill,
         actor,
         automatic))
        {
            return false;
        }

        return true;
    }

    public static bool Launch(MonsterSkillData skill, MonsterSkillExecutor source,
        Transform selected, Vector2 facing)
    {
        if (ModularBeamSummonRuntime.Handles(skill))
        {
            return ModularBeamSummonRuntime.Launch(
                skill,
                source,
                selected,
                facing
            );
        }
        if (ModularMeleeRuntime.Handles(skill))
        {
            return ModularMeleeRuntime.Direct(
                skill,
                source,
                selected
            );
        }
        if (skill != null &&
    skill.deliveryProfile is AreaSkillDeliveryData)
        {
            return ModularAreaRuntime.Launch(
                skill,
                source,
                selected,
                facing
            );
        }
        if (source == null || !source.IsAlive ||
            !IsConfigurationSupported(skill))
            return false;

        ProjectileSkillDeliveryData p =
            (ProjectileSkillDeliveryData)skill.deliveryProfile;

        Vector2 origin = (Vector2)source.transform.position + p.spawnOffset;
        Vector2 delta = selected != null
            ? (Vector2)selected.position - origin : facing;

        if (delta.sqrMagnitude < 0.0001f)
            delta = facing.sqrMagnitude > 0.0001f ? facing : Vector2.down;

        delta.Normalize();

        Dispatch(skill, source, SkillEffectTrigger.Cast, null, selected, origin);
        SpawnVFX(skill.presentationProfile.castVFX, origin,
            skill.presentationProfile.castVFXDuration);

        if (skill.presentationProfile.castSound != null)
            AudioSource.PlayClipAtPoint(skill.presentationProfile.castSound, origin);
        else
            AudioManager.Instance?.PlaySoundAtPosition(SoundType.SkillActivation, origin);

        int count = p.projectileCount;
        for (int i = 0; i < count; i++)
        {
            float angle = count == 1 ? 0f :
                Mathf.Lerp(-p.spreadAngle * 0.5f, p.spreadAngle * 0.5f,
                    (float)i / (count - 1));
            Vector2 direction = Quaternion.Euler(0f, 0f, angle) * delta;

            GameObject instance = Object.Instantiate(p.projectilePrefab,
                new Vector3(origin.x, origin.y, source.transform.position.z),
                Quaternion.identity);

            // The prefab can still be used by the legacy skills. Disable
            // its old projectile component only on this runtime instance.
            foreach (MonsterProjectile legacy in
                instance.GetComponentsInChildren<MonsterProjectile>(true))
                legacy.enabled = false;
            foreach (Collider2D collider in instance.GetComponentsInChildren<Collider2D>(true))
                collider.enabled = false;
            foreach (Rigidbody2D body in instance.GetComponentsInChildren<Rigidbody2D>(true))
                body.simulated = false;

            ModularProjectileFlight flight =
                instance.GetComponent<ModularProjectileFlight>();
            if (flight == null)
                flight = instance.AddComponent<ModularProjectileFlight>();

            flight.Initialize(skill, source, selected, direction);
        }

        return true;
    }

    public static void Dispatch(MonsterSkillData skill, MonsterSkillExecutor source,
        SkillEffectTrigger trigger, Component delivered, Transform selected,
        Vector2 eventPosition)
    {
        if (skill == null || source == null || !source.IsAlive)
            return;

        foreach (SkillEffectBinding link in skill.effectProfiles)
        {
            if (link == null || link.trigger != trigger || link.effect == null)
                continue;

            if (link.effect is SpawnAreaSkillEffectData area)
            {
                ModularSpawnAreaRuntime.Spawn(
                    skill,
                    source,
                    area,
                    eventPosition
                );

                continue;
            }
            switch (link.recipient)
            {
                case SkillEffectRecipient.DeliveryTarget:
                    Apply(skill, source, link.effect, delivered);
                    break;
                case SkillEffectRecipient.Caster:
                    Apply(skill, source, link.effect, Resolve(source.transform));
                    break;
                case SkillEffectRecipient.SelectedTarget:
                    Apply(skill, source, link.effect, Resolve(selected));
                    break;
                default:
                    bool allies =
                        link.recipient == SkillEffectRecipient.AlliesAroundEvent ||
                        link.recipient == SkillEffectRecipient.AlliesAroundCaster;
                    bool aroundCaster =
                        link.recipient == SkillEffectRecipient.AlliesAroundCaster ||
                        link.recipient == SkillEffectRecipient.EnemiesAroundCaster;

                    Vector2 center = aroundCaster
                        ? (Vector2)source.transform.position : eventPosition;
                    SkillRangeDebug.DrawImpactCircle(
                        new Vector3(
                            center.x,
                            center.y,
                            source.transform.position.z
                        ),
                        link.radius,
                        allies
                    );
                    List<Component> targets = new List<Component>(8);
                    CollectActors(center, link.radius, targets);
                    if (allies && link.includeCaster)
                        AddUnique(targets, Resolve(source.transform));

                    foreach (Component actor in targets)
                    {
                        if (!TryHealth(actor, out _, out _) ||
                            Vector2.Distance(center, actor.transform.position) > link.radius)
                            continue;
                        if (allies ? !IsAlly(source, actor) : !IsEnemy(source, actor))
                            continue;
                        if (!link.includeCaster && actor.transform == source.transform)
                            continue;
                        if (!ClearFromEvent(skill, center, actor.transform.position))
                            continue;
                        Apply(skill, source, link.effect, actor);
                    }
                    break;
            }
        }
    }

    private static bool ClearFromEvent(MonsterSkillData skill, Vector2 from, Vector2 to)
    {
        if (!skill.targetingProfile.requiresLineOfSight)
            return true;

        ProjectileSkillDeliveryData p =
            (ProjectileSkillDeliveryData)skill.deliveryProfile;

        // Ignore a contact at the impact point itself; otherwise an
        // explosion touching a wall would be blocked on both sides.
        Vector2 direction = (to - from).normalized;
        if (direction.sqrMagnitude < 0.001f)
            return true;

        foreach (RaycastHit2D hit in Physics2D.LinecastAll(
            from + direction * 0.015f, to, p.obstacleLayers))
            if (hit.collider != null && !hit.collider.isTrigger)
                return false;

        return true;
    }

    public static void Apply(MonsterSkillData skill, MonsterSkillExecutor source,
        SkillEffectData effect, Component actor)
    {
        if (!TryHealth(actor, out float hp, out float maximum))
            return;

        int level = Mathf.Clamp(source.GetSkillLevel(skill), 1, Mathf.Max(1, skill.maxSkillLevel));
        if (effect is StatusSkillEffectData status)
        {
            CombatStatus.Give(
                actor,
                source,
                status,
                level
            );
            if (status.kind == SkillStatusKind.Stun && CombatStatus.Stunned(actor))
                GolemCrystalFX.Dazed(skill, actor.transform, status.duration);

            return;
        }
        if (effect is DamageSkillEffectData damage && IsEnemy(source, actor))
        {
            source.ApplyModularProjectileDamage(skill, damage,
                actor.transform, maximum, level);
        }
        else if (effect is HealSkillEffectData heal && IsAlly(source, actor))
        {
            float power = Mathf.Max(0f, heal.baseAmount + (level - 1) * heal.amountPerLevel);
            float amount = power;

            switch (heal.scale)
            {
                case SkillHealScale.TargetMaxHealthPercent:
                    amount = maximum * power / 100f; break;
                case SkillHealScale.CasterAttackPercent:
                    amount = source.ModularAttack * power / 100f; break;
                case SkillHealScale.CasterMaxHealthPercent:
                    if (TryHealth(Resolve(source.transform), out _, out float casterMax))
                        amount = casterMax * power / 100f;
                    else
                        amount = 0f;
                    break;
            }

            amount = Mathf.Min(amount, maximum - hp);
            if (amount <= 0f)
                return;

            if (actor is CompanionHealth companion)
                companion.Heal(amount);
            else if (actor is MonsterHealth wild)
                wild.Heal(amount);
            else if (actor is PlayerStats player)
                player.Heal(amount);

            if (source.IsCompanion)
                SaveManager.Instance?.RequestSave();
        }
    }

    public static Component Resolve(Transform t)
    {
        if (t == null)
            return null;
        CompanionHealth companion = t.GetComponentInParent<CompanionHealth>();
        if (companion != null)
            return companion;
        MonsterHealth wild = t.GetComponentInParent<MonsterHealth>();
        if (wild != null)
            return wild;
        return t.GetComponentInParent<PlayerStats>();
    }

    public static bool TryHealth(Component actor, out float hp, out float max)
    {
        hp = max = 0f;
        if (actor == null || !actor.gameObject.activeInHierarchy)
            return false;
        if (actor is CompanionHealth c && !c.IsDead)
        { hp = c.CurrentHealth; max = c.MaxHealth; }
        else if (actor is MonsterHealth m && !m.IsDead)
        { hp = m.CurrentHealth; max = m.MaxHealth; }
        else if (actor is PlayerStats p && !p.IsDead)
        { hp = p.CurrentHealth; max = p.MaxHealth; }
        return hp > 0f && max > 0f;
    }

    private static float AttackOf(Component actor)
    {
        if (actor is MonsterHealth wild)
        {
            MonsterController c = wild.GetComponent<MonsterController>();
            return c != null && c.Data != null ? c.Data.damage : 0f;
        }
        if (actor is CompanionHealth companion && companion.Monster != null)
            return companion.Monster.attack;
        if (actor is PlayerStats player)
        {
            PlayerCombat combat = player.GetComponentInChildren<PlayerCombat>();
            return combat != null ? combat.CurrentAttackDamage : 0f;
        }
        return 0f;
    }

    public static bool IsAlly(MonsterSkillExecutor source, Component actor)
    {
        if (source == null || actor == null)
            return false;
        if (!source.IsCompanion)
            return actor is MonsterHealth;

        CompanionController caster = source.GetComponent<CompanionController>();
        if (caster == null || caster.OwnerPlayer == null)
            return false;

        if (actor is PlayerStats player)
            return player == caster.OwnerPlayer.GetComponentInParent<PlayerStats>();
        if (actor is CompanionHealth health)
        {
            CompanionController other = health.GetComponent<CompanionController>();
            return other != null && other.OwnerPlayer == caster.OwnerPlayer;
        }
        return false;
    }

    public static bool IsEnemy(MonsterSkillExecutor source, Component actor)
    {
        if (source == null || actor == null)
            return false;
        return source.IsCompanion
            ? actor is MonsterHealth
            : actor is PlayerStats || actor is CompanionHealth;
    }

    public static bool CanHit(MonsterSkillData skill,
        MonsterSkillExecutor source, Component actor)
    {
        if (!TryHealth(actor, out float hp, out float maximum))
            return false;
        if (IsSupport(skill) &&
              hp >= maximum &&
              !CombatStatus.HasBuff(skill))
                    return false;
        SkillTargetingData t = skill.targetingProfile;
        if (actor.transform == source.transform && !t.includeCaster)
            return false;

        switch (t.targetTeam)
        {
            case SkillTargetTeam.Enemies: return IsEnemy(source, actor);
            case SkillTargetTeam.Allies: return IsAlly(source, actor);
            case SkillTargetTeam.AllLiving: return IsAlly(source, actor) || IsEnemy(source, actor);
            default: return false;
        }
    }

    public static Component FindRedirect(MonsterSkillData skill,
        MonsterSkillExecutor source, Vector2 origin, float radius,
        HashSet<Component> excluded)
    {
        List<Component> actors = new List<Component>(8);
        CollectActors(origin, radius, actors);
        Component best = null;
        float bestDistance = float.PositiveInfinity;
        foreach (Component actor in actors)
        {
            if (!CanHit(skill, source, actor) || excluded.Contains(actor))
                continue;
            float distance = Vector2.Distance(origin, actor.transform.position);
            if (distance > radius || distance >= bestDistance ||
                !ClearFromEvent(skill, origin, actor.transform.position))
                continue;
            best = actor;
            bestDistance = distance;
        }
        return best;
    }

    private static void CollectActors(Vector2 center, float radius, List<Component> result)
    {
        if (radius < 0f)
            return;
        foreach (Collider2D collider in Physics2D.OverlapCircleAll(center, radius))
        {
            if (collider == null)
                continue;
            Component actor = Resolve(collider.transform);
            if (actor != null && Vector2.Distance(center, actor.transform.position) <= radius)
                AddUnique(result, actor);
        }
    }

    private static void AddUnique(List<Component> list, Component actor)
    {
        if (actor != null && !list.Contains(actor))
            list.Add(actor);
    }

    public static void SpawnVFX(GameObject prefab, Vector2 pos, float duration)
    {
        if (prefab == null)
            return;
        GameObject fx = Object.Instantiate(prefab, pos, Quaternion.identity);
        Object.Destroy(fx, Mathf.Max(0.1f, duration));
    }
}
