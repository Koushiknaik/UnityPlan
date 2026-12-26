
using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EvolutionPathSlotUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Image evolutionIcon;
    [SerializeField] private TMP_Text pathNameText;
    [SerializeField] private GameObject selectedFrame;
    [SerializeField] private GameObject lockIcon;
    [SerializeField] private Button selectButton;

    public MonsterEvolutionData Evolution
    {
        get;
        private set;
    }

    public void Setup(
        MonsterEvolutionData evolution,
        Action<MonsterEvolutionData> onSelected)
    {
        Evolution = evolution;

        Sprite icon = evolution.evolutionIcon;

        if (icon == null &&
            evolution.evolvedMonster != null)
        {
            icon = evolution.evolvedMonster.icon;
        }

        evolutionIcon.sprite = icon;
        evolutionIcon.preserveAspect = true;
        Era.Hud.TamerScreenLayout.Caption(pathNameText,24,15);
        evolutionIcon.enabled = icon != null;

        pathNameText.text = evolution.evolutionName;

        selectButton.onClick.RemoveAllListeners();

        selectButton.onClick.AddListener(
            () => onSelected?.Invoke(Evolution)
        );

        SetSelected(false);
    }

    public void SetSelected(bool selected)
    {
        if (selectedFrame != null)
            selectedFrame.SetActive(selected);
    }

    public void SetLocked(bool locked)
    {
        if (lockIcon != null)
            lockIcon.SetActive(locked);
    }
}
