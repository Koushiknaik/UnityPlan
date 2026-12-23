using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class RecoveryTargetUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ItemRecoverySystem recoverySystem;
    [SerializeField] private PlayerInventory inventory;

    [Header("Selected Item")]
    [SerializeField] private Image itemIcon;
    [SerializeField] private TMP_Text itemNameText;
    [SerializeField] private TMP_Text recoveryText;
    [SerializeField] private TMP_Text ownedText;

    [Header("Target List")]
    [SerializeField] private Transform targetContainer;

    [SerializeField]
    private RecoveryTargetSlotUI targetSlotPrefab;

    [SerializeField] private Sprite playerIcon;

    private ItemData selectedItem;

    public void Open(ItemData item)
    {
        if (recoverySystem == null ||
            inventory == null ||
            !recoverySystem.CanUseItem(item))
            return;

        selectedItem = item;

        gameObject.SetActive(true);

        RefreshTargets();
    }

    public void Close()
    {
        selectedItem = null;

        gameObject.SetActive(false);
    }

    private void RefreshTargets()
    {
        if (selectedItem == null ||
            !recoverySystem.CanUseItem(selectedItem))
        {
            Close();
            return;
        }

        itemIcon.sprite = selectedItem.icon;
        itemIcon.enabled = selectedItem.icon != null;

        itemNameText.text = selectedItem.itemName;

        ownedText.text =
            "Owned: " +
            inventory.GetItemCount(selectedItem);

        recoveryText.text =
            "Restores " +
            selectedItem.recoveryPercent +
            (selectedItem.recoveryType ==
             RecoveryType.Stamina
                ? "% Max Stamina"
                : "% Max HP");

        ClearTargets();

        if (selectedItem.recoveryTarget !=
            RecoveryTarget.MonsterOnly)
        {
            AddPlayerTarget();
        }

        if (selectedItem.recoveryTarget !=
            RecoveryTarget.PlayerOnly &&
            selectedItem.recoveryType ==
            RecoveryType.Health)
        {
            AddMonsterTargets();
        }
    }

    private void AddPlayerTarget()
    {
        PlayerStats stats =
            recoverySystem.PlayerStats;

        if (stats == null)
            return;

        float currentValue = stats.CurrentHealth;
        float maxValue = stats.MaxHealth;

        if (selectedItem.recoveryType ==
            RecoveryType.Stamina)
        {
            PlayerStamina stamina =
                recoverySystem.PlayerStamina;

            if (stamina == null)
                return;

            currentValue = stamina.CurrentStamina;
            maxValue = stamina.MaxStamina;
        }

        bool canUse =
            recoverySystem.CanUseOnPlayer(
                selectedItem
            );

        string actionText = canUse
            ? "Use"
            : currentValue >= maxValue
                ? "Full"
                : "Unavailable";

        RecoveryTargetSlotUI slot =
            Instantiate(
                targetSlotPrefab,
                targetContainer
            );

        slot.Setup(
            playerIcon,
            stats.PlayerName,
            stats.PlayerLevel,
            currentValue,
            maxValue,
            canUse,
            actionText,
            UseOnPlayer
        );
    }

    private void AddMonsterTargets()
    {
        MonsterCollection collection =
            recoverySystem.MonsterCollection;

        if (collection == null)
            return;

        foreach (OwnedMonster monster
                 in collection.OwnedMonsters)
        {
            if (monster == null ||
                monster.monsterData == null)
                continue;

            // Dead monsters cannot receive recovery.
            if (monster.isDead ||
                monster.currentHealth <= 0f)
                continue;

            bool canUse =
                recoverySystem.CanUseOnMonster(
                    selectedItem,
                    monster
                );

            string actionText = canUse
                ? "Use"
                : monster.currentHealth >=
                  monster.maxHealth
                    ? "Full"
                    : "Unavailable";

            RecoveryTargetSlotUI slot =
                Instantiate(
                    targetSlotPrefab,
                    targetContainer
                );

            OwnedMonster target = monster;

            slot.Setup(
                monster.monsterData.icon,
                monster.nickname,
                monster.level,
                monster.currentHealth,
                monster.maxHealth,
                canUse,
                actionText,
                () => UseOnMonster(target)
            );
        }
    }

    private void UseOnPlayer()
    {
        if (selectedItem == null)
            return;

        recoverySystem.UseOnPlayer(selectedItem);

        RefreshTargets();
    }

    private void UseOnMonster(OwnedMonster monster)
    {
        if (selectedItem == null)
            return;

        recoverySystem.UseOnMonster(
            selectedItem,
            monster
        );

        RefreshTargets();
    }

    private void ClearTargets()
    {
        for (int i = targetContainer.childCount - 1;
             i >= 0;
             i--)
        {
            GameObject child =
                targetContainer.GetChild(i).gameObject;

            child.SetActive(false);

            Destroy(child);
        }
    }
}