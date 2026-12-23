using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Checkpoint : MonoBehaviour
{
    [Header("Checkpoint Settings")]
    [SerializeField] private string checkpointName;

    [Tooltip("Optional. Uses this object's position if left empty.")]
    [SerializeField] private Transform respawnPosition;

    // ---------- Unity Messages ----------

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerDeath playerDeath = other.GetComponentInParent<PlayerDeath>();

        if (playerDeath == null || playerDeath.IsRespawning)
            return;

        playerDeath.SetCheckpoint(GetRespawnPosition());

        Debug.Log("Checkpoint reached: " + checkpointName);
    }

    // ---------- Private Methods ----------

    private Vector3 GetRespawnPosition()
    {
        return respawnPosition != null
            ? respawnPosition.position
            : transform.position;
    }
}