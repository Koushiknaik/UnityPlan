using UnityEngine;

[RequireComponent(typeof(PlayerStats))]
public class PlayerHealthRecovery : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private PlayerCombat playerCombat;

    [Header("Natural Health Recovery")]
    [SerializeField] private bool enableNaturalRecovery = true;

    [Min(0f)]
    [SerializeField] private float recoveryDelay = 10f;

    [Min(0f)]
    [SerializeField] private float recoveryPercentPerSecond = 0.5f;

    [Min(0.1f)]
    [SerializeField] private float recoveryInterval = 1f;

    private float lastCombatTime;
    private float recoveryTimer;
    private float previousHealth;

    private void Awake()
    {
        if (playerStats == null)
            playerStats = GetComponent<PlayerStats>();

        if (playerCombat == null)
            playerCombat = GetComponent<PlayerCombat>();
    }

    private void OnEnable()
    {
        previousHealth = playerStats.CurrentHealth;

        playerStats.OnHealthChanged += OnHealthChanged;
        playerStats.OnPlayerRespawn += OnRespawn;

        ResetRecoveryDelay();
    }

    private void OnDisable()
    {
        playerStats.OnHealthChanged -= OnHealthChanged;
        playerStats.OnPlayerRespawn -= OnRespawn;
    }

    private void Update()
    {
        if (playerStats.IsDead)
        {
            ResetRecoveryDelay();
            return;
        }

        // Pause recovery while attacking.
        if (playerCombat != null &&
            playerCombat.IsAttacking)
        {
            ResetRecoveryDelay();
            return;
        }

        if (!enableNaturalRecovery)
            return;

        if (playerStats.CurrentHealth >=
            playerStats.MaxHealth)
        {
            recoveryTimer = 0f;
            return;
        }

        // Wait after combat.
        if (Time.time - lastCombatTime < recoveryDelay)
            return;

        recoveryTimer += Time.deltaTime;

        if (recoveryTimer >= recoveryInterval)
        {
            float healAmount =
                playerStats.MaxHealth *
                (recoveryPercentPerSecond / 100f) *
                recoveryTimer;

            recoveryTimer = 0f;

            playerStats.Heal(healAmount);
        }
    }

    private void OnHealthChanged(
        float currentHealth,
        float maxHealth)
    {
        // Receiving damage resets recovery.
        if (currentHealth < previousHealth)
        {
            ResetRecoveryDelay();
        }

        previousHealth = currentHealth;
    }

    private void OnRespawn()
    {
        previousHealth = playerStats.CurrentHealth;

        ResetRecoveryDelay();
    }

    public void ResetRecoveryDelay()
    {
        lastCombatTime = Time.time;
        recoveryTimer = 0f;
    }
}