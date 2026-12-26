
using UnityEngine;

public class InteractivePanel : MonoBehaviour
{
    [Header("Player References")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerCombat playerCombat;
    [SerializeField] private PlayerInteraction playerInteraction;
    [SerializeField] private PlayerStats playerStats;

    private static InteractivePanel activePanel;

    private bool movementWasEnabled;
    private bool combatWasEnabled;
    private bool interactionWasEnabled;

    private void OnEnable()
    {
        if (activePanel != null && activePanel != this)
        {
            gameObject.SetActive(false);
            return;
        }

        if (playerStats.IsDead ||
            (ScreenTransition.Instance != null &&
             ScreenTransition.Instance.IsTransitioning))
        {
            gameObject.SetActive(false);
            return;
        }

        activePanel = this;

        movementWasEnabled = playerController.enabled;
        combatWasEnabled = playerCombat.enabled;
        interactionWasEnabled = playerInteraction.enabled;

        playerCombat.CancelAttack();
        playerCombat.enabled = false;

        playerController.StopMovement();
        playerController.enabled = false;

        playerInteraction.enabled = false;

        playerStats.OnPlayerDeath += ClosePanel;
    }

    private void OnDisable()
    {
        if (activePanel != this)
            return;

        playerStats.OnPlayerDeath -= ClosePanel;

        bool transitioning =
            ScreenTransition.Instance != null &&
            ScreenTransition.Instance.IsTransitioning;

        if (!playerStats.IsDead && !transitioning && playerController != null)
        {
            
              
            playerController.enabled = movementWasEnabled;
            playerCombat.enabled = combatWasEnabled;
        }

        playerInteraction.enabled = interactionWasEnabled;

        activePanel = null;
    }

    public void OpenPanel()
    {
        gameObject.SetActive(true);
    }

    public void ClosePanel()
    {
        gameObject.SetActive(false);
    }
}
