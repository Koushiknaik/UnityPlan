using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

[RequireComponent(typeof(PlayerStats))]
public class PlayerDeath : MonoBehaviour
{
    [Header("Player Components")]
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private PlayerStamina playerStamina;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerCombat playerCombat;
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private Animator animator;

    [Header("Respawn Settings")]
    [SerializeField] private Transform respawnPoint;
    [SerializeField] private float respawnDelay = 3f;

    [Header("Death UI")]
    [SerializeField] private GameObject deathPanel;
    [SerializeField] private TMP_Text countdownText;
    [SerializeField] private Image countdownFill;

    private Vector3 initialPosition;
    private Vector3 lastCheckpointPosition;

    private bool hasCheckpoint;
    private bool isRespawning;

    public bool IsRespawning => isRespawning;
    public bool HasCheckpoint => hasCheckpoint;
    public event System.Action OnCheckpointChanged;
    public event System.Action OnRespawnCompleted;
    private void Awake()
    {
        if (playerStats == null)
            playerStats = GetComponent<PlayerStats>();

        if (playerStamina == null)
            playerStamina = GetComponent<PlayerStamina>();

        if (playerController == null)
            playerController = GetComponent<PlayerController>();

        if (playerCombat == null)
            playerCombat = GetComponent<PlayerCombat>();

        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (animator == null)
            animator = GetComponent<Animator>();

        initialPosition = transform.position;

        if (deathPanel != null)
            deathPanel.SetActive(false);

        if (animator != null)
            animator.SetBool("IsDead", false);
    }

    private void OnEnable()
    {
        playerStats.OnPlayerDeath += HandleDeath;
    }

    private void OnDisable()
    {
        playerStats.OnPlayerDeath -= HandleDeath;
    }

    public void SetCheckpoint(Vector3 position)
    {
        if (isRespawning || playerStats.IsDead)
            return;

        if (hasCheckpoint &&
            lastCheckpointPosition == position)
            return;

        lastCheckpointPosition = position;
        hasCheckpoint = true;

        Debug.Log("Checkpoint activated: " + position);

        OnCheckpointChanged?.Invoke();
    }

    public void LoadCheckpoint(
    bool checkpointAvailable,
    Vector3 checkpointPosition)
    {
        hasCheckpoint = checkpointAvailable;

        lastCheckpointPosition = checkpointPosition;
    }
    public Vector3 GetRespawnPosition()
    {
        if (hasCheckpoint)
            return lastCheckpointPosition;

        if (respawnPoint != null)
            return respawnPoint.position;

        return initialPosition;
    }

    private void HandleDeath()
    {
        if (isRespawning)
            return;

        StartCoroutine(RespawnRoutine());
    }

    private IEnumerator RespawnRoutine()
    {
        isRespawning = true;

        // Play player death sound.
        AudioManager.Instance?.PlaySound(
            SoundType.PlayerDeath
        );

        // Cancel attack.
        if (playerCombat != null)
        {
            playerCombat.CancelAttack();
            playerCombat.enabled = false;
        }

        // Disable movement.
        if (playerController != null)
        {
            playerController.StopMovement();
            playerController.enabled = false;
        }

        // Disable physics.
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.simulated = false;
        }

        // Play death animation.
        if (animator != null)
        {
            animator.SetBool("IsMoving", false);
            animator.SetBool("IsRunning", false);
            animator.SetBool("IsAttacking", false);
            animator.SetBool("IsDead", true);
        }

        float duration = Mathf.Max(0f, respawnDelay);
        float remainingTime = duration;

        UpdateCountdown(remainingTime, duration);

        // Show Death UI.
        if (deathPanel != null)
            deathPanel.SetActive(true);

        // Countdown.
        while (remainingTime > 0f)
        {
            yield return null;

            remainingTime = Mathf.Max(
                0f,
                remainingTime - Time.deltaTime
            );

            UpdateCountdown(
                remainingTime,
                duration
            );
        }

        // Get last activated checkpoint.
        Vector3 spawnPosition = GetRespawnPosition();

        // Teleport player.
        transform.position = spawnPosition;

        if (rb != null)
            rb.position = (Vector2)spawnPosition;

        // Reset movement.
        if (playerController != null)
            playerController.ResetAfterRespawn();

        // Restore health.
        playerStats.Respawn();

        // Restore stamina.
        if (playerStamina != null)
        {
            playerStamina.RestoreStamina(
                playerStamina.MaxStamina
            );
        }

        // Reset animation.
        if (animator != null)
        {
            animator.SetFloat("MoveX", 0f);
            animator.SetFloat("MoveY", -1f);

            animator.SetBool("IsMoving", false);
            animator.SetBool("IsRunning", false);
            animator.SetBool("IsAttacking", false);
            animator.SetBool("IsDead", false);
        }

        // Enable physics.
        if (rb != null)
            rb.simulated = true;

        // Enable player controls.
        if (playerController != null)
            playerController.enabled = true;

        if (playerCombat != null)
            playerCombat.enabled = true;

        // Hide Death UI.
        if (deathPanel != null)
            deathPanel.SetActive(false);

        isRespawning = false;

        OnRespawnCompleted?.Invoke();
    }

    private void UpdateCountdown(
        float remainingTime,
        float totalTime)
    {
        if (countdownText != null)
        {
            countdownText.text =
                Mathf.CeilToInt(remainingTime).ToString();
        }

        if (countdownFill != null)
        {
            countdownFill.fillAmount =
                totalTime > 0f
                ? Mathf.Clamp01(remainingTime / totalTime)
                : 0f;
        }
    }
}