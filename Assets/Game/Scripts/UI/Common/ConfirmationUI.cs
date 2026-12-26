using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class ConfirmationUI : MonoBehaviour
{
    public static ConfirmationUI Instance
    {
        get;
        private set;
    }

    [Header("Panel References")]
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text messageText;

    [Header("Buttons")]
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button cancelButton;

    [SerializeField] private TMP_Text confirmButtonText;
    [SerializeField] private TMP_Text cancelButtonText;

    [Header("Quantity Selector")]
    [SerializeField] private GameObject quantityPanel;
    [SerializeField] private Slider quantitySlider;
    [SerializeField] private TMP_Text quantityText;

    [SerializeField] private Button minusButton;
    [SerializeField] private Button plusButton;
    [SerializeField] private Button minButton;
    [SerializeField] private Button maxButton;

    private Action onConfirm;
    private Action onCancel;
    private Action<int> onQuantityConfirm;

    private bool quantityMode;
    private int selectedQuantity = 1;
    private int maximumQuantity = 1;

    private string quantityItemName;

    public bool IsOpen =>
        panel != null && panel.activeSelf;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        confirmButton.onClick.AddListener(Confirm);
        cancelButton.onClick.AddListener(Cancel);

        if (quantitySlider != null)
        {
            quantitySlider.wholeNumbers = true;

            quantitySlider.onValueChanged.AddListener(
                OnQuantityChanged
            );
        }

        if (minusButton != null)
            minusButton.onClick.AddListener(
                DecreaseQuantity
            );

        if (plusButton != null)
            plusButton.onClick.AddListener(
                IncreaseQuantity
            );

        if (minButton != null)
            minButton.onClick.AddListener(
                SelectMinimum
            );

        if (maxButton != null)
            maxButton.onClick.AddListener(
                SelectMaximum
            );

        SetQuantityVisible(false);

        panel.SetActive(false);
    }

    // Existing normal confirmation.
    public void Show(
        string title,
        string message,
        Action confirmAction,
        string confirmLabel = "Confirm",
        string cancelLabel = "Cancel",
        Action cancelAction = null)
    {
        if (IsOpen)
            return;

        quantityMode = false;
        onQuantityConfirm = null;

        SetQuantityVisible(false);

        titleText.text = title;
        messageText.text = message;

        confirmButtonText.text = confirmLabel;
        cancelButtonText.text = cancelLabel;

        onConfirm = confirmAction;
        onCancel = cancelAction;

        panel.SetActive(true);
    }

    // New quantity confirmation.
    public void ShowQuantity(
        string itemName,
        int maxQuantity,
        Action<int> confirmAction)
    {
        if (IsOpen || maxQuantity <= 0)
            return;

        // Normal confirmation for single items.
        if (maxQuantity == 1)
        {
            Show(
                "Discard Item",
                "Are you sure you want to discard 1 x "
                + itemName + "?",
                () => confirmAction?.Invoke(1),
                "Discard",
                "Cancel"
            );

            return;
        }

        if (quantityPanel == null ||
            quantitySlider == null ||
            quantityText == null)
        {
            Debug.LogError(
                "Quantity selector references are missing!"
            );

            return;
        }

        quantityMode = true;

        quantityItemName = itemName;
        maximumQuantity = maxQuantity;
        selectedQuantity = 1;

        onConfirm = null;
        onCancel = null;
        onQuantityConfirm = confirmAction;

        titleText.text = "Discard Item";
        cancelButtonText.text = "Cancel";

        quantitySlider.minValue = 1;
        quantitySlider.maxValue = maximumQuantity;

        quantitySlider.SetValueWithoutNotify(1);

        SetQuantityVisible(true);

        RefreshQuantityUI();

        panel.SetActive(true);
    }

    private void SetQuantityVisible(bool visible)
    {
        // The village canvas uses the dialog itself as the quantity panel.
        if (quantityPanel && quantityPanel != panel) quantityPanel.SetActive(visible);
        if (quantitySlider) quantitySlider.gameObject.SetActive(visible);
        if (quantityText)
        {
            quantityText.gameObject.SetActive(visible);
            Era.Hud.TamerScreenLayout.Box(quantityText.rectTransform, 0, -72, 182, 50);
            Era.Hud.TamerScreenLayout.Caption(quantityText, 26);
        }
        if (minusButton) minusButton.gameObject.SetActive(visible);
        if (plusButton) plusButton.gameObject.SetActive(visible);
        if (minButton) minButton.gameObject.SetActive(visible);
        if (maxButton) maxButton.gameObject.SetActive(visible);
        if (messageText)
        {
            Era.Hud.TamerScreenLayout.Box(messageText.rectTransform, 0, visible ? 93 : 28,
                614, visible ? 138 : 232);
            Era.Hud.TamerScreenLayout.Caption(messageText, 32, 18, true);
        }
        Era.Hud.TamerScreenLayout.Caption(titleText, 32, 19);
    }

    private void OnQuantityChanged(float value)
    {
        if (!quantityMode)
            return;

        selectedQuantity = Mathf.Clamp(
            Mathf.RoundToInt(value),
            1,
            maximumQuantity
        );

        RefreshQuantityUI();
    }

    private void SetQuantity(int amount)
    {
        if (!quantityMode)
            return;

        selectedQuantity = Mathf.Clamp(
            amount,
            1,
            maximumQuantity
        );

        quantitySlider.SetValueWithoutNotify(
            selectedQuantity
        );

        RefreshQuantityUI();
    }

    public void IncreaseQuantity()
    {
        SetQuantity(selectedQuantity + 1);
    }

    public void DecreaseQuantity()
    {
        SetQuantity(selectedQuantity - 1);
    }

    public void SelectMinimum()
    {
        SetQuantity(1);
    }

    public void SelectMaximum()
    {
        SetQuantity(maximumQuantity);
    }

    private void RefreshQuantityUI()
    {
        quantityText.text =
            selectedQuantity + " / " + maximumQuantity;

        messageText.text =
            "Are you sure you want to discard "
            + selectedQuantity + " x "
            + quantityItemName + "?";

        confirmButtonText.text =
            "Discard x" + selectedQuantity;

        if (minusButton != null)
            minusButton.interactable =
                selectedQuantity > 1;

        if (plusButton != null)
            plusButton.interactable =
                selectedQuantity < maximumQuantity;

        if (minButton != null)
            minButton.interactable =
                selectedQuantity > 1;

        if (maxButton != null)
            maxButton.interactable =
                selectedQuantity < maximumQuantity;
    }

    public void Confirm()
    {
        if (!IsOpen)
            return;

        if (quantityMode)
        {
            Action<int> action = onQuantityConfirm;

            int amount = selectedQuantity;

            Close();

            action?.Invoke(amount);

            return;
        }

        Action normalAction = onConfirm;

        Close();

        normalAction?.Invoke();
    }

    public void Cancel()
    {
        if (!IsOpen)
            return;

        Action action = onCancel;

        Close();

        action?.Invoke();
    }

    public void Close()
    {
        onConfirm = null;
        onCancel = null;
        onQuantityConfirm = null;

        quantityMode = false;
        selectedQuantity = 1;
        maximumQuantity = 1;
        quantityItemName = null;

        SetQuantityVisible(false);

        panel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
