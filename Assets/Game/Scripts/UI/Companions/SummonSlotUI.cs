
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

public class SummonSlotUI : MonoBehaviour,IPointerDownHandler,IPointerUpHandler,IDragHandler,IInitializePotentialDragHandler
{
    [Header("Player Systems")]
    [SerializeField] private MonsterParty monsterParty;
    [SerializeField] private MonsterSummoner monsterSummoner;

    [Header("Slot Settings")]
    [Range(0, 2)]
    [SerializeField] private int slotIndex;

    [Header("UI References")]
    [SerializeField] private Button slotButton;
    [SerializeField] private Image monsterIcon;
    [SerializeField] private Image healthFill;
    [SerializeField] private TMP_Text levelText;

    [SerializeField] private GameObject summonedHighlight;
    [SerializeField] private GameObject emptyIcon;
    [SerializeField] private GameObject deadIcon;

    [Header("Low HP Warning")]

    [Range(0f, 100f)]
    [SerializeField] private float lowHPPercent = 25f;

    [Range(0f, 100f)]
    [SerializeField] private float criticalHPPercent = 10f;

    [SerializeField]
    private Color lowHPColor =
        new Color(1f, 0.55f, 0f, 1f);

    [SerializeField]
    private Color criticalHPColor =
        Color.red;

    [SerializeField] private float flashSpeed = 3f;

    private Image summonedImage;
    private Color originalSummonedColor;
    private bool isCriticalHP;

    [Header("Skill Wheel")]
    [SerializeField] private CompanionSkillWheel skillWheel;

    [SerializeField] private float holdDuration = 0.25f;

    private bool isHolding;
    private bool holdTriggered;
    private float pressTime;

    private int activePointerID;
    private OwnedMonster pressedMonster;
    private bool wasSummoned;
    private bool movedOutside;
    private void Awake()
    {
        if (summonedHighlight != null)
        {
            summonedImage =
                summonedHighlight.GetComponent<Image>();

            if (summonedImage != null)
            {
                originalSummonedColor =
                    summonedImage.color;
            }
        }
    }

    private void Update()
    {
        UpdateHoldInput();

        if (!isCriticalHP || summonedImage == null)
            return;

        float pulse = Mathf.PingPong(
            Time.unscaledTime * flashSpeed, 1f
        );

        summonedImage.color = Color.Lerp(
            originalSummonedColor,
            criticalHPColor,
            pulse
        );
    }
    private void OnEnable()
    {
        monsterParty.OnPartyChanged += RefreshSlot;

        monsterSummoner.OnSummonChanged += RefreshSlot;

       

        RefreshSlot();
    }

    private void OnDisable()
    {
        if (monsterParty != null)
            monsterParty.OnPartyChanged -= RefreshSlot;

        if (monsterSummoner != null)
            monsterSummoner.OnSummonChanged -= RefreshSlot;

        CancelHold();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button !=
            PointerEventData.InputButton.Left)
            return;

        if (isHolding ||
            slotButton == null ||
            !slotButton.IsInteractable())
            return;

        pressedMonster =
            monsterParty.GetMonster(slotIndex);

        if (pressedMonster == null ||
            pressedMonster.isDead ||
            pressedMonster.currentHealth <= 0f)
            return;

        activePointerID = eventData.pointerId;

        isHolding = true;
        holdTriggered = false;
        movedOutside = false;

        pressTime = Time.unscaledTime;

