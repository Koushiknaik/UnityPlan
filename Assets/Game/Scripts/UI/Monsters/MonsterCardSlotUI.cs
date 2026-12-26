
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
        cardIcon.preserveAspect = true;
        cardIcon.rectTransform.localScale = Vector3.one;
        Era.Hud.TamerScreenLayout.Box(cardIcon.rectTransform,0,6,74,72);
        Era.Hud.TamerScreenLayout.Caption(quantityText,17,12);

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
