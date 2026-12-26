
using System;
using System.Collections.Generic;

public static class EvolutionRequirementChecker
{
    public static bool CanEvolve(
        OwnedMonster monster,
        MonsterEvolutionData evolution,
        EvolutionLocation location,
        PlayerInventory inventory,
        MonsterCollection collection,
        out string reason)
    {
        reason = "";

        if (monster == null ||
            monster.monsterData == null)
        {
            reason = "Select a monster.";
            return false;
        }

        if (collection == null ||
            collection.GetMonsterByID(monster.uniqueID)
            != monster)
        {
            reason = "Monster is not owned.";
            return false;
        }

        if (monster.isDead ||
            monster.currentHealth <= 0f)
        {
            reason = "Monster is unavailable.";
            return false;
        }

        if (evolution == null ||
            evolution.evolvedMonster == null)
        {
            reason = "Select an evolution path.";
            return false;
        }

        if (monster.monsterData != evolution.originalMonster ||
            monster.monsterData.evolutionPaths == null ||
            Array.IndexOf(
                monster.monsterData.evolutionPaths,
                evolution) < 0)
        {
            reason = "Invalid evolution path.";
            return false;
        }

        if (location == null ||
            location.LocationID !=
            evolution.requiredLocationID)
        {
            reason = "Incorrect evolution location.";
            return false;
        }

        if (monster.level < evolution.requiredLevel)
        {
            reason = "Required level: " +
                evolution.requiredLevel;

            return false;
        }

        if (monster.level > evolution.evolvedMonster.maxLevel)
        {
            reason = "Evolved monster level limit is too low.";
            return false;
        }

        if (inventory == null)
        {
            reason = "Inventory is missing.";
            return false;
        }

        if (evolution.requiredMaterials == null ||
            evolution.requiredMaterials.Length == 0)
        {
            reason = "Evolution materials are not configured.";
            return false;
        }

        HashSet<ItemData> checkedItems =
            new HashSet<ItemData>();

        foreach (EvolutionMaterialRequirement requirement
                 in evolution.requiredMaterials)
        {
            if (requirement == null ||
                requirement.item == null ||
                requirement.quantity <= 0 ||
                requirement.item.itemType != ItemType.Material ||
                !checkedItems.Add(requirement.item))
            {
                reason = "Invalid material configuration.";
                return false;
            }

            int owned = inventory.GetItemCount(
                requirement.item
            );

            if (owned < requirement.quantity)
            {
                reason = "Not enough " +
                    requirement.item.itemName;

                return false;
            }
        }

        reason = "Ready to evolve!";
        return true;
    }
}
