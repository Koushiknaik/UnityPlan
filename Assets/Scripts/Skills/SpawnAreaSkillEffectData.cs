using UnityEngine;
using Combat = ModularProjectileRuntime;

public enum SpawnAreaTargetTeam
{
    Allies,
    Enemies
}

/// <summary>
/// A projectile event spawns a fixed circular area at its event position.
/// Payload effects are applied by the area, not by the projectile's recipient loop.
/// </summary>
[CreateAssetMenu(menuName = "Game/Skills/Effect/Spawn Area", fileName = "SpawnAreaEffect")]
public sealed class SpawnAreaSkillEffectData : SkillEffectData
{
    [Header("Recipients")]
    public SpawnAreaTargetTeam targetTeam = SpawnAreaTargetTeam.Allies;
    public bool includeCaster = true;
    [Tooltip("Zero means all valid recipients currently in the zone.")]
    [Min(0)] public int maxTargetsPerPulse = 0;

    [Header("Zone")]
    [Min(0.01f)] public float radius = 2f;
    [Min(0.05f)] public float duration = 5f;
    [Min(0.05f)] public float tickInterval = 1f;
    public bool pulseImmediately = true;
    [Tooltip("Oldest zone of this profile and caster is removed when the limit is reached.")]
    [Range(1,16)] public int maxActiveAreasPerCaster = 1;

    [Header("Obstacles")]
    public bool requireClearPath = false;
    public LayerMask obstacleLayers;

    [Header("Effects applied at every pulse")]
    [Tooltip("Heal, damage or supported status profiles. Spawn Area cannot be nested.")]
    public SkillEffectData[] pulseEffects = new SkillEffectData[0];

    [Header("Visuals")]
    [Tooltip("Persistent visual-only prefab, destroyed when the zone ends. Size it to match the configured radius.")]
    public GameObject zoneVFX;
    public Vector3 visualOffset;
    public GameObject expireVFX;
    [Min(0.05f)] public float expireVFXDuration = 0.6f;

    static bool Finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
    static bool Positive(float v) => Finite(v) && v > 0f;
    static bool NonNegative(float v) => Finite(v) && v >= 0f;

    public bool TryValidate(out string error, bool checkVisual = true)
    {
        error = null;
        if (targetTeam != SpawnAreaTargetTeam.Allies && targetTeam != SpawnAreaTargetTeam.Enemies)
            error = "Select Allies or Enemies as the area team.";
        else if (!Positive(radius) || !Positive(duration) || !Positive(tickInterval) ||
            duration < 0.05f || tickInterval < 0.05f)
            error = "Radius must be positive. Duration and tick interval must be at least 0.05 seconds.";
        else if (!pulseImmediately && tickInterval >= duration)
            error = "The first delayed pulse would occur after the zone has expired.";
        else if (maxTargetsPerPulse < 0 || maxActiveAreasPerCaster < 1 || maxActiveAreasPerCaster > 16)
            error = "Maximum targets must be non-negative. Active area limit must be 1–16.";
        else if (requireClearPath && obstacleLayers.value == 0)
            error = "Assign obstacle layers or disable Require Clear Path.";
        else if (pulseEffects == null || pulseEffects.Length == 0)
            error = "Assign at least one pulse effect.";
        else if (!Positive(expireVFXDuration))
            error = "Expire VFX duration must be positive.";
        else if (!Finite(visualOffset.x) || !Finite(visualOffset.y) || !Finite(visualOffset.z))
            error = "Visual offset must be finite.";
        else if (checkVisual && zoneVFX != null && (zoneVFX.GetComponentInChildren<Collider2D>(true) != null ||
            zoneVFX.GetComponentInChildren<Rigidbody2D>(true) != null ||
            zoneVFX.GetComponentInChildren<MonsterProjectile>(true) != null))
            error = "Zone VFX must be visual-only. Remove colliders, rigidbodies and projectile scripts from the visual prefab.";
        if (error != null) return false;

        bool allies = targetTeam == SpawnAreaTargetTeam.Allies;
        foreach (SkillEffectData effect in pulseEffects)
        {
            // Reuses the Phase 5 effect legality/faction rules. In particular,
            // a nested Spawn Area effect is not legal, avoiding recursion.
            if (effect == null || !CombatStatus.Matches(effect, allies))
            {
                error = "Each pulse effect must be a supported heal, damage or status effect matching the area's team. Nested areas are not supported.";
                return false;
            }
            if (effect is HealSkillEffectData heal &&
                (!NonNegative(heal.baseAmount) || !NonNegative(heal.amountPerLevel) ||
                 !NonNegative(heal.autoHealThresholdPercent) || heal.autoHealThresholdPercent > 100f))
                error = "Heal amounts must be non-negative and auto-heal threshold must be 0–100.";
            else if (effect is DamageSkillEffectData damage &&
                (!NonNegative(damage.baseAmount) || !NonNegative(damage.amountPerLevel)))
                error = "Damage amounts must be non-negative.";
            else if (effect is StatusSkillEffectData status &&
                (!Finite(status.magnitude) || !Finite(status.magnitudePerLevel) ||
                 !NonNegative(status.duration) || !Positive(status.tickInterval) ||
                 status.maxStacks < 1))
                error = "Status effect values or timing are invalid.";
            if (error != null) return false;
        }
        return true;
    }

