
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections.Generic;

public class ReconstructionUI : MonoBehaviour
{
    [Header("System References")]
    [SerializeField] private PlayerInventory playerInventory;
    [SerializeField] private MonsterCollection monsterCollection;
    [SerializeField] private ReconstructionChamber chamber;

    [Header("Monster Card Grid")]
    [SerializeField] private Transform cardContainer;
    [SerializeField] private MonsterCardSlotUI cardSlotPrefab;
    [SerializeField] private int minimumSlots = 20;

    [Header("Selected Card")]
    [SerializeField] private Image selectedCardImage;


    [Header("Monster Preview")]
    [SerializeField] private Image monsterImage;
    [SerializeField] private Image monsterPortrait;

    [SerializeField] private TMP_Text monsterNameText;
    [SerializeField] private TMP_Text monsterLevelText;
    [SerializeField] private TMP_Text monsterRarityText;

    [SerializeField] private Image rarityBackground;

    [Header("Monster Stats")]
    [SerializeField] private TMP_Text monsterHPText;
    [SerializeField] private TMP_Text monsterAttackText;
    [SerializeField] private TMP_Text monsterDefenseText;
    [SerializeField] private TMP_Text monsterReconstructionTimeText;


    [Header("Reconstruction Progress")]
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text percentageText;
    [SerializeField] private Image progressFill;

    [Header("Action Button")]
    [SerializeField] private Button actionButton;
    [SerializeField] private TMP_Text actionButtonText;

    private ItemData selectedCard;

    private readonly List<MonsterCardSlotUI> spawnedSlots =
        new List<MonsterCardSlotUI>();

    private void OnEnable()
    {
        playerInventory.OnInventoryChanged += RefreshCards;

        chamber.OnChamberChanged += RefreshUI;

        monsterCollection.OnCollectionChanged += RefreshUI;

        RefreshCards();
    }

    private void OnDisable()
    {
        playerInventory.OnInventoryChanged -= RefreshCards;

        chamber.OnChamberChanged -= RefreshUI;

        monsterCollection.OnCollectionChanged -= RefreshUI;
    }

    private void Update()
    {
        UpdateProgress();
    }

    private void RefreshCards()
    {
        foreach (MonsterCardSlotUI slot in spawnedSlots)
        {
            if (slot != null)
            {
                slot.gameObject.SetActive(false);

                Destroy(slot.gameObject);
            }
        }

        spawnedSlots.Clear();

        Dictionary<ItemData, int> availableCards =
            new Dictionary<ItemData, int>();

        int slotCount = Mathf.Min(
            playerInventory.UnlockedSlots,
            playerInventory.Items.Count
        );

        for (int i = 0; i < slotCount; i++)
        {
            var inventorySlot =
                playerInventory.Items[i];

            if (inventorySlot.IsEmpty ||
                inventorySlot.quantity <= 0)
                continue;

            ItemData item = inventorySlot.itemData;

            if (item.itemType != ItemType.MonsterCard ||
                item.monsterData == null)
                continue;

            if (!availableCards.ContainsKey(item))
            {
                availableCards.Add(item, 0);
            }

            availableCards[item] +=
                inventorySlot.quantity;
        }

        if (selectedCard != null &&
            !availableCards.ContainsKey(selectedCard))
        {
            selectedCard = null;
        }

        foreach (var entry in availableCards)
        {
            CreateSlot(entry.Key, entry.Value);
        }

        int targetSlotCount = Mathf.Max(
            minimumSlots,
            Mathf.CeilToInt(
                availableCards.Count / 5f
            ) * 5
        );

        while (spawnedSlots.Count < targetSlotCount)
        {
            CreateSlot(null, 0);
        }

        RefreshUI();
    }

    private void CreateSlot(ItemData card, int quantity)
    {
        MonsterCardSlotUI slot = Instantiate(
            cardSlotPrefab,
            cardContainer
        );

        slot.Setup(
            card,
            quantity,
            SelectCard
        );

        spawnedSlots.Add(slot);
    }

    private void SelectCard(ItemData card)
    {
        if (chamber.HasActiveJob || card == null)
            return;

        selectedCard = card;

        RefreshUI();
    }

    private void RefreshUI()
    {
        ItemData displayCard = chamber.HasActiveJob
            ? chamber.ActiveCard
            : selectedCard;

        UpdateSelectedCard(displayCard);

        UpdateMonsterPreview(displayCard);

        foreach (MonsterCardSlotUI slot in spawnedSlots)
        {
            slot.SetSelected(
                slot.Card == displayCard
            );

            slot.SetInteractable(
                !chamber.HasActiveJob
            );
        }

        UpdateProgress();
    }

