
using System;
using UnityEngine;

[Serializable]
public class EvolutionMaterialRequirement
{
    public ItemData item;

    [Min(1)]
    public int quantity = 1;
}

[CreateAssetMenu(
    fileName = "New Evolution",
    menuName = "Game/Monsters/Evolution Data")]
public class MonsterEvolutionData : ScriptableObject
{
    [Header("Evolution Information")]

    public string evolutionID;
    public string evolutionName;

    [TextArea(3, 6)]
    public string description;

    public Sprite evolutionIcon;

    [Header("Monster Forms")]

    public MonsterData originalMonster;
    public MonsterData evolvedMonster;

    [Header("Evolution Requirements")]

    [Min(1)]
    public int requiredLevel = 1;

    public string requiredLocationID;

    public EvolutionMaterialRequirement[] requiredMaterials =
        new EvolutionMaterialRequirement[0];

    [Header("Evolution Process")]

    [Min(1f)]
    public float evolutionDuration = 60f;

    [Header("Evolution Aura")]

    [Min(0.1f)]
    public float auraInterval = 10f;
    [Min(0.1f)]
    public float auraDuration = 5f;
    [Min(1f)]
    public float auraRadius = 15f;

    [Header("Evolution Vulnerability")]

    [Min(1f)]
    public float incomingCriticalMultiplier = 2f;

    [Header("Failure Penalty")]

    [Min(1)]
    public int failureLevelLoss = 3;

    [Range(1f, 100f)]
    public float failureHealthPercent = 5f;

    [Header("Evolution Visual Effects")]

    public GameObject evolutionEffectPrefab;
    public GameObject auraEffectPrefab;
    public GameObject successEffectPrefab;
    public GameObject failureEffectPrefab;
}
