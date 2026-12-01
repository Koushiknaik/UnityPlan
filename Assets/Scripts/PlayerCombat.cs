using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class PlayerCombat : MonoBehaviour
{

    public bool IsAttacking => isAttacking;
    [Header("Combat Settings")]
    [SerializeField] private float attackCooldown = 0.4f;
    [SerializeField] private float attackDuration = 0.3f;
    [SerializeField] private int attackDamage = 10;

    [Header("Components")]
    [SerializeField] private Animator animator;
    [SerializeField] private PlayerController playerController;

    [Header("Attack Point")]
    [SerializeField] private Transform attackPoint;
    [SerializeField] private float attackRadius = 0.5f;

    [Header("Directional Positions")]
    [SerializeField] private Vector2 upPosition = new Vector2(0, 0.8f);
    [SerializeField] private Vector2 downPosition = new Vector2(0, -0.8f);
    [SerializeField] private Vector2 leftPosition = new Vector2(-0.8f, 0);
    [SerializeField] private Vector2 rightPosition = new Vector2(0.8f, 0);

    [Header("Enemy Detection")]
    [SerializeField] private LayerMask enemyLayer;

    private bool isAttacking;
    private float nextAttackTime;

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
    private void TryAttack()
    {
        if (isAttacking || Time.time < nextAttackTime)
            return;

        StartCoroutine(AttackRoutine());
    }

    private IEnumerator AttackRoutine()
    {
        isAttacking = true;
        nextAttackTime = Time.time + attackCooldown;

        string direction = playerController.GetFacingDirectionName();

        UpdateAttackPoint(direction);

        animator.Play(direction + "AttackAnimation");

        yield return new WaitForSeconds(0.1f);

        Collider2D[] enemies = Physics2D.OverlapCircleAll(
            attackPoint.position,
            attackRadius,
            enemyLayer
        );

        foreach (Collider2D enemy in enemies)
        {
            EnemyHealth health = enemy.GetComponent<EnemyHealth>();

            if (health != null)
                health.TakeDamage(attackDamage);
        }

        yield return new WaitForSeconds(attackDuration);

        isAttacking = false;
    }

    private void UpdateAttackPoint(string direction)
    {
        switch (direction)
        {
            case "Up":
                attackPoint.localPosition = upPosition;
                break;

            case "Down":
                attackPoint.localPosition = downPosition;
                break;

            case "Left":
                attackPoint.localPosition = leftPosition;
                break;

            case "Right":
                attackPoint.localPosition = rightPosition;
                break;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (attackPoint == null)
            return;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(attackPoint.position, attackRadius);
    }
}