
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MonsterCollectionUI : MonoBehaviour
{
    [Header("Player Systems")]
    [SerializeField] private MonsterCollection monsterCollection;
    [SerializeField] private MonsterParty monsterParty;

    [Header("Owned Monster List")]
    [SerializeField] private Transform slotContainer;
    [SerializeField] private MonsterSlotUI slotPrefab;
    [SerializeField] private TMP_Text capacityText;
    [SerializeField] private TMP_InputField searchInput;

    [Header("Monster Preview")]
    [SerializeField] private Image monsterDisplayImage;
    [SerializeField] private Image monsterPortrait;
    [SerializeField] private TMP_Text monsterNameText;
    [SerializeField] private TMP_Text monsterRarityText;
    [SerializeField] private Image[] starImages;
    [SerializeField] private Sprite filledStar;
    [SerializeField] private Sprite emptyStar;

    [Header("Dynamic Monster Header")]
    [SerializeField] private Image monsterElementImage;
    [SerializeField] private Image monsterRankImage;

    [Header("Monster Background")]
    [SerializeField] private Image monsterBackgroundImage;
    [SerializeField] private Sprite defaultBackground;

    [System.Serializable]
    public class ElementIconEntry
    {
        public MonsterElement element;
        public Sprite icon;
    }

    [System.Serializable]
    public class RankIconEntry
    {
        public string rank;
        public Sprite icon;
    }

    [Header("Element Icons")]
    [SerializeField] private ElementIconEntry[] elementIcons;

    [Header("Rank Icons")]
    [SerializeField] private RankIconEntry[] rankIcons;

    [Header("Level Information")]
[SerializeField] private TMP_Text monsterLevelText;
[SerializeField] private TMP_Text experienceText;
[SerializeField] private Image experienceFill;

    [Header("Monster Stats")]
    [SerializeField] private TMP_Text hpText;
    [SerializeField] private TMP_Text attackText;
    [SerializeField] private TMP_Text defenseText;
    [SerializeField] private TMP_Text speedText;
    [SerializeField] private TMP_Text criticalText;
    [SerializeField] private TMP_Text elementText;
    [SerializeField] private TMP_Text typeText;
    [SerializeField] private TMP_Text growthText;
    [SerializeField] private TMP_Text favorabilityText;
    [SerializeField] private TMP_Text descriptionText;

    [Header("Additional Information")]
    [SerializeField] private TMP_Text skillsText;
    [SerializeField] private TMP_Text feelingText;
    [SerializeField] private TMP_Text loreText;

    [Header("Monster Skill UI")]
    [SerializeField] private MonsterSkillUI monsterSkillUI;

    [Header("Navigation Panels")]
    [SerializeField] private GameObject infoPanel;
    [SerializeField] private GameObject skillsPanel;
    [SerializeField] private GameObject bondPanel;
    [SerializeField] private GameObject lorePanel;

    [Header("Party Setup")]
    [SerializeField] private PartySlotUI[] partySlots;
    [SerializeField] private TMP_Text partyCountText;
    [SerializeField] private TMP_Text changePartyButtonText;
    [SerializeField] private TMP_Text partyInstructionText;

    private readonly List<MonsterSlotUI> spawnedSlots =
        new List<MonsterSlotUI>();

    private OwnedMonster selectedMonster;

    private int currentCategory = 0;
    private int sortMode = 0;

    private bool editingParty;
    private bool initialized;

    private string searchQuery = "";

    public OwnedMonster SelectedMonster =>
        selectedMonster;

    
    private void OnEnable()
    {
        if (monsterCollection == null ||
            monsterParty == null)
        {
            Debug.LogError(
                "Monster Collection or Monster Party is missing!");

            return;
        }

        if (!initialized)
        {
            InitializePartySlots();
            initialized = true;
        }

        editingParty = false;
        currentCategory = 0;
        searchQuery = "";

        if (searchInput != null)
        {
            searchInput.SetTextWithoutNotify("");
            searchInput.onValueChanged.AddListener(SearchMonsters);
        }

        monsterCollection.OnCollectionChanged +=
            RefreshCollection;

        monsterParty.OnPartyChanged += RefreshParty;

        ConnectPackPages();
        ShowTab(0);

        RefreshCollection();
    }

    private void OnDisable()
    {
        if (packBag) packBag.OnInventoryChanged -= RefreshPackPages;
        if (packSummons) packSummons.OnSummonChanged -= RefreshPackPages;
        if (monsterCollection != null)
        {
            monsterCollection.OnCollectionChanged -=
                RefreshCollection;
        }

        if (monsterParty != null)
        {
            monsterParty.OnPartyChanged -= RefreshParty;
        }

        if (searchInput != null)
        {
            searchInput.onValueChanged.RemoveListener(
                SearchMonsters);
        }

        editingParty = false;
    }

    private void InitializePartySlots()
    {
        for (int i = 0; i < partySlots.Length; i++)
        {
            if (partySlots[i] == null)
                continue;

            partySlots[i].Initialize(
                i,
                OnPartySlotPressed,
                RemovePartyMonster
            );
        }
    }

    public void RefreshCollection()
    {
        string previousID = selectedMonster != null
            ? selectedMonster.uniqueID
            : null;

        ClearSlots();

        selectedMonster = null;

        List<OwnedMonster> visibleMonsters =
            new List<OwnedMonster>();

        foreach (OwnedMonster monster
                 in monsterCollection.OwnedMonsters)
        {
            if (monster == null ||
                monster.monsterData == null)
                continue;

            if (!MatchesCategory(monster))
                continue;

            if (!MatchesSearch(monster))
                continue;

            visibleMonsters.Add(monster);
        }

        SortMonsters(visibleMonsters);

        foreach (OwnedMonster monster in visibleMonsters)
        {
            MonsterSlotUI slot = Instantiate(
                slotPrefab,
                slotContainer
            );

            slot.Setup(monster, SelectMonster);

            slot.SetInParty(
                monsterParty.IsEquipped(monster)
            );

            spawnedSlots.Add(slot);

            if (monster.uniqueID == previousID)
                selectedMonster = monster;
        }

        if (selectedMonster == null &&
            spawnedSlots.Count > 0)
        {
            selectedMonster = spawnedSlots[0].Monster;
        }

        SetText(
            capacityText,
            monsterCollection.OwnedMonsters.Count
            + " / " +
            monsterCollection.MaxMonsters
        );

        RefreshSelection();
        RefreshParty();
    }
    private Sprite GetElementIcon(MonsterElement element)
    {
        if (elementIcons == null)
            return null;

        foreach (var entry in elementIcons)
        {
            if (entry != null && entry.element == element)
                return entry.icon;
        }

        return null;
    }

    private Sprite GetRankIcon(string rank)
    {
        if (rankIcons == null)
            return null;

        foreach (var entry in rankIcons)
        {
            if (entry != null &&
                string.Equals(
                    entry.rank,
                    rank,
                    System.StringComparison.OrdinalIgnoreCase))
            {
                return entry.icon;
            }
        }

        return null;
    }

    private void UpdateMonsterHeader(MonsterData data)
    {
        SetImage(
            monsterElementImage,
            GetElementIcon(data.element)
        );

        SetImage(
            monsterRankImage,
            GetRankIcon(data.rarity.ToString())
        );

        UpdateStars(selectedMonster.stars);

        if (monsterBackgroundImage != null)
        {
            Sprite background = data.displayBackground != null
                ? data.displayBackground
                : defaultBackground;

            monsterBackgroundImage.sprite = background;
            monsterBackgroundImage.enabled = background != null;
            monsterBackgroundImage.preserveAspect = false;
        }
    }
    private void ClearSlots()
    {
        foreach (MonsterSlotUI slot in spawnedSlots)
        {
            if (slot != null)
            {
                slot.gameObject.SetActive(false);
                Destroy(slot.gameObject);
            }
        }

        spawnedSlots.Clear();
    }

    public void SelectMonster(OwnedMonster monster)
    {
        selectedMonster = monster;

        RefreshSelection();
    }

    private void RefreshSelection()
    {
        foreach (MonsterSlotUI slot in spawnedSlots)
        {
            slot.SetSelected(
                slot.Monster == selectedMonster
            );
        }

        UpdateMonsterInformation();
        RefreshPackPages();

        if (monsterSkillUI != null)
        {
            monsterSkillUI.SetMonster(
                selectedMonster
            );
        }
    }
    private void UpdateMonsterInformation()
    {
        if (selectedMonster == null)
        {
            ClearInformation();
            return;
        }

        MonsterData data = selectedMonster.monsterData;

        SetText(
            monsterNameText,
            GetMonsterName(selectedMonster)
        );

        SetText(
            monsterRarityText,
            data.rarity.ToString()
        );

        Sprite display = data.displaySprite != null
            ? data.displaySprite
            : data.icon;

        SetImage(monsterDisplayImage, display);
        SetImage(monsterPortrait, data.icon);

        SetText(
            monsterLevelText,
            "Lv. " + selectedMonster.level +
            " / " + data.maxLevel
        );

        UpdateMonsterExperience();

        SetText(
    hpText,
    Mathf.CeilToInt(selectedMonster.currentHealth)
    + " / " +
    Mathf.CeilToInt(selectedMonster.maxHealth)
    );

        SetText(
            attackText,
            (selectedMonster.attack * PlayerInventory.BondFactor(selectedMonster.favorability)).ToString("0")
        );

        SetText(
            defenseText,
            (selectedMonster.defense * PlayerInventory.BondFactor(selectedMonster.favorability)).ToString("0")
        );

        SetText(
            speedText,
            selectedMonster.speed.ToString("0")
        );

        SetText(
            criticalText,
            selectedMonster.criticalChance.ToString("0.#") + "%"
        );

        SetText(
            growthText,
            selectedMonster.growthRank
        );
        SetText(elementText, data.element.ToString());
        SetText(typeText, data.monsterType);
      

        SetText(
            favorabilityText,
            selectedMonster.favorability + "/100"
        );

        SetText(descriptionText, data.description);
        SetText(loreText, data.description);

        

        SetText(
            feelingText,
            GetFeeling(selectedMonster.favorability)
        );

        UpdateMonsterHeader(data);
    }

    private void UpdateMonsterExperience()
    {
        if (selectedMonster == null)
            return;

        bool maxLevel =
            selectedMonster.level >=
            selectedMonster.monsterData.maxLevel;

        int requiredXP = Mathf.Max(
            1,
            selectedMonster.RequiredExperience
        );

        float progress = maxLevel
            ? 1f
            : Mathf.Clamp01(
                (float)selectedMonster.experience /
                requiredXP
            );

        if (experienceText != null)
        {
            experienceText.text = maxLevel
                ? "MAX LEVEL"
                : selectedMonster.experience +
                  " / " + requiredXP;
        }

        if (experienceFill != null)
        {
            experienceFill.fillAmount = progress;
        }
    }
    private string GetMonsterName(OwnedMonster monster)
    {
        return string.IsNullOrEmpty(monster.nickname)
            ? monster.monsterData.monsterName
            : monster.nickname;
    }

    private string GetFeeling(int value)
    {
        if (value >= 80)
            return "Devoted";

        if (value >= 50)
            return "Happy";

        if (value >= 20)
            return "Friendly";

        if (value >= 0)
            return "Neutral";

        return "Unhappy";
    }

    private void UpdateStars(int amount)
    {
        if (starImages == null)
            return;

        for (int i = 0; i < starImages.Length; i++)
        {
            if (starImages[i] == null)
                continue;

            starImages[i].sprite =
                i < amount ? filledStar : emptyStar;
        }
    }

    private void ClearInformation()
    {
        SetText(monsterNameText, "No Monster");
        SetText(monsterRarityText, "--");
        SetText(monsterLevelText, "--");
        SetText(experienceText, "--");

        SetText(hpText, "--");
        SetText(attackText, "--");
        SetText(defenseText, "--");
        SetText(speedText, "--");
        SetText(criticalText, "--");
        SetText(elementText, "--");
        SetText(typeText, "--");
        SetText(growthText, "--");
        SetText(favorabilityText, "--");

        SetText(skillsText, "--");
        SetText(feelingText, "--");
        SetText(loreText, "--");
        SetImage(monsterElementImage, null);
        SetImage(monsterRankImage, null);

        if (monsterBackgroundImage != null)
        {
            monsterBackgroundImage.sprite = defaultBackground;
            monsterBackgroundImage.enabled = defaultBackground != null;
        }
        SetText(
            descriptionText,
            "No monster available."
        );

        SetImage(monsterDisplayImage, null);
        SetImage(monsterPortrait, null);

        if (experienceFill != null)
            experienceFill.fillAmount = 0;


        if (experienceFill != null)
            experienceFill.fillAmount = 0f;
        UpdateStars(0);
    }

    // CATEGORY FILTERING

    public void SetCategory(int category)
    {
        currentCategory = Mathf.Clamp(category, 0, 7);

        RefreshCollection();
    }

    private bool MatchesCategory(OwnedMonster monster)
    {
        if (currentCategory == 0)
            return true;

        return monster.monsterData.element ==
            (MonsterElement)(currentCategory - 1);
    }

    // SEARCH AND SORTING

    public void SearchMonsters(string query)
    {
        searchQuery = query.Trim();

        RefreshCollection();
    }

    private bool MatchesSearch(OwnedMonster monster)
    {
        if (string.IsNullOrEmpty(searchQuery))
            return true;

        return GetMonsterName(monster).IndexOf(
            searchQuery,
            System.StringComparison.OrdinalIgnoreCase
        ) >= 0;
    }

    public void SetSortMode(int mode)
    {
        sortMode = mode;

        RefreshCollection();
    }

    private void SortMonsters(List<OwnedMonster> monsters)
    {
        switch (sortMode)
        {
            case 1:
                monsters.Sort((a, b) =>
                    b.monsterData.rarity.CompareTo(
                        a.monsterData.rarity));
                break;

            case 2:
                monsters.Sort((a, b) =>
                    b.level.CompareTo(a.level));
                break;

            case 3:
                monsters.Sort((a, b) =>
                    string.Compare(
                        GetMonsterName(a),
                        GetMonsterName(b),
                        System.StringComparison.OrdinalIgnoreCase));
                break;
        }
    }

    // PREVIOUS AND NEXT MONSTER

    public void NextMonster()
    {
        ChangeSelectedMonster(1);
    }

    public void PreviousMonster()
    {
        ChangeSelectedMonster(-1);
    }

    private void ChangeSelectedMonster(int direction)
    {
        if (spawnedSlots.Count == 0)
            return;

        int index = spawnedSlots.FindIndex(
            slot => slot.Monster == selectedMonster
        );

        if (index < 0)
            index = 0;
        else
            index = (index + direction + spawnedSlots.Count)
                % spawnedSlots.Count;

        SelectMonster(spawnedSlots[index].Monster);
    }

    // PARTY MANAGEMENT

    public void TogglePartyEditing()
    {
        editingParty = !editingParty;

        RefreshParty();
    }

    public void OnPartySlotPressed(int index)
    {
        if (!editingParty ||
            selectedMonster == null)
            return;

        monsterParty.EquipMonster(
            selectedMonster,
            index
        );
    }

    public void RemovePartyMonster(int index)
    {
        if (!editingParty)
            return;

        monsterParty.RemoveMonster(index);
    }

    private void RefreshParty()
    {
        for (int i = 0; i < partySlots.Length; i++)
        {
            if (partySlots[i] == null)
                continue;

            partySlots[i].Refresh(
                monsterParty.GetMonster(i),
                editingParty
            );
        }

        foreach (MonsterSlotUI slot in spawnedSlots)
        {
            slot.SetInParty(
                monsterParty.IsEquipped(slot.Monster)
            );
        }

        SetText(
            partyCountText,
            "Current Party (" +
            monsterParty.PartyCount + " / 3)"
        );

        SetText(
            changePartyButtonText,
            editingParty ? "Done" : "Change Party"
        );

        // Some layouts share the heading between the count and edit instructions.
        if (editingParty || partyInstructionText != partyCountText)
            SetText(partyInstructionText, editingParty ? "Choose a monster, then a slot" : "");
    }

    [Header("Pack bond and lore")]
    [SerializeField] private TMP_Text bondName, bondScore, bondPower, bondHint;
    [SerializeField] private TMP_Text biscuitStock, jellyStock, loreName, loreType;
    [SerializeField] private Image bondFill, lorePortrait;
    [SerializeField] private Button biscuitFeed, jellyFeed;
    private PlayerInventory packBag;
    private MonsterSummoner packSummons;

    private void ConnectPackPages()
    {
        packBag = FindFirstObjectByType<PlayerInventory>();
        packSummons = FindFirstObjectByType<MonsterSummoner>();
        if (packBag) packBag.OnInventoryChanged += RefreshPackPages;
        if (packSummons) packSummons.OnSummonChanged += RefreshPackPages;
    }

    private void RefreshPackPages()
    {
        if (!bondPanel || !lorePanel) return;
        var beast = selectedMonster;
        bool has = beast != null && beast.monsterData;
        int score = has ? Mathf.Clamp(beast.favorability, 0, 100) : 0;
        string title = has ? GetMonsterName(beast) : "Select a beast";
        SetText(bondName, has ? title + "   /   " + GetFeeling(score) : title);
        SetText(bondScore, has ? score + " / 100" : "--");
        if (bondFill) bondFill.fillAmount = score / 100f;
        float boost = (PlayerInventory.BondFactor(score) - 1f) * 100f;
        SetText(bondPower, has ? $"Attack +{boost:0.##}%     Defense +{boost:0.##}%" : "");
        var ally = has && packSummons ? packSummons.GetCompanion(beast) : null;
        bool summoned = ally && ally.isActiveAndEnabled && !beast.isDead && beast.currentHealth > 0;
        bool ready = summoned && !ally.IsEvolving && score < 100;
        int food = 0;
        void Stock(int index, TMP_Text label, Button feed)
        {
            var recipe = packBag && packBag.Recipes.Count > index ? packBag.Recipes[index] : null;
            int owned = recipe != null && recipe.Valid ? packBag.GetItemCount(recipe.output) : 0;
            food += owned;
            SetText(label, recipe == null ? "" : $"Owned {owned}   /   +{Mathf.Min(100-score,recipe.bond)} bond");
            if (feed) feed.interactable = ready && owned > 0;
        }
        Stock(3,biscuitStock,biscuitFeed);
        Stock(4,jellyStock,jellyFeed);
        SetText(bondHint, !has ? "Reconstruct a beast to start a bond." :
            score >= 100 ? "Maximum bond reached" :
            !summoned ? "Summon this beast to feed it." :
            ally.IsEvolving ? "Wait for evolution to finish." :
            food == 0 ? "Make treats in Character > Craft & Bond." :
            "Every point above 20 adds 0.25% to attack and defense.");
        SetText(loreName, has ? beast.monsterData.monsterName : title);
        SetText(loreType, has ? beast.monsterData.element + "   /   " + beast.monsterData.rarity : "");
        SetImage(lorePortrait, has ? beast.monsterData.icon : null);
        SetText(loreText, has ? Era.Hud.TamerMenus.BeastLore(beast.monsterData) :
            "Your field notes will appear after reconstruction.");
    }

    public void FeedSelectedBeast(int index)
    {
        if (!packBag || !packSummons || selectedMonster == null || (index != 3 && index != 4)) return;
        string result = packBag.FeedBeast(index, selectedMonster, packSummons);
        UpdateMonsterInformation();
        RefreshPackPages();
        SetText(bondHint, result);
    }

    // NAVIGATION

    public void ShowTab(int tabIndex)
    {
        RefreshPackPages();
        if (infoPanel != null)
            infoPanel.SetActive(tabIndex == 0);

        if (skillsPanel != null)
            skillsPanel.SetActive(tabIndex == 1);

        if (bondPanel != null)
            bondPanel.SetActive(tabIndex == 2);

        if (lorePanel != null)
            lorePanel.SetActive(tabIndex == 3);

        if (tabIndex == 1 &&
            monsterSkillUI != null)
        {
            monsterSkillUI.SetMonster(
                selectedMonster
            );
        }
    }

    private void SetText(TMP_Text target, string value)
    {
        if (target != null)
            target.text = value;
    }

    private void SetImage(Image target, Sprite sprite)
    {
        if (target == null)
            return;

        target.sprite = sprite;
        target.enabled = sprite != null;
        target.preserveAspect = true;
    }

    public void OpenPanel()
    {
        gameObject.SetActive(true);
    }

    public void ClosePanel()
    {
        gameObject.SetActive(false);
    }
}
