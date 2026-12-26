
using UnityEngine;
using System;

public class PlayerStats : MonoBehaviour
{
    [Header("Player Information")]
    [SerializeField] private string playerName = "Adventurer";
    [SerializeField] private int playerLevel = 1;

    [Header("Health")]
    [SerializeField] private float maxHealth = 100f;

    [Header("Hit Effects")]
    [SerializeField] private HitEffect hitEffect;

    [Header("Damage Immunity")]
    [SerializeField] private PlayerInvulnerability invulnerability;

    [Header("Attack Speed")]

    [Min(0f)]
    [SerializeField] private float baseSpeed = 10f;

    public float Speed =>
        baseSpeed * Mathf.Pow(
            1.03f,
            PlayerLevel - 1
        );
    public float AttackSpeedMultiplier =>
        AttackSpeedSystem.GetMultiplier(Speed) *
        CombatStatus.Factor(
            this,
            SkillStatusKind.AttackSpeed
        );
    public string PlayerName => playerName;
    public int PlayerLevel => playerLevel;

    public float CurrentHealth { get; private set; }
    public float MaxHealth => maxHealth;

    public bool IsDead => isDead;

    public event Action<float, float> OnHealthChanged;
    public event Action OnPlayerDeath;
    public event Action OnPlayerRespawn;
    public event Action<int> OnLevelChanged;

    private bool isDead;

    [Header("Combat Stats")]
    [SerializeField] private float baseDefense = 5f;

    public float AttackMultiplier =>
        Mathf.Pow(1.08f, PlayerLevel - 1);

    public float Defense =>
        baseDefense * Mathf.Pow(1.05f, PlayerLevel - 1);

    [Header("Critical Stats")]

    [Range(0f, 100f)]
    [SerializeField] private float criticalChance = 5f;

    [Min(100f)]
    [SerializeField] private float criticalDamage = 150f;

    public float CriticalChance =>
        CombatStatus.Crit(this, criticalChance);

    public float CriticalDamage => criticalDamage;

    public float GetAttackDamage(float baseDamage)
    {
        return baseDamage *
            AttackMultiplier *
            CombatStatus.Factor(
                this,
                SkillStatusKind.Attack
            );
    }
    [Header("Experience")]
    [SerializeField] private int currentExperience = 0;

    public int CurrentExperience => currentExperience;

    public int RequiredExperience =>
        ExperienceSystem.GetRequiredExperience(playerLevel);

    public event Action<int, int> OnExperienceChanged;
    private void Awake()
    {
        CurrentHealth = maxHealth;
        if (invulnerability == null)
            invulnerability = GetComponent<PlayerInvulnerability>();
        if (hitEffect == null)
            hitEffect = GetComponent<HitEffect>();
    }
    public void TakeDamage(
     float damage,
     bool isCritical = false)
    {
        if (isDead || damage <= 0)
            return;

        // Ignore damage during immunity.
        if (invulnerability != null &&
            invulnerability.IsInvulnerable)
        {
            return;
        }

        damage = CombatDamageSystem.ApplyDefense(
      damage,
      Defense *
      CombatStatus.Factor(
          this,
          SkillStatusKind.Defense
      )
  );

        damage = CombatStatus.Absorb(this, damage);

        if (damage <= 0f)
            return;

        float previousHealth = CurrentHealth;
    
        CurrentHealth = Mathf.Max(
            0,
            CurrentHealth - damage
        );

        float actualDamage =
        previousHealth - CurrentHealth;
        if(actualDamage>0f) AudioManager.Instance?.PlaySound(SoundType.PlayerHit);

        if (hitEffect != null)
            hitEffect.PlayHitEffect(
        actualDamage,
        isCritical
        );

        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

        if (CurrentHealth <= 0)
        {
            isDead = true;

            if (invulnerability != null)
                invulnerability.ClearImmunity();

            AudioManager.Instance?.PlaySound(SoundType.PlayerDeath);
            OnPlayerDeath?.Invoke();
            return;
        }

        // Activate immunity after a successful hit.
        if (invulnerability != null)
            invulnerability.ActivateHitImmunity();
    }
    public void Heal(float amount)
    {
        if (isDead || amount <= 0)
            return;
        amount *= CombatStatus.Factor(
    this,
    SkillStatusKind.HealingReceived
);
        CurrentHealth = Mathf.Min(
            maxHealth,
            CurrentHealth + amount
        );

        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    public void Respawn()
    {
        CombatStatus.ClearAll(this);
        isDead = false;
        CurrentHealth = maxHealth;

        if (invulnerability != null)
            invulnerability.ActivateRespawnImmunity();

        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        AudioManager.Instance?.PlaySound(SoundType.PlayerRespawn);
        OnPlayerRespawn?.Invoke();
    }

    public void SetLevel(int newLevel)
    {
        playerLevel = Mathf.Max(1, newLevel);
        OnLevelChanged?.Invoke(playerLevel);
    }

    public void SetPlayerName(string newName)
    {
        playerName = newName;
    }

    public void AddExperience(int amount)
    {
        if (amount <= 0 || isDead)
            return;

        currentExperience += amount;

        while (currentExperience >= RequiredExperience)
        {
            currentExperience -= RequiredExperience;

            LevelUp();
        }

        OnExperienceChanged?.Invoke(
            currentExperience,
            RequiredExperience
        );
    }

    public void LoadSaveData(PlayerSaveData data)
    {
        if (data == null)
            return;

        playerName = string.IsNullOrWhiteSpace(data.playerName)
            ? "Adventurer"
            : data.playerName;

        playerLevel = Mathf.Max(1, data.level);

        currentExperience = Mathf.Clamp(
            data.experience,
            0,
            Mathf.Max(0, RequiredExperience - 1)
        );

        maxHealth = Mathf.Max(1f, data.maxHealth);

        CurrentHealth = Mathf.Clamp(
            data.currentHealth,
            1f,
            maxHealth
        );

        isDead = false;

        if (invulnerability != null)
            invulnerability.ClearImmunity();

        // Refresh all connected UI.
        OnLevelChanged?.Invoke(playerLevel);

        OnHealthChanged?.Invoke(
            CurrentHealth,
            maxHealth
        );

        OnExperienceChanged?.Invoke(
            currentExperience,
            RequiredExperience
        );
    }
    private void LevelUp()
    {
        // Increase maximum HP.
        float previousMaxHealth = maxHealth;

        maxHealth = Mathf.Ceil(maxHealth * 1.08f);

        float healthIncrease =
            maxHealth - previousMaxHealth;

        CurrentHealth = Mathf.Min(
            maxHealth,
            CurrentHealth + healthIncrease
        );

        // Increase maximum stamina.
        PlayerStamina stamina =
            GetComponent<PlayerStamina>();

        if (stamina != null)
        {
            stamina.IncreaseMaxStamina(1.05f);
        }

        // Increase level.
        // Attack and defense scale automatically.
        SetLevel(playerLevel + 1);

        OnHealthChanged?.Invoke(
            CurrentHealth,
            maxHealth
        );

        Debug.Log(
            "PLAYER LEVEL UP!" +
            " | Level: " + playerLevel +
            " | HP: " + maxHealth +
            " | Defense: " + Defense.ToString("F2") +
            " | Attack Multiplier: " +
            AttackMultiplier.ToString("F2")
        );
    }
}
