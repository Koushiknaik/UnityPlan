
using UnityEngine;
using System;
using System.Collections;

[RequireComponent(typeof(MonsterController))]
public class MonsterHealth : MonoBehaviour
{
    [Header("Components")]
    [SerializeField] private MonsterController monsterController;
    [SerializeField] private Animator animator;

    [Header("Death Settings")]
    [SerializeField] private string deathAnimationName = "Death";
    [SerializeField] private float deathAnimationDuration = 0.8f;
    private bool healthRestoredFromSave;
    [Header("Hit Effects")]
    [SerializeField] private HitEffect hitEffect;
    public float CurrentHealth { get; private set; }
    public float MaxHealth { get; private set; }
    public bool IsDead { get; private set; }

    public event Action<float, float> OnHealthChanged;
    public event Action OnDeath;

    private void Awake()
    {
        if (monsterController == null)
            monsterController = GetComponent<MonsterController>();

        if (animator == null)
            animator = GetComponent<Animator>();


        if (hitEffect == null)
            hitEffect = GetComponent<HitEffect>();
    }

    private void Start()
    {
        if (monsterController.Data == null)
        {
            Debug.LogError(
                "Monster Data is missing!", this
            );

            enabled = false;
            return;
        }

        if (healthRestoredFromSave)
            return;

        MaxHealth = monsterController.Data.maxHealth;
        CurrentHealth = MaxHealth;

        OnHealthChanged?.Invoke(
            CurrentHealth,
            MaxHealth
        );
    }
    public bool RestoreHealthFromSave(float savedHealth)
    {
        if (monsterController == null ||
            monsterController.Data == null)
        {
            return false;
        }

        if (float.IsNaN(savedHealth) ||
            float.IsInfinity(savedHealth) ||
            savedHealth <= 0f ||
            IsDead)
        {
            return false;
        }

        float maximumHealth =
            monsterController.Data.maxHealth;

        if (maximumHealth <= 0f ||
            float.IsNaN(maximumHealth) ||
            float.IsInfinity(maximumHealth))
        {
            return false;
        }

        MaxHealth = maximumHealth;

        CurrentHealth = Mathf.Min(
            savedHealth,
            MaxHealth
        );

        IsDead = false;

        healthRestoredFromSave = true;

        OnHealthChanged?.Invoke(
            CurrentHealth,
            MaxHealth
        );

        return true;
    }
    public void TakeDamage(
      float damage,
      bool isCritical = false)
    {
        if (IsDead || damage <= 0 || MaxHealth <= 0)
            return;
        damage = CombatDamageSystem.ApplyDefense(
      damage,
      monsterController.Data.defense *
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

        float actualDamage = previousHealth - CurrentHealth;
        if(actualDamage>0f) AudioManager.Instance?.PlaySoundAtPosition(SoundType.MonsterHit,transform.position);

        if (hitEffect != null)
            hitEffect.PlayHitEffect(
     actualDamage,
     isCritical
 );

        OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);

        if (CurrentHealth <= 0)
            Die();
    }

    private void Die()
    {
        if (IsDead)
            return;

        IsDead = true;
        // Report monster defeat to the quest system.
        if (monsterController.Data != null)
        {
            QuestManager.Instance?.ReportProgress(
                QuestObjectiveType.DefeatMonster,
                monsterController.Data.monsterID,
                1
            );
        }
        // Play monster death sound.
        AudioManager.Instance?.PlaySoundAtPosition(
            SoundType.MonsterDeath,
            transform.position
        );

        // Distribute experience.
        if (monsterController.Data != null &&
            monsterController.Player != null)
        {
            PlayerStats player =
                monsterController.Player
                .GetComponentInParent<PlayerStats>();

            ExperienceSystem.DistributeExperience(
                monsterController.Data.monsterLevel,
                player
            );
        }

        monsterController.enabled = false;

        Rigidbody2D rb = GetComponent<Rigidbody2D>();

        if (rb != null)
            rb.simulated = false;

        foreach (Collider2D col
            in GetComponentsInChildren<Collider2D>())
        {
            col.enabled = false;
        }
        DropMonsterCard();

        SaveManager.Instance?.RequestSave();

        OnDeath?.Invoke();

        StartCoroutine(DeathRoutine());
    }
    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f)
            return;

        CurrentHealth = Mathf.Min(
            MaxHealth,
            CurrentHealth + amount
        );

        OnHealthChanged?.Invoke(
            CurrentHealth,
            MaxHealth
        );
    }
    private IEnumerator DeathRoutine()
    {
        if (animator != null &&
            !string.IsNullOrEmpty(deathAnimationName) &&
            (animator.HasState(0, Animator.StringToHash(deathAnimationName)) ||
             animator.HasState(0, Animator.StringToHash("Base Layer." + deathAnimationName))))
        {
            animator.Play(deathAnimationName, 0, 0f);

            yield return new WaitForSeconds(
                deathAnimationDuration
            );
        }

       

        Destroy(gameObject);
    }

    private void DropMonsterCard()
    {
        GameObject cardPrefab =
            monsterController.Data.monsterCardPrefab;

        if (cardPrefab == null)
        {
            Debug.LogError("Monster card prefab is missing!", this);
            return;
        }

        Instantiate(
            cardPrefab,
            transform.position,
            Quaternion.identity
        );
    }
}
