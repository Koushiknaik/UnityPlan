using UnityEngine;

public class ItemPickup : MonoBehaviour
{
    [Header("Item Information")]
    [SerializeField] private ItemData itemData;

    [Header("Pickup Settings")]
    [SerializeField] private int amount = 1;

    private bool isCollected;

    private bool hasExpiration;

    private long expirationTicks;

    public ItemData Item => itemData;

    public int Amount => amount;

    public long ExpirationTicks => expirationTicks;

    public bool HasExpiration => hasExpiration;

    public bool IsCollected => isCollected;

    public double RemainingSeconds =>
        CardExpirationSystem.GetRemainingSeconds(
            expirationTicks
        );

    private void Awake()
    {
        InitializeExpiration();

        SaveManager.Instance?.RequestSave();
    }

    private void InitializeExpiration()
    {
        hasExpiration =
            CardExpirationSystem.IsMonsterCard(itemData);

        expirationTicks = hasExpiration
            ? CardExpirationSystem.CreateExpirationTime(
                itemData
            )
            : 0;
    }

    private void Update()
    {
        if (isCollected || !hasExpiration)
            return;

        if (CardExpirationSystem.IsExpired(
            expirationTicks))
        {
            ExpireCard();
        }
    }

    private void ExpireCard()
    {
        if (isCollected)
            return;

        isCollected = true;

        Debug.Log(
            itemData.itemName +
            " expired on the ground."
        );

        SaveManager.Instance?.RequestSave();

        Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isCollected ||
            !other.CompareTag("Player"))
            return;

        if (hasExpiration &&
            CardExpirationSystem.IsExpired(
                expirationTicks))
        {
            ExpireCard();
            return;
        }

        PlayerInventory inventory =
            other.GetComponent<PlayerInventory>();

        if (inventory == null || itemData == null)
            return;

        if (inventory.AddItem(
            itemData,
            amount,
            expirationTicks))
        {
            isCollected = true;

            Debug.Log(
                "Picked up: " + itemData.itemName
            );

            if (hasExpiration)
            {
                Debug.Log(
                    "Remaining card lifetime: " +
                    CardExpirationSystem.GetFormattedTime(
                        expirationTicks
                    )
                );
            }

            SaveManager.Instance?.RequestSave();

            Destroy(gameObject);
        }
    }

    public GroundItemSaveData CaptureSaveData(
        ItemDatabase database)
    {
        if (isCollected || itemData == null)
            return null;

        if (hasExpiration &&
            CardExpirationSystem.IsExpired(
                expirationTicks))
            return null;

        return new GroundItemSaveData
        {
            itemID = database.GetItemID(itemData),

            amount = amount,

            position = transform.position,

            rotation = transform.rotation,

            expirationTicks = expirationTicks
        };
    }

    public void RestoreSaveData(
        ItemData restoredItem,
        GroundItemSaveData data)
    {
        itemData = restoredItem;

        amount = data.amount;

        hasExpiration =
            CardExpirationSystem.IsMonsterCard(itemData);

        expirationTicks = hasExpiration
            ? data.expirationTicks
            : 0;

        isCollected = false;

        transform.SetPositionAndRotation(
            data.position,
            data.rotation
        );

        if (hasExpiration &&
            CardExpirationSystem.IsExpired(
                expirationTicks))
        {
            ExpireCard();
        }
    }

    public void RemoveForLoading()
    {
        isCollected = true;

        gameObject.SetActive(false);

        Destroy(gameObject);
    }
}