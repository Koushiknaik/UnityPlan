
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EvolutionProgressSlotUI : MonoBehaviour
{
    [Header("Monster")]
    [SerializeField] private Image monsterIcon;
    [SerializeField] private TMP_Text evolutionNameText;

    [Header("Health")]
    [SerializeField] private Image healthFill;
    [SerializeField] private TMP_Text healthPercentText;

    [Header("Evolution Progress")]
    [SerializeField] private Image progressFill;
    [SerializeField] private TMP_Text progressPercentText;
    [SerializeField] private TMP_Text evolutionTimerText;

    [Header("Aura")]
    [SerializeField] private TMP_Text auraTitleText;
    [SerializeField] private TMP_Text auraTimerText;
    [SerializeField] private TMP_Text auraIntervalText;
    [SerializeField] private Image auraProgressFill;
    [SerializeField] private GameObject auraWarning;

    [Header("Colors")]
    [SerializeField]
    private Color normalHealthColor =
        new Color32(120, 210, 70, 255);

    [SerializeField]
    private Color lowHealthColor =
        new Color32(230, 65, 65, 255);

    [SerializeField]
    private Color auraColor =
        new Color32(180, 110, 240, 255);

    [SerializeField]
    private Color warningColor =
        new Color32(255, 155, 40, 255);

    [SerializeField]
    private Color activeAuraColor =
        new Color32(255, 155, 40, 255);

    [Header("Settings")]
    [SerializeField] private float auraWarningTime = 3f;

    [SerializeField] private float lowHealthThreshold = 0.3f;

    public EvolutionSession Session { get; private set; }

    public void Setup(EvolutionSession session)
    {
        Session = session;
        if (monsterIcon) monsterIcon.preserveAspect = true;
        Era.Hud.TamerScreenLayout.Caption(evolutionNameText,18,13);
        Era.Hud.TamerScreenLayout.Caption(evolutionTimerText,17,12);

        if (Session == null)
            return;

        monsterIcon.sprite =
            Session.Monster.monsterData.icon;

        evolutionNameText.text =
            Session.Monster.nickname +
            " → " +
            Session.Evolution.evolvedMonster.monsterName;

        Refresh();
    }

    private void Update()
    {
        Refresh();
    }

    public void Refresh()
    {
        if (Session == null)
            return;

        RefreshHealth();
        RefreshEvolution();
        RefreshAura();
    }

    private void RefreshHealth()
    {
        float health = Session.HealthPercent;

        healthFill.fillAmount = health;

        healthPercentText.text =
            Mathf.CeilToInt(health * 100f) + "%";

        healthFill.color =
            health <= lowHealthThreshold
            ? lowHealthColor
            : normalHealthColor;
    }

    private void RefreshEvolution()
    {
        float progress = Session.EvolutionProgress;

        progressFill.fillAmount = progress;

        progressPercentText.text =
            Mathf.FloorToInt(progress * 100f) + "%";

        int seconds = Mathf.CeilToInt(
            Session.RemainingEvolutionTime
        );

        int minutes = seconds / 60;
        int remainingSeconds = seconds % 60;

        evolutionTimerText.text =
            minutes.ToString("00") +
            ":" +
            remainingSeconds.ToString("00");
    }

    private void RefreshAura()
    {
        // Aura is currently releasing
        if (Session.IsAuraActive)
        {
            auraTitleText.text = "Aura Active";

            auraTimerText.text =
                Mathf.CeilToInt(
                    Session.RemainingAuraDuration
                ).ToString("00") + "s";

            auraIntervalText.text = "Releasing aura";

            auraProgressFill.fillAmount =
                Session.AuraProgress;

            auraProgressFill.color = activeAuraColor;
            auraTimerText.color = activeAuraColor;

            auraWarning.SetActive(false);

            return;
        }

        // Evolution will finish before the next aura
        if (!Session.HasNextAura)
        {
            auraTitleText.text = "Aura Release";

            auraTimerText.text = "--";

            auraIntervalText.text = "No more aura";

            auraProgressFill.fillAmount = 0f;

            auraProgressFill.color = auraColor;
            auraTimerText.color = auraColor;

            auraWarning.SetActive(false);

            return;
        }

        // Waiting for the next aura release
        auraTitleText.text = "Next Aura Release";

        auraTimerText.text =
            Mathf.CeilToInt(
                Session.RemainingAuraTime
            ).ToString("00") + "s";

        auraIntervalText.text =
            "Duration: " +
            Session.Evolution.auraDuration + "s";

        auraProgressFill.fillAmount =
            Session.AuraProgress;

        bool warning =
            Session.RemainingAuraTime <= auraWarningTime;

        auraProgressFill.color =
            warning ? warningColor : auraColor;

        auraTimerText.color =
            warning ? warningColor : auraColor;

        auraWarning.SetActive(warning);
    }
}
