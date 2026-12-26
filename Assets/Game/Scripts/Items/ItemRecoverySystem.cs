using UnityEngine;

[RequireComponent(typeof(PlayerInventory))]
[RequireComponent(typeof(PlayerStats))]
public class ItemRecoverySystem : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private PlayerStamina playerStamina;

    [SerializeField] private MonsterCollection monsterCollection;
    [SerializeField] private MonsterSummoner monsterSummoner;

    public PlayerStats PlayerStats => playerStats;

    public PlayerStamina PlayerStamina => playerStamina;

    public MonsterCollection MonsterCollection =>
        monsterCollection;

    private bool isUsingItem;

    private void Awake()
    {
        if (inventory == null)
            inventory = GetComponent<PlayerInventory>();

        if (playerStats == null)
            playerStats = GetComponent<PlayerStats>();

        if (playerStamina == null)
            playerStamina = GetComponent<PlayerStamina>();

        if (monsterCollection == null)
            monsterCollection = GetComponent<MonsterCollection>();

        if (monsterSummoner == null)
            monsterSummoner = GetComponent<MonsterSummoner>();
    }

    public bool CanUseItem(ItemData item)
    {
        if (item == null ||
            inventory == null ||
            playerStats == null ||
            playerStats.IsDead)
            return false;

        if (ScreenTransition.Instance != null &&
            ScreenTransition.Instance.IsTransitioning)
            return false;

        return item.canUse &&
               item.itemType == ItemType.Consumable &&
               item.recoveryType != RecoveryType.None &&
               item.recoveryPercent > 0f &&
               inventory.GetItemCount(item) > 0;
    }

    public bool CanUseOnPlayer(ItemData item)
    {
        if (!CanUseItem(item))
            return false;

        if (item.recoveryTarget ==
            RecoveryTarget.MonsterOnly)
            return false;

        switch (item.recoveryType)
        {
            case RecoveryType.Health:

                return playerStats.CurrentHealth <
                       playerStats.MaxHealth;

            case RecoveryType.Stamina:

                return playerStamina != null &&
                       playerStamina.CurrentStamina <
                       playerStamina.MaxStamina;

            default:
                return false;
        }
    }

    public bool CanUseOnMonster(
     ItemData item,
     OwnedMonster monster)
    {
        if (!CanUseItem(item) ||
            monster == null ||
            monsterCollection == null)
            return false;

        if (item.recoveryTarget ==
            RecoveryTarget.PlayerOnly)
            return false;

        if (item.recoveryType != RecoveryType.Health)
            return false;

        if (monsterCollection.GetMonsterByID(
            monster.uniqueID) != monster)
            return false;

        if (monster.isDead ||
            monster.currentHealth <= 0f ||
            monster.maxHealth <= 0f)
            return false;

        return monster.currentHealth <
               monster.maxHealth;
    }
    public bool UseOnPlayer(ItemData item)
    {
        if (isUsingItem || !CanUseOnPlayer(item))
            return false;

        isUsingItem = true;

        try
        {
            if (!inventory.RemoveItem(item, 1))
                return false;

            float percent =
                Mathf.Clamp01(
                    item.recoveryPercent / 100f
                );

            switch (item.recoveryType)
            {
                case RecoveryType.Health:

                    playerStats.Heal(
                        playerStats.MaxHealth * percent
                    );

                    break;

                case RecoveryType.Stamina:

                    playerStamina.RestoreStamina(
                        playerStamina.MaxStamina * percent
                    );

                    break;
            }

            Debug.Log(
                "Used " + item.itemName +
                " on player."
            );

            return true;
        }
        finally
        {
            isUsingItem = false;
        }
    }

    public bool UseOnMonster(
        ItemData item,
        OwnedMonster monster)
    {
        if (isUsingItem ||
            !CanUseOnMonster(item, monster))
            return false;

        isUsingItem = true;

        try
        {
            if (!inventory.RemoveItem(item, 1))
                return false;

            float recoveryAmount =
                monster.maxHealth *
                Mathf.Clamp01(
                    item.recoveryPercent / 100f
                );

            monster.currentHealth = Mathf.Min(
                monster.maxHealth,
                monster.currentHealth + recoveryAmount
            );

            RefreshMonsterHealth(monster);

            Debug.Log(
                "Used " + item.itemName +
                " on " + monster.nickname
            );

            return true;
        }
        finally
        {
            isUsingItem = false;
        }
    }
    private void RefreshMonsterHealth(
        OwnedMonster monster)
    {
        CompanionHealth[] activeCompanions =
            FindObjectsByType<CompanionHealth>(
                FindObjectsSortMode.None
            );

        foreach (CompanionHealth companion
                 in activeCompanions)
        {
            if (companion.Monster == monster)
            {
                companion.RefreshHealth();
            }
        }

        if (monsterSummoner != null)
        {
            monsterSummoner.RefreshSummonUI();
        }

        if (monsterCollection != null)
        {
            monsterCollection.RefreshCollection();
        }
    }
}