    private void UpdateSelectedCard(ItemData card)
    {
        selectedCardImage.sprite = card != null
            ? card.icon
            : null;

        selectedCardImage.enabled =
            card != null && card.icon != null;
    }

    private void UpdateMonsterPreview(ItemData card)
    {
        bool hasMonster =
            card != null && card.monsterData != null;

        if (!hasMonster)
        {
            monsterImage.sprite = null;
            monsterImage.enabled = false;

            monsterPortrait.sprite = null;
            monsterPortrait.enabled = false;

            monsterNameText.text = "No Monster";
            monsterLevelText.text = "Lv. --";
            monsterRarityText.text = "---";

            monsterHPText.text = "--";
            monsterAttackText.text = "--";
            monsterDefenseText.text = "--";

            monsterReconstructionTimeText.text =
                "00:00:00";

            rarityBackground.color =
                new Color32(65, 50, 35, 255);

            return;
        }

        MonsterData data = card.monsterData;

        // Monster inside the chamber
        monsterImage.sprite = data.icon;
        monsterImage.enabled = data.icon != null;

        // Small monster portrait
        monsterPortrait.sprite = data.icon;
        monsterPortrait.enabled = data.icon != null;

        // Monster information
        monsterNameText.text = data.monsterName;

        monsterLevelText.text =
            "Lv. " + data.monsterLevel;

        monsterRarityText.text =
            data.rarity.ToString();

        rarityBackground.color =
            GetRarityColor(data.rarity);

        // Individual monster stats
        monsterHPText.text =
            data.maxHealth.ToString("0.##");

        monsterAttackText.text =
            data.damage.ToString("0.##");

        monsterDefenseText.text =
            data.defense.ToString("0.##");

        // Total reconstruction duration
        monsterReconstructionTimeText.text =
            FormatTime(
                Mathf.Max(1f, card.reconstructionTime)
            );
    }
    private Color GetRarityColor(MonsterRarity rarity)
    {
        switch (rarity)
        {
            case MonsterRarity.Common:
                return new Color32(88, 117, 46, 255);

            case MonsterRarity.Uncommon:
                return new Color32(38, 126, 101, 255);

            case MonsterRarity.Rare:
                return new Color32(38, 95, 167, 255);

            case MonsterRarity.Epic:
                return new Color32(129, 59, 169, 255);

            case MonsterRarity.Legendary:
                return new Color32(189, 119, 28, 255);

            case MonsterRarity.Mythical:
                return new Color32(163, 45, 64, 255);

            default:
                return Color.gray;
        }
    }

    private void UpdateProgress()
    {
        if (!chamber.HasActiveJob)
        {
            progressFill.fillAmount = 0f;

            percentageText.text = "0%";

            actionButtonText.text =
                "Start Reconstruction";

            bool canStart =
                selectedCard != null &&
                monsterCollection.HasSpace &&
                playerInventory.GetItemCount(
                    selectedCard
                ) > 0;

            actionButton.interactable = canStart;

            if (selectedCard == null)
            {
                statusText.text =
                    "Select a monster card";

                timerText.text = "--:--:--";
            }
            else
            {
                statusText.text =
                    monsterCollection.HasSpace
                    ? "Ready to reconstruct"
                    : "Monster collection is full!";

                timerText.text = FormatTime(
                    selectedCard.reconstructionTime
                );
            }

            return;
        }

        float progress = chamber.Progress;

        progressFill.fillAmount = progress;

        percentageText.text =
            Mathf.FloorToInt(progress * 100f) + "%";

        timerText.text = FormatTime(
            chamber.RemainingSeconds
        );

        if (chamber.IsReady)
        {
            statusText.text =
                monsterCollection.HasSpace
                ? "Reconstruction Complete!"
                : "Monster collection is full!";

            actionButtonText.text =
                "Collect Monster";

            actionButton.interactable =
                monsterCollection.HasSpace;

            progressFill.fillAmount = 1f;

            percentageText.text = "100%";
        }
        else
        {
            statusText.text = "Reconstructing...";

            actionButtonText.text =
                "Reconstructing...";

            actionButton.interactable = false;
        }
    }

    public void OnActionButtonPressed()
    {
        if (chamber.HasActiveJob)
        {
            if (chamber.IsReady &&
                chamber.CollectMonster())
            {
                selectedCard = null;

                RefreshCards();
            }

            return;
        }

        if (selectedCard == null)
            return;

        if (chamber.StartReconstruction(selectedCard))
        {
            selectedCard = null;

            RefreshUI();
        }
    }

    private string FormatTime(double seconds)
    {
        TimeSpan time = TimeSpan.FromSeconds(
            Math.Ceiling(Math.Max(0, seconds))
        );

        return string.Format(
            "{0:00}:{1:00}:{2:00}",
            (int)time.TotalHours,
            time.Minutes,
            time.Seconds
        );
    }
}
