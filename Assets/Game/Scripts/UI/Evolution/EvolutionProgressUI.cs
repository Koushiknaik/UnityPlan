
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EvolutionProgressUI : MonoBehaviour
{
    [Header("System")]
    [SerializeField] private EvolutionManager evolutionManager;

    [Header("Panel")]
    [SerializeField] private GameObject progressPanel;
    [SerializeField] private GameObject toggleButtonObject;

    [Header("Buttons")]
    [SerializeField] private Button toggleButton;
    [SerializeField] private Button closeButton;

    [Header("Toggle Button UI")]
    [SerializeField] private TMP_Text activeCountText;
    [SerializeField] private RectTransform arrowIcon;

    [Header("Evolution Slots")]
    [SerializeField] private Transform evolutionContainer;
    [SerializeField] private EvolutionProgressSlotUI slotPrefab;

    [Header("Settings")]
    [SerializeField] private bool autoOpenFirstEvolution = true;

    private bool isExpanded;
    private int previousCount;

    private readonly Dictionary<
        EvolutionSession,
        EvolutionProgressSlotUI
    > activeSlots = new Dictionary<
        EvolutionSession,
        EvolutionProgressSlotUI
    >();

    private void OnEnable()
    {
        if (evolutionManager == null ||
            progressPanel == null ||
            toggleButtonObject == null ||
            toggleButton == null ||
            closeButton == null ||
            activeCountText == null ||
            evolutionContainer == null ||
            slotPrefab == null)
        {
            Debug.LogError(
                "EvolutionProgressUI references missing.",
                this
            );

            return;
        }

        evolutionManager.OnEvolutionListChanged +=
            RefreshSlots;

        toggleButton.onClick.AddListener(TogglePanel);
        closeButton.onClick.AddListener(HidePanel);

        RefreshSlots();
    }

    private void OnDisable()
    {
        if (evolutionManager != null)
        {
            evolutionManager.OnEvolutionListChanged -=
                RefreshSlots;
        }

        if (toggleButton != null)
            toggleButton.onClick.RemoveListener(TogglePanel);

        if (closeButton != null)
            closeButton.onClick.RemoveListener(HidePanel);
    }

    private void RefreshSlots()
    {
        int count = evolutionManager.ActiveCount;

        activeCountText.text =
            "Evolution (" + count + ")";

        RemoveOldSlots();
        CreateMissingSlots();

        toggleButtonObject.SetActive(count > 0);

        if (count == 0)
        {
            HidePanel();
        }
        else if (previousCount == 0 &&
                 autoOpenFirstEvolution)
        {
            ShowPanel();
        }
        else
        {
            UpdatePanelState();
        }

        previousCount = count;
    }

    private void RemoveOldSlots()
    {
        List<EvolutionSession> removedSessions =
            new List<EvolutionSession>();

        foreach (var pair in activeSlots)
        {
            bool stillActive = false;

            foreach (EvolutionSession session
                     in evolutionManager.ActiveEvolutions)
            {
                if (session == pair.Key)
                {
                    stillActive = true;
                    break;
                }
            }

            if (!stillActive)
            {
                if (pair.Value != null)
                {
                    pair.Value.gameObject.SetActive(false);
                    Destroy(pair.Value.gameObject);
                }

                removedSessions.Add(pair.Key);
            }
        }

        foreach (EvolutionSession session in removedSessions)
        {
            activeSlots.Remove(session);
        }
    }

    private void CreateMissingSlots()
    {
        foreach (EvolutionSession session
                 in evolutionManager.ActiveEvolutions)
        {
            if (activeSlots.ContainsKey(session))
                continue;

            EvolutionProgressSlotUI slot =
                Instantiate(
                    slotPrefab,
                    evolutionContainer
                );

            slot.Setup(session);

            activeSlots.Add(session, slot);
        }
    }

    public void TogglePanel()
    {
        if (evolutionManager.ActiveCount == 0)
            return;

        isExpanded = !isExpanded;

        UpdatePanelState();
    }

    public void ShowPanel()
    {
        if (evolutionManager.ActiveCount == 0)
            return;

        isExpanded = true;

        UpdatePanelState();
    }

    public void HidePanel()
    {
        isExpanded = false;

        UpdatePanelState();
    }

    private void UpdatePanelState()
    {
        int count=evolutionManager.ActiveCount;
        var label=toggleButton.GetComponentInChildren<TMP_Text>(true);
        if(label) label.text="Evolution ("+count+")";
        toggleButtonObject.SetActive(count>0 && !isExpanded);
        progressPanel.SetActive(
            isExpanded &&
            count > 0
        );

        if (arrowIcon != null)
        {
            arrowIcon.localRotation =
                Quaternion.Euler(
                    0f,
                    0f,
                    isExpanded ? 180f : 0f
                );
        }

        if (isExpanded)
        {
            foreach (var pair in activeSlots)
            {
                if (pair.Value != null)
                    pair.Value.Refresh();
            }
        }
    }
}
