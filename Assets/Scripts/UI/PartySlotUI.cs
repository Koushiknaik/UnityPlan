using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class PartySlotUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Image monsterIcon;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private Button slotButton;
    [SerializeField] private Button removeButton;
    [SerializeField] private GameObject emptyIcon;
    [SerializeField] private GameObject deadIcon;
    [SerializeField] private GameObject editHighlight;

    public void Initialize(
        int index,
        Action<int> onSelected,
        Action<int> onRemove)
    {
        slotButton.onClick.RemoveAllListeners();

        slotButton.onClick.AddListener(() =>
        {
            onSelected?.Invoke(index);
        });

        if (removeButton != null)
        {
            removeButton.onClick.RemoveAllListeners();

            removeButton.onClick.AddListener(() =>
            {
                onRemove?.Invoke(index);
            });
        }
    }

    public void Refresh(
        OwnedMonster monster,
        bool editing)
    {
        bool hasMonster =
            monster != null &&
            monster.monsterData != null;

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

        if (emptyIcon != null)
            emptyIcon.SetActive(!hasMonster);

        if (deadIcon != null)
            deadIcon.SetActive(
                hasMonster && monster.isDead);

        if (editHighlight != null)
            editHighlight.SetActive(editing);

        if (removeButton != null)
        {
            removeButton.gameObject.SetActive(
                editing && hasMonster);
        }

        slotButton.interactable = editing;
    }
}