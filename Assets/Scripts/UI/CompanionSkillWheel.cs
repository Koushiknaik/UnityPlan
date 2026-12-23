using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CompanionSkillWheel : MonoBehaviour
{
    [Header("Wheel UI")]
    [SerializeField] private GameObject wheelPanel;

    [SerializeField] private Image monsterIcon;

    [Header("Auto Skill Option")]
    [SerializeField] private RectTransform autoHitArea;

    [SerializeField] private Image autoModeImage;

    [SerializeField] private TMP_Text autoModeText;

    [SerializeField] private GameObject autoHighlight;

    [SerializeField] private Color autoOnColor = Color.green;

    [SerializeField] private Color autoOffColor = Color.gray;

    private CompanionController activeCompanion;

    private bool autoSelected;
    [Header("Skill Cooldown")]
    [SerializeField]
    private Image[] cooldownFills =
new Image[4];

    [SerializeField]
    private TMP_Text[] cooldownTexts =
        new TMP_Text[4];
    [Header("Skill Icons")]
    [SerializeField]
    private Image[] skillIcons =
        new Image[4];

    [SerializeField]
    private GameObject[] emptyStates =
        new GameObject[4];

    [Header("Skill Selection")]
    [SerializeField]
    private RectTransform[] skillHitAreas =
    new RectTransform[4];

    [SerializeField]
    private GameObject[] selectedHighlights =
        new GameObject[4];

    private OwnedMonster activeMonster;
    private int selectedSkillIndex = -1;
    private SummonSlotUI activeSlot;




    private void Awake()
    {
        wheelPanel.SetActive(false);
    }

    public bool Open(
        SummonSlotUI source,
        OwnedMonster monster)
    {
        if (source == null ||
            monster == null ||
            monster.isDead ||
            monster.currentHealth <= 0f)
            return false;

        if (activeSlot != null &&
            activeSlot != source)
            return false;

        CompanionController companion =
            source.GetActiveCompanion();

        if (companion == null ||
            companion.IsEvolving)
            return false;

        activeSlot = source;
        activeCompanion = companion;

        autoSelected = false;

        RefreshAutoMode();
        activeSkillExecutor = companion != null
            ? companion.GetSkillExecutor()
            : null;
        activeMonster = monster;
        SetSelectedSkill(-1);
        if (monsterIcon != null)
        {
            monsterIcon.sprite =
                monster.monsterData.icon;

            monsterIcon.preserveAspect = true;
        }

        for (int i = 0; i < 4; i++)
        {
            OwnedMonsterSkill skill =
                monster.skillLoadout != null
                ? monster.skillLoadout.GetEquippedSkill(i)
                : null;

            bool hasSkill =
                skill != null &&
                skill.skillData != null;

            if (skillIcons[i] != null)
            {
                skillIcons[i].sprite = hasSkill
                    ? skill.skillData.skillIcon
                    : null;

                skillIcons[i].enabled = hasSkill;
                skillIcons[i].preserveAspect = true;
            }

            if (emptyStates[i] != null)
            {
                emptyStates[i].SetActive(!hasSkill);
            }
        }

        wheelPanel.SetActive(true);

        RefreshCooldowns();

        return true;
    }



    private MonsterSkillExecutor activeSkillExecutor;
    public void UpdateSelection(
    SummonSlotUI source,
    Vector2 screenPosition,
    Camera eventCamera)
    {
        if (activeSlot != source ||
            activeMonster == null ||
            !wheelPanel.activeInHierarchy)
            return;
        autoSelected =
    autoHitArea != null &&
    RectTransformUtility.RectangleContainsScreenPoint(
        autoHitArea,
        screenPosition,
        eventCamera
    );

        RefreshAutoMode();

        if (autoSelected)
        {
            SetSelectedSkill(-1);
            return;
        }
        int newSelection = -1;

        for (int i = 0; i < 4; i++)
        {
            if (skillHitAreas[i] == null)
                continue;

            if (activeMonster.skillLoadout == null)
                continue;

            OwnedMonsterSkill skill =
                activeMonster.skillLoadout.GetEquippedSkill(i);

            if (skill == null || skill.skillData == null)
                continue;
            if (activeSkillExecutor == null ||
    !activeSkillExecutor.IsSkillReady(skill.skillData))
            {
                continue;
            }
            if (RectTransformUtility.RectangleContainsScreenPoint(
                skillHitAreas[i],
                screenPosition,
                eventCamera))
            {
                newSelection = i;
                break;
            }
        }

        SetSelectedSkill(newSelection);
    }
    private void Update()
    {
        if (activeSlot == null ||
            !wheelPanel.activeInHierarchy)
            return;

        RefreshCooldowns();
    }
    private void RefreshCooldowns()
    {
        for (int i = 0; i < 4; i++)
        {
            OwnedMonsterSkill ownedSkill = null;

            if (activeMonster != null &&
                activeMonster.skillLoadout != null)
            {
                ownedSkill =
                    activeMonster.skillLoadout
                        .GetEquippedSkill(i);
            }

            MonsterSkillData skill =
                ownedSkill != null
                    ? ownedSkill.skillData
                    : null;

            float remaining = 0f;
            float progress = 0f;

            if (skill != null &&
                activeSkillExecutor != null)
            {
                remaining =
                    activeSkillExecutor
                        .GetRemainingCooldown(skill);

                progress =
                    activeSkillExecutor
                        .GetCooldownProgress(skill);
            }

            bool onCooldown = remaining > 0f;

            if (cooldownFills[i] != null)
            {
                cooldownFills[i].fillAmount = progress;

                cooldownFills[i].gameObject
                    .SetActive(onCooldown);
            }

            if (cooldownTexts[i] != null)
            {
                cooldownTexts[i].text =
                    Mathf.CeilToInt(remaining).ToString();

                cooldownTexts[i].gameObject
                    .SetActive(onCooldown);
            }

            // Remove selection if the skill
            // is no longer available.
            if (onCooldown && selectedSkillIndex == i)
            {
                SetSelectedSkill(-1);
            }
        }
    }
    private void SetSelectedSkill(int index)
    {
        selectedSkillIndex = index;

        for (int i = 0; i < selectedHighlights.Length; i++)
        {
            if (selectedHighlights[i] != null)
            {
                selectedHighlights[i].SetActive(
                    i == selectedSkillIndex
                );
            }
        }
    }
    private void RefreshAutoMode()
    {
        bool enabled = activeCompanion != null &&
                       activeCompanion.AutoSkillsEnabled;

        if (autoModeImage != null)
        {
            autoModeImage.enabled = enabled;
        }

        if (autoModeText != null)
        {
            autoModeText.text = enabled ? "AUTO" : "";
            autoModeText.enabled = enabled;
        }

        if (autoHighlight != null)
        {
            autoHighlight.SetActive(autoSelected);
        }
    }
    public void ReleaseSelection(
    SummonSlotUI source,
    Vector2 screenPosition,
    Camera eventCamera)
    {
        if (activeSlot != source)
            return;

        UpdateSelection(
            source,
            screenPosition,
            eventCamera
        );
        if (autoSelected)
        {
            if (activeCompanion != null)
            {
                activeCompanion.SetAutoSkills(
                    !activeCompanion.AutoSkillsEnabled
                );
            }

            Close(source);
            return;
        }
        MonsterSkillData selectedSkill = null;

        if (selectedSkillIndex >= 0 &&
            activeMonster != null &&
            activeMonster.skillLoadout != null)
        {
            OwnedMonsterSkill skill =
                activeMonster.skillLoadout.GetEquippedSkill(
                    selectedSkillIndex
                );

            if (skill != null)
            {
                selectedSkill = skill.skillData;
            }
        }

        Close(source);

        if (selectedSkill != null)
        {
            source.TryUseSelectedSkill(selectedSkill);
        }
    }
    public void Close(SummonSlotUI source)
    {
        if (activeSlot != source)
            return;


        SetSelectedSkill(-1);
        autoSelected = false;

        activeCompanion = null;

        RefreshAutoMode();
        activeSkillExecutor = null;
        activeSlot = null;
        activeMonster = null;

        wheelPanel.SetActive(false);
    }
}