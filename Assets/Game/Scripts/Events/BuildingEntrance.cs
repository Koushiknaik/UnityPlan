using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class BuildingEntrance : MonoBehaviour
{
    [Header("Building Information")]
    [SerializeField] private string buildingName = "Player Home";

    [Header("Teleport Destination")]
    [SerializeField] private Transform destination;

    public Transform Destination => destination;

    [Header("Settings")]
    [Tooltip("Seconds before any entrance can be used again.")]
    [SerializeField] private float teleportCooldown = 1f;

    // Shared by all entrances to stop instant back-and-forth teleporting.
    private static float nextTeleportTime;

    // ---------- Unity Messages ----------

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerController player = other.GetComponentInParent<PlayerController>();

        if (player == null || destination == null || Time.time < nextTeleportTime)
            return;

        PlayerStats stats = player.GetComponent<PlayerStats>();

        if (stats != null && stats.IsDead)
            return;

        if (ScreenTransition.Instance == null)
        {
            Debug.LogWarning("ScreenTransition is missing!");
            return;
        }

        if (ScreenTransition.Instance.IsTransitioning)
            return;

        nextTeleportTime = Time.time + teleportCooldown;
        AudioManager.Instance?.PlaySound(SoundType.Door);

        ScreenTransition.Instance.Transition(player, destination);
    }

    private void OnDrawGizmos()
    {
        if (destination == null)
            return;

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(transform.position, destination.position);
        Gizmos.DrawWireSphere(destination.position, 0.25f);
    }
}