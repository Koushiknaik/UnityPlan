using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class EvolutionSystemSaveData
{
    public bool hasData;

    public long savedUtcTicks;

    public List<EvolutionSessionSaveData> activeEvolutions =
        new List<EvolutionSessionSaveData>();

    public List<OfflineEvolutionResultSaveData> pendingResults =
        new List<OfflineEvolutionResultSaveData>();

    public List<EvolutionSpawnerSaveData> spawners =
    new List<EvolutionSpawnerSaveData>();
}

[Serializable]
public class EvolutionSessionSaveData
{
    // Identity
    public string monsterUniqueID;
    public string evolutionID;
    public string locationID;
    public float totalEvolutionTime;
    // Evolution position
    public Vector3 evolutionPosition;

    // Timing
    public float remainingEvolutionTime;
    public float remainingAuraTime;
    public float remainingAuraDuration;

    public int auraReleaseCount;

    // Defenders
    public List<EvolutionDefenderSaveData> defenders =
        new List<EvolutionDefenderSaveData>();

    // Attacking enemies
    public List<EvolutionEnemySaveData> enemies =
        new List<EvolutionEnemySaveData>();

    // Nearby potential enemies
    public List<EvolutionEnemySaveData> nearbyEnemies =
        new List<EvolutionEnemySaveData>();
}

[Serializable]
public class EvolutionDefenderSaveData
{
    public string monsterUniqueID;

    public Vector3 position;

    public float remainingAttackCooldown;
}

[Serializable]
public class EvolutionEnemySaveData
{
    public string spawnerID;
    public string enemyUniqueID;
    public string monsterID;
    public int monsterLevel;
    public Vector3 position;

    public float currentHealth;
    public float remainingAttackCooldown;

    public bool attractedByAura;

    public string targetMonsterUniqueID;
    public Vector3 spawnPosition;
}

[Serializable]
public class EvolutionSpawnerSaveData
{
    public string spawnerID;
    public int minMonsterLevel;
    public int maxMonsterLevel;
    public Vector3 position;
    public Vector2 areaSize;

    public int maxMonsters;
    public float respawnTime;

    public List<string> monsterIDs =
        new List<string>();

    public List<float> remainingRespawnTimes =
        new List<float>();

    public List<EvolutionEnemySaveData> livingEnemies =
        new List<EvolutionEnemySaveData>();
}
[Serializable]
public class OfflineEvolutionResultSaveData
{
    public string monsterUniqueID;

    public string monsterName;

    public string originalMonsterID;
    public string evolvedMonsterID;

    public bool successful;

    public int previousLevel;
    public int resultingLevel;

    public long completedUtcTicks;

    public int defeatedEnemies;
    public int lostDefenders;
}