    public static bool IsBindingSupported(MonsterSkillData skill, SkillEffectBinding link)
    {
        if (skill == null || !(skill.deliveryProfile is ProjectileSkillDeliveryData) ||
            link == null || !(link.effect is SpawnAreaSkillEffectData zone)) return false;

        // A zone has its own team/radius. DeliveryTarget is simply the
        // event-position binding; it does not need an actual actor on Impact/Expire.
        return link.recipient == SkillEffectRecipient.DeliveryTarget &&
            (link.trigger == SkillEffectTrigger.Hit || link.trigger == SkillEffectTrigger.Impact ||
             link.trigger == SkillEffectTrigger.Expire) &&
            zone.TryValidate(out _, false);
    }

    /// <summary>Lets the existing support targeting pipeline consider zone payloads.</summary>
    public static bool CanSupport(MonsterSkillData skill, Component actor, bool automatic)
    {
        if (skill == null || skill.effectProfiles == null ||
            !Combat.TryHealth(actor, out float hp, out float max) || max <= 0f) return false;

        foreach (SkillEffectBinding binding in skill.effectProfiles)
        {
            if (binding == null || !(binding.effect is SpawnAreaSkillEffectData area) ||
                area.targetTeam != SpawnAreaTargetTeam.Allies ||
                !IsBindingSupported(skill,binding)) continue;

            foreach (SkillEffectData effect in area.pulseEffects)
            {
                if (effect is HealSkillEffectData heal &&
                    hp < max && (!automatic || hp/max*100f <= heal.autoHealThresholdPercent))
                    return true;

                if (!(effect is StatusSkillEffectData status)) continue;
                if (status.kind == SkillStatusKind.Regeneration && hp >= max) continue;

                // Cleanse is deliberately only considered for manual casts here;
                // the status runtime does not expose a public per-actor debuff query.
                if (status.kind == SkillStatusKind.Cleanse)
                {
                    if (!automatic) return true;
                    continue;
                }
                if (!automatic || !CombatStatus.Has(actor,status.kind)) return true;
            }
        }
        return false;
    }

    public static bool HasHealing(MonsterSkillData skill)
    {
        if (skill == null || skill.effectProfiles == null) return false;
        foreach (SkillEffectBinding binding in skill.effectProfiles)
        {
            if (binding == null || !(binding.effect is SpawnAreaSkillEffectData area) ||
                area.targetTeam != SpawnAreaTargetTeam.Allies || area.pulseEffects == null)
                continue;

            foreach (SkillEffectData effect in area.pulseEffects)
                if (effect is HealSkillEffectData ||
                    (effect is StatusSkillEffectData status && status.kind == SkillStatusKind.Regeneration))
                    return true;
        }
        return false;
    }
}
