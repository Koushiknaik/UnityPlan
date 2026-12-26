
using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EvolutionMonsterSlotUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Image monsterIcon;
    [SerializeField] private TMP_Text monsterNameText;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text elementText;
    [SerializeField] private TMP_Text starsText;

    [SerializeField] private GameObject selectedFrame;
    [SerializeField] private Button selectButton;

    public OwnedMonster Monster { get; private set; }

    public void Setup(
        OwnedMonster monster,
        Action<OwnedMonster> onSelected)
    {
        Monster = monster;

        MonsterData data = monster.monsterData;

        monsterIcon.sprite = data.icon;
        monsterIcon.preserveAspect = true;
        Era.Hud.TamerScreenLayout.Caption(monsterNameText,20,13);
        Era.Hud.TamerScreenLayout.Caption(starsText,18,10);
        monsterIcon.enabled = data.icon != null;

        monsterNameText.text = monster.nickname;
        levelText.text = "Lv. " + monster.level;
        elementText.text = data.element.ToString();

        starsText.text = new string(
            '★',
            Mathf.Clamp(monster.stars, 1, 10)
        );

        selectButton.onClick.RemoveAllListeners();

        selectButton.onClick.AddListener(
            () => onSelected?.Invoke(Monster)
        );

        SetSelected(false);
    }

    public void SetSelected(bool selected)
    {
        if (selectedFrame != null)
            selectedFrame.SetActive(selected);
    }
}
