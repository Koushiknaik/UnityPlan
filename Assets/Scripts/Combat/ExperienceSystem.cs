using UnityEngine;
using System.Collections.Generic;

public static class ExperienceSystem
{
    private const int ExpPerEnemyLevel = 40;
    private const int ExpPerPlayerLevel = 100;

    public static int CalculateReward(int enemyLevel)
    {
        return Mathf.Max(1, enemyLevel)
            * ExpPerEnemyLevel;
    }

    public static int GetRequiredExperience(
        int currentLevel)
    {
        return Mathf.Max(1, currentLevel)
            * ExpPerPlayerLevel;
    }

    public static void DistributeExperience(
        int enemyLevel,
        PlayerStats player)
    {
        if (player == null || player.IsDead)
            return;

        int totalExp = CalculateReward(enemyLevel);

        MonsterSummoner summoner =
            player.GetComponent<MonsterSummoner>();

        List<OwnedMonster> activeMonsters =
            new List<OwnedMonster>();

        if (summoner != null)
        {
            activeMonsters =
                summoner.GetActiveMonsters();
        }

        int totalMembers = 1 + activeMonsters.Count;

        int sharedExp = totalExp / totalMembers;
        int remainingExp = totalExp % totalMembers;

        // PLAYER EXPERIENCE

        int previousPlayerLevel = player.PlayerLevel;

        player.AddExperience(
            sharedExp + remainingExp
        );

        // Play effect only when player levels up.

        if (player.PlayerLevel > previousPlayerLevel)
        {
            if (summoner != null)
            {
                summoner.PlayPlayerLevelUpEffect();
            }
        }

        // MONSTER EXPERIENCE

        foreach (OwnedMonster monster in activeMonsters)
        {
            int previousMonsterLevel = monster.level;

            monster.AddExperience(sharedExp);
            if (QuestManager.Instance != null &&
       monster.monsterData != null)
            {
                QuestManager.Instance.SetObjectiveProgress(
                    QuestObjectiveType.ReachMonsterLevel,
                    monster.monsterData.monsterName,
                    monster.level
                );
            }
            // Play effect only on the monster
            // that actually leveled up.

            if (monster.level > previousMonsterLevel)
            {
                if (summoner != null)
                {
                    summoner.PlayMonsterLevelUpEffect(
                        monster
                    );
                }
            }
        }

        // Refresh summoned monster HUD.

        if (summoner != null)
        {
            summoner.RefreshSummonUI();
        }

        // Refresh monster collection.

        MonsterCollection collection =
            player.GetComponent<MonsterCollection>();

        if (collection != null)
        {
            collection.RefreshCollection();
        }

        Debug.Log(
            "Enemy Level: " + enemyLevel +
            " | Total EXP: " + totalExp +
            " | Members: " + totalMembers +
            " | Shared EXP: " + sharedExp
        );
    }
}