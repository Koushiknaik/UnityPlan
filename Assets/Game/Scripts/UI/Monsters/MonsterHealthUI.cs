
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MonsterHealthUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private MonsterHealth monsterHealth;
    [SerializeField] private MonsterController monsterController;

    [Header("UI")]
    [SerializeField] private Image healthFill;
    [SerializeField] private TMP_Text monsterNameText;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private GameObject healthBarCanvas;
    [Header("Settings")]
    [SerializeField] private float smoothSpeed = 8f;

    private float targetFill = 1f;

    private void Start()
    {
        if (monsterHealth == null)
            monsterHealth = GetComponentInParent<MonsterHealth>();

        if (monsterController == null)
            monsterController = GetComponentInParent<MonsterController>();

        if (monsterHealth == null || healthFill == null)
        {
            Debug.LogError("Monster Health UI references missing!", this);
            enabled = false;
            return;
        }

        if (monsterController != null &&
            monsterController.Data != null &&
            monsterNameText != null)
        {
            MonsterData data = monsterController.Data;

            monsterNameText.text =
                "Lv. " + data.monsterLevel +
                " " + data.monsterName;
        }

        monsterHealth.OnHealthChanged += UpdateHealth;
        monsterHealth.OnDeath += HideHealthBar;

        healthFill.fillAmount = 1f;
    }

    private void Update()
    {
        if (monsterHealth.MaxHealth <= 0)
            return;

        UpdateHealth(
            monsterHealth.CurrentHealth,
            monsterHealth.MaxHealth
        );

        healthFill.fillAmount = Mathf.Lerp(
            healthFill.fillAmount,
            targetFill,
            Time.deltaTime * smoothSpeed
        );
    }

    private void UpdateHealth(float current, float max)
    {
        targetFill = max > 0 ? current / max : 0f;

        if (healthText != null)
        {
            healthText.text =
                Mathf.CeilToInt(current) + "/" +
                Mathf.CeilToInt(max);
        }
    }

    private void HideHealthBar()
    {
        if (healthBarCanvas != null)
        {
            healthBarCanvas.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (monsterHealth != null)
        {
            monsterHealth.OnHealthChanged -= UpdateHealth;
            monsterHealth.OnDeath -= HideHealthBar;
        }
    }
}
