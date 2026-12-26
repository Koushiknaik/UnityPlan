using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DialogueUI : MonoBehaviour
{
    public static DialogueUI Instance
    {
        get;
        private set;
    }

    [Header("Panel")]
    [SerializeField] private GameObject dialoguePanel;

    [Header("NPC Information")]
    [SerializeField] private Image npcPortrait;
    [SerializeField] private TMP_Text npcNameText;
    [SerializeField] private TMP_Text dialogueText;

    [Header("Buttons")]
    [SerializeField] private Button continueButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private TMP_Text continueButtonText;

    [Header("Typing Settings")]
    [SerializeField] private float typingSpeed = 0.025f;

    private string[] dialogueLines;
    private int currentLineIndex;

    private bool isTyping;
    private Coroutine typingCoroutine;

    private Action onDialogueCompleted;

    private float previousTimeScale = 1f;

    public bool IsOpen { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        continueButton.onClick.AddListener(
            ContinueDialogue
        );

        if (closeButton != null)
        {
            closeButton.onClick.AddListener(
                CloseDialogue
            );
        }

        dialoguePanel.SetActive(false);
    }

    public bool ShowDialogue(
        string npcName,
        Sprite portrait,
        string[] lines,
        Action completedAction = null)
    {
        if (IsOpen ||
            lines == null ||
            lines.Length == 0)
        {
            return false;
        }

        dialogueLines = lines;
        currentLineIndex = 0;

        onDialogueCompleted = completedAction;

        npcNameText.text = npcName;

        if (npcPortrait != null)
        {
            npcPortrait.sprite = portrait;
            npcPortrait.enabled = portrait != null;
        }

        previousTimeScale = Time.timeScale;

        IsOpen = true;
        AudioManager.Instance?.PlaySound(SoundType.Dialogue);

        Time.timeScale = 0f;

        dialoguePanel.SetActive(true);

        DisplayCurrentLine();

        return true;
    }

    private void DisplayCurrentLine()
    {
        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
            typingCoroutine = null;
        }

        dialogueText.text =
            dialogueLines[currentLineIndex] ?? "";

        dialogueText.maxVisibleCharacters = 0;

        dialogueText.ForceMeshUpdate();

        isTyping = true;

        RefreshButtonText();

        typingCoroutine = StartCoroutine(
            TypeDialogue()
        );
    }

    private IEnumerator TypeDialogue()
    {
        int characterCount =
            dialogueText.textInfo.characterCount;

        for (int i = 1; i <= characterCount; i++)
        {
            dialogueText.maxVisibleCharacters = i;

            yield return new WaitForSecondsRealtime(
                Mathf.Max(0.001f, typingSpeed)
            );
        }

        isTyping = false;

        typingCoroutine = null;

        RefreshButtonText();
    }

    public void ContinueDialogue()
    {
        if (!IsOpen)
            return;

        if (isTyping)
        {
            FinishTyping();
            return;
        }

        currentLineIndex++;

        if (currentLineIndex >= dialogueLines.Length)
        {
            CompleteDialogue();
            return;
        }

        DisplayCurrentLine();
    }

    private void FinishTyping()
    {
        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
            typingCoroutine = null;
        }

        dialogueText.maxVisibleCharacters = int.MaxValue;

        isTyping = false;

        RefreshButtonText();
    }

    private void RefreshButtonText()
    {
        if (continueButtonText == null)
            return;

        if (isTyping)
        {
            continueButtonText.text = "Skip";
        }
        else if (currentLineIndex >=
                 dialogueLines.Length - 1)
        {
            continueButtonText.text = "Finish";
        }
        else
        {
            continueButtonText.text = "Continue";
        }
    }

    private void CompleteDialogue()
    {
        Action completedAction =
            onDialogueCompleted;

        CloseDialogue();

        completedAction?.Invoke();
    }

    public void CloseDialogue()
    {
        if (!IsOpen)
            return;

        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
            typingCoroutine = null;
        }

        IsOpen = false;
        isTyping = false;

        dialogueLines = null;

        onDialogueCompleted = null;

        Time.timeScale = previousTimeScale;

        dialoguePanel.SetActive(false);
    }

    private void OnDisable()
    {
        CloseDialogue();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}