        wasSummoned =
            monsterSummoner.IsSummoned(slotIndex);
    }

    private void UpdateHoldInput()
    {
        if (!isHolding)
            return;

        if (!IsPressedMonsterValid())
        {
            CancelHold();
            return;
        }

        if (holdTriggered)
            return;

        if (Time.unscaledTime - pressTime < holdDuration)
            return;

        holdTriggered = true;

        if (wasSummoned && skillWheel != null)
        {
            skillWheel.Open(this, pressedMonster);
        }
    }
    public CompanionController GetActiveCompanion()
    {
        return monsterSummoner.GetSummonedCompanion(
            slotIndex
        );
    }
    public bool TryUseSelectedSkill(
        MonsterSkillData skill)
    {
        if (!isHolding ||
            !holdTriggered ||
            !wasSummoned ||
            !IsPressedMonsterValid() ||
            skill == null)
            return false;

        CompanionController companion =
            monsterSummoner.GetSummonedCompanion(
                slotIndex
            );

        if (companion == null ||
            companion.Monster != pressedMonster)
            return false;

        return companion.TryUseManualSkill(skill);
    }
    private bool IsPressedMonsterValid()
    {
        return pressedMonster != null &&
               !pressedMonster.isDead &&
               pressedMonster.currentHealth > 0f &&
               monsterParty.GetMonster(slotIndex)
                   == pressedMonster &&
               monsterSummoner.IsSummoned(slotIndex)
                   == wasSummoned;
    }

    public void OnInitializePotentialDrag(
        PointerEventData eventData)
    {
        eventData.useDragThreshold = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isHolding ||
            eventData.pointerId != activePointerID)
            return;

        RectTransform buttonRect =
            slotButton.transform as RectTransform;

        if (!RectTransformUtility.RectangleContainsScreenPoint(
            buttonRect,
            eventData.position,
            eventData.pressEventCamera))
        {
            movedOutside = true;
        }

        UpdateHoldInput();
        if (holdTriggered &&
            wasSummoned &&
            skillWheel != null)
        {
            skillWheel.UpdateSelection(
                this,
                eventData.position,
                eventData.pressEventCamera
            );
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!isHolding ||
            eventData.pointerId != activePointerID)
            return;

        UpdateHoldInput();

        if (!isHolding)
            return;

        bool valid = IsPressedMonsterValid();

        RectTransform buttonRect =
            slotButton.transform as RectTransform;

        bool releasedInside =
            RectTransformUtility.RectangleContainsScreenPoint(
                buttonRect,
                eventData.position,
                eventData.pressEventCamera
            );

        bool quickTap =
            valid &&
            !holdTriggered &&
            !movedOutside &&
            releasedInside;
        if (valid &&
    holdTriggered &&
    wasSummoned &&
    skillWheel != null)
        {
            skillWheel.ReleaseSelection(
                this,
                eventData.position,
                eventData.pressEventCamera
            );
        }
        CancelHold();

        if (quickTap)
        {
            monsterSummoner.ToggleSummon(slotIndex);
        }
    }

    private void CancelHold()
    {
        if (skillWheel != null)
        {
            skillWheel.Close(this);
        }

        isHolding = false;
        holdTriggered = false;
        movedOutside = false;
        pressedMonster = null;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
            CancelHold();
    }
    public void OnSlotPressed()
    {
        monsterSummoner.ToggleSummon(slotIndex);
    }

    public void RefreshSlot()
    {
        OwnedMonster monster =
            monsterParty.GetMonster(slotIndex);

        bool hasMonster =
            monster != null &&
            monster.monsterData != null;

        bool isSummoned =
            monsterSummoner.IsSummoned(slotIndex);

        bool isDead = hasMonster &&
            (monster.isDead || monster.currentHealth <= 0);

        monsterIcon.sprite = hasMonster
            ? monster.monsterData.icon
            : null;

        monsterIcon.enabled =
            hasMonster && monsterIcon.sprite != null;

        monsterIcon.preserveAspect = true;

        if (levelText != null)
        {
            levelText.text = hasMonster
                ? "Lv. " + monster.level
                : "";
        }

        if (healthFill != null)
        {
            healthFill.fillAmount = hasMonster
                ? Mathf.Clamp01(
                    monster.currentHealth /
                    Mathf.Max(1f, monster.maxHealth))
                : 0f;
        }

        if (emptyIcon != null)
            emptyIcon.SetActive(!hasMonster);

        if (deadIcon != null)
            deadIcon.SetActive(isDead);

        if (summonedHighlight != null)
        {
            summonedHighlight.SetActive(
                hasMonster && isSummoned && !isDead
            );
        }

        UpdateHPWarning(monster, isSummoned);

        slotButton.interactable =
            hasMonster && (!isDead || isSummoned);
    }
    private void UpdateHPWarning(
    OwnedMonster monster,
    bool isSummoned)
    {
        isCriticalHP = false;

        if (summonedImage == null)
            return;

        // Reset to the original color.
        summonedImage.color = originalSummonedColor;

        if (monster == null ||
            !isSummoned ||
            monster.isDead ||
            monster.currentHealth <= 0f ||
            monster.maxHealth <= 0f)
        {
            return;
        }

        float hpPercent =
            (monster.currentHealth /
             monster.maxHealth) * 100f;

        // Critical HP warning.
        if (hpPercent <= criticalHPPercent)
        {
            isCriticalHP = true;
            summonedImage.color = criticalHPColor;
        }
        // Low HP warning.
        else if (hpPercent <= lowHPPercent)
        {
            summonedImage.color = lowHPColor;
        }
    }
}
