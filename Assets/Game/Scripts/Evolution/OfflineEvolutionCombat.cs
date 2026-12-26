using System;
using UnityEngine;

public static class OfflineEvolutionCombat
{
    public static float GetAttackInterval(
        float cooldown,
        float speed)
    {
        float multiplier = Mathf.Max(
            0.01f,
            AttackSpeedSystem.GetMultiplier(speed)
        );

        float animationDuration = 0.8f / multiplier;

        float attackCooldown = cooldown / multiplier;

        return Mathf.Max(
            0.01f,
            animationDuration,
            attackCooldown
        );
    }

    public static float GetImpactDelay(float speed)
    {
        float multiplier = Mathf.Max(
            0.01f,
            AttackSpeedSystem.GetMultiplier(speed)
        );

        return 0.4f / multiplier;
    }

    public static float CalculateDamage(
        float attack,
        float criticalChance,
        float criticalDamage,
        MonsterElement attackerElement,
        MonsterElement targetElement,
        float targetDefense,
        System.Random random)
    {
        float damage = Mathf.Max(0f, attack);

        float chance = Mathf.Clamp(
            criticalChance,
            0f,
            100f
        );

        bool critical =
            chance >= 100f ||
            random.NextDouble() * 100.0 < chance;

        if (critical)
        {
            damage *= Mathf.Max(
                1f,
                criticalDamage / 100f
            );
        }

        damage *=
            CombatDamageSystem.GetElementMultiplier(
                attackerElement,
                targetElement
            );

        return CombatDamageSystem.ApplyDefense(
            damage,
            targetDefense
        );
    }

    public static float CalculateEvolutionDamage(
        MonsterData enemy,
        OwnedMonsterSaveData target,
        MonsterData targetData,
        MonsterEvolutionData evolution,
        System.Random random)
    {
        return CalculateDamage(
            enemy.damage,
            100f,
            evolution.incomingCriticalMultiplier * 100f,
            enemy.element,
            targetData.element,
            target.defense * PlayerInventory.BondFactor(target.favorability),
            random
        );
    }

    public static float CalculateDefenderDamage(
        OwnedMonsterSaveData defender,
        MonsterData defenderData,
        MonsterData enemy,
        System.Random random)
    {
        return CalculateDamage(
            defender.attack * PlayerInventory.BondFactor(defender.favorability),
            defender.criticalChance,
            defender.criticalDamage,
            defenderData.element,
            enemy.element,
            enemy.defense,
            random
        );
    }

    public static Vector3 MoveTowardsTarget(
        Vector3 position,
        Vector3 target,
        float movementSpeed,
        float attackRange,
        float elapsed)
    {
        Vector2 direction =
            (Vector2)target - (Vector2)position;

        float distance = direction.magnitude;

        if (distance <= attackRange)
            return position;

        float requiredDistance =
            Mathf.Max(0f, distance - attackRange);

        float moveDistance = Mathf.Min(
            requiredDistance,
            Mathf.Max(0f, movementSpeed) * elapsed
        );

        return position +
            (Vector3)(direction.normalized * moveDistance);
    }

    public static bool IsInAttackRange(
        Vector3 position,
        Vector3 target,
        float attackRange)
    {
        return Vector2.Distance(
            position,
            target
        ) <= attackRange + 0.001f;
    }
}