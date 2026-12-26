
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PlayerInteraction : MonoBehaviour
{
    [Header("Detection Settings")]
    [SerializeField] private float detectionRadius = 2.5f;
    [SerializeField] private LayerMask interactableLayer;

    [Header("Interaction Button")]
    [SerializeField] private GameObject interactionButton;
    [SerializeField] private Image interactionButtonImage;
    [SerializeField] private Sprite defaultInteractionSprite;

    private InteractableObject currentInteractable;

    private PlayerStats playerStats;
    private PlayerController playerController;
    private PlayerCombat playerCombat;

    private void Awake()
    {
        playerStats = GetComponent<PlayerStats>();
        playerController = GetComponent<PlayerController>();
        playerCombat = GetComponent<PlayerCombat>();

        if (interactionButtonImage != null &&
            defaultInteractionSprite == null)
        {
            defaultInteractionSprite =
                interactionButtonImage.sprite;
        }
    }

    private void Start()
    {
        HideInteractionUI();
    }

    private void Update()
    {
        if (!CanInteract())
        {
            currentInteractable = null;
            HideInteractionUI();
            return;
        }

        DetectInteractable();
        UpdateInteractionUI();

        if (Keyboard.current != null &&
            Keyboard.current.eKey.wasPressedThisFrame)
        {
            OnInteractButtonPressed();
        }
    }

    private bool CanInteract()
    {
        if (Time.timeScale <= 0f) return false;
        if (DialogueUI.Instance != null &&
    DialogueUI.Instance.IsOpen)
        {
            return false;
        }
        if (playerStats != null && playerStats.IsDead)
            return false;

        if (playerController != null &&
            !playerController.isActiveAndEnabled)
            return false;

        if (playerCombat != null &&
            playerCombat.IsAttacking)
            return false;

        if (ScreenTransition.Instance != null &&
            ScreenTransition.Instance.IsTransitioning)
            return false;

        return true;
    }

    private void DetectInteractable()
    {
        currentInteractable = null;

        Collider2D[] nearbyObjects =
            Physics2D.OverlapCircleAll(
                transform.position,
                detectionRadius,
                interactableLayer
            );

        float closestDistance = float.MaxValue;

        foreach (Collider2D col in nearbyObjects)
        {
            InteractableObject interactable =
                col.GetComponentInParent<InteractableObject>();

            if (interactable == null ||
                !interactable.isActiveAndEnabled)
                continue;

            float distance = Vector2.Distance(
                transform.position,
                interactable.transform.position
            );

            if (distance <= interactable.InteractionRange &&
                distance < closestDistance)
            {
                closestDistance = distance;
                currentInteractable = interactable;
            }
        }
    }

    private void UpdateInteractionUI()
    {
        if (currentInteractable == null)
        {
            HideInteractionUI();
            return;
        }

        // Select the correct interaction sprite.
        Sprite targetSprite =
            currentInteractable.InteractionSprite;

        if (targetSprite == null)
        {
            targetSprite = defaultInteractionSprite;
        }

        // Update the button image.
        if (interactionButtonImage != null)
        {
            interactionButtonImage.sprite = targetSprite;
        }

        // Show the interaction button.
        if (interactionButton != null &&
            !interactionButton.activeSelf)
        {
            interactionButton.SetActive(true);
        }
    }

    private void HideInteractionUI()
    {
        if (interactionButton != null &&
            interactionButton.activeSelf)
        {
            interactionButton.SetActive(false);
        }
    }

    public void OnInteractButtonPressed()
    {
        if (!isActiveAndEnabled || !CanInteract())
            return;

        DetectInteractable();

        if (currentInteractable == null)
            return;

        currentInteractable.Interact();
    }

    private void OnDisable()
    {
        currentInteractable = null;
        HideInteractionUI();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;

        Gizmos.DrawWireSphere(
            transform.position,
            detectionRadius
        );
    }
}
