using System;
using UnityEngine;

[RequireComponent(typeof(CompanionController))]
public class CompanionHealth : MonoBehaviour
{
    private bool deathProcessed;
    [Header("References")]
    [SerializeField] private CompanionController companion;
    [SerializeField] private HitEffect hitEffect;
    [Header("Evolution Vulnerability")]
    [SerializeField] private bool evolutionVulnerability;

    [SerializeField] private float evolutionCriticalMultiplier = 1f;

    public bool HasEvolutionVulnerability =>
        evolutionVulnerability;

    public float EvolutionCriticalMultiplier =>
        evolutionCriticalMultiplier;

    public void EnableEvolutionVulnerability(float multiplier)
    {
        evolutionVulnerability = true;

        evolutionCriticalMultiplier =
            Mathf.Max(1f, multiplier);
    }

    public void DisableEvolutionVulnerability()
    {
        evolutionVulnerability = false;

        evolutionCriticalMultiplier = 1f;
    }

    public event Action OnHealthChanged;
    public event Action OnDeath;
    public event Action OnEvolutionFailed;
    public OwnedMonster Monster => companion.Monster;

    public float CurrentHealth =>
        Monster != null ? Monster.currentHealth : 0f;

    public float MaxHealth =>
        Monster != null ? Monster.maxHealth : 1f;

    public bool IsDead =>
        Monster == null ||
        Monster.isDead ||
        CurrentHealth <= 0f;

    private void Awake()
    {
        if (companion == null)
            companion = GetComponent<CompanionController>();

        if (hitEffect == null)
            hitEffect = GetComponent<HitEffect>();
    }
    public void RefreshHealth()
    {
        OnHealthChanged?.Invoke();
    }
    public void TakeDamage(
    float damage,
    MonsterHealth attacker,
    bool isCritical = false)
    {
        if (IsDead || damage <= 0f)
            return;

        float finalDamage =
   CombatDamageSystem.ApplyDefense(
       damage,
       Monster.defense * PlayerInventory.BondFactor(Monster.favorability) *
       CombatStatus.Factor(
           this,
           SkillStatusKind.Defense
       )
   );

        finalDamage = CombatStatus.Absorb(
            this,
            finalDamage
        );

        if (finalDamage <= 0f)
            return;

        float previousHealth = Monster.currentHealth;

        Monster.currentHealth = Mathf.Max(
            0f,
            Monster.currentHealth - finalDamage
        );

        float actualDamage =
            previousHealth - Monster.currentHealth;

        if (hitEffect != null)
            hitEffect.PlayHitEffect(
     actualDamage,
     isCritical
 );

        if (Monster.currentHealth <= 0f)
        {
            Monster.isDead = true;

            OnHealthChanged?.Invoke();

            Die();
            return;
        }

        OnHealthChanged?.Invoke();

        companion.Retaliate(attacker);
    }

    private void Die()
    {
        if (deathProcessed || Monster == null)
            return;

        deathProcessed = true;

        Monster.currentHealth = 0f;
        Monster.isDead = true;

        if (companion.IsEvolving)
        {
            OnEvolutionFailed?.Invoke();
            return;
        }
        // Play companion death sound.
        AudioManager.Instance?.PlaySoundAtPosition(
            SoundType.MonsterDeath,
            transform.position
        );

        OnDeath?.Invoke();
    }
    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f)
            return;

        Monster.currentHealth = Mathf.Min(
            Monster.maxHealth,
            Monster.currentHealth + amount
        );

        OnHealthChanged?.Invoke();
    }

    public void ResetAfterEvolutionFailure()
    {
        deathProcessed = false;

        OnHealthChanged?.Invoke();
    }
}