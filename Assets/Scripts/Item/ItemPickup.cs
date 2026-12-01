using UnityEngine;

public class ItemPickup : MonoBehaviour
{
    [Header("Item Information")]
    [SerializeField] private ItemData itemData;

    [Header("Pickup Settings")]
    [SerializeField] private int amount = 1;

    private bool isCollected;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isCollected || !other.CompareTag("Player"))
            return;

        PlayerInventory inventory = other.GetComponent<PlayerInventory>();

        if (inventory == null || itemData == null)
            return;

        if (inventory.AddItem(itemData, amount))
        {
            isCollected = true;

            Debug.Log("Picked up: " + itemData.itemName);

            Destroy(gameObject);
        }
    }
}