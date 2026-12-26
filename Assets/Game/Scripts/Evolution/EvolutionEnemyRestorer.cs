using System;
using System.Collections.Generic;
using UnityEngine;

public class EvolutionEnemyRestorer
{
    private readonly MonsterDatabase monsterDatabase;

    private readonly EvolutionManager evolutionManager;

    private readonly Dictionary<string, MonsterController>
        restoredEnemies = new();

    public int RestoredEnemyCount =>
        restoredEnemies.Count;

    public EvolutionEnemyRestorer(
        MonsterDatabase monsterDatabase,
        EvolutionManager evolutionManager)
    {
        this.monsterDatabase = monsterDatabase;
        this.evolutionManager = evolutionManager;
    }

    public MonsterController RestoreEnemy(
        EvolutionEnemySaveData savedData)
    {
        if (savedData == null)
            return null;

        if (savedData.currentHealth <= 0f)
            return null;

        if (string.IsNullOrWhiteSpace(
            savedData.enemyUniqueID))
        {
            throw new Exception(
                "Saved enemy ID is missing."
            );
        }

        // Prevent duplicate enemy creation.
        if (restoredEnemies.TryGetValue(
            savedData.enemyUniqueID,
            out MonsterController existingEnemy))
        {
            if (existingEnemy == null ||
                existingEnemy.Data.monsterID !=
                    savedData.monsterID)
            {
                throw new Exception(
                    "Conflicting saved enemy ID: " +
                    savedData.enemyUniqueID
                );
            }

            return existingEnemy;
        }

        MonsterData monsterData =
            monsterDatabase.GetMonster(
                savedData.monsterID
            );

        if (monsterData == null ||
            monsterData.monsterPrefab == null)
        {
            throw new Exception(
                "Saved enemy prefab not found: " +
                savedData.monsterID
            );
        }

        EvolutionSession targetSession = null;

        if (savedData.attractedByAura)
        {
            targetSession =
                evolutionManager.GetSessionByMonsterID(
                    savedData.targetMonsterUniqueID
                );

            if (targetSession == null)
            {
                throw new Exception(
                    "Saved enemy evolution target not found."
                );
            }
        }

        GameObject enemyObject =
            UnityEngine.Object.Instantiate(
                monsterData.monsterPrefab,
                savedData.position,
                Quaternion.identity
            );

        try
        {
            MonsterController controller =
                enemyObject.GetComponent<MonsterController>();

            if (controller == null)
            {
                throw new Exception(
                    "MonsterController is missing."
                );
            }

            bool restored =
                controller.RestoreEvolutionEnemy(
                    savedData,
                    evolutionManager,
                    targetSession
                );

            if (!restored)
            {
                throw new Exception(
                    "Unable to restore enemy: " +
                    savedData.enemyUniqueID
                );
            }

            restoredEnemies.Add(
                savedData.enemyUniqueID,
                controller
            );

            return controller;
        }
        catch
        {
            enemyObject.SetActive(false);

            UnityEngine.Object.Destroy(
                enemyObject
            );

            throw;
        }
    }

    public MonsterController GetRestoredEnemy(
        string enemyUniqueID)
    {
        if (string.IsNullOrWhiteSpace(enemyUniqueID))
            return null;

        restoredEnemies.TryGetValue(
            enemyUniqueID,
            out MonsterController controller
        );

        return controller;
    }

    public void ClearRestoredEnemies()
    {
        foreach (MonsterController controller
                 in restoredEnemies.Values)
        {
            if (controller == null)
                continue;

            controller.gameObject.SetActive(false);

            UnityEngine.Object.Destroy(
                controller.gameObject
            );
        }

        restoredEnemies.Clear();
    }
}