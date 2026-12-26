using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;

public class PlayerCombat : MonoBehaviour
{
    public bool IsAttacking => isAttacking;

    [Header("Combat Settings")]
    [SerializeField] private float attackCooldown = 0.4f;
    [SerializeField] private float attackDuration = 0.3f;
    [SerializeField] private int attackDamage = 10;

    [Header("Attack Stamina")]
    [SerializeField] private PlayerStamina playerStamina;
    [SerializeField] private float attackStaminaCost = 10f;

    [Header("Components")]
    [SerializeField] private Animator animator;
    [SerializeField] private PlayerController playerController;

    [Header("Attack Point")]
    [SerializeField] private Transform attackPoint;
    [SerializeField] private float attackRadius = 0.5f;

    [Header("Directional Positions")]
    [SerializeField]
    private Vector2 upPosition =
        new Vector2(0, 0.8f);

    [SerializeField]
    private Vector2 downPosition =
        new Vector2(0, -0.8f);

    [SerializeField]
    private Vector2 leftPosition =
        new Vector2(-0.8f, 0);

    [SerializeField]
    private Vector2 rightPosition =
        new Vector2(0.8f, 0);

    [Header("Diagonal Attack Positions")]
    [SerializeField]
    private Vector2 upRightPosition =
        new Vector2(0.566f, 0.566f);

    [SerializeField]
    private Vector2 upLeftPosition =
        new Vector2(-0.566f, 0.566f);

    [SerializeField]
    private Vector2 downRightPosition =
        new Vector2(0.566f, -0.566f);

    [SerializeField]
    private Vector2 downLeftPosition =
        new Vector2(-0.566f, -0.566f);


    [Header("Smart Attack Assist")]

    [SerializeField]
    private bool enableAttackAssist = true;

    [SerializeField]
    private float targetDetectionRadius = 1.8f;

    [SerializeField]
    private float assistedAttackRange = 1.5f;

    [SerializeField, Range(0f, 2f)]
    private float facingPriority = 0.6f;

    [SerializeField]
    private LayerMask obstacleLayer;

    private MonsterHealth selectedAttackTarget;
    [Header("Enemy Detection")]
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private PlayerStats playerStats;

    public float CurrentAttackDamage =>
        playerStats != null
        ? playerStats.GetAttackDamage(attackDamage)
        : attackDamage;

    private bool isAttacking;
    private float nextAttackTime;

