using System;
using System.Collections;
using UnityEngine;

public class ScreenTransition : MonoBehaviour
{
    public static ScreenTransition Instance { get; private set; }

    [Header("Fade Settings")]
    [SerializeField] private CanvasGroup fadeGroup;
    [SerializeField] private float fadeDuration = 0.3f;
    [SerializeField] private float blackScreenTime = 0.1f;

    public bool IsTransitioning { get; private set; }

    // ---------- Unity Messages ----------

    private void Awake()
    {
        Instance = this;

        fadeGroup.alpha = 0f;
        fadeGroup.blocksRaycasts = false;
        fadeGroup.interactable = false;
    }

    // ---------- Public Methods ----------

    public void Transition(
        PlayerController player,
        Transform destination,
        Action onBlackScreen = null,
        Action onTransitionComplete = null)
    {
        if (IsTransitioning ||
            player == null ||
            destination == null ||
            fadeGroup == null)
            return;

        PlayerStats stats = player.GetComponent<PlayerStats>();

        if (IsDead(stats))
            return;

        StartCoroutine(TransitionRoutine(
            player,
            destination,
            onBlackScreen,
            onTransitionComplete));
    }

    public void Rest(
        PlayerController player,
        float restDuration,
        Action onRestComplete)
    {
        if (IsTransitioning || player == null || fadeGroup == null)
            return;

        PlayerStats stats = player.GetComponent<PlayerStats>();

        if (stats == null || stats.IsDead)
            return;

        StartCoroutine(RestRoutine(player, restDuration, onRestComplete));
    }

    // ---------- Routines ----------

    private IEnumerator TransitionRoutine(
        PlayerController player,
        Transform destination,
        Action onBlackScreen,
        Action onTransitionComplete)
    {
        IsTransitioning = true;
        bool teleportSuccessful = false;

        PlayerStats stats = player.GetComponent<PlayerStats>();
        PlayerCombat combat = player.GetComponent<PlayerCombat>();
        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();

        LockPlayer(player, combat, rb);

        // Fade to black.
        yield return StartCoroutine(Fade(1f));

        // Cancel travel if the player died during the fade.
        if (!IsDead(stats))
        {
            Vector3 positionDelta =
                destination.position - player.transform.position;

            TeleportPlayer(player, rb, destination.position);
            onBlackScreen?.Invoke();
            teleportSuccessful = true;

            Physics2D.SyncTransforms();
            MoveMainCamera(positionDelta);
        }

        yield return new WaitForSecondsRealtime(blackScreenTime);

        // Fade back to gameplay.
        yield return StartCoroutine(Fade(0f));

        // Restore controls only if the player is alive.
        if (!IsDead(stats))
        {
            player.enabled = true;

            if (combat != null)
                combat.enabled = true;
        }

        fadeGroup.blocksRaycasts = false;
        IsTransitioning = false;

        if (teleportSuccessful && !IsDead(stats))
            onTransitionComplete?.Invoke();
    }

    private IEnumerator RestRoutine(
        PlayerController player,
        float restDuration,
        Action onRestComplete)
    {
        IsTransitioning = true;

        PlayerStats stats = player.GetComponent<PlayerStats>();
        PlayerCombat combat = player.GetComponent<PlayerCombat>();
        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();

        // Remember the control settings so they can be restored.
        bool movementWasEnabled = player.enabled;
        bool combatWasEnabled = combat != null && combat.enabled;

        LockPlayer(player, combat, rb);

        // Fade to black.
        yield return StartCoroutine(Fade(1f));

        // Rest while the screen is black.
        yield return new WaitForSecondsRealtime(Mathf.Max(0f, restDuration));

        // Recover health only if the player is alive.
        if (stats != null && !stats.IsDead)
            onRestComplete?.Invoke();

        // Fade back to gameplay.
        yield return StartCoroutine(Fade(0f));

        // Restore previous control settings.
        if (stats != null && !stats.IsDead)
        {
            player.enabled = movementWasEnabled;

            if (combat != null)
                combat.enabled = combatWasEnabled;
        }

        fadeGroup.blocksRaycasts = false;
        IsTransitioning = false;
    }

    private IEnumerator Fade(float targetAlpha)
    {
        float startAlpha = fadeGroup.alpha;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            fadeGroup.alpha = Mathf.Lerp(
                startAlpha,
                targetAlpha,
                elapsed / fadeDuration);

            yield return null;
        }

        fadeGroup.alpha = targetAlpha;
    }

    // ---------- Helpers ----------

    private void LockPlayer(
        PlayerController player,
        PlayerCombat combat,
        Rigidbody2D rb)
    {
        // Stop combat.
        if (combat != null)
        {
            combat.CancelAttack();
            combat.enabled = false;
        }

        // Stop movement, play the idle animation and lock controls.
        player.StopMovement();
        player.enabled = false;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        fadeGroup.blocksRaycasts = true;
    }

    private static void TeleportPlayer(
        PlayerController player,
        Rigidbody2D rb,
        Vector3 position)
    {
        if (rb != null)
            rb.position = position;

        player.transform.position = position;
    }

    private static void MoveMainCamera(Vector3 positionDelta)
    {
        if (Camera.main != null)
            Camera.main.transform.position += positionDelta;
    }

    private static bool IsDead(PlayerStats stats)
    {
        return stats != null && stats.IsDead;
    }
}