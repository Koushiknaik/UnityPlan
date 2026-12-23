
using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(
    fileName = "EvolutionDatabase",
    menuName = "Game/Save System/Evolution Database")]
public class EvolutionDatabase : ScriptableObject
{
    [SerializeField]
    private List<MonsterEvolutionData> allEvolutions =
        new List<MonsterEvolutionData>();

    private Dictionary<string, MonsterEvolutionData> lookup;

    public void Initialize()
    {
        Dictionary<string, MonsterEvolutionData> newLookup =
            new Dictionary<string, MonsterEvolutionData>();

        foreach (MonsterEvolutionData evolution in allEvolutions)
        {
            if (evolution == null)
                continue;

            ValidateEvolution(evolution);

            if (newLookup.ContainsKey(evolution.evolutionID))
            {
                throw new Exception(
                    "Duplicate evolution ID: " +
                    evolution.evolutionID
                );
            }

            newLookup.Add(
                evolution.evolutionID,
                evolution
            );
        }

        lookup = newLookup;
    }

    public MonsterEvolutionData GetEvolution(string evolutionID)
    {
        if (lookup == null)
            Initialize();

        if (string.IsNullOrWhiteSpace(evolutionID))
            return null;

        lookup.TryGetValue(
            evolutionID,
            out MonsterEvolutionData evolution
        );

        return evolution;
    }

    public string GetEvolutionID(MonsterEvolutionData evolution)
    {
        if (evolution == null)
            throw new Exception("Evolution data is missing.");

        if (GetEvolution(evolution.evolutionID) != evolution)
        {
            throw new Exception(
                "Evolution not registered correctly: " +
                evolution.name
            );
        }

        return evolution.evolutionID;
    }

    private void ValidateEvolution(MonsterEvolutionData evolution)
    {
        if (string.IsNullOrWhiteSpace(evolution.evolutionID))
        {
            throw new Exception(
                "Missing evolution ID: " + evolution.name
            );
        }

        if (evolution.originalMonster == null ||
            evolution.evolvedMonster == null)
        {
            throw new Exception(
                "Missing monster form: " + evolution.name
            );
        }

        if (evolution.originalMonster == evolution.evolvedMonster)
        {
            throw new Exception(
                "Original and evolved monsters cannot be the same."
            );
        }

        if (evolution.requiredLevel < 1 ||
            evolution.requiredLevel >
            evolution.originalMonster.maxLevel)
        {
            throw new Exception(
                "Invalid required evolution level: " +
                evolution.name
            );
        }

        if (string.IsNullOrWhiteSpace(
            evolution.requiredLocationID))
        {
            throw new Exception(
                "Missing evolution location ID: " +
                evolution.name
            );
        }

        if (!IsValidPositive(evolution.evolutionDuration) ||
            !IsValidPositive(evolution.auraInterval) ||
            !IsValidPositive(evolution.auraDuration) ||
            !IsValidPositive(evolution.auraRadius) ||
            !IsValidPositive(evolution.incomingCriticalMultiplier) ||
            evolution.incomingCriticalMultiplier < 1f ||
            evolution.failureLevelLoss < 1 ||
            !IsValidPositive(evolution.failureHealthPercent) ||
            evolution.failureHealthPercent > 100f)
        {
            throw new Exception(
                "Invalid evolution settings: " +
                evolution.name
            );
        }

        if (evolution.requiredMaterials == null ||
            evolution.requiredMaterials.Length == 0)
        {
            throw new Exception(
                "Evolution materials are missing: " +
                evolution.name
            );
        }

        HashSet<ItemData> usedMaterials =
            new HashSet<ItemData>();

        foreach (EvolutionMaterialRequirement requirement
                 in evolution.requiredMaterials)
        {
            if (requirement == null ||
                requirement.item == null ||
                requirement.quantity <= 0)
            {
                throw new Exception(
                    "Invalid evolution material: " +
                    evolution.name
                );
            }

            if (requirement.item.itemType != ItemType.Material)
            {
                throw new Exception(
                    "Evolution requires a material item: " +
                    requirement.item.itemName
                );
            }

            if (!usedMaterials.Add(requirement.item))
            {
                throw new Exception(
                    "Duplicate evolution material: " +
                    requirement.item.itemName
                );
            }
        }

        if (evolution.originalMonster.evolutionPaths == null ||
            Array.IndexOf(
                evolution.originalMonster.evolutionPaths,
                evolution) < 0)
        {
            throw new Exception(
                "Evolution not assigned to original monster: " +
                evolution.name
            );
        }
    }

    private bool IsValidPositive(float value)
    {
        return !float.IsNaN(value) &&
               !float.IsInfinity(value) &&
               value > 0f;
    }

    [ContextMenu("Validate Evolution Database")]
    private void ValidateDatabase()
    {
        try
        {
            Initialize();

            Debug.Log(
                "Evolution Database validated successfully. " +
                "Total evolutions: " + lookup.Count
            );
        }
        catch (Exception exception)
        {
            Debug.LogError(exception.Message);
        }
    }

    private void OnValidate()
    {
        lookup = null;
    }
}
