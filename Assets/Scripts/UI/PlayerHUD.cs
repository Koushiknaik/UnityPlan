using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerHUD : MonoBehaviour
{
    [Header("Player Components")]
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private PlayerStamina playerStamina;

    [Header("Health UI")]
    [SerializeField] private Image healthFill;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private float healthSmoothSpeed = 5f;

    [Header("Stamina UI")]
    [SerializeField] private Image staminaFill;
    [SerializeField] private TMP_Text staminaText;
    [SerializeField] private float staminaSmoothSpeed = 5f;

    [Header("Experience UI")] 
    [SerializeField] private Image experienceFill;
    [SerializeField] private TMP_Text experienceText;
    [SerializeField] private float experienceSmoothSpeed = 5f;

    [Header("Player Information")]
    [SerializeField] private TMP_Text playerNameText;
    [SerializeField] private TMP_Text playerLevelText;

    private float targetHealth;
    private float targetStamina;
    private float targetExperience;

    private int displayedLevel;

    private void Start()
    {
        if (playerStats != null)
        {
            playerStats.OnHealthChanged += UpdateHealth;
            playerStats.OnLevelChanged += UpdateLevel;
            playerStats.OnExperienceChanged += UpdateExperience;

            UpdateHealth(
                playerStats.CurrentHealth,
                playerStats.MaxHealth
            );

            if (playerNameText != null)
                playerNameText.text = playerStats.PlayerName;

            displayedLevel = playerStats.PlayerLevel;

            UpdateLevel(playerStats.PlayerLevel);

            UpdateExperience(
                playerStats.CurrentExperience,
                playerStats.RequiredExperience
            );
        }

        if (playerStamina != null)
        {
            playerStamina.OnStaminaChanged += UpdateStamina;

            UpdateStamina(
                playerStamina.CurrentStamina,
                playerStamina.MaxStamina
            );
        }

        if (healthFill != null)
            healthFill.fillAmount = targetHealth;

        if (staminaFill != null)
            staminaFill.fillAmount = targetStamina;

        if (experienceFill != null)
        {
            experienceFill.fillAmount = targetExperience;
        }
    }

    private void Update()
    {
        if (healthFill != null)
        {
            healthFill.fillAmount = Mathf.Lerp(
                healthFill.fillAmount,
                targetHealth,
                healthSmoothSpeed * Time.deltaTime
            );
        }

        if (staminaFill != null)
        {
            staminaFill.fillAmount = Mathf.Lerp(
                staminaFill.fillAmount,
                targetStamina,
                staminaSmoothSpeed * Time.deltaTime
            );
        }

        if (experienceFill != null)
        {
            experienceFill.fillAmount = Mathf.Lerp(
                experienceFill.fillAmount,
                targetExperience,
                experienceSmoothSpeed * Time.deltaTime
            );
        }
    }

    private void UpdateHealth(float current, float max)
    {
        targetHealth = max > 0
            ? Mathf.Clamp01(current / max)
            : 0f;

        if (healthText != null)
        {
            healthText.text =
                Mathf.CeilToInt(current) + " / " +
                Mathf.CeilToInt(max);
        }
    }

    private void UpdateStamina(float current, float max)
    {
        targetStamina = max > 0
            ? Mathf.Clamp01(current / max)
            : 0f;

        if (staminaText != null)
        {
            staminaText.text =
                Mathf.CeilToInt(current) + " / " +
                Mathf.CeilToInt(max);
        }
    }

    private void UpdateExperience(int current, int required)
    {
        targetExperience = required > 0
            ? Mathf.Clamp01((float)current / required)
            : 0f;

        if (experienceText != null)
        {
            experienceText.text =
                current + " / " + required;
        }
    }

    private void UpdateLevel(int level)
    {
        if (playerLevelText != null)
            playerLevelText.text = "Lv. " + level;

        if (level > displayedLevel)
        {
            if (experienceFill != null)
                experienceFill.fillAmount = 0f;
        }

        displayedLevel = level;
    }

    private void OnDestroy()
    {
        if (playerStats != null)
        {
            playerStats.OnHealthChanged -= UpdateHealth;
            playerStats.OnLevelChanged -= UpdateLevel;
            playerStats.OnExperienceChanged -= UpdateExperience;
        }

        if (playerStamina != null)
            playerStamina.OnStaminaChanged -= UpdateStamina;
    }
}