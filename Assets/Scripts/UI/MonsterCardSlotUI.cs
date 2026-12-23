
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class MonsterCardSlotUI : MonoBehaviour
{
    [Header("Slot References")]
    [SerializeField] private Image cardIcon;

    [SerializeField] private TMP_Text quantityText;

    [SerializeField] private Button selectButton;

    [SerializeField] private GameObject selectionHighlight;

    public ItemData Card { get; private set; }

    public void Setup(
        ItemData card,
        int quantity,
        Action<ItemData> onSelected)
    {
        Card = card;

        bool hasCard = card != null && quantity > 0;

        cardIcon.sprite = hasCard
            ? card.icon
            : null;

        cardIcon.enabled =
            hasCard && card.icon != null;

        quantityText.text = hasCard
            ? "x" + quantity
            : "";

        quantityText.gameObject.SetActive(hasCard);

        selectButton.interactable = hasCard;

        selectButton.onClick.RemoveAllListeners();

        if (hasCard)
        {
            selectButton.onClick.AddListener(
                () => onSelected?.Invoke(Card)
            );
        }

        SetSelected(false);
    }

    public void SetSelected(bool selected)
    {
        if (selectionHighlight != null)
        {
            selectionHighlight.SetActive(
                selected && Card != null
            );
        }
    }

    public void SetInteractable(bool value)
    {
        selectButton.interactable =
            value && Card != null;
    }
}
