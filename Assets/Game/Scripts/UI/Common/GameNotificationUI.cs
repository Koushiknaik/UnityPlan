using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public enum GameNotificationType
{
    Info,
    Success,
    Warning,
    Error
}

public class GameNotificationUI : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public static GameNotificationUI Instance
    {
        get;
        private set;
    }

    [Header("UI References")]
    [SerializeField] private CanvasGroup notificationPanel;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private Image iconImage;
    [SerializeField] private Image accentImage;

    [Header("Timing")]
    [SerializeField] private float displayDuration = 2.5f;
    [SerializeField] private float fadeDuration = 0.2f;

    [Header("Swipe Settings")]
    [SerializeField] private bool enableSwipe = true;
    [SerializeField] private float swipeThreshold = 90f;
    [SerializeField] private float swipeExitDuration = 0.2f;

    [Header("Notification Colors")]
    [SerializeField]
    private Color infoColor =
        new Color32(230, 211, 172, 255);

    [SerializeField]
    private Color successColor =
        new Color32(118, 224, 151, 255);

    [SerializeField]
    private Color warningColor =
        new Color32(255, 200, 90, 255);

    [SerializeField]
    private Color errorColor =
        new Color32(246, 120, 120, 255);

    [Header("Reconstruction")]
    [SerializeField]
    private ReconstructionChamber reconstructionChamber;

    [Header("Debug")]
    [SerializeField] private bool testOnStart = false;
    [SerializeField] private bool debugLogs = true;

    private class Notification
    {
        public string message;
        public GameNotificationType type;
        public Sprite icon;
    }

    private readonly Queue<Notification> queue =
        new Queue<Notification>();

    private Coroutine displayRoutine;

    private RectTransform panelRect;
    private RectTransform panelParent;

    private Vector2 homePosition;
    private Vector2 dragOrigin;

    private bool configured;
    private bool canSwipe;
    private bool dragging;
    private bool dismissRequested;
    private bool reconstructionNotified;

    private float dragOffset;
    private int activePointer;

    private void Awake()
    {
        if (notificationPanel == null ||
            messageText == null)
        {
            Debug.LogError(
                "[NOTIFICATION] Missing UI references!"
            );

            return;
        }

        if (notificationPanel.gameObject == gameObject ||
            !notificationPanel.transform.IsChildOf(transform))
        {
            Debug.LogError(
                "[NOTIFICATION] The manager must be " +
                "on the parent of NotificationPanel!"
            );

            return;
        }

        panelRect =
            notificationPanel.GetComponent<RectTransform>();

        panelParent =
            panelRect.parent as RectTransform;

        if (panelParent == null)
        {
            Debug.LogError(
                "[NOTIFICATION] Missing RectTransform parent!"
            );

            return;
        }

        homePosition = panelRect.anchoredPosition;

        configured = true;

        HidePanel();
    }

    private void OnEnable()
    {
        if (!configured)
            return;

        if (Instance != null && Instance != this)
        {
            Debug.LogWarning(
                "[NOTIFICATION] Duplicate manager!"
            );

            enabled = false;
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        if (!configured)
            return;

        if (debugLogs)
        {
            Debug.Log(
                "[NOTIFICATION] System ready!"
            );
        }

        if (testOnStart)
        {
            TestNotification();
        }
    }

    private void Update()
    {
        CheckReconstruction();
    }

    private void CheckReconstruction()
    {
        if (Instance != this ||
            reconstructionChamber == null)
            return;

        if (!reconstructionChamber.IsReady)
        {
            reconstructionNotified = false;
            return;
        }

        if (reconstructionNotified)
            return;

        reconstructionNotified = true;

        ItemData card =
            reconstructionChamber.ActiveCard;

        if (card == null ||
            card.monsterData == null)
            return;

        MonsterData monster = card.monsterData;

        Show(
            monster.monsterName +
            " is ready to collect!",
            GameNotificationType.Success,
            monster.icon
        );
    }

    public static void Show(
        string message,
        GameNotificationType type =
            GameNotificationType.Info,
        Sprite icon = null)
    {
        if (Instance == null)
        {
            Debug.LogWarning(
                "[NOTIFICATION] Manager not found!"
            );

            return;
        }

        if (string.IsNullOrWhiteSpace(message))
            return;

        Instance.AddNotification(
            message,
            type,
            icon
        );
    }

    private void AddNotification(
        string message,
        GameNotificationType type,
        Sprite icon)
    {
        queue.Enqueue(new Notification
        {
            message = message,
            type = type,
            icon = icon
        });

        if (debugLogs)
        {
            Debug.Log(
                "[NOTIFICATION] " + message
            );
        }

        if (displayRoutine == null)
        {
            displayRoutine =
                StartCoroutine(DisplayNotifications());
        }
    }

    private IEnumerator DisplayNotifications()
    {
        while (queue.Count > 0)
        {
            Notification notification =
                queue.Dequeue();

            ResetSwipe();

            messageText.text =
                notification.message;

            Color color =
                GetNotificationColor(notification.type);

            if (accentImage != null)
            {
                accentImage.color = color;
                messageText.color = Color.white;
            }
            else
            {
                messageText.color = color;
            }

            if (iconImage != null)
            {
                iconImage.sprite = notification.icon;

                iconImage.gameObject.SetActive(
                    notification.icon != null
                );
            }

            panelRect.anchoredPosition =
                homePosition;

            notificationPanel.alpha = 0f;

            notificationPanel.gameObject.SetActive(true);

            yield return AnimatePanel(
                1f,
                homePosition,
                fadeDuration
            );

            canSwipe = enableSwipe;

            notificationPanel.blocksRaycasts =
                canSwipe;

            float timer =
                Mathf.Max(0.1f, displayDuration);

            while (!dismissRequested &&
                   (timer > 0f || dragging))
            {
                if (!dragging)
                {
                    timer -= Time.unscaledDeltaTime;

                    panelRect.anchoredPosition =
                        Vector2.MoveTowards(
                            panelRect.anchoredPosition,
                            homePosition,
                            1200f * Time.unscaledDeltaTime
                        );
                }

                yield return null;
            }

            canSwipe = false;

            notificationPanel.blocksRaycasts = false;

            if (dismissRequested)
            {
                float direction =
                    Mathf.Sign(dragOffset);

                Vector2 destination =
                    panelRect.anchoredPosition +
                    Vector2.right *
                    direction *
                    Mathf.Max(
                        panelRect.rect.width,
                        swipeThreshold * 2f
                    );

                yield return AnimatePanel(
                    0f,
                    destination,
                    swipeExitDuration
                );
            }
            else
            {
                yield return AnimatePanel(
                    0f,
                    homePosition,
                    fadeDuration
                );
            }

            HidePanel();
        }

        displayRoutine = null;
    }

    public void OnBeginDrag(
        PointerEventData eventData)
    {
        if (!canSwipe ||
            dragging ||
            dismissRequested)
            return;

        if (!RectTransformUtility
            .ScreenPointToLocalPointInRectangle(
                panelParent,
                eventData.pressPosition,
                eventData.pressEventCamera,
                out dragOrigin
            ))
        {
            return;
        }

        dragOrigin.x -=
            panelRect.anchoredPosition.x -
            homePosition.x;

        activePointer = eventData.pointerId;

        dragging = true;
    }

    public void OnDrag(
        PointerEventData eventData)
    {
        if (!dragging ||
            eventData.pointerId != activePointer)
            return;

        if (!RectTransformUtility
            .ScreenPointToLocalPointInRectangle(
                panelParent,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 pointerPosition
            ))
        {
            return;
        }

        dragOffset =
            pointerPosition.x - dragOrigin.x;

        panelRect.anchoredPosition =
            homePosition +
            Vector2.right * dragOffset;
    }

    public void OnEndDrag(
        PointerEventData eventData)
    {
        if (!dragging ||
            eventData.pointerId != activePointer)
            return;

        OnDrag(eventData);

        dragging = false;

        if (Mathf.Abs(dragOffset) >=
            Mathf.Max(1f, swipeThreshold))
        {
            dismissRequested = true;
            canSwipe = false;

            notificationPanel.blocksRaycasts = false;
        }
    }

    private IEnumerator AnimatePanel(
        float targetAlpha,
        Vector2 targetPosition,
        float duration)
    {
        float initialAlpha =
            notificationPanel.alpha;

        Vector2 initialPosition =
            panelRect.anchoredPosition;

        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.unscaledDeltaTime;

            float progress =
                Mathf.Clamp01(timer / duration);

            notificationPanel.alpha =
                Mathf.Lerp(
                    initialAlpha,
                    targetAlpha,
                    progress
                );

            panelRect.anchoredPosition =
                Vector2.Lerp(
                    initialPosition,
                    targetPosition,
                    progress
                );

            yield return null;
        }

        notificationPanel.alpha = targetAlpha;

        panelRect.anchoredPosition =
            targetPosition;
    }

    private Color GetNotificationColor(
        GameNotificationType type)
    {
        switch (type)
        {
            case GameNotificationType.Success:
                return successColor;

            case GameNotificationType.Warning:
                return warningColor;

            case GameNotificationType.Error:
                return errorColor;

            default:
                return infoColor;
        }
    }

    private void ResetSwipe()
    {
        dragging = false;
        canSwipe = false;
        dismissRequested = false;
        dragOffset = 0f;
    }

    private void HidePanel()
    {
        ResetSwipe();

        notificationPanel.alpha = 0f;
        notificationPanel.interactable = false;
        notificationPanel.blocksRaycasts = false;

        panelRect.anchoredPosition =
            homePosition;

        notificationPanel.gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        if (Instance == this)
            Instance = null;

        if (displayRoutine != null)
        {
            StopCoroutine(displayRoutine);
            displayRoutine = null;
        }

        queue.Clear();

        if (configured)
            HidePanel();
    }

    [ContextMenu("Test Notification")]
    private void TestNotification()
    {
        if (!Application.isPlaying)
            return;

        Show(
            "Notification system is working!",
            GameNotificationType.Success
        );
    }
}