    private void Awake()
    {
        if (playerStamina == null)
            playerStamina = GetComponent<PlayerStamina>();

        if (playerStats == null)
            playerStats = GetComponent<PlayerStats>();

        if (playerController == null)
            playerController = GetComponent<PlayerController>();

        if (animator == null)
            animator = GetComponent<Animator>();
    }

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        if (Keyboard.current.jKey.wasPressedThisFrame)
            TryAttack();
    }

    public void OnAttackButtonPressed()
    {
        TryAttack();
    }
    private MonsterHealth FindBestAttackTarget()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(
            transform.position,
            targetDetectionRadius,
            enemyLayer
        );

        MonsterHealth bestTarget = null;

        float bestScore = float.PositiveInfinity;

        Vector2 facing =
            playerController.GetFacingDirection();

        HashSet<MonsterHealth> checkedMonsters =
            new HashSet<MonsterHealth>();

        foreach (Collider2D hit in hits)
        {
            MonsterHealth enemy =
                hit.GetComponentInParent<MonsterHealth>();

            if (enemy == null ||
                enemy.IsDead ||
                !enemy.gameObject.activeInHierarchy)
                continue;

            if (!checkedMonsters.Add(enemy))
                continue;

            Vector2 direction =
                (Vector2)enemy.transform.position -
                (Vector2)transform.position;

            float distance = direction.magnitude;

            if (distance > assistedAttackRange)
                continue;

            if (!HasClearAttackPath(enemy.transform))
                continue;

            float dot = Vector2.Dot(
                facing,
                direction.normalized
            );

            float score =
                distance + (1f - dot) * facingPriority;

            if (score < bestScore)
            {
                bestScore = score;
                bestTarget = enemy;
            }
        }

        return bestTarget;
    }
    private bool HasClearAttackPath(Transform target)
    {
        if (target == null)
            return false;

        Vector2 origin = transform.position;

        Vector2 direction =
            (Vector2)target.position - origin;

        RaycastHit2D[] hits = Physics2D.RaycastAll(
            origin,
            direction.normalized,
            direction.magnitude,
            obstacleLayer
        );

        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null ||
                hit.collider.isTrigger)
                continue;

            if (hit.collider.transform == transform ||
                hit.collider.transform.IsChildOf(transform))
                continue;

            if (hit.collider.transform == target ||
                hit.collider.transform.IsChildOf(target))
                continue;

            return false;
        }

        return true;
    }
    private void TryAttack()
    {
        if (CombatStatus.Stunned(this))
            return;
        if (DialogueUI.Instance != null &&
    DialogueUI.Instance.IsOpen)
        {
            return;
        }
        if (!isActiveAndEnabled)
            return;

        if (isAttacking || Time.time < nextAttackTime)
            return;

        if (playerStats != null && playerStats.IsDead)
            return;

        if (playerController == null ||
            animator == null ||
            attackPoint == null)
        {
            Debug.LogWarning(
                "Player combat references are missing!",
                this
            );

            return;
        }

        // Check and consume stamina.
        if (playerStamina == null)
        {
            Debug.LogWarning("PlayerStamina is missing!");
            return;
        }

        if (!playerStamina.UseStamina(
            Mathf.Max(0f, attackStaminaCost)))
        {
            Debug.Log("Not enough stamina!");
            return;
        }

        StartCoroutine(AttackRoutine());
    }

    private IEnumerator AttackRoutine()
    {
        isAttacking = true;

        float speedMultiplier =
            playerStats != null
            ? playerStats.AttackSpeedMultiplier
            : 1f;

        speedMultiplier =
            Mathf.Max(0.01f, speedMultiplier);

        nextAttackTime =
            Time.time + attackCooldown / speedMultiplier;

        animator.SetFloat(
            "AttackSpeedMultiplier",
            speedMultiplier
        );

        // Get the available attack animation direction.
        selectedAttackTarget = null;

        if (enableAttackAssist)
        {
            selectedAttackTarget = FindBestAttackTarget();

            if (selectedAttackTarget != null)
            {
                playerController.FaceAttackTarget(
                    selectedAttackTarget.transform.position
                );
            }
        }

        Vector2 direction =
            playerController.GetAttackDirection();

        // Match the hitbox to the animation direction.
        UpdateAttackPoint(direction);

        // Start the Attack Blend Tree.
        playerController.BeginAttackAnimation();

        // Wait until the damage impact.
        yield return new WaitForSeconds(
            0.1f / speedMultiplier
        );

        Collider2D[] enemies =
      Physics2D.OverlapCircleAll(
          attackPoint.position,
          attackRadius,
          enemyLayer
      );

        HashSet<MonsterHealth> damagedMonsters =
            new HashSet<MonsterHealth>();

        // Apply assisted damage to the selected target.
        if (selectedAttackTarget != null &&
            !selectedAttackTarget.IsDead)
        {
            float distance = Vector2.Distance(
                transform.position,
                selectedAttackTarget.transform.position
            );

            if (distance <= assistedAttackRange &&
                HasClearAttackPath(
                    selectedAttackTarget.transform))
            {
                damagedMonsters.Add(selectedAttackTarget);

                ApplyAttackDamage(selectedAttackTarget);
            }
        }

        foreach (Collider2D enemy in enemies)
        {
            MonsterHealth health =
                enemy.GetComponentInParent<MonsterHealth>();

            if (health == null || health.IsDead)
                continue;

            if (!HasClearAttackPath(health.transform))
                continue;

            if (!damagedMonsters.Add(health))
                continue;

            ApplyAttackDamage(health);
        }
        yield return new WaitForSeconds(
            attackDuration / speedMultiplier
        );

        isAttacking = false;

        // Return to Idle or Walk.
        playerController.EndAttackAnimation();
    }
    private void ApplyAttackDamage(MonsterHealth health)
    {
        if (health == null || health.IsDead)
            return;

        float damage =
            CombatDamageSystem.CalculateDamage(
                CurrentAttackDamage,

                playerStats != null
                    ? playerStats.CriticalChance
                    : 0f,

                playerStats != null
                    ? playerStats.CriticalDamage
                    : 150f,

                MonsterElement.Neutral,
                MonsterElement.Neutral,

                out bool isCritical
            );

        health.TakeDamage(damage, isCritical);
        if (!health.IsDead)
        {
            GetComponentInParent<CompanionDefense>()
                ?.NotifyPlayerAttack(health);
        }
        if (isCritical)
        {
            Debug.Log("PLAYER CRITICAL HIT!");
        }
    }
    public void CancelAttack()
    {
        StopAllCoroutines();
        selectedAttackTarget = null;
        isAttacking = false;
        nextAttackTime = 0f;

        if (playerController != null)
            playerController.EndAttackAnimation();
    }

    private void OnDisable()
    {
        CancelAttack();
    }

    private void UpdateAttackPoint(Vector2 direction)
    {
        if (attackPoint == null)
            return;

        float x = direction.x;
        float y = direction.y;

        // Diagonal directions.
        if (Mathf.Abs(x) > 0.1f &&
            Mathf.Abs(y) > 0.1f)
        {
            if (x > 0f && y > 0f)
                attackPoint.localPosition = upRightPosition;

            else if (x < 0f && y > 0f)
                attackPoint.localPosition = upLeftPosition;

            else if (x > 0f && y < 0f)
                attackPoint.localPosition = downRightPosition;

            else
                attackPoint.localPosition = downLeftPosition;

            return;
        }

        // Basic four directions.
        if (Mathf.Abs(x) > Mathf.Abs(y))
        {
            attackPoint.localPosition =
                x > 0f ? rightPosition : leftPosition;
        }
        else
        {
            attackPoint.localPosition =
                y > 0f ? upPosition : downPosition;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (attackPoint == null)
            return;

        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            attackPoint.position,
            attackRadius
        );
    }
}