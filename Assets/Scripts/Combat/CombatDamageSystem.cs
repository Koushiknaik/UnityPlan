using UnityEngine;

public static class CombatDamageSystem
{
    public static float CalculateDamage(
        float attack,
        float criticalChance,
        float criticalDamage,
        MonsterElement attackerElement,
        MonsterElement targetElement,
        out bool isCritical)
    {
        float damage = Mathf.Max(0f, attack);

        criticalChance = Mathf.Clamp(
            criticalChance, 0f, 100f
        );

        isCritical = criticalChance >= 100f ||
            (criticalChance > 0f &&
            Random.value * 100f < criticalChance);

        // Critical damage.
        if (isCritical)
        {
            damage *= Mathf.Max(
                1f, criticalDamage / 100f
            );
        }

        // Elemental damage.
        damage *= GetElementMultiplier(
            attackerElement,
            targetElement
        );

        return damage;
    }

    public static float ApplyDefense(
        float damage,
        float defense)
    {
        if (damage <= 0f)
            return 0f;

        defense = Mathf.Max(0f, defense);

        float finalDamage =
            damage * (100f / (100f + defense));

        return Mathf.Max(1f, finalDamage);
    }

    public static float GetElementMultiplier(
        MonsterElement attacker,
        MonsterElement target)
    {
        // Neutral has no elemental advantage.
        if (attacker == MonsterElement.Neutral ||
            target == MonsterElement.Neutral)
            return 1f;

        if (IsStrongAgainst(attacker, target))
            return 1.5f;

        if (IsStrongAgainst(target, attacker))
            return 0.75f;

        return 1f;
    }

    private static bool IsStrongAgainst(
        MonsterElement attacker,
        MonsterElement target)
    {
        switch (attacker)
        {
            case MonsterElement.Fire:
                return target == MonsterElement.Earth;

            case MonsterElement.Water:
                return target == MonsterElement.Fire;

            case MonsterElement.Earth:
                return target == MonsterElement.Lightning;

            case MonsterElement.Lightning:
                return target == MonsterElement.Water;

            case MonsterElement.Light:
                return target == MonsterElement.Dark;

            case MonsterElement.Dark:
                return target == MonsterElement.Light;

            default:
                return false;
        }
    }

    public static float CalculateDamageAgainstCompanion(
    float attack,
    float criticalChance,
    float criticalDamage,
    MonsterElement attackerElement,
    CompanionHealth target,
    out bool isCritical)
    {
        isCritical = false;

        if (target == null ||
            target.IsDead ||
            target.Monster == null)
        {
            return 0f;
        }

        if (target.HasEvolutionVulnerability)
        {
            criticalChance = 100f;

            criticalDamage =
                target.EvolutionCriticalMultiplier * 100f;
        }

        return CalculateDamage(
            attack,
            criticalChance,
            criticalDamage,
            attackerElement,
            target.Monster.monsterData.element,
            out isCritical
        );
    }
}