using System.Collections.Generic;
using UnityEngine;

// Runtime helper owned by each MonsterSkillExecutor.
// No MonoBehaviour or Inspector component is required.
public sealed class MonsterHealingSkill
{
    private readonly List<Component> targets = new List<Component>(8);
    private readonly HashSet<Component> seen = new HashSet<Component>();
    private readonly List<Collider2D> hits = new List<Collider2D>(32);

    public bool HasTarget(
        MonsterSkillData skill,
        Transform caster,
        CompanionController companion,
        bool automatic)
    {
        if (!CollectTargets(skill, caster, companion))
            return false;

        if (!automatic)
            return targets.Count > 0;

        float threshold = Mathf.Clamp01(skill.autoHealThresholdPercent / 100f);

        foreach (Component target in targets)
        {
            if (TryGetHealth(target, out float current, out float maximum) &&
                current / maximum <= threshold)
                return true;
        }

        return false;
    }

    // Re-evaluate targets on impact, so a dead, recalled, or out-of-range
    // ally cannot receive a late heal.
    public bool Apply(
        MonsterSkillData skill,
        Transform caster,
        CompanionController companion,
        int skillLevel)
    {
        if (!CollectTargets(skill, caster, companion) || targets.Count == 0)
            return false;

        float percent = Mathf.Clamp(
            skill.healBasePercent +
            (Mathf.Max(1, skillLevel) - 1) * skill.healPercentPerLevel,
            0f, 100f);

        if (percent <= 0f)
            return false;

        if (skill.targetType == MonsterSkillTarget.SingleAlly)
        {
            Component lowest = null;
            float lowestRatio = float.PositiveInfinity;

            foreach (Component target in targets)
            {
                if (!TryGetHealth(target, out float current, out float maximum))
                    continue;

                float ratio = current / maximum;
                if (ratio >= lowestRatio)
                    continue;

                lowestRatio = ratio;
                lowest = target;
            }

            return ApplyToTarget(skill, lowest, percent);
        }

        bool healed = false;

        foreach (Component target in targets)
        {
            if (ApplyToTarget(skill, target, percent))
                healed = true;
        }

        return healed;
    }

    private bool CollectTargets(
        MonsterSkillData skill,
        Transform caster,
        CompanionController companion)
    {
        targets.Clear();
        seen.Clear();
        hits.Clear();

        if (skill == null || caster == null ||
            skill.skillEffect != MonsterSkillEffect.Heal)
            return false;

        bool isCompanion = companion != null;
        Transform owner = isCompanion ? companion.OwnerPlayer : null;
        if (isCompanion && owner == null)
            return false;

        Component self = isCompanion
            ? (Component)caster.GetComponent<CompanionHealth>()
            : caster.GetComponent<MonsterHealth>();

        if (skill.targetType == MonsterSkillTarget.Self)
        {
            AddTarget(self, caster, null, 0f);
            return true;
        }

        if (skill.targetType != MonsterSkillTarget.SingleAlly &&
            skill.targetType != MonsterSkillTarget.AllAllies)
            return false;

        float radius = Mathf.Max(0f,
            skill.targetType == MonsterSkillTarget.AllAllies
                ? skill.areaRadius
                : skill.attackRange);

        MonsterAttackMotion motion = caster.GetComponent<MonsterAttackMotion>();

        // Include the caster in ally targeting. The player is considered
        // directly, regardless of the player's collider arrangement.
        AddTarget(self, caster, motion, radius);

        if (isCompanion)
        {
            PlayerStats player = owner.GetComponentInParent<PlayerStats>();
            AddTarget(player, caster, motion, radius);
        }

        if (radius <= 0f)
            return true;

        ContactFilter2D filter = new ContactFilter2D
        {
            useTriggers = true
        };

        Physics2D.OverlapCircle(caster.position, radius, filter, hits);

        foreach (Collider2D hit in hits)
        {
            if (hit == null)
                continue;

            if (isCompanion)
            {
                CompanionHealth health =
                    hit.GetComponentInParent<CompanionHealth>();
                if (health == null)
                    continue;

                CompanionController ally =
                    health.GetComponent<CompanionController>();

                if (ally == null || ally.OwnerPlayer != owner)
                    continue;

                AddTarget(health, caster, motion, radius);
            }
            else
            {
                // Wild monsters heal other wild monsters, never the player
                // or summoned companions.
                MonsterHealth health =
                    hit.GetComponentInParent<MonsterHealth>();
                AddTarget(health, caster, motion, radius);
            }
        }

        return true;
    }

    private void AddTarget(
        Component target,
        Transform caster,
        MonsterAttackMotion motion,
        float radius)
    {
        if (!TryGetHealth(target, out float current, out float maximum) ||
            current >= maximum || !seen.Add(target))
            return;

        if (target.transform != caster)
        {
            if (Vector2.Distance(caster.position, target.transform.position) > radius)
                return;

            if (motion != null && !motion.HasClearHit(target.transform))
                return;
        }

        targets.Add(target);
    }

    private static bool TryGetHealth(
        Component target, out float current, out float maximum)
    {
        current = 0f;
        maximum = 0f;

        if (target == null || !target.gameObject.activeInHierarchy)
            return false;

        if (target is CompanionHealth companion && !companion.IsDead)
        {
            current = companion.CurrentHealth;
            maximum = companion.MaxHealth;
        }
        else if (target is MonsterHealth wild && !wild.IsDead)
        {
            current = wild.CurrentHealth;
            maximum = wild.MaxHealth;
        }
        else if (target is PlayerStats player && !player.IsDead)
        {
            current = player.CurrentHealth;
            maximum = player.MaxHealth;
        }
        else
        {
            return false;
        }

        return current > 0f && maximum > 0f &&
               !float.IsNaN(current) && !float.IsNaN(maximum) &&
               !float.IsInfinity(current) && !float.IsInfinity(maximum);
    }

    private static bool ApplyToTarget(
        MonsterSkillData skill, Component target, float percent)
    {
        if (!TryGetHealth(target, out float before, out float maximum) ||
            before >= maximum)
            return false;

        float amount = maximum * percent / 100f;

        if (target is CompanionHealth companion)
            companion.Heal(amount);
        else if (target is MonsterHealth wild)
            wild.Heal(amount);
        else if (target is PlayerStats player)
            player.Heal(amount);

        if (!TryGetHealth(target, out float after, out _) || after <= before)
            return false;

        if (skill.hitVFX != null)
        {
            GameObject fx = Object.Instantiate(
                skill.hitVFX, target.transform.position, Quaternion.identity);
            Object.Destroy(fx, Mathf.Max(0.1f, skill.hitEffectDuration));
        }

        Debug.Log("[HEAL] " + skill.skillName + " | " + target.name +
                  " restored " + (after - before).ToString("F1") + " HP");
        return true;
    }
}
