using UnityEngine;

public class MinimapController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera minimapCamera;
    [SerializeField] private Transform playerArrow;
    [SerializeField] private Animator playerAnimator;

    [Header("Zoom Settings")]
    [SerializeField] private float minZoom = 5f;
    [SerializeField] private float maxZoom = 25f;
    [SerializeField] private float zoomStep = 2f;
    [SerializeField] private float zoomSpeed = 8f;

    [Header("Arrow Settings")]
    [SerializeField] private float rotationSpeed = 15f;
    [SerializeField] private float arrowAngleOffset = 0f;

    private float targetZoom;

    private void Start()
    {
        targetZoom = Mathf.Clamp(
            minimapCamera.orthographicSize,
            minZoom,
            maxZoom
        );
    }

    private void LateUpdate()
    {
        UpdateZoom();
        UpdateArrow();
    }

    public void ZoomIn()
    {
        targetZoom = Mathf.Clamp(
            targetZoom - zoomStep,
            minZoom,
            maxZoom
        );
    }

    public void ZoomOut()
    {
        targetZoom = Mathf.Clamp(
            targetZoom + zoomStep,
            minZoom,
            maxZoom
        );
    }

    private void UpdateZoom()
    {
        minimapCamera.orthographicSize = Mathf.Lerp(
            minimapCamera.orthographicSize,
            targetZoom,
            Time.unscaledDeltaTime * zoomSpeed
        );
    }

    private void UpdateArrow()
    {
        if (playerArrow == null || playerAnimator == null)
            return;

        float x = playerAnimator.GetFloat("MoveX");
        float y = playerAnimator.GetFloat("MoveY");

        Vector2 direction = new Vector2(x, y);

        if (direction.sqrMagnitude < 0.01f)
            return;

        float angle = Mathf.Atan2(
            direction.y,
            direction.x
        ) * Mathf.Rad2Deg - 90f;

        angle += arrowAngleOffset;

        Quaternion targetRotation =
            Quaternion.Euler(0f, 0f, angle);

        playerArrow.localRotation = Quaternion.Slerp(
            playerArrow.localRotation,
            targetRotation,
            Time.unscaledDeltaTime * rotationSpeed
        );
    }
}