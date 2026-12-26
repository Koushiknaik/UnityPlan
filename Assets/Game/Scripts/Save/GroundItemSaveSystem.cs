using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GroundItemSaveSystem : MonoBehaviour
{
    public GroundWorldSaveData CaptureSaveData(
        ItemDatabase database)
    {
        GroundWorldSaveData data =
            new GroundWorldSaveData();

        data.hasData = true;

        ItemPickup[] pickups =
            FindObjectsByType<ItemPickup>(
                FindObjectsSortMode.None
            );

        foreach (ItemPickup pickup in pickups)
        {
            if (pickup == null ||
                pickup.IsCollected)
                continue;

            if (pickup.gameObject.scene !=
                SceneManager.GetActiveScene())
                continue;

            GroundItemSaveData savedItem =
                pickup.CaptureSaveData(database);

            if (savedItem == null)
                continue;

            ValidateGroundItem(
                savedItem,
                database
            );

            data.groundItems.Add(savedItem);
        }

        return data;
    }

    public void LoadSaveData(
        GroundWorldSaveData data,
        ItemDatabase database)
    {
        // Old saves keep their original scene items.
        if (data == null || !data.hasData)
            return;

        if (data.groundItems == null)
        {
            throw new Exception(
                "Ground item save data is missing."
            );
        }

        // Validate before removing existing objects.
        foreach (GroundItemSaveData savedItem
            in data.groundItems)
        {
            ValidateGroundItem(
                savedItem,
                database
            );
        }

        // Remove the original scene pickups.
        ItemPickup[] existingPickups =
            FindObjectsByType<ItemPickup>(
                FindObjectsSortMode.None
            );

        foreach (ItemPickup pickup
            in existingPickups)
        {
            if (pickup.gameObject.scene !=
                SceneManager.GetActiveScene())
                continue;

            pickup.RemoveForLoading();
        }

        int restoredCount = 0;

        foreach (GroundItemSaveData savedItem
            in data.groundItems)
        {
            ItemData item =
                database.GetItem(savedItem.itemID);

            bool isCard =
                CardExpirationSystem.IsMonsterCard(item);

            // Expired ground cards are not restored.
            if (isCard &&
                CardExpirationSystem.IsExpired(
                    savedItem.expirationTicks))
                continue;

            GameObject pickupObject = Instantiate(
                item.groundPickupPrefab,
                savedItem.position,
                savedItem.rotation
            );

            ItemPickup pickup =
                pickupObject.GetComponent<ItemPickup>();

            pickup.RestoreSaveData(
                item,
                savedItem
            );

            restoredCount++;
        }

        Physics2D.SyncTransforms();

        Debug.Log(
            "Ground items restored: " +
            restoredCount
        );
    }

    private void ValidateGroundItem(
        GroundItemSaveData data,
        ItemDatabase database)
    {
        if (data == null ||
            data.amount <= 0)
        {
            throw new Exception(
                "Invalid ground item data."
            );
        }

        ItemData item =
            database.GetItem(data.itemID);

        if (item == null)
        {
            throw new Exception(
                "Ground item not registered: " +
                data.itemID
            );
        }

        if (!IsFinite(data.position.x) ||
            !IsFinite(data.position.y) ||
            !IsFinite(data.position.z))
        {
            throw new Exception(
                "Invalid ground item position."
            );
        }

        if (CardExpirationSystem.IsMonsterCard(item))
        {
            if (data.expirationTicks <= 0 ||
                data.expirationTicks >
                DateTime.MaxValue.Ticks)
            {
                throw new Exception(
                    "Invalid ground card expiration."
                );
            }

            if (CardExpirationSystem.IsExpired(
                data.expirationTicks))
                return;
        }

        if (item.groundPickupPrefab == null)
        {
            throw new Exception(
                "Ground pickup prefab missing: " +
                item.itemName
            );
        }

        ItemPickup prefabPickup =
            item.groundPickupPrefab
                .GetComponent<ItemPickup>();

        if (prefabPickup == null)
        {
            throw new Exception(
                "ItemPickup component missing: " +
                item.itemName
            );
        }

        if (prefabPickup.Item != item)
        {
            throw new Exception(
                "Incorrect ground pickup prefab: " +
                item.itemName
            );
        }
    }

    private bool IsFinite(float value)
    {
        return !float.IsNaN(value) &&
               !float.IsInfinity(value);
    }
}