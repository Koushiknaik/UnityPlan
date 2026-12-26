using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class RecoveryTargetSlotUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Image targetIcon;
    [SerializeField] private TMP_Text targetNameText;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private Image healthFill;
    [SerializeField] private TMP_Text buttonText;
    [SerializeField] private Button useButton;

    public void Setup(
        Sprite icon,
        string targetName,
        int level,
        float currentValue,
        float maxValue,
        bool canUse,
        string actionText,
        Action onUse)
    {
        targetIcon.sprite = icon;
        targetIcon.preserveAspect = true;
        Era.Hud.TamerScreenLayout.Caption(targetNameText,21,14);
        Era.Hud.TamerScreenLayout.Caption(buttonText,20,14);
        Era.Hud.TamerScreenLayout.Caption(healthText,14,10);
        targetIcon.enabled = icon != null;

        targetNameText.text = targetName;

        levelText.text = "Lv. " + level;

        healthText.text =
            Mathf.CeilToInt(currentValue) +
            " / " +
            Mathf.CeilToInt(maxValue);

        healthFill.fillAmount =
            maxValue > 0f
            ? Mathf.Clamp01(currentValue / maxValue)
            : 0f;

        buttonText.text = actionText;

        useButton.interactable = canUse;

        useButton.onClick.RemoveAllListeners();

        if (canUse)
        {
            useButton.onClick.AddListener(
                () => onUse?.Invoke()
            );
        }
    }
}
