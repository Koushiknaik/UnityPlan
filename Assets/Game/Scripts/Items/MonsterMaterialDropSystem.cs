using System.Collections.Generic;
using UnityEngine;

public static class MonsterMaterialDropSystem
{
    public static Dictionary<ItemData, int> GenerateMaterials(
        MonsterData monsterData)
    {
        Dictionary<ItemData, int> rewards =
            new Dictionary<ItemData, int>();

        if (monsterData == null ||
            monsterData.materialDropTable == null)
        {
            return rewards;
        }

        foreach (MonsterMaterialDrop drop
            in monsterData.materialDropTable)
        {
            if (drop == null ||
                drop.materialItem == null)
                continue;

            // Only material items are allowed.
            if (drop.materialItem.itemType !=
                ItemType.Material)
            {
                Debug.LogWarning(
                    drop.materialItem.itemName +
                    " is not a material item."
                );

                continue;
            }

            float chance = Mathf.Clamp(
                drop.dropChance, 0f, 100f
            );

            // Zero percent never drops.
            if (chance <= 0f)
                continue;

            // 100 percent always drops.
            if (chance < 100f &&
                Random.value * 100f >= chance)
                continue;

            int min = Mathf.Max(
                1, drop.minQuantity
            );

            int max = Mathf.Clamp(
                drop.maxQuantity,
                min,
                int.MaxValue - 1
            );

            int quantity = Random.Range(
                min, max + 1
            );

            // Combine duplicate material rewards.
            if (rewards.ContainsKey(drop.materialItem))
            {
                rewards[drop.materialItem] += quantity;
            }
            else
            {
                rewards.Add(
                    drop.materialItem,
                    quantity
                );
            }
        }

        return rewards;
    }
}