
using System;
using UnityEngine;

public class EvolutionSession
{
    public OwnedMonster Monster;
    public MonsterEvolutionData Evolution;
    public EvolutionLocation Location;

    public CompanionController Companion;
    public CompanionHealth Health;

    public GameObject EvolutionEffect;

    public float RemainingEvolutionTime;
    public float TotalEvolutionTime;
    public float RemainingAuraTime;

    public int AuraReleaseCount;
    public float RemainingAuraDuration;

    public GameObject ActiveAuraEffect;

    public bool IsAuraActive =>
        RemainingAuraDuration > 0f;
    public Action FailureHandler;

    public float EvolutionProgress =>
     Mathf.Clamp01(
         1f - RemainingEvolutionTime /
         Mathf.Max(0.01f, TotalEvolutionTime)
     );

    public float AuraProgress
    {
        get
        {
            if (IsAuraActive)
            {
                return Mathf.Clamp01(
                    RemainingAuraDuration /
                    Evolution.auraDuration
                );
            }

            return Mathf.Clamp01(
                1f - RemainingAuraTime /
                Evolution.auraInterval
            );
        }
    }

    public bool HasNextAura =>
        !IsAuraActive &&
        RemainingAuraTime < RemainingEvolutionTime;
    public float HealthPercent =>
        Monster != null && Monster.maxHealth > 0f
        ? Mathf.Clamp01(
            Monster.currentHealth / Monster.maxHealth
        )
        : 0f;


    public EvolutionSession(
        OwnedMonster monster,
        MonsterEvolutionData evolution,
        EvolutionLocation location,
        CompanionController companion,
        CompanionHealth health)
    {
        Monster = monster;
        Evolution = evolution;
        Location = location;
        Companion = companion;
        Health = health;

        TotalEvolutionTime =
      evolution.evolutionDuration;

        RemainingEvolutionTime =
            TotalEvolutionTime;

        RemainingAuraTime =
            evolution.auraInterval;

        AuraReleaseCount = 0;
    }
}
