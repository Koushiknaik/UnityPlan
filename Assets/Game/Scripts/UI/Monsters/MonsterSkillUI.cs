using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MonsterSkillUI : MonoBehaviour
{
    private const int PageSize = 4;

    [Header("Skill Slots")]
    [SerializeField] private MonsterSkillSlotUI[] skillSlots;

    [Header("Page Navigation")]
    [SerializeField] private Button previousButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private TMP_Text pageText;
    [SerializeField] private Image[] pageDots;
    [SerializeField] private Color selectedDotColor = Color.white;
    [SerializeField] private Color normalDotColor = Color.gray;

    [Header("Skill Information")]
    [SerializeField] private Image skillIcon;
    [SerializeField] private TMP_Text skillNameText;
    [SerializeField] private TMP_Text skillTypeText;
    [SerializeField] private TMP_Text skillLevelText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text cooldownText;
    [SerializeField] private TMP_Text targetText;
    [SerializeField] private TMP_Text powerText;

    [Header("Upgrade Information")]
    [SerializeField] private TMP_Text nextLevelText;
    [SerializeField] private TMP_Text nextLevelPowerText;
    [SerializeField] private TMP_Text upgradeCostText;
    [SerializeField] private Button upgradeButton;

    [Header("Change Skill")]
    [SerializeField] private Button changeSkillButton;
    [SerializeField] private TMP_Text changeSkillButtonText;
    [SerializeField] private TMP_Text changeSkillStatusText;

    private OwnedMonster currentMonster;

    private readonly List<OwnedMonsterSkill> additionalSkills =
        new List<OwnedMonsterSkill>();

    private int currentPage;
    private int selectedSlot;
    private int replacementSlot = -1;

    private OwnedMonsterSkill selectedSkill;

    private bool changingSkill;
    private bool initialized;

    private int TotalPages =>
        1 + Mathf.CeilToInt(
            additionalSkills.Count / (float)PageSize
        );

    private bool HasMonster =>
        currentMonster != null &&
        currentMonster.skillLoadout != null &&
        !currentMonster.isDead;

    private void Awake()
    {
        Initialize();
    }

    private void Initialize()
    {
        if (initialized)
            return;

        initialized = true;

        for (int i = 0; i < skillSlots.Length; i++)
        {
            if (skillSlots[i] != null)
            {
                skillSlots[i].Initialize(
                    i,
                    OnSkillSlotPressed
                );
            }
        }

        if (previousButton != null)
            previousButton.onClick.AddListener(PreviousPage);

        if (nextButton != null)
            nextButton.onClick.AddListener(NextPage);

        if (changeSkillButton != null)
            changeSkillButton.onClick.AddListener(
                ToggleChangeSkill
            );

        if (upgradeButton != null)
            upgradeButton.interactable = false;
    }

    public void SetMonster(OwnedMonster monster)
    {
        Initialize();

        bool monsterChanged = currentMonster != monster;

        currentMonster = monster;

        if (currentMonster != null)
            currentMonster.RefreshLearnedSkills();

        if (monsterChanged)
        {
            currentPage = 0;
            selectedSlot = 0;
            replacementSlot = -1;
            changingSkill = false;
            selectedSkill = null;
        }

        Refresh();
    }

    private void OnEnable()
    {
        Initialize();
        Refresh();
    }

    private void OnDisable()
    {
        changingSkill = false;
        replacementSlot = -1;
        currentPage = 0;
        selectedSlot = 0;
        selectedSkill = null;
    }

    public void Refresh()
    {
        BuildAdditionalSkills();

        currentPage = Mathf.Clamp(
            currentPage,
            0,
            TotalPages - 1
        );

        selectedSkill = GetSkillAtSlot(selectedSlot);

        RefreshSlots();
        RefreshNavigation();
        RefreshSkillInformation();
        RefreshChangeButton();
    }

    private void BuildAdditionalSkills()
    {
        additionalSkills.Clear();

        if (!HasMonster)
            return;

        MonsterSkillLoadout loadout =
            currentMonster.skillLoadout;

        // Add learned active skills that are not equipped.
        foreach (OwnedMonsterSkill skill
            in loadout.LearnedActiveSkills)
        {
            if (skill == null ||
                skill.skillData == null)
                continue;

            if (loadout.IsSkillEquipped(skill.skillData))
                continue;

            additionalSkills.Add(skill);
        }

        // Add all learned passive skills.
        foreach (OwnedMonsterSkill skill
            in loadout.LearnedPassiveSkills)
        {
            if (skill == null ||
                skill.skillData == null)
                continue;

            additionalSkills.Add(skill);
        }
    }

    private OwnedMonsterSkill GetSkillAtSlot(int index)
    {
        if (!HasMonster ||
            index < 0 ||
            index >= PageSize)
            return null;

        // First page: equipped active skills.
        if (currentPage == 0)
        {
            return currentMonster.skillLoadout
                .GetEquippedSkill(index);
        }

        // Remaining pages: additional learned skills.
        int skillIndex =
            (currentPage - 1) * PageSize + index;

        if (skillIndex >= additionalSkills.Count)
            return null;

        return additionalSkills[skillIndex];
    }

    private void RefreshSlots()
    {
        for (int i = 0; i < skillSlots.Length; i++)
        {
            if (skillSlots[i] == null)
                continue;

            OwnedMonsterSkill skill = GetSkillAtSlot(i);

            bool canSelect =
                HasMonster &&
                (currentPage == 0 || skill != null);

            // Keep the original replacement slot locked.
            if (changingSkill && currentPage == 0)
                canSelect = false;

            bool isSelected = changingSkill &&
                              currentPage == 0
                ? i == replacementSlot
                : i == selectedSlot;

            skillSlots[i].Refresh(
                skill,
                isSelected,
                HasMonster
            );

            skillSlots[i].SetInteractable(canSelect);
        }
    }

    private void OnSkillSlotPressed(int index)
    {
        if (!HasMonster ||
            index < 0 ||
            index >= PageSize)
            return;

        OwnedMonsterSkill skill = GetSkillAtSlot(index);

        if (changingSkill)
        {
            if (currentPage == 0 || skill == null)
                return;

            // Passive skills can be viewed,
            // but never equipped into an active slot.
            if (skill.skillData.skillType ==
                MonsterSkillType.Passive)
            {
                selectedSlot = index;
                selectedSkill = skill;

                RefreshSlots();
                RefreshSkillInformation();
                RefreshChangeButton();

                return;
            }

            ReplaceSkill(skill.skillData);
            return;
        }

        selectedSlot = index;
        selectedSkill = skill;

        RefreshSlots();
        RefreshSkillInformation();
        RefreshChangeButton();
    }

    public void NextPage()
    {
        if (currentPage >= TotalPages - 1)
            return;

        currentPage++;
        SelectFirstSkillOnPage();
    }

    public void PreviousPage()
    {
        if (currentPage <= 0)
            return;

        currentPage--;
        SelectFirstSkillOnPage();
    }

    private void SelectFirstSkillOnPage()
    {
        selectedSlot =
            changingSkill && currentPage == 0
                ? replacementSlot
                : 0;

        Refresh();
    }

    private void RefreshNavigation()
    {
        if (previousButton != null)
        {
            previousButton.interactable =
                HasMonster && currentPage > 0;
        }

        if (nextButton != null)
        {
            nextButton.interactable =
                HasMonster &&
                currentPage < TotalPages - 1;
        }

        SetText(
            pageText,
            (currentPage + 1) + " / " + TotalPages
        );

        if (pageDots == null)
            return;

        for (int i = 0; i < pageDots.Length; i++)
        {
            if (pageDots[i] == null)
                continue;

            pageDots[i].gameObject.SetActive(
                i < TotalPages
            );

            pageDots[i].color = i == currentPage
                ? selectedDotColor
                : normalDotColor;
        }
    }

    private bool HasAvailableReplacement()
    {
        if (!HasMonster)
            return false;

        foreach (OwnedMonsterSkill skill in additionalSkills)
        {
            if (skill.skillData.skillType ==
                MonsterSkillType.Active &&
                currentMonster.skillLoadout.CanEquipSkill(
                    selectedSlot,
                    skill.skillData))
            {
                return true;
            }
        }

        return false;
    }

    public void ToggleChangeSkill()
    {
        if (!HasMonster)
            return;

        if (changingSkill)
        {
            CancelChangeSkill();
            return;
        }

        if (currentPage != 0 ||
            !HasAvailableReplacement())
            return;

        replacementSlot = selectedSlot;
        changingSkill = true;

        RefreshSlots();
        RefreshChangeButton();
    }

    private void ReplaceSkill(MonsterSkillData data)
    {
        if (!HasMonster ||
            !changingSkill ||
            replacementSlot < 0 ||
            data == null ||
            data.skillType != MonsterSkillType.Active)
            return;

        bool success =
            currentMonster.skillLoadout.EquipSkill(
                replacementSlot,
                data
            );

        if (!success)
            return;

        Debug.Log(
            currentMonster.nickname +
            " equipped " + data.skillName +
            " in slot " + (replacementSlot + 1)
        );

        selectedSlot = replacementSlot;
        currentPage = 0;

        changingSkill = false;
        replacementSlot = -1;

        Refresh();
    }

    public void CancelChangeSkill()
    {
        if (replacementSlot >= 0)
            selectedSlot = replacementSlot;

        changingSkill = false;
        replacementSlot = -1;
        currentPage = 0;

        Refresh();
    }

    private void RefreshChangeButton()
    {
        if (changeSkillButton != null)
        {
            changeSkillButton.interactable =
                HasMonster &&
                (changingSkill ||
                 (currentPage == 0 &&
                  HasAvailableReplacement()));
        }

        SetText(
            changeSkillButtonText,
            changingSkill ? "Cancel" : "Change Skill"
        );

        if (changingSkill && HasMonster)
        {
            OwnedMonsterSkill original =
                currentMonster.skillLoadout
                    .GetEquippedSkill(replacementSlot);

            string originalName = original != null
                ? original.skillData.skillName
                : "Empty Slot";

            SetText(
                changeSkillStatusText,
                "Replacing: " + originalName +
                "\nSelect an available active skill."
            );
        }
        else
        {
            SetText(changeSkillStatusText, "");
        }
    }

    private void RefreshSkillInformation()
    {
        if (selectedSkill == null ||
            selectedSkill.skillData == null)
        {
            ClearInformation();
            return;
        }

        MonsterSkillData data = selectedSkill.skillData;

        bool isPassive =
            data.skillType == MonsterSkillType.Passive;

        bool isEquipped =
            HasMonster &&
            currentMonster.skillLoadout
                .IsSkillEquipped(data);

        SetImage(data.skillIcon);
        SetText(skillNameText, data.skillName);

        SetText(
            skillTypeText,
            isPassive
                ? "Passive"
                : isEquipped
                    ? "Active | Equipped"
                    : "Active | Learned"
        );

        SetText(
            skillLevelText,
            "Lv. " + selectedSkill.skillLevel +
            " / " + data.maxSkillLevel
        );

        SetText(descriptionText, data.description);

        SetText(
            cooldownText,
            isPassive
                ? "None"
                : data.cooldown.ToString("0.#") + "s"
        );

        SetText(
            targetText,
            FormatEnumName(data.targetType.ToString())
        );

        SetText(
            powerText,
            data.GetSkillPower(selectedSkill.skillLevel)
                .ToString("0.#") + "%"
        );

        RefreshUpgradeInformation();
    }

    private void RefreshUpgradeInformation()
    {
        MonsterSkillData data = selectedSkill.skillData;

        int level = selectedSkill.skillLevel;

        if (level >= data.maxSkillLevel)
        {
            SetText(nextLevelText, "MAX LEVEL");
            SetText(nextLevelPowerText, "--");
            SetText(upgradeCostText, "--");
        }
        else
        {
            SetText(
                nextLevelText,
                "Next Level - Lv. " + (level + 1)
            );

            SetText(
                nextLevelPowerText,
                data.GetSkillPower(level)
                    .ToString("0.#") + "% -> " +
                data.GetSkillPower(level + 1)
                    .ToString("0.#") + "%"
            );

            SetText(
                upgradeCostText,
                data.GetUpgradeCost(level)
                    .ToString("N0")
            );
        }

        // Upgrade functionality comes in Phase 11.
        if (upgradeButton != null)
            upgradeButton.interactable = false;
    }

    private void ClearInformation()
    {
        SetImage(null);

        SetText(
            skillNameText,
            HasMonster ? "Empty Skill Slot" : "No Skill"
        );

        SetText(skillTypeText, "--");
        SetText(skillLevelText, "--");

        SetText(
            descriptionText,
            HasMonster
                ? "No skill in this slot."
                : "No monster selected."
        );

        SetText(cooldownText, "--");
        SetText(targetText, "--");
        SetText(powerText, "--");
        SetText(nextLevelText, "--");
        SetText(nextLevelPowerText, "--");
        SetText(upgradeCostText, "--");

        if (upgradeButton != null)
            upgradeButton.interactable = false;
    }

    private string FormatEnumName(string value)
    {
        return System.Text.RegularExpressions.Regex.Replace(
            value,
            "([a-z])([A-Z])",
            "$1 $2"
        );
    }

    private void SetText(TMP_Text target, string value)
    {
        if (target != null)
            target.text = value;
    }

    private void SetImage(Sprite sprite)
    {
        if (skillIcon == null)
            return;

        skillIcon.sprite = sprite;
        skillIcon.enabled = sprite != null;
        skillIcon.preserveAspect = true;
    }

    private void OnDestroy()
    {
        if (previousButton != null)
            previousButton.onClick.RemoveListener(PreviousPage);

        if (nextButton != null)
            nextButton.onClick.RemoveListener(NextPage);

        if (changeSkillButton != null)
            changeSkillButton.onClick.RemoveListener(
                ToggleChangeSkill
            );
    }
}