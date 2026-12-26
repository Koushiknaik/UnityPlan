using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MonsterSkillSlotUI : MonoBehaviour
{
    [Header("Slot References")]
    [SerializeField] private Button slotButton;
    [SerializeField] private Image skillIcon;
    [SerializeField] private TMP_Text levelText;

    [Header("Slot States")]
    [SerializeField] private GameObject emptyState;
    [SerializeField] private GameObject selectedHighlight;

    private int slotIndex;
    private Action<int> onSelected;

    public void Initialize(
        int index,
        Action<int> callback)
    {
        slotIndex = index;
        onSelected = callback;

        slotButton.onClick.RemoveListener(OnPressed);
        slotButton.onClick.AddListener(OnPressed);
    }

    public void Refresh(
        OwnedMonsterSkill skill,
        bool isSelected,
        bool hasMonster)
    {
        bool hasSkill =
            skill != null &&
            skill.skillData != null;

        if (skillIcon != null)
        {
            skillIcon.preserveAspect = true;
            skillIcon.sprite = hasSkill
                ? skill.skillData.skillIcon
                : null;

            skillIcon.enabled =
                hasSkill && skillIcon.sprite != null;
        }

        if (levelText != null)
        {
            levelText.text = hasSkill
                ? "Lv. " + skill.skillLevel +
                  "/" + skill.skillData.maxSkillLevel
                : "";
        }

        if (emptyState != null)
            emptyState.SetActive(!hasSkill);

        if (selectedHighlight != null)
            selectedHighlight.SetActive(
                isSelected && hasMonster);

        slotButton.interactable = hasMonster;
    }
    public void SetInteractable(bool value)
    {
        if (slotButton != null)
            slotButton.interactable = value;
    }
    private void OnPressed()
    {
        onSelected?.Invoke(slotIndex);
    }

    private void OnDestroy()
    {
        if (slotButton != null)
            slotButton.onClick.RemoveListener(OnPressed);
    }
}
