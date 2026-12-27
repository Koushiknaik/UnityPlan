
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EvolutionUI : MonoBehaviour
{
    [Header("System References")]
    [SerializeField] private PlayerInventory playerInventory;
    [SerializeField] private MonsterCollection monsterCollection;
    [SerializeField] private InteractivePanel interactivePanel;
    [SerializeField] private MonsterSummoner monsterSummoner;
    [Header("Monster List")]
    [SerializeField] private Transform monsterContainer;
    [SerializeField] private EvolutionMonsterSlotUI monsterSlotPrefab;
    [SerializeField] private TMP_Text monsterCountText;

    [Header("Monster Preview")]
    [SerializeField] private Image originalMonsterImage;
    [SerializeField] private Image evolvedMonsterImage;

    [SerializeField] private TMP_Text originalMonsterNameText;
    [SerializeField] private TMP_Text originalMonsterLevelText;
    [SerializeField] private TMP_Text evolvedMonsterNameText;

    [Header("Evolution Paths")]
    [SerializeField] private Transform pathContainer;
    [SerializeField] private EvolutionPathSlotUI pathSlotPrefab;

    [Header("Evolution Information")]
    [SerializeField] private TMP_Text evolutionNameText;
    [SerializeField] private TMP_Text descriptionText;

    [Header("Requirements")]
    [SerializeField] private Transform requirementContainer;

    [SerializeField]
    private EvolutionRequirementSlotUI requirementSlotPrefab;

    [SerializeField] private Sprite levelRequirementIcon;
    [SerializeField] private Sprite locationRequirementIcon;

    [Header("Evolution Challenge")]
    [SerializeField] private TMP_Text durationText;
    [SerializeField] private TMP_Text criticalDamageText;
    [SerializeField] private TMP_Text failureLevelText;
    [SerializeField] private TMP_Text failureHealthText;

    [Header("Action")]
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Button startEvolutionButton;

    [Header("Status Colors")]
    [SerializeField]
    private Color availableColor =
        new Color32(120, 220, 100, 255);

    [SerializeField]
    private Color unavailableColor =
        new Color32(240, 90, 90, 255);
    [SerializeField] private EvolutionManager evolutionManager;
    private EvolutionLocation currentLocation;
    private OwnedMonster selectedMonster;
    private MonsterEvolutionData selectedEvolution;

    private readonly List<EvolutionMonsterSlotUI>
        monsterSlots = new List<EvolutionMonsterSlotUI>();

    private readonly List<EvolutionPathSlotUI>
        pathSlots = new List<EvolutionPathSlotUI>();

    public void Open(EvolutionLocation location)
    {
        if (location == null)
            return;

        currentLocation = location;
        selectedMonster = null;
        selectedEvolution = null;

        if (gameObject.activeSelf)
            RefreshMonsters();
        else
            interactivePanel.OpenPanel();
    }

    private void OnEnable()
    {
        playerInventory.OnInventoryChanged +=
            RefreshDetails;

        monsterCollection.OnCollectionChanged +=
            RefreshMonsters;

        monsterSummoner.OnSummonChanged +=
            RefreshMonsters;

        RefreshMonsters();
    }
    private void OnDisable()
    {
        if (playerInventory != null)
        {
            playerInventory.OnInventoryChanged -=
                RefreshDetails;
        }

        if (monsterCollection != null)
        {
            monsterCollection.OnCollectionChanged -=
                RefreshMonsters;
        }

        if (monsterSummoner != null)
        {
            monsterSummoner.OnSummonChanged -=
                RefreshMonsters;
        }
    }


    private void RefreshMonsters()
    {
        ClearContainer(monsterContainer);
        monsterSlots.Clear();

        List<OwnedMonster> activeMonsters =
            monsterSummoner.GetActiveMonsters();

        // Clear selection if the monster is no longer summoned.
        if (selectedMonster != null &&
            !activeMonsters.Contains(selectedMonster))
        {
            selectedMonster = null;
            selectedEvolution = null;
        }

        foreach (OwnedMonster monster in activeMonsters)
        {
            if (monster == null ||
                monster.monsterData == null)
                continue;

            EvolutionMonsterSlotUI slot =
                Instantiate(
                    monsterSlotPrefab,
                    monsterContainer
                );

            slot.Setup(monster, SelectMonster);

            monsterSlots.Add(slot);
        }

        monsterCountText.text =
            "Summoned Monsters (" +
            monsterSlots.Count + "/" +
            MonsterParty.MaxPartySize + ")";

        if (selectedMonster == null &&
            monsterSlots.Count > 0)
        {
            selectedMonster = monsterSlots[0].Monster;
        }

        SelectMonster(selectedMonster);
    }


    private void SelectMonster(OwnedMonster monster)
    {
        selectedMonster = monster;
        selectedEvolution = null;

        foreach (EvolutionMonsterSlotUI slot
                 in monsterSlots)
        {
            slot.SetSelected(
                slot.Monster == selectedMonster
            );
        }

        RefreshPaths();
    }

    private void RefreshPaths()
    {
        ClearContainer(pathContainer);
        pathSlots.Clear();

        selectedEvolution = null;

        if (selectedMonster == null ||
            selectedMonster.monsterData == null)
        {
            RefreshDetails();
            return;
        }

        MonsterEvolutionData[] evolutions =
            selectedMonster.monsterData.evolutionPaths;

        if (evolutions != null)
        {
            foreach (MonsterEvolutionData evolution
                     in evolutions)
            {
                if (evolution == null ||
                    evolution.evolvedMonster == null ||
                    evolution.originalMonster !=
                    selectedMonster.monsterData)
                    continue;

                EvolutionPathSlotUI slot =
                    Instantiate(
                        pathSlotPrefab,
                        pathContainer
                    );

                slot.Setup(
                    evolution,
                    SelectEvolution
                );

                pathSlots.Add(slot);
            }
        }

        // Only a single path is unambiguous. Never choose a branch for the player.
        SelectEvolution(pathSlots.Count == 1 ? pathSlots[0].Evolution : null);
    }

    private void SelectEvolution(
        MonsterEvolutionData evolution)
    {
        selectedEvolution = evolution;

        RefreshDetails();
    }

    private void RefreshDetails()
    {
        ClearContainer(requirementContainer);

        UpdateOriginalMonster();

        foreach (EvolutionPathSlotUI slot in pathSlots)
        {
            bool unlocked =
                EvolutionRequirementChecker.CanEvolve(
                    selectedMonster,
                    slot.Evolution,
                    currentLocation,
                    playerInventory,
                    monsterCollection,
                    out _
                );

            slot.SetLocked(!unlocked);

            slot.SetSelected(
                slot.Evolution == selectedEvolution
            );
        }

        if (selectedMonster == null ||
            selectedEvolution == null)
        {
            ClearEvolutionDetails();
            return;
        }

        MonsterEvolutionData evolution =
            selectedEvolution;

        MonsterData evolved =
            evolution.evolvedMonster;

        SetImage(
            evolvedMonsterImage,
            evolved.icon
        );

        evolvedMonsterNameText.text =
            evolved.monsterName;

        evolutionNameText.text =
            evolution.evolutionName;

        descriptionText.text =
            evolution.description;


        // Level Requirement
        bool levelMet =
            selectedMonster.level >= evolution.requiredLevel;

        CreateRequirementSlot(
            levelRequirementIcon,
            "Required Level",
            "Lv. " + selectedMonster.level +
            " / " + evolution.requiredLevel,
            levelMet
        );

        // Location Requirement
        bool locationMet =
            currentLocation != null &&
            currentLocation.LocationID ==
            evolution.requiredLocationID;

        string locationName = locationMet
            ? currentLocation.LocationName
            : evolution.requiredLocationID.Replace("_", " ");

        CreateRequirementSlot(
            locationRequirementIcon,
            "Required Location",
            locationName,
            locationMet
        );

        // Material Requirements
        if (evolution.requiredMaterials != null)
        {
            foreach (EvolutionMaterialRequirement requirement
                     in evolution.requiredMaterials)
            {
                if (requirement == null ||
                    requirement.item == null)
                    continue;

                int owned = playerInventory.GetItemCount(
                    requirement.item
                );

                CreateRequirementSlot(
                    requirement.item.icon,
                    requirement.item.itemName,
                    owned + " / " + requirement.quantity,
                    owned >= requirement.quantity
                );
            }
        }


        float duration = evolutionManager != null
    ? evolutionManager.GetEvolutionDuration(evolution)
    : evolution.evolutionDuration;

        durationText.text =
            duration.ToString("0.#") + " s";
        criticalDamageText.text =
            "x" +
            evolution.incomingCriticalMultiplier
                .ToString("0.0");

        int actualLevelLoss = Mathf.Min(
            evolution.failureLevelLoss,
            Mathf.Max(0, selectedMonster.level - 1)
        );

        failureLevelText.text =
            "Lose " + actualLevelLoss + " Levels";

        failureHealthText.text =
            "HP reduced to " +
            evolution.failureHealthPercent
                .ToString("0.#") + "%";

        bool canEvolve =
            EvolutionRequirementChecker.CanEvolve(
                selectedMonster,
                selectedEvolution,
                currentLocation,
                playerInventory,
                monsterCollection,
                out string reason
            );

        if (evolutionManager != null &&
    evolutionManager.IsEvolving)
        {
            canEvolve = false;
            reason = "Another monster is already evolving!";
        }
        startEvolutionButton.interactable =
            canEvolve;

        statusText.text = reason;

        statusText.color = canEvolve
            ? availableColor
            : unavailableColor;
    }

    private void UpdateOriginalMonster()
    {
        if (selectedMonster == null)
        {
            SetImage(originalMonsterImage, null);

            originalMonsterNameText.text = "---";
            originalMonsterLevelText.text = "Lv. --";

            return;
        }

        SetImage(
            originalMonsterImage,
            selectedMonster.monsterData.icon
        );

        originalMonsterNameText.text =
            selectedMonster.nickname;

        originalMonsterLevelText.text =
            "Lv. " + selectedMonster.level;
    }

    private void CreateRequirementSlot(
        Sprite icon,
        string requirementName,
        string requirementValue,
        bool isMet)
    {
        EvolutionRequirementSlotUI slot =
            Instantiate(
                requirementSlotPrefab,
                requirementContainer
            );

        slot.Setup(
            icon,
            requirementName,
            requirementValue,
            isMet
        );
    }

    private void ClearEvolutionDetails()
    {
        SetImage(evolvedMonsterImage, null);

        evolvedMonsterNameText.text = "---";
        evolutionNameText.text = "---";
        descriptionText.text = "";

        durationText.text = "--";
        criticalDamageText.text = "--";
        failureLevelText.text = "--";
        failureHealthText.text = "--";

        startEvolutionButton.interactable = false;

        if (selectedMonster != null && pathSlots.Count > 1)
        {
            evolutionNameText.text = "Choose an evolution";
            descriptionText.text = "Select a form to preview its skill and requirements.";
            statusText.text = "Choose a path for " + selectedMonster.monsterData.monsterName + ".";
            statusText.color = availableColor;
            return;
        }

        statusText.text = selectedMonster == null
            ? "Summon a monster to begin evolution."
            : "No evolution paths available.";

        statusText.color = unavailableColor;
    }

    public void OnStartEvolutionPressed()
    {
        if (selectedEvolution == null)
            return;

        if (evolutionManager == null)
        {
            statusText.text = "Evolution Manager missing!";
            statusText.color = unavailableColor;
            return;
        }

        if (!evolutionManager.TryStartEvolution(
            selectedMonster,
            selectedEvolution,
            currentLocation,
            out string reason))
        {
            statusText.text = reason;
            statusText.color = unavailableColor;
            return;
        }

        Close();
    }

    public void Close()
    {
        interactivePanel.ClosePanel();
    }

    private void SetImage(Image image, Sprite sprite)
    {
        image.sprite = sprite;
        image.preserveAspect = true;
        image.enabled = sprite != null;
    }

    private void ClearContainer(Transform container)
    {
        for (int i = container.childCount - 1;
             i >= 0;
             i--)
        {
            GameObject child =
                container.GetChild(i).gameObject;

            child.SetActive(false);
            Destroy(child);
        }
    }
}
