using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerInventory : MonoBehaviour
{
    [Serializable]
    public class InventorySlot
    {
        public ItemData itemData;
        public int quantity;

        public bool IsEmpty => itemData == null;
    }

    [Header("Inventory Settings")]
    [SerializeField] private int maxSlots = 40;
    [SerializeField] private int unlockedSlots = 20;

    [Header("Inventory Data")]
    [SerializeField] private List<InventorySlot> items = new List<InventorySlot>();

    public IReadOnlyList<InventorySlot> Items => items;
    public int UnlockedSlots => unlockedSlots;
    public int MaxSlots => maxSlots;

    public event Action OnInventoryChanged;

    private void Awake()
    {
        // Create inventory data for all available UI slots.
        while (items.Count < maxSlots)
            items.Add(new InventorySlot());

        if (items.Count > maxSlots)
            items.RemoveRange(maxSlots, items.Count - maxSlots);

        unlockedSlots = Mathf.Clamp(unlockedSlots, 0, maxSlots);
    }

    public bool AddItem(ItemData item, int amount)
    {
        if (item == null || amount <= 0)
            return false;

        int remaining = amount;

        // First, fill existing stacks.
        if (item.stackable)
        {
            foreach (InventorySlot slot in items)
            {
                if (slot.itemData != item || slot.quantity >= item.maxStack)
                    continue;

                int space = item.maxStack - slot.quantity;
                remaining -= Mathf.Min(remaining, space);

                if (remaining <= 0)
                    break;
            }
        }

        // Check whether enough empty unlocked slots are available.
        int requiredSlots = item.stackable
            ? Mathf.CeilToInt((float)remaining / item.maxStack)
            : remaining;

        int emptySlots = 0;

        for (int i = 0; i < unlockedSlots; i++)
        {
            if (items[i].IsEmpty)
                emptySlots++;
        }

        if (emptySlots < requiredSlots)
        {
            Debug.Log("Inventory Full!");
            return false;
        }

        // Actually fill existing stacks.
        remaining = amount;

        if (item.stackable)
        {
            foreach (InventorySlot slot in items)
            {
                if (slot.itemData != item || slot.quantity >= item.maxStack)
                    continue;

                int space = item.maxStack - slot.quantity;
                int addAmount = Mathf.Min(remaining, space);

                slot.quantity += addAmount;
                remaining -= addAmount;

                if (remaining <= 0)
                    break;
            }
        }

        // Add remaining items to empty unlocked slots.
        for (int i = 0; i < unlockedSlots && remaining > 0; i++)
        {
            if (!items[i].IsEmpty)
                continue;

            int addAmount = item.stackable
                ? Mathf.Min(remaining, item.maxStack)
                : 1;

            items[i].itemData = item;
            items[i].quantity = addAmount;

            remaining -= addAmount;
        }

        OnInventoryChanged?.Invoke();

        Debug.Log("Added " + amount + " x " + item.itemName);

        return true;
    }

    public bool UnlockSlot(int amount = 1)
    {
        if (unlockedSlots + amount > maxSlots)
            return false;

        unlockedSlots += amount;

        OnInventoryChanged?.Invoke();

        return true;
    }

}