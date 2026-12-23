
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class InventorySlotUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Image itemIcon;
    [SerializeField] private TMP_Text quantityText;
    [SerializeField] private GameObject lockIcon;

    [Header("Selection")]
    [SerializeField] private Button slotButton;
    [SerializeField] private GameObject selectionHighlight;

    private int slotIndex;

    public void Initialize(
        int index,
        Action<int> onSelected)
    {
        slotIndex = index;

        slotButton.onClick.RemoveAllListeners();

        slotButton.onClick.AddListener(
            () => onSelected?.Invoke(slotIndex)
        );
    }

    public void UpdateSlot(
        ItemData item,
        int quantity,
        bool unlocked)
    {
        bool hasItem =
            unlocked && item != null && quantity > 0;

        lockIcon.SetActive(!unlocked);

        itemIcon.sprite = hasItem ? item.icon : null;

        itemIcon.enabled =
            hasItem && item.icon != null;

        quantityText.text =
            hasItem && quantity > 1
            ? quantity.ToString()
            : "";

        slotButton.interactable = unlocked;

        SetSelected(false);
    }

    public void SetSelected(bool selected)
    {
        if (selectionHighlight != null)
        {
            selectionHighlight.SetActive(selected);
        }
    }
}
