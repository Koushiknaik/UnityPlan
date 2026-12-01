using System.Collections.Generic;
using UnityEngine;

public class InventoryUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerInventory playerInventory;
    [SerializeField] private Transform slotContainer;
    [SerializeField] private InventorySlotUI slotPrefab;

    [Header("Slot Settings")]
    [SerializeField] private int totalVisibleSlots = 20;

    private List<InventorySlotUI> spawnedSlots = new List<InventorySlotUI>();

    private void Start()
    {
        SpawnSlots();

        playerInventory.OnInventoryChanged += RefreshInventory;

        RefreshInventory();
    }

    private void OnDestroy()
    {
        if (playerInventory != null)
            playerInventory.OnInventoryChanged -= RefreshInventory;
    }

    private void SpawnSlots()
    {
        for (int i = 0; i < totalVisibleSlots; i++)
        {
            InventorySlotUI slot = Instantiate(slotPrefab, slotContainer);
            spawnedSlots.Add(slot);
        }
    }

    private void RefreshInventory()
    {
        for (int i = 0; i < spawnedSlots.Count; i++)
        {
            bool unlocked = i < playerInventory.UnlockedSlots;

            var item = playerInventory.Items[i];

            spawnedSlots[i].UpdateSlot(
                item.itemData,
                item.quantity,
                unlocked
            );
        }
    }
    public void OppenInventory()
    {
        this.gameObject.SetActive(true);
        RefreshInventory();
    }
    public void CloseInventory()
    {
        this.gameObject.SetActive(false);
    }

    

}