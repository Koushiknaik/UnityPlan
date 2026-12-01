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
    [SerializeField] private float healthSmoothSpeed = 5f;

    [Header("Stamina UI")]
    [SerializeField] private Image staminaFill;
    [SerializeField] private float staminaSmoothSpeed = 5f;

    [Header("Player Information")]
    [SerializeField] private TMP_Text playerNameText;
    [SerializeField] private TMP_Text playerLevelText;

    private float targetHealth;
    private float targetStamina;

    private void Start()
    {
        if (playerStats != null)
        {
            targetHealth = playerStats.CurrentHealth / playerStats.MaxHealth;

            playerStats.OnHealthChanged += UpdateHealth;
            playerStats.OnLevelChanged += UpdateLevel;

            playerNameText.text = playerStats.PlayerName;
            playerLevelText.text = "Lv. " + playerStats.PlayerLevel;
        }

        if (playerStamina != null)
        {
            targetStamina = playerStamina.CurrentStamina / playerStamina.MaxStamina;

            playerStamina.OnStaminaChanged += UpdateStamina;
        }

        if (healthFill != null)
            healthFill.fillAmount = targetHealth;

        if (staminaFill != null)
            staminaFill.fillAmount = targetStamina;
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
    }

    private void UpdateHealth(float current, float max)
    {
        targetHealth = max > 0 ? current / max : 0;
    }

    private void UpdateStamina(float current, float max)
    {
        targetStamina = max > 0 ? current / max : 0;
    }

    private void UpdateLevel(int level)
    {
        if (playerLevelText != null)
            playerLevelText.text = "Lv. " + level;
    }

    private void OnDestroy()
    {
        if (playerStats != null)
        {
            playerStats.OnHealthChanged -= UpdateHealth;
            playerStats.OnLevelChanged -= UpdateLevel;
        }

        if (playerStamina != null)
            playerStamina.OnStaminaChanged -= UpdateStamina;
    }
}