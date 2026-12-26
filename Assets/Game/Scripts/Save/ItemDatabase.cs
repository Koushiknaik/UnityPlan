using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(
    fileName = "ItemDatabase",
    menuName = "Game/Save System/Item Database")]
public class ItemDatabase : ScriptableObject
{
    [SerializeField]
    private List<ItemData> allItems =
        new List<ItemData>();

    private Dictionary<string, ItemData> lookup;

    public void Initialize()
    {
        lookup = new Dictionary<string, ItemData>();

        foreach (ItemData item in allItems)
        {
            if (item == null)
                continue;

            if (string.IsNullOrWhiteSpace(item.itemID))
            {
                throw new Exception(
                    "Missing item ID: " + item.name
                );
            }

            if (lookup.ContainsKey(item.itemID))
            {
                throw new Exception(
                    "Duplicate item ID: " + item.itemID
                );
            }

            lookup.Add(item.itemID, item);
        }
    }

    public ItemData GetItem(string itemID)
    {
        if (lookup == null)
            Initialize();

        if (string.IsNullOrEmpty(itemID))
            return null;

        if (lookup.TryGetValue(
            itemID,
            out ItemData item))
        {
            return item;
        }

        return null;
    }

    public string GetItemID(ItemData item)
    {
        if (item == null)
            throw new Exception("Item is missing.");

        if (GetItem(item.itemID) != item)
        {
            throw new Exception(
                "Item not registered correctly: " +
                item.name
            );
        }

        return item.itemID;
    }
}