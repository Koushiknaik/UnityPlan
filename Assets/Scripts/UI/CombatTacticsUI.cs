using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CombatTacticsUI : MonoBehaviour
{
    [Serializable]
    public class MonsterRow
    {
        public Image monsterIcon;
        public TMP_Text monsterName;
        public TMP_Text modeText;
        public TMP_Text levelText;
        public Button normalButton;
        public Button aggressiveButton;
        public Button defensiveButton;
        public Button stationaryButton;

        // Optional selection borders, in mode order.
        public GameObject[] selectedHighlights;

        // Optional status badge on the existing summon slot.
        public Image hudModeIcon;

        public Button GetButton(int mode)
        {
            switch (mode)
            {
                case 0: return normalButton;
                case 1: return aggressiveButton;
                case 2: return defensiveButton;
                case 3: return stationaryButton;
                default: return null;
            }
        }
    }

    [Header("Systems")]
    [SerializeField] private MonsterParty monsterParty;
    [SerializeField] private MonsterSummoner monsterSummoner;

    [Header("Panel")]
    [SerializeField] private GameObject tacticsPanel;
    [SerializeField] private Button openButton;
    [SerializeField] private Button closeButton;

    [Header("Rows (party slot 0, 1, 2)")]
    [SerializeField] private MonsterRow[] rows = new MonsterRow[3];

    [Header("Optional HUD mode sprites (Normal, Aggressive, Defensive, Stationary)")]
    [SerializeField] private Sprite[] modeIcons = new Sprite[4];

    [Header("Mode Colors")]
    [SerializeField] private Color normalColor = new Color(0.93f, 0.82f, 0.58f);
    [SerializeField] private Color aggressiveColor = new Color(1f, 0.34f, 0.34f);
    [SerializeField] private Color defensiveColor = new Color(0.36f, 0.68f, 1f);
    [SerializeField] private Color stationaryColor = new Color(0.44f, 0.87f, 0.55f);
    [SerializeField, Min(0.05f)] private float refreshInterval = 0.2f;

    private float nextRefresh;

    private void Awake()
    {
        if (tacticsPanel == gameObject)
        {
            Debug.LogError("CombatTacticsUI must be on an always-active object outside the tactics panel.", this);
            enabled = false;
            return;
        }

        if (openButton != null)
            openButton.onClick.AddListener(TogglePanel);
        if (closeButton != null)
            closeButton.onClick.AddListener(ClosePanel);

        if (rows != null)
        {
            for (int i = 0; i < rows.Length && i < MonsterParty.MaxPartySize; i++)
            {
                MonsterRow row = rows[i];
                if (row == null)
                    continue;

                int slot = i;
                for (int m = 0; m < 4; m++)
                {
                    Button button = row.GetButton(m);
                    if (button == null)
                        continue;

                    CompanionCombatMode selectedMode = (CompanionCombatMode)m;
                    button.onClick.AddListener(() => SetMode(slot, selectedMode));
                }
            }
        }

        ClosePanel();
        Refresh();
    }

    private void Update()
    {
        if (Time.unscaledTime < nextRefresh)
            return;

        nextRefresh = Time.unscaledTime + refreshInterval;
        Refresh();
    }

    public void TogglePanel()
    {
        if (tacticsPanel == null)
            return;

        if (tacticsPanel.activeSelf)
            ClosePanel();
        else
            OpenPanel();
    }

    public void OpenPanel()
    {
        if (tacticsPanel == null)
            return;

        tacticsPanel.SetActive(true);
        Refresh();
    }

    public void ClosePanel()
    {
        if (tacticsPanel != null && tacticsPanel != gameObject)
            tacticsPanel.SetActive(false);
    }

    public void SetMode(int slotIndex, CompanionCombatMode mode)
    {
        if (monsterParty == null)
            return;

        OwnedMonster monster = monsterParty.GetMonster(slotIndex);
        if (!IsAvailable(monster))
            return;

        // Store on the monster, not the party slot.
        monster.combatMode = mode;

        CompanionController companion = monsterSummoner != null
            ? monsterSummoner.GetSummonedCompanion(slotIndex)
            : null;

        if (companion != null && companion.Monster == monster)
            companion.SetCombatMode(mode);

        Refresh();
    }

    public void Refresh()
    {
        if (rows == null || monsterParty == null)
            return;

        for (int i = 0; i < rows.Length && i < MonsterParty.MaxPartySize; i++)
        {
            MonsterRow row = rows[i];
            if (row == null)
                continue;

            OwnedMonster monster = monsterParty.GetMonster(i);
            bool available = IsAvailable(monster);
            CompanionCombatMode mode = available
                ? monster.combatMode
                : CompanionCombatMode.Normal;

            CompanionController companion = monsterSummoner != null
                ? monsterSummoner.GetSummonedCompanion(i)
                : null;

            bool summoned = available && companion != null &&
                companion.Monster == monster;

            if (summoned)
                mode = companion.CombatMode;

            Color color = GetModeColor(mode);

            if (row.monsterIcon != null)
            {
                row.monsterIcon.sprite = available && monster.monsterData != null
                    ? monster.monsterData.icon
                    : null;

                row.monsterIcon.enabled = row.monsterIcon.sprite != null;
            }

            if (row.monsterName != null)
            {
                row.monsterName.text = available
                    ? (string.IsNullOrEmpty(monster.nickname) && monster.monsterData != null
                        ? monster.monsterData.monsterName
                        : monster.nickname)
                    : "Empty Slot";
            }
            if (row.levelText != null)
            {
                row.levelText.text = available
                    ? "Lv. " + monster.level
                    : "";
            }
            if (row.modeText != null)
            {
                row.modeText.text = available
                    ? mode.ToString()
                    : "No Monster";
                row.modeText.color = available ? color : Color.gray;
            }

            for (int m = 0; m < 4; m++)
            {
                Button button = row.GetButton(m);
                if (button != null)
                    button.interactable = available;

                if (row.selectedHighlights != null &&
                    m < row.selectedHighlights.Length &&
                    row.selectedHighlights[m] != null)
                {
                    row.selectedHighlights[m].SetActive(available && (int)mode == m);
                }
            }

            if (row.hudModeIcon != null)
            {
                int iconIndex = (int)mode;

                Sprite icon = modeIcons != null &&
                    iconIndex >= 0 && iconIndex < modeIcons.Length
                    ? modeIcons[iconIndex]
                    : null;

                row.hudModeIcon.sprite = icon;
                row.hudModeIcon.color = color;
                row.hudModeIcon.raycastTarget = false;
                row.hudModeIcon.enabled = available && icon != null;
            }
        }
    }

    private bool IsAvailable(OwnedMonster monster)
    {
        return monster != null && !monster.isDead && monster.currentHealth > 0f;
    }

    private Color GetModeColor(CompanionCombatMode mode)
    {
        switch (mode)
        {
            case CompanionCombatMode.Aggressive: return aggressiveColor;
            case CompanionCombatMode.Defensive: return defensiveColor;
            case CompanionCombatMode.Stationary: return stationaryColor;
            default: return normalColor;
        }
    }
}
