
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class InventoryUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerInventory playerInventory;
    [SerializeField] private Transform slotContainer;
    [SerializeField] private InventorySlotUI slotPrefab;

    [Header("Item Information")]
    [SerializeField] private Image selectedItemIcon;
    [SerializeField] private TMP_Text itemNameText;
    [SerializeField] private TMP_Text itemTypeText;
    [SerializeField] private TMP_Text rarityText;
    [SerializeField] private Image rarityBackground;
    [SerializeField] private TMP_Text ownedText;
    [SerializeField] private TMP_Text descriptionText;


    [Header("Card Expiration UI")]

    [SerializeField]
    private TMP_Text cardExpirationText;

    [SerializeField]
    private Color normalTimerColor =
        new Color32(230, 185, 80, 255);

    [SerializeField]
    private Color warningTimerColor =
        new Color32(255, 65, 65, 255);

    [Min(0f)]
    [SerializeField]
    private float warningSeconds = 30f;


    [Header("Recovery Item UI")]
    [SerializeField]
    private RecoveryTargetUI recoveryTargetUI;

    [Header("Inventory Capacity")]
    [SerializeField] private TMP_Text capacityText;

    [Header("Action Buttons")]
    [SerializeField] private Button useButton;
    [SerializeField] private Button discardButton;


    private readonly List<InventorySlotUI> spawnedSlots =
        new List<InventorySlotUI>();

    private int selectedIndex = -1;
    private int currentCategory = 0;



    private bool initialized;

    private void OnEnable()
    {
        if (!initialized)
        {
            SpawnSlots();
            initialized = true;
        }

        selectedIndex = -1;
        currentCategory = 0;

        playerInventory.OnInventoryChanged +=
            RefreshInventory;

       

        RefreshInventory();
    }

    private void OnDisable()
    {
        if (playerInventory != null)
        {
            playerInventory.OnInventoryChanged -=
                RefreshInventory;
        }

        if (recoveryTargetUI != null)
        {
            recoveryTargetUI.Close();
        }
    }
    private void Update()
    {
        UpdateCardExpiration();
    }

    private void UpdateCardExpiration()
    {
        if (cardExpirationText == null)
            return;

        ItemData item = GetSelectedItem();

        // Only monster cards display the timer.
        if (!CardExpirationSystem.IsMonsterCard(item))
        {
            HideCardExpiration();
            return;
        }

        long expirationTicks =
            playerInventory.GetNextCardExpiration(
                selectedIndex
            );

        if (expirationTicks <= 0)
        {
            HideCardExpiration();
            return;
        }

        double remainingSeconds =
            CardExpirationSystem.GetRemainingSeconds(
                expirationTicks
            );

        string formattedTime =
            CardExpirationSystem.GetFormattedTime(
                expirationTicks
            );

        if (!cardExpirationText.gameObject.activeSelf)
        {
            cardExpirationText.gameObject.SetActive(true);
        }

        string displayText =
            "Expires in: " + formattedTime;

        if (cardExpirationText.text != displayText)
        {
            cardExpirationText.text = displayText;
        }

        cardExpirationText.color =
            remainingSeconds <= warningSeconds
            ? warningTimerColor
            : normalTimerColor;
    }
    private void HideCardExpiration()
    {
        if (cardExpirationText == null)
            return;

        cardExpirationText.text = "";

        if (cardExpirationText.gameObject.activeSelf)
        {
            cardExpirationText.gameObject.SetActive(false);
        }
    }
    private void SpawnSlots()
    {
        for (int i = 0;
             i < playerInventory.MaxSlots;
             i++)
        {
            InventorySlotUI slot = Instantiate(
                slotPrefab,
                slotContainer
            );

            slot.Initialize(i, SelectSlot);

            spawnedSlots.Add(slot);
        }
    }

    private void RefreshInventory()
    {
        int usedSlots = 0;

        for (int i = 0; i < spawnedSlots.Count; i++)
        {
            var slot = playerInventory.Items[i];

            bool unlocked =
                i < playerInventory.UnlockedSlots;

            bool hasItem =
                unlocked &&
                slot.itemData != null &&
                slot.quantity > 0;

            if (hasItem)
                usedSlots++;

            bool visible =
                currentCategory == 0 ||
                (hasItem && MatchesCategory(slot.itemData));

            spawnedSlots[i].gameObject.SetActive(visible);

            spawnedSlots[i].UpdateSlot(
                slot.itemData,
                slot.quantity,
                unlocked
            );
        }

        capacityText.text =
            usedSlots + "/" +
            playerInventory.UnlockedSlots;

        ItemData selectedItem = GetSelectedItem();

        if (selectedItem == null ||
            !MatchesCategory(selectedItem))
        {
            selectedIndex = -1;
        }

        RefreshSelection();
    }

    private void SelectSlot(int index)
    {
        if (index < 0 ||
            index >= playerInventory.UnlockedSlots)
            return;

        selectedIndex = index;

        RefreshSelection();
    }

    private ItemData GetSelectedItem()
    {
        if (selectedIndex < 0 ||
            selectedIndex >= playerInventory.UnlockedSlots ||
            selectedIndex >= playerInventory.Items.Count)
            return null;

        var slot = playerInventory.Items[selectedIndex];

        return slot.quantity > 0
            ? slot.itemData
            : null;
    }

    private void RefreshSelection()
    {
        ItemData item = GetSelectedItem();

        for (int i = 0; i < spawnedSlots.Count; i++)
        {
            spawnedSlots[i].SetSelected(
                i == selectedIndex && item != null
            );
        }

        if (item == null)
        {
            ClearInformation();
            return;
        }

        selectedItemIcon.sprite = item.icon;
        selectedItemIcon.enabled = item.icon != null;

        itemNameText.text = item.itemName;

        itemTypeText.text = item.itemType.ToString();

        ownedText.text =
            "x" + playerInventory.GetItemCount(item);

        descriptionText.text = item.description;

        string rarity = item.rarity.ToString();

        // Monster cards use their monster's rarity.
        if (item.itemType == ItemType.MonsterCard &&
            item.monsterData != null)
        {
            rarity = item.monsterData.rarity.ToString();
        }

        rarityText.text = rarity;

        rarityBackground.color =
            GetRarityColor(rarity);

        // Consumable effects will be added next.
        useButton.interactable =
       item.canUse &&
       item.itemType == ItemType.Consumable &&
       item.recoveryType != RecoveryType.None;

        discardButton.interactable =
            item.canDiscard;

        UpdateCardExpiration();
    }

    private void ClearInformation()
    {
        selectedItemIcon.sprite = null;
        selectedItemIcon.enabled = false;

        itemNameText.text = "No Item";
        itemTypeText.text = "--";
        rarityText.text = "--";
        ownedText.text = "--";

        descriptionText.text =
            "Select an item to view its information.";

        rarityBackground.color =
            new Color32(65, 50, 35, 255);

        useButton.interactable = false;
        discardButton.interactable = false;

        HideCardExpiration();
    }
    public void SetCategory(int category)
    {
        currentCategory = Mathf.Clamp(category, 0, 5);

        selectedIndex = -1;

        RefreshInventory();
    }

    private bool MatchesCategory(ItemData item)
    {
        if (item == null)
            return false;

        switch (currentCategory)
        {
            case 0:
                return true;

            case 1:
                return item.itemType ==
                    ItemType.Consumable;

            case 2:
                return item.itemType ==
                    ItemType.MonsterCard;

            case 3:
                return item.itemType ==
                    ItemType.Material;

            case 4:
                return item.itemType ==
                    ItemType.Equipment;

            case 5:
                return item.itemType ==
                    ItemType.QuestItem;

            default:
                return true;
        }
    }

    public void OnUsePressed()
    {
        ItemData item = GetSelectedItem();

        if (item == null ||
            !item.canUse ||
            item.itemType != ItemType.Consumable)
            return;

        if (item.recoveryType != RecoveryType.None)
        {
            if (recoveryTargetUI == null)
            {
                Debug.LogWarning(
                    "RecoveryTargetUI is missing!"
                );

                return;
            }

            recoveryTargetUI.Open(item);
        }
    }

    public void OnDiscardPressed()
    {
        ItemData item = GetSelectedItem();

        if (item == null || !item.canDiscard)
            return;

        if (ConfirmationUI.Instance == null)
        {
            Debug.LogError("ConfirmationUI is missing!");
            return;
        }

        int index = selectedIndex;

        if (index < 0 ||
            index >= playerInventory.UnlockedSlots ||
            index >= playerInventory.Items.Count)
            return;

        var slot = playerInventory.Items[index];

        int availableQuantity = slot.quantity;

        if (availableQuantity <= 0)
            return;

        ConfirmationUI.Instance.ShowQuantity(
            item.itemName,
            availableQuantity,

            amount => DiscardItem(
                index,
                item,
                amount
            )
        );
    }

    private void DiscardItem(
        int index,
        ItemData item,
        int amount)
    {
        if (!isActiveAndEnabled ||
            item == null ||
            !item.canDiscard ||
            amount <= 0)
            return;

        if (index < 0 ||
            index >= playerInventory.UnlockedSlots ||
            index >= playerInventory.Items.Count)
            return;

        var slot = playerInventory.Items[index];

        // Validate again because cards may expire
        // while the confirmation panel is open.
        if (slot.itemData != item ||
            slot.quantity < amount)
        {
            Debug.LogWarning(
                "Item quantity changed. Please try again."
            );

            return;
        }

        playerInventory.RemoveItemAt(
            index,
            amount
        );
    }

    private Color GetRarityColor(string rarity)
    {
        switch (rarity)
        {
            case "Common":
                return new Color32(88, 117, 46, 255);

            case "Uncommon":
                return new Color32(38, 126, 101, 255);

            case "Rare":
                return new Color32(38, 95, 167, 255);

            case "Epic":
                return new Color32(129, 59, 169, 255);

            case "Legendary":
                return new Color32(189, 119, 28, 255);

            case "Mythical":
                return new Color32(163, 45, 64, 255);

            default:
                return Color.gray;
        }
    }

    public void OppenInventory()
    {
        gameObject.SetActive(true);
    }

    public void CloseInventory()
    {
        gameObject.SetActive(false);
    }
}
