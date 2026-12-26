using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EvolutionResultUI : MonoBehaviour
{
    [Header("Panel")]
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;

    [Header("Original Monster")]
    [SerializeField] private Image originalMonsterImage;
    [SerializeField] private TMP_Text originalMonsterName;

    [Header("Evolved Monster")]
    [SerializeField] private Image evolvedMonsterImage;
    [SerializeField] private TMP_Text evolvedMonsterName;
    [SerializeField] private GameObject arrowImage;

    [Header("Unsummon")]
    [SerializeField] private Button unsummonButton;

    [Header("Settings")]
    [SerializeField] private float displayDuration = 2f;
    [SerializeField] private float failureDuration = 5f;

    [Header("Colors")]
    [SerializeField]
    private Color successColor =
        new Color(1f, 0.84f, 0.35f);

    [SerializeField]
    private Color failureColor =
        new Color(1f, 0.35f, 0.35f);

    private Coroutine displayRoutine;

    private OwnedMonster currentMonster;
    private MonsterSummoner monsterSummoner;

    public bool IsShowing { get; private set; }

    private void Awake()
    {
        originalMonsterImage.preserveAspect = evolvedMonsterImage.preserveAspect = true;
        Era.Hud.TamerScreenLayout.Caption(originalMonsterName,22,13);
        Era.Hud.TamerScreenLayout.Caption(evolvedMonsterName,22,13);
        resultPanel.SetActive(false);

        unsummonButton.onClick.AddListener(
            OnUnsummonPressed
        );
    }

    private void Update()
    {
        if (!IsShowing)
            return;

        RefreshUnsummonButton();
    }

    public void Show(
        OwnedMonster monster,
        MonsterData original,
        MonsterData evolved,
        MonsterSummoner summoner)
    {
        if (monster == null ||
            original == null ||
            evolved == null)
            return;

        PreparePanel(monster, summoner);

        titleText.text = "EVOLUTION COMPLETE!";
        titleText.color = successColor;

        descriptionText.text =
            "Your companion has evolved!";

        originalMonsterImage.sprite = original.icon;
        originalMonsterName.text = original.monsterName;

        evolvedMonsterImage.sprite = evolved.icon;
        evolvedMonsterName.text = evolved.monsterName;

        evolvedMonsterImage.gameObject.SetActive(true);
        evolvedMonsterName.gameObject.SetActive(true);
        arrowImage.SetActive(true);

        OpenPanel(displayDuration);
    }

    public void ShowFailure(
        OwnedMonster monster,
        MonsterSummoner summoner)
    {
        if (monster == null ||
            monster.monsterData == null)
            return;

        PreparePanel(monster, summoner);

        titleText.text = "EVOLUTION FAILED!";
        titleText.color = failureColor;

        descriptionText.text =
            "Your companion has lost levels.\n" +
            "Current Level: " + monster.level;

        originalMonsterImage.sprite =
            monster.monsterData.icon;

        originalMonsterName.text =
            monster.monsterData.monsterName;

        evolvedMonsterImage.gameObject.SetActive(false);
        evolvedMonsterName.gameObject.SetActive(false);
        arrowImage.SetActive(false);

        OpenPanel(failureDuration);
    }

    private void PreparePanel(
        OwnedMonster monster,
        MonsterSummoner summoner)
    {
        if (displayRoutine != null)
        {
            StopCoroutine(displayRoutine);
            displayRoutine = null;
        }

        currentMonster = monster;
        monsterSummoner = summoner;
    }

    private void OpenPanel(float duration)
    {
        resultPanel.SetActive(true);
        IsShowing = true;

        RefreshUnsummonButton();

        displayRoutine = StartCoroutine(
            HideRoutine(duration)
        );
    }

    private void RefreshUnsummonButton()
    {
        unsummonButton.interactable =
            monsterSummoner != null &&
            monsterSummoner.CanRecallMonster(
                currentMonster
            );
    }

    private void OnUnsummonPressed()
    {
        if (!IsShowing ||
            monsterSummoner == null)
            return;

        if (monsterSummoner.TryRecallMonster(
            currentMonster))
        {
            ClosePanel();
        }
    }

    private IEnumerator HideRoutine(float duration)
    {
        yield return new WaitForSecondsRealtime(
            duration
        );

        displayRoutine = null;
        ClosePanel();
    }

    public void ClosePanel()
    {
        if (displayRoutine != null)
        {
            StopCoroutine(displayRoutine);
            displayRoutine = null;
        }

        resultPanel.SetActive(false);

        IsShowing = false;
        currentMonster = null;
        monsterSummoner = null;
    }

    private void OnDisable()
    {
        ClosePanel();
    }

    private void OnDestroy()
    {
        if (unsummonButton != null)
        {
            unsummonButton.onClick.RemoveListener(
                OnUnsummonPressed
            );
        }
    }
}
