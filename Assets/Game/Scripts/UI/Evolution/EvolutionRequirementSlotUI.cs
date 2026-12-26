
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EvolutionRequirementSlotUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Image requirementIcon;
    [SerializeField] private TMP_Text requirementNameText;
    [SerializeField] private TMP_Text requirementValueText;

    [SerializeField] private GameObject checkIcon;
    [SerializeField] private GameObject crossIcon;

    [Header("Status Colors")]
    [SerializeField]
    private Color availableColor =
        new Color32(120, 220, 100, 255);

    [SerializeField]
    private Color unavailableColor =
        new Color32(240, 90, 90, 255);

    public void Setup(
        Sprite icon,
        string requirementName,
        string requirementValue,
        bool isMet)
    {
        requirementIcon.sprite = icon;
        requirementIcon.preserveAspect = true;
        Era.Hud.TamerScreenLayout.Caption(requirementNameText,22,14);
        Era.Hud.TamerScreenLayout.Caption(requirementValueText,21,13);
        requirementIcon.enabled = icon != null;

        requirementNameText.text = requirementName;
        requirementValueText.text = requirementValue;

        requirementValueText.color = isMet
            ? availableColor
            : unavailableColor;

        if (checkIcon != null)
            checkIcon.SetActive(isMet);

        if (crossIcon != null)
            crossIcon.SetActive(!isMet);
    }
}
