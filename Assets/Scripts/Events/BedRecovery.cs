using UnityEngine;

[RequireComponent(typeof(InteractableObject))]
public class BedRecovery : MonoBehaviour
{
    [Header("Player References")]
    [Tooltip("Optional. Found by the 'Player' tag if left empty.")]
    [SerializeField] private PlayerController player;

    [Header("Recovery Settings")]
    [Tooltip("Seconds the screen stays black while resting.")]
    [SerializeField, Min(0f)] private float restDuration = 3f;
    [SerializeField] private bool recoverPlayerHealth = true;
    [SerializeField] private bool recoverPlayerStamina = true;
    [SerializeField] private bool recoverPartyMonsters = true;

    private PlayerStats playerStats;
    private PlayerStamina playerStamina;
    private MonsterParty monsterParty;
    private MonsterSummoner monsterSummoner;
    private MonsterCollection monsterCollection;

    // ---------- Unity Messages ----------

    private void Start()
    {
        FindPlayer();
    }

    // ---------- Public Methods ----------

    public void StartRest()
    {
        if (!FindPlayer())
            return;

        if (playerStats.IsDead || !player.isActiveAndEnabled)
            return;

        if (ScreenTransition.Instance == null)
        {
            Debug.LogWarning("ScreenTransition is missing!");
            return;
        }

        if (ScreenTransition.Instance.IsTransitioning || !IsPlayerInRange())
            return;

        ScreenTransition.Instance.Rest(player, restDuration, RecoverAll);
    }

    // ---------- Player Lookup ----------

    private bool FindPlayer()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
                player = playerObject.GetComponent<PlayerController>();
        }

        if (player == null)
            return false;

        playerStats = player.GetComponent<PlayerStats>();
        playerStamina = player.GetComponent<PlayerStamina>();
        monsterParty = player.GetComponent<MonsterParty>();
        monsterSummoner = player.GetComponent<MonsterSummoner>();
        monsterCollection = player.GetComponent<MonsterCollection>();

        return playerStats != null;
    }

    private bool IsPlayerInRange()
    {
        InteractableObject interactable = GetComponent<InteractableObject>();

        float distance = Vector2.Distance(
            player.transform.position,
            transform.position);

        return distance <= interactable.InteractionRange;
    }

    // ---------- Recovery ----------

    private void RecoverAll()
    {
        if (playerStats == null || playerStats.IsDead)
            return;

        if (recoverPlayerHealth)
            playerStats.Heal(playerStats.MaxHealth);

        if (recoverPlayerStamina && playerStamina != null)
            playerStamina.RestoreStamina(playerStamina.MaxStamina);

        if (recoverPartyMonsters)
            RecoverMonsters();

        Debug.Log("Rest completed successfully!");
    }

    private void RecoverMonsters()
    {
        if (monsterParty == null)
            return;

        int recoveredCount = 0;

        for (int i = 0; i < MonsterParty.MaxPartySize; i++)
        {
            OwnedMonster monster = monsterParty.GetMonster(i);

            // Resting cannot revive dead monsters.
            if (monster == null || monster.isDead || monster.currentHealth <= 0f)
                continue;

            if (monster.currentHealth < monster.maxHealth)
            {
                monster.currentHealth = monster.maxHealth;
                recoveredCount++;
            }
        }

        RefreshMonsterUI();

        Debug.Log("Recovered party monsters: " + recoveredCount);
    }

    private void RefreshMonsterUI()
    {
        if (monsterSummoner != null)
            monsterSummoner.RefreshSummonUI();

        if (monsterCollection != null)
            monsterCollection.RefreshCollection();
    }
}