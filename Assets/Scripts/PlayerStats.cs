using UnityEngine;
using System;

public class PlayerStats : MonoBehaviour
{
    [Header("Player Information")]
    [SerializeField] private string playerName = "Adventurer";
    [SerializeField] private int playerLevel = 1;

    [Header("Health")]
    [SerializeField] private float maxHealth = 100f;

    public string PlayerName => playerName;
    public int PlayerLevel => playerLevel;

    public float CurrentHealth { get; private set; }
    public float MaxHealth => maxHealth;

    public event Action<float, float> OnHealthChanged;
    public event Action OnPlayerDeath;
    public event Action<int> OnLevelChanged;

    private bool isDead;

    private void Awake()
    {
        CurrentHealth = maxHealth;
    }

    public void TakeDamage(float damage)
    {
        if (isDead || damage <= 0)
            return;

        CurrentHealth = Mathf.Max(0, CurrentHealth - damage);

        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);

        if (CurrentHealth <= 0)
        {
            isDead = true;
            OnPlayerDeath?.Invoke();
        }
    }

    public void Heal(float amount)
    {
        if (isDead || amount <= 0)
            return;

        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);

        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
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
}