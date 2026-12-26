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

        public List<long> cardExpirationTicks =
            new List<long>();

        public bool IsEmpty => itemData == null;
    }

    [Header("Inventory Settings")]
    [SerializeField] private int maxSlots = 40;
    [SerializeField] private int unlockedSlots = 20;

    [Header("Inventory Data")]
    [SerializeField] private List<InventorySlot> items = new List<InventorySlot>();

    public IReadOnlyList<InventorySlot> Items => items;
    public int UnlockedSlots => unlockedSlots;
    public MarketSaveData Market { get; private set; } = new MarketSaveData();
    public int MaxSlots => maxSlots;

    public event Action OnInventoryChanged;

    [Serializable]
    public class PendingMaterialReward
    {
        public ItemData itemData;
        public int quantity;
    }
    [Header("Tutorial Card Settings")]
    [SerializeField] private QuestData tutorialQuest;

    [SerializeField] private ItemData tutorialSlimeCard;

    [SerializeField] private int tutorialCardObjectiveIndex = 2;

    [SerializeField]
    [Min(1f)]
    private float tutorialCardLifetime = 600f;
    [Header("Card Conversion Settings")]

    [SerializeField]
    [Min(0.1f)]
    private float expirationCheckInterval = 1f;

    [SerializeField]
    private List<PendingMaterialReward> pendingMaterials =
        new List<PendingMaterialReward>();

    private float nextExpirationCheck;

    private bool isProcessingExpiration;

    private void Awake()
    {
        // Create inventory data for all available UI slots.
        while (items.Count < maxSlots)
            items.Add(new InventorySlot());

        if (items.Count > maxSlots)
            items.RemoveRange(maxSlots, items.Count - maxSlots);

        unlockedSlots = Mathf.Clamp(unlockedSlots, 0, maxSlots);
        InitializeCardTimers();
    }
    private void Update()
    {
        if (Time.unscaledTime < nextExpirationCheck)
            return;

        nextExpirationCheck =
            Time.unscaledTime +
            Mathf.Max(0.1f, expirationCheckInterval);

        ProcessExpiredCards();
    }

    private bool IsTutorialCard(ItemData item)
    {
        QuestManager manager = QuestManager.Instance;

        if (manager == null ||
            tutorialQuest == null ||
            tutorialSlimeCard == null ||
            manager.QuestCompleted ||
            manager.ActiveQuest != tutorialQuest ||
            item != tutorialSlimeCard)
        {
            return false;
        }

        int index = manager.CurrentObjectiveIndex;

        return index == tutorialCardObjectiveIndex - 1 ||
               index == tutorialCardObjectiveIndex;
    }

    public void GiveQuestMaterialReward(
      ItemData item,
      int quantity)
    {
        if (item == null ||
            quantity <= 0 ||
            (item.itemType != ItemType.Material &&
             item.itemType != ItemType.Consumable))
        {
            return;
        }

        QueueMaterialReward(item, quantity);

        ProcessExpiredCards();

        OnInventoryChanged?.Invoke();
    }

    public void ProcessExpiredCards()
    {
        if (isProcessingExpiration)
            return;

        isProcessingExpiration = true;

        bool inventoryChanged = false;

        try
        {
            for (int i = 0; i < unlockedSlots; i++)
            {
                InventorySlot slot = items[i];

                if (!CardExpirationSystem.IsMonsterCard(
                    slot.itemData))
                    continue;

                if (slot.cardExpirationTicks == null)
                    continue;

                while (slot.quantity > 0 &&
                       slot.cardExpirationTicks.Count > 0)
                {
                    long expirationTicks =
                        slot.cardExpirationTicks[0];

                    if (!CardExpirationSystem.IsExpired(
                        expirationTicks))
                        break;

                    ItemData expiredCard = slot.itemData;

                    MonsterData monsterData =
                        expiredCard.monsterData;

                    // Generate rewards for one expired card.
                    Dictionary<ItemData, int> rewards =
                        MonsterMaterialDropSystem
                        .GenerateMaterials(monsterData);

                    // Store rewards before removing the card.
                    foreach (var reward in rewards)
                    {
                        QueueMaterialReward(
                            reward.Key,
                            reward.Value
                        );
                    }

                    // Remove only the expired card.
                    RemoveFromSlot(slot, 1);

                    inventoryChanged = true;

                    Debug.Log(
                        expiredCard.itemName +
                        " expired and converted into materials."
                    );
                }
            }

            // Deliver rewards after processing all expired cards.
            DeliverPendingMaterials();

            if (inventoryChanged)
            {
                OnInventoryChanged?.Invoke();
            }
        }
        finally
        {
            isProcessingExpiration = false;
        }
    }

    private void QueueMaterialReward(
    ItemData item,
    int quantity)
    {
        if (item == null ||
      quantity <= 0 ||
      (item.itemType != ItemType.Material &&
       item.itemType != ItemType.Consumable))
        {
            return;
        }

        foreach (PendingMaterialReward reward
            in pendingMaterials)
        {
            if (reward.itemData == item)
            {
                reward.quantity += quantity;
                return;
            }
        }

        pendingMaterials.Add(
            new PendingMaterialReward
            {
                itemData = item,
                quantity = quantity
            }
        );
    }

    private int GetAvailableItemSpace(ItemData item)
    {
        if (item == null)
            return 0;

        int maxStack = item.stackable
            ? Mathf.Max(1, item.maxStack)
            : 1;

        int availableSpace = 0;

        for (int i = 0; i < unlockedSlots; i++)
        {
            InventorySlot slot = items[i];

            if (slot.IsEmpty)
            {
                availableSpace += maxStack;
            }
            else if (item.stackable &&
                     slot.itemData == item)
            {
                availableSpace += Mathf.Max(
                    0,
                    maxStack - slot.quantity
                );
            }
        }

        return availableSpace;
    }
    private void DeliverPendingMaterials()
    {
        for (int i = pendingMaterials.Count - 1;
             i >= 0;
             i--)
        {
            PendingMaterialReward reward =
                pendingMaterials[i];

            if (reward.itemData == null ||
                reward.quantity <= 0)
            {
                pendingMaterials.RemoveAt(i);
                continue;
            }

            int availableSpace =
                GetAvailableItemSpace(
                    reward.itemData
                );

            if (availableSpace <= 0)
                continue;

            int amountToAdd = Mathf.Min(
                availableSpace,
                reward.quantity
            );

            if (AddItem(
                reward.itemData,
                amountToAdd))
            {
                reward.quantity -= amountToAdd;

                Debug.Log(
                    "Card conversion reward: " +
                    amountToAdd + " x " +
                    reward.itemData.itemName
                );

                if (reward.quantity <= 0)
                {
                    pendingMaterials.RemoveAt(i);
                }
            }
        }
    }
    public void LoadSaveData(
    InventorySaveData data,
    ItemDatabase database)
    {
        if (data == null)
            return;
        Market = data.market ?? new MarketSaveData();
        Market.veins ??= new List<VeinTimer>();
        // Handle old saves without inventory data.
        if (data.unlockedSlots == 0 &&
            (data.slots == null || data.slots.Count == 0) &&
            (data.pendingMaterials == null ||
             data.pendingMaterials.Count == 0))
        {
            Debug.LogWarning(
                "Old inventory save detected. " +
                "Keeping default inventory settings."
            );

            OnInventoryChanged?.Invoke();

            return;
        }
        if (data.unlockedSlots < 0 ||
            data.unlockedSlots > maxSlots)
        {
            throw new Exception(
                "Invalid unlocked inventory slots."
            );
        }

        if (data.slots == null ||
            data.pendingMaterials == null)
        {
            throw new Exception(
                "Inventory save data is incomplete."
            );
        }

        // Prepare restored inventory before replacing
        // the current inventory.
        List<InventorySlot> restoredItems =
            new List<InventorySlot>();

        for (int i = 0; i < maxSlots; i++)
        {
            restoredItems.Add(new InventorySlot());
        }

        HashSet<int> usedSlots =
            new HashSet<int>();

        foreach (InventorySlotSaveData savedSlot
            in data.slots)
        {
            if (savedSlot == null ||
                savedSlot.slotIndex < 0 ||
                savedSlot.slotIndex >= data.unlockedSlots ||
                savedSlot.quantity <= 0)
            {
                throw new Exception(
                    "Invalid saved inventory slot."
                );
            }

            if (!usedSlots.Add(savedSlot.slotIndex))
            {
                throw new Exception(
                    "Duplicate saved inventory slot."
                );
            }

            ItemData item =
                database.GetItem(savedSlot.itemID);

            if (item == null)
            {
                throw new Exception(
                    "Saved item not found: " +
                    savedSlot.itemID
                );
            }

            int maxStack = item.stackable
                ? Mathf.Max(1, item.maxStack)
                : 1;

            if (savedSlot.quantity > maxStack)
            {
                throw new Exception(
                    "Invalid saved stack: " +
                    savedSlot.itemID
                );
            }

            InventorySlot slot =
                restoredItems[savedSlot.slotIndex];

            slot.itemData = item;
            slot.quantity = savedSlot.quantity;

            slot.cardExpirationTicks =
                savedSlot.cardExpirationTicks != null
                ? new List<long>(
                    savedSlot.cardExpirationTicks)
                : new List<long>();

            if (CardExpirationSystem.IsMonsterCard(item))
            {
                if (slot.cardExpirationTicks.Count !=
                    slot.quantity)
                {
                    throw new Exception(
                        "Missing card expiration data: " +
                        savedSlot.itemID
                    );
                }

                foreach (long ticks
                    in slot.cardExpirationTicks)
                {
                    if (ticks <= 0 ||
                        ticks > DateTime.MaxValue.Ticks)
                    {
                        throw new Exception(
                            "Invalid card expiration time."
                        );
                    }
                }

                slot.cardExpirationTicks.Sort();
            }
            else
            {
                slot.cardExpirationTicks.Clear();
            }
        }

        // Restore pending conversion rewards.
        List<PendingMaterialReward> restoredRewards =
            new List<PendingMaterialReward>();

        foreach (PendingMaterialSaveData savedReward
            in data.pendingMaterials)
        {
            if (savedReward == null ||
                savedReward.quantity <= 0)
            {
                throw new Exception(
                    "Invalid pending material reward."
                );
            }

            ItemData item =
                database.GetItem(savedReward.itemID);

            if (item == null ||
                (item.itemType != ItemType.Material &&
                 item.itemType != ItemType.Consumable))
            {
                throw new Exception(
                    "Saved reward item not found or invalid: " +
                    savedReward.itemID
                );
            }

            restoredRewards.Add(
                new PendingMaterialReward
                {
                    itemData = item,
                    quantity = savedReward.quantity
                }
            );
        }

        // Apply only after successful validation.
        items = restoredItems;

        unlockedSlots = data.unlockedSlots;

        pendingMaterials = restoredRewards;

        // Process cards that expired offline.
        ProcessExpiredCards();

        // Refresh inventory UI.
        OnInventoryChanged?.Invoke();

        Debug.Log("Inventory loaded successfully.");
    }

    public bool TryConsumeEvolutionMaterials(
        EvolutionMaterialRequirement[] requirements)
    {
        if (requirements == null ||
            requirements.Length == 0)
            return false;

        Dictionary<ItemData, int> requiredItems =
            new Dictionary<ItemData, int>();

        // Collect all requirements.
        foreach (EvolutionMaterialRequirement requirement
                 in requirements)
        {
            if (requirement == null ||
                requirement.item == null ||
                requirement.quantity <= 0 ||
                requirement.item.itemType != ItemType.Material)
                return false;

            if (requiredItems.ContainsKey(requirement.item))
            {
                if (requiredItems[requirement.item] >
                    int.MaxValue - requirement.quantity)
                    return false;

                requiredItems[requirement.item] +=
                    requirement.quantity;
            }
            else
            {
                requiredItems.Add(
                    requirement.item,
                    requirement.quantity
                );
            }
        }

        // Validate everything before removing anything.
        foreach (var requirement in requiredItems)
        {
            if (GetItemCount(requirement.Key) <
                requirement.Value)
                return false;
        }

        // Consume materials across inventory stacks.
        foreach (var requirement in requiredItems)
        {
            int remaining = requirement.Value;

            for (int i = 0;
                 i < unlockedSlots && remaining > 0;
                 i++)
            {
                InventorySlot slot = items[i];

                if (slot.itemData != requirement.Key)
                    continue;

                int removeAmount = Mathf.Min(
                    remaining,
                    slot.quantity
                );

                RemoveFromSlot(slot, removeAmount);

                remaining -= removeAmount;
            }
        }

        OnInventoryChanged?.Invoke();

        return true;
    }

    public InventorySaveData CaptureSaveData(
    ItemDatabase database)
    {
        InventorySaveData data =
            new InventorySaveData();

        data.unlockedSlots = unlockedSlots;
        data.market = Market;

        // Save occupied inventory slots.
        for (int i = 0; i < items.Count; i++)
        {
            InventorySlot slot = items[i];

            if (slot == null ||
                slot.IsEmpty ||
                slot.quantity <= 0)
                continue;

            InventorySlotSaveData slotData =
                new InventorySlotSaveData
                {
                    slotIndex = i,

                    itemID = database.GetItemID(
                        slot.itemData
                    ),

                    quantity = slot.quantity,

                    cardExpirationTicks =
                        slot.cardExpirationTicks != null
                        ? new List<long>(
                            slot.cardExpirationTicks)
                        : new List<long>()
                };

            data.slots.Add(slotData);
        }

        // Save undelivered material rewards.
        foreach (PendingMaterialReward reward
            in pendingMaterials)
        {
            if (reward.itemData == null ||
                reward.quantity <= 0)
                continue;

            data.pendingMaterials.Add(
                new PendingMaterialSaveData
                {
                    itemID = database.GetItemID(
                        reward.itemData
                    ),

                    quantity = reward.quantity
                }
            );
        }

        return data;
    }
    private void InitializeCardTimers()
    {
        foreach (InventorySlot slot in items)
        {
            if (slot.cardExpirationTicks == null)
            {
                slot.cardExpirationTicks =
                    new List<long>();
            }

            if (!CardExpirationSystem.IsMonsterCard(
                slot.itemData))
            {
                slot.cardExpirationTicks.Clear();
                continue;
            }

            while (slot.cardExpirationTicks.Count >
                   slot.quantity)
            {
                slot.cardExpirationTicks.RemoveAt(
                    slot.cardExpirationTicks.Count - 1
                );
            }

            while (slot.cardExpirationTicks.Count <
                   slot.quantity)
            {
                slot.cardExpirationTicks.Add(
                    CardExpirationSystem.CreateExpirationTime(
                        slot.itemData
                    )
                );
            }

            slot.cardExpirationTicks.Sort();
        }
    }

    public bool AddItem(
     ItemData item,
     int amount,
     long expirationTicks = 0)
    {
        if (item == null || amount <= 0)
            return false;

        bool isCard =
            CardExpirationSystem.IsMonsterCard(item);

        if (isCard)
        {
            // Cards added directly to inventory receive
            // a new lifetime if no timestamp was supplied.
            if (expirationTicks <= 0)
            {
                expirationTicks =
                    CardExpirationSystem.CreateExpirationTime(
                        item
                    );
            }

            if (CardExpirationSystem.IsExpired(
       expirationTicks))
            {
                return false;
            }


            // Extend the tutorial card's lifetime.
            if (IsTutorialCard(item))
            {
                long tutorialExpiration = DateTime.UtcNow
                    .AddSeconds(tutorialCardLifetime).Ticks;

                expirationTicks = Math.Max(
                    expirationTicks,
                    tutorialExpiration
                );

                Debug.Log(
                    "[TUTORIAL EXPIRATION] " +
                    CardExpirationSystem.GetRemainingSeconds(
                        expirationTicks
                    ) + " seconds"
                );
            }
        }

        int maxStack = item.stackable
            ? Mathf.Max(1, item.maxStack)
            : 1;

        int remaining = amount;

        // Calculate available stack space.
        if (item.stackable)
        {
            for (int i = 0; i < unlockedSlots; i++)
            {
                InventorySlot slot = items[i];

                if (slot.itemData != item)
                    continue;

                int space = Mathf.Max(
                    0, maxStack - slot.quantity
                );

                remaining -= Mathf.Min(
                    remaining, space
                );

                if (remaining <= 0)
                    break;
            }
        }

        int requiredSlots = Mathf.CeilToInt(
            (float)remaining / maxStack
        );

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

        remaining = amount;

        // Fill existing stacks.
        if (item.stackable)
        {
            for (int i = 0;
                 i < unlockedSlots && remaining > 0;
                 i++)
            {
                InventorySlot slot = items[i];

                if (slot.itemData != item)
                    continue;

                int space = Mathf.Max(
                    0, maxStack - slot.quantity
                );

                int addAmount = Mathf.Min(
                    remaining, space
                );

                if (addAmount <= 0)
                    continue;

                slot.quantity += addAmount;

                AddCardTimers(
                    slot,
                    item,
                    addAmount,
                    expirationTicks
                );

                remaining -= addAmount;
            }
        }

        // Fill empty slots.
        for (int i = 0;
             i < unlockedSlots && remaining > 0;
             i++)
        {
            InventorySlot slot = items[i];

            if (!slot.IsEmpty)
                continue;

            int addAmount = Mathf.Min(
                remaining, maxStack
            );

            slot.itemData = item;
            slot.quantity = addAmount;

            slot.cardExpirationTicks.Clear();

            AddCardTimers(
                slot,
                item,
                addAmount,
                expirationTicks
            );

            remaining -= addAmount;
        }

        OnInventoryChanged?.Invoke();

        AudioManager.Instance?.PlaySound(isCard ? SoundType.CardPickup : SoundType.ItemPickup);
        Debug.Log(
            "Added " + amount + " x " + item.itemName
        );

        return true;
    }
    private void AddCardTimers(
    InventorySlot slot,
    ItemData item,
    int amount,
    long expirationTicks)
    {
        if (!CardExpirationSystem.IsMonsterCard(item))
            return;

        if (slot.cardExpirationTicks == null)
        {
            slot.cardExpirationTicks =
                new List<long>();
        }

        for (int i = 0; i < amount; i++)
        {
            slot.cardExpirationTicks.Add(
                expirationTicks
            );
        }

        // Earliest expiration comes first.
        slot.cardExpirationTicks.Sort();
        Debug.Log(
    "[STORED CARD EXPIRATION] " +
    CardExpirationSystem.GetRemainingSeconds(
        slot.cardExpirationTicks[0]
    ) + " seconds"
);
    }
    // Bond lives on each owned beast. Keep the saved base stats unchanged.
    public static float BondFactor(int points) => 1f + Mathf.Clamp(points - 20, 0, 80) * .0025f;

    public sealed class Recipe
    {
        public readonly ItemData output, first, second;
        public readonly int count, extra, bond;

        public Recipe(ItemDatabase db, string product, string a, int amount, string b = null, int more = 0, int gain = 0)
        {
            output = db.GetItem(product);
            first = db.GetItem(a);
            second = db.GetItem(b);
            count = amount;
            extra = more;
            bond = gain;
        }
        public bool Valid => output && output.itemType == ItemType.Consumable &&
            first && first.itemType == ItemType.Material && count > 0 &&
            (extra == 0 || (extra > 0 && second && first != second && second.itemType == ItemType.Material));
    }

    Recipe[] recipes;
    public IReadOnlyList<Recipe> Recipes
    {
        get
        {
            if (recipes == null)
            {
                var db = Resources.Load<ItemDatabase>("SaveSystem/ItemDatabase");
                const string gel = "Slime_Gel_Skill", essence = "Slime_Essense_Skill";
                recipes = new Recipe[] {
                    new Recipe(db, "Small_Healt_postion_Item", gel, 2),
                    new Recipe(db, "tonic_verdant", gel, 3, "ore_frost_quartz", 1),
                    new Recipe(db, "elixir_ruby", essence, 2, "ore_star_amethyst", 1),
                    new Recipe(db, "food_paw_biscuit", gel, 1, "ore_copper_ore", 1, 5),
                    new Recipe(db, "food_starlight_jelly", essence, 1, "ore_star_amethyst", 1, 15)
                };
            }
            return recipes;
        }
    }

    public string CraftOne(int index)
    {
        if (index < 0 || index >= Recipes.Count || !Recipes[index].Valid)
            return "Recipe unavailable";
        Recipe recipe = Recipes[index];
        // Reserve ingredients first so a full pack can reuse a newly emptied slot.
        int a = recipe.count, b = recipe.extra, free = -1, stack = -1;
        int[] take = new int[unlockedSlots];
        for (int i = 0; i < unlockedSlots; i++)
        {
            var slot = items[i];
            if (slot.itemData == recipe.first)
            {
                take[i] = Mathf.Min(a, slot.quantity);
                a -= take[i];
            }
            else if (recipe.second && slot.itemData == recipe.second)
            {
                take[i] = Mathf.Min(b, slot.quantity);
                b -= take[i];
            }
            if (free < 0 && (slot.IsEmpty || (take[i] > 0 && slot.quantity == take[i]))) free = i;
            if (stack < 0 && slot.itemData == recipe.output && recipe.output.stackable &&
                slot.quantity < recipe.output.maxStack) stack = i;
        }
        if (a > 0 || b > 0) return "Gather the missing ingredients first";
        int dest = stack >= 0 ? stack : free;
        if (dest < 0) return "Pack full. Free a slot first.";
        for (int i = 0; i < unlockedSlots; i++)
            if (take[i] > 0) RemoveFromSlot(items[i], take[i]);
        var target = items[dest];
        target.itemData = recipe.output;
        target.quantity = stack >= 0 ? target.quantity + 1 : 1;
        target.cardExpirationTicks.Clear();
        OnInventoryChanged?.Invoke();
        AudioManager.Instance?.PlaySound(SoundType.ItemPickup);
        return "Crafted  " + recipe.output.itemName + "   +1";
    }

    public string FeedBeast(int index, OwnedMonster beast, MonsterSummoner summoner)
    {
        if (index < 0 || index >= Recipes.Count || !Recipes[index].Valid || Recipes[index].bond <= 0)
            return "Choose a treat";
        var companion = summoner ? summoner.GetCompanion(beast) : null;
        if (!companion || !companion.isActiveAndEnabled || beast == null || beast.isDead || beast.currentHealth <= 0)
            return "Summon this beast first";
        if (companion.IsEvolving) return "Wait until evolution finishes";
        if (beast.favorability >= 100) return "Bond is already at its maximum";
        var food = Recipes[index];
        int before = beast.favorability;
        beast.favorability = Mathf.Min(100, before + food.bond);
        // RemoveItem signals the save manager, which must see the updated bond.
        if (!RemoveItem(food.output, 1))
        {
            beast.favorability = before;
            return "Craft " + food.output.itemName + " first";
        }
        return "Bond  +" + (beast.favorability - before) + "    " + beast.favorability + " / 100";
    }

    public int GetItemCount(ItemData item)
    {
        if (item == null)
            return 0;

        int total = 0;

        for (int i = 0; i < unlockedSlots; i++)
        {
            if (items[i].itemData == item)
            {
                total += items[i].quantity;
            }
        }

        return total;
    }

    public bool RemoveItem(ItemData item, int amount)
    {
        if (item == null || amount <= 0)
            return false;

        if (GetItemCount(item) < amount)
            return false;

        // Monster cards: remove earliest-expiring
        // cards first, across all inventory stacks.
        if (CardExpirationSystem.IsMonsterCard(item))
        {
            for (int n = 0; n < amount; n++)
            {
                int selectedIndex = -1;
                long earliestTicks = long.MaxValue;

                for (int i = 0; i < unlockedSlots; i++)
                {
                    InventorySlot slot = items[i];

                    if (slot.itemData != item ||
                        slot.quantity <= 0 ||
                        slot.cardExpirationTicks.Count == 0)
                        continue;

                    long ticks =
                        slot.cardExpirationTicks[0];

                    if (ticks < earliestTicks)
                    {
                        earliestTicks = ticks;
                        selectedIndex = i;
                    }
                }

                if (selectedIndex < 0)
                {
                    Debug.LogError(
                        "Monster card timer data is missing."
                    );

                    OnInventoryChanged?.Invoke();
                    return false;
                }

                RemoveFromSlot(
                    items[selectedIndex], 1
                );
            }

            OnInventoryChanged?.Invoke();
            return true;
        }

        // Normal item removal.
        int remaining = amount;

        for (int i = 0;
             i < unlockedSlots && remaining > 0;
             i++)
        {
            InventorySlot slot = items[i];

            if (slot.itemData != item)
                continue;

            int removeAmount = Mathf.Min(
                remaining, slot.quantity
            );

            RemoveFromSlot(slot, removeAmount);

            remaining -= removeAmount;
        }

        OnInventoryChanged?.Invoke();

        return true;
    }

    public bool RemoveItemAt(
     int index,
     int amount = 1)
    {
        if (index < 0 ||
            index >= unlockedSlots ||
            index >= items.Count ||
            amount <= 0)
            return false;

        InventorySlot slot = items[index];

        if (slot.IsEmpty ||
            slot.quantity < amount)
            return false;

        if (CardExpirationSystem.IsMonsterCard(
            slot.itemData) &&
            slot.cardExpirationTicks.Count < amount)
        {
            Debug.LogError(
                "Monster card timer data is missing."
            );

            return false;
        }

        RemoveFromSlot(slot, amount);

        OnInventoryChanged?.Invoke();

        return true;
    }
    private void RemoveFromSlot(
    InventorySlot slot,
    int amount)
    {
        if (CardExpirationSystem.IsMonsterCard(
            slot.itemData))
        {
            int removeTimers = Mathf.Min(
                amount,
                slot.cardExpirationTicks.Count
            );

            slot.cardExpirationTicks.RemoveRange(
                0, removeTimers
            );
        }

        slot.quantity -= amount;

        if (slot.quantity <= 0)
        {
            slot.itemData = null;
            slot.quantity = 0;
            slot.cardExpirationTicks.Clear();
        }
    }
    public bool UnlockSlot(int amount = 1)
    {
        if (unlockedSlots + amount > maxSlots)
            return false;

        unlockedSlots += amount;

        OnInventoryChanged?.Invoke();

        return true;
    }

    public long GetNextCardExpiration(int slotIndex)
    {
        if (slotIndex < 0 ||
            slotIndex >= unlockedSlots ||
            slotIndex >= items.Count)
            return 0;

        InventorySlot slot = items[slotIndex];

        if (!CardExpirationSystem.IsMonsterCard(
            slot.itemData))
            return 0;

        if (slot.cardExpirationTicks == null ||
            slot.cardExpirationTicks.Count == 0)
            return 0;

        return slot.cardExpirationTicks[0];
    }

    public string GetCardRemainingTime(int slotIndex)
    {
        long ticks =
            GetNextCardExpiration(slotIndex);

        if (ticks <= 0)
            return "";

        return CardExpirationSystem.GetFormattedTime(
            ticks
        );
    }

}