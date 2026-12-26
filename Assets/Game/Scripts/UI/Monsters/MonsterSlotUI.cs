
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class MonsterSlotUI : MonoBehaviour
{
    [Header("Monster Information")]
    [SerializeField] private Image monsterIcon;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text rarityText;

    [Header("Slot References")]
    [SerializeField] private Button slotButton;
    [SerializeField] private GameObject selectionHighlight;
    [SerializeField] private GameObject deadIcon;


    [SerializeField] private GameObject inPartyIcon;
    private OwnedMonster ownedMonster;

    public OwnedMonster Monster => ownedMonster;

    public void SetInParty(bool inParty)
    {
        if (inPartyIcon != null)
            inPartyIcon.SetActive(inParty);
    }
    public void Setup(
        OwnedMonster monster,
        Action<OwnedMonster> onSelected)
    {
        ownedMonster = monster;

        MonsterData data = monster.monsterData;

        monsterIcon.sprite = data.icon;
        monsterIcon.preserveAspect = true;
        Era.Hud.TamerScreenLayout.Box(monsterIcon.rectTransform,0,13,128,100);
        if (nameText) Era.Hud.TamerScreenLayout.Box(nameText.rectTransform,0,-51,146,25);
        if (levelText) Era.Hud.TamerScreenLayout.Box(levelText.rectTransform,4,82,64,28);
        Era.Hud.TamerScreenLayout.Caption(nameText, 21, 13);
        Era.Hud.TamerScreenLayout.Caption(levelText, 18, 12);
        monsterIcon.enabled = data.icon != null;

        if (nameText != null)
            nameText.text =
                string.IsNullOrEmpty(monster.nickname)
                ? data.monsterName
                : monster.nickname;

        if (levelText != null)
            levelText.text = "Lv. " + monster.level;

        if (rarityText != null)
            rarityText.text = data.rarity.ToString();

        if (deadIcon != null)
            deadIcon.SetActive(monster.isDead);

        slotButton.onClick.RemoveAllListeners();

        slotButton.onClick.AddListener(() =>
        {
            onSelected?.Invoke(ownedMonster);
        });

        SetSelected(false);
    }

    public void SetSelected(bool selected)
    {
        if (selectionHighlight != null)
            selectionHighlight.SetActive(selected);
    }
}
