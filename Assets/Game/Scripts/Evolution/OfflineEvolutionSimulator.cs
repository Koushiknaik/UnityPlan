using System;
using System.Collections.Generic;
using UnityEngine;

public class OfflineEvolutionSimulator : IDisposable
{
    private readonly MonsterDatabase monsterDatabase;
    private readonly EvolutionDatabase evolutionDatabase;
    
    private readonly Dictionary<string, OwnedMonsterSaveData>
        ownedMonsters = new();

    private readonly Dictionary<string, SimulatedEnemy>
        enemies = new();

    private readonly Dictionary<string, SimulatedSpawner>
        spawners = new();

    private readonly List<SimulatedEvolution>
        evolutions = new();

    private System.Random random;

    public int EnemyCount => enemies.Count;

    public int SpawnerCount => spawners.Count;

    public int EvolutionCount => evolutions.Count;

    private const float SimulationStep = 0.1f;

    private double simulatedSeconds;
    private bool resultsApplied;
    
    public double SimulatedSeconds =>
        simulatedSeconds;

    public int SuccessfulEvolutions =>
        evolutions.FindAll(
            e => e.Finished && e.Successful
        ).Count;

    public int FailedEvolutions =>
        evolutions.FindAll(
            e => e.Finished && !e.Successful
        ).Count;
    public double ElapsedOfflineSeconds
    {
        get;
        private set;
    }

    private class SimulatedEnemy
    {
        public EvolutionEnemySaveData SaveData;

        public MonsterData Data;

        public float AttackImpactTimer;

        public bool IsAttacking;

        public bool IsDead =>
            SaveData.currentHealth <= 0f;
    }
    private readonly Dictionary<(MonsterData, int), MonsterData>
    runtimeLevelData = new();

    private MonsterData GetOfflineLevelData(
        MonsterData source,
        int level)
    {
        level = source.ClampWildLevel(level);

        if (level == source.monsterLevel)
            return source;

        var key = (source, level);

        if (runtimeLevelData.TryGetValue(
            key,
            out MonsterData existing))
        {
            return existing;
        }

        MonsterData data =
            source.CreateWildLevelData(level);

        runtimeLevelData.Add(key, data);

        return data;
    }

    public void Dispose()
    {
        foreach (MonsterData data in runtimeLevelData.Values)
        {
            if (data != null)
                UnityEngine.Object.Destroy(data);
        }

        runtimeLevelData.Clear();
    }
    public void ApplyResults(
    GameSaveData gameData,
    SkillDatabase skillDatabase,
    long currentUtcTicks)
    {
        if (resultsApplied)
            return;

        if (gameData == null ||
            gameData.evolutionSystem == null ||
            gameData.monsterSystem == null)
        {
            return;
        }

        if (evolutions.Count == 0)
            return;

        if (skillDatabase == null)
        {
            throw new Exception(
                "Skill database is missing."
            );
        }

        EvolutionSystemSaveData evolutionData =
            gameData.evolutionSystem;

        MonsterSystemSaveData monsterSystem =
            gameData.monsterSystem;

        long originalSavedTicks =
            evolutionData.savedUtcTicks;

        List<EvolutionSessionSaveData>
            remainingSessions = new();

        List<OfflineEvolutionResultSaveData>
            newResults = new();

        Dictionary<string, OwnedMonsterSaveData>
            updatedMonsters = new();

        foreach (SimulatedEvolution evolution
                 in evolutions)
        {
            if (!evolution.Finished)
            {
                SynchronizeSession(evolution);

                remainingSessions.Add(
                    evolution.SaveData
                );

                continue;
            }

            int previousLevel =
                evolution.Monster.level;

            string originalMonsterID =
                evolution.Monster.monsterID;

            string originalName =
                evolution.Monster.nickname;

            OwnedMonsterSaveData updatedMonster =
                ApplyMonsterResult(
                    evolution,
                    skillDatabase
                );

            updatedMonsters.Add(
                updatedMonster.uniqueID,
                updatedMonster
            );

            long completedTicks =
                originalSavedTicks +
                (long)(
                    evolution.CompletedAtSeconds *
                    TimeSpan.TicksPerSecond
                );

            completedTicks = Math.Min(
                completedTicks,
                currentUtcTicks
            );

            OfflineEvolutionResultSaveData result =
                new OfflineEvolutionResultSaveData
                {
                    monsterUniqueID =
                        updatedMonster.uniqueID,

                    monsterName = originalName,

                    originalMonsterID =
                        originalMonsterID,

                    evolvedMonsterID =
                        updatedMonster.monsterID,

                    successful =
                        evolution.Successful,

                    previousLevel =
                        previousLevel,

                    resultingLevel =
                        updatedMonster.level,

                    completedUtcTicks =
                        completedTicks,

                    defeatedEnemies =
                        evolution.DefeatedEnemies,

                    lostDefenders =
                        evolution.LostDefenders
                };

            newResults.Add(result);
        }

        // Replace completed monster records.
        for (int i = 0;
             i < monsterSystem.ownedMonsters.Count;
             i++)
        {
            OwnedMonsterSaveData existing =
                monsterSystem.ownedMonsters[i];

            if (updatedMonsters.TryGetValue(
                existing.uniqueID,
                out OwnedMonsterSaveData updated))
            {
                monsterSystem.ownedMonsters[i] =
                    updated;
            }
        }

        // Preserve unfinished evolutions.
        evolutionData.activeEvolutions =
            remainingSessions;

        if (evolutionData.pendingResults == null)
        {
            evolutionData.pendingResults =
                new List<OfflineEvolutionResultSaveData>();
        }

        evolutionData.pendingResults.AddRange(
            newResults
        );

        SynchronizeSpawners(evolutionData);

        // Prevent processing the same offline time twice.
        evolutionData.savedUtcTicks =
            Math.Max(
                originalSavedTicks,
                currentUtcTicks
            );

        resultsApplied = true;

        Debug.Log(
            "[Offline Evolution] Results applied" +
            "\nCompleted: " + newResults.Count +
            "\nStill evolving: " +
            remainingSessions.Count
        );
    }
    private class SimulatedDefender
    {
        public EvolutionDefenderSaveData SaveData;

        public OwnedMonsterSaveData Monster;

        public MonsterData Data;

        public string TargetEnemyID;

        public float AttackImpactTimer;

        public bool IsAttacking;

        public bool IsDead =>
            Monster.isDead ||
            Monster.currentHealth <= 0f;
    }

    private class SimulatedSpawner
    {
        public EvolutionSpawnerSaveData SaveData;

        public List<float> RespawnTimers = new();

        public HashSet<string> EnemyIDs = new();
    }

    private class SimulatedEvolution
    {
        public EvolutionSessionSaveData SaveData;

        public OwnedMonsterSaveData Monster;

        public MonsterData Data;

        public MonsterEvolutionData Evolution;

        public List<SimulatedDefender> Defenders = new();

        public bool Finished;

        public bool Successful;

        public double CompletedAtSeconds;

        public int DefeatedEnemies;

        public int LostDefenders;
    }

    public OfflineEvolutionSimulator(
        MonsterDatabase monsterDatabase,
        EvolutionDatabase evolutionDatabase)
    {
        this.monsterDatabase = monsterDatabase;

        this.evolutionDatabase = evolutionDatabase;
    }
    public void Simulate()
    {
        if (evolutions.Count == 0 ||
            ElapsedOfflineSeconds <= 0d)
        {
            return;
        }

        while (simulatedSeconds < ElapsedOfflineSeconds)
        {
            float longestRemainingTime = 0f;

            foreach (SimulatedEvolution evolution
                     in evolutions)
            {
                if (evolution.Finished)
                    continue;

                CheckEvolutionOutcome(evolution);

                if (evolution.Finished)
                    continue;

                longestRemainingTime = Mathf.Max(
                    longestRemainingTime,
                    evolution.SaveData.remainingEvolutionTime
                );
            }

            if (longestRemainingTime <= 0f)
                break;

            float step = (float)Math.Min(
                SimulationStep,
                ElapsedOfflineSeconds - simulatedSeconds
            );

            step = Mathf.Min(
                step,
                longestRemainingTime
            );

            if (step <= 0f)
                break;

            SimulateStep(step);

            simulatedSeconds += step;
        }

        Debug.Log(
            "[Offline Evolution] Simulation finished" +
            "\nSimulated seconds: " +
            simulatedSeconds.ToString("F2") +
            "\nSuccessful: " + SuccessfulEvolutions +
            "\nFailed: " + FailedEvolutions
        );
    }
    private SimulatedEvolution FindActiveEvolution(
    string monsterUniqueID)
    {
        if (string.IsNullOrEmpty(monsterUniqueID))
            return null;

        foreach (SimulatedEvolution evolution
                 in evolutions)
        {
            if (evolution.Finished ||
                evolution.Monster.currentHealth <= 0f)
            {
                continue;
            }

            if (evolution.Monster.uniqueID ==
                monsterUniqueID)
            {
                return evolution;
            }
        }

        return null;
    }

    private void UpdateAuraAttraction()
    {
        foreach (SimulatedEnemy enemy in enemies.Values)
        {
            if (enemy.IsDead)
                continue;

            SimulatedEvolution existingTarget =
                FindActiveEvolution(
                    enemy.SaveData.targetMonsterUniqueID
                );

            // Continue attacking the same evolution
            // even after its aura stops.
            if (enemy.SaveData.attractedByAura &&
                existingTarget != null)
            {
                continue;
            }

            enemy.SaveData.attractedByAura = false;

            enemy.SaveData.targetMonsterUniqueID =
                string.Empty;

            SimulatedEvolution nearest = null;

            float nearestDistance = float.MaxValue;

            foreach (SimulatedEvolution evolution
                     in evolutions)
            {
                if (evolution.Finished ||
                    evolution.Monster.currentHealth <= 0f ||
                    !OfflineEvolutionClock.IsAuraActive(
                        evolution.SaveData))
                {
                    continue;
                }

                float distance = Vector2.Distance(
                    enemy.SaveData.position,
                    evolution.SaveData.evolutionPosition
                );

                if (distance >
                    evolution.Evolution.auraRadius)
                {
                    continue;
                }

                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearest = evolution;
                }
            }

            if (nearest == null)
                continue;

            enemy.SaveData.attractedByAura = true;

            enemy.SaveData.targetMonsterUniqueID =
                nearest.Monster.uniqueID;

            enemy.IsAttacking = false;

            enemy.AttackImpactTimer = 0f;
        }
    }
    private void UpdateEnemyCombat(float elapsed)
    {
        foreach (SimulatedEnemy enemy in enemies.Values)
        {
            if (enemy.IsDead)
                continue;

            enemy.SaveData.remainingAttackCooldown =
                Mathf.Max(
                    0f,
                    enemy.SaveData.remainingAttackCooldown
                    - elapsed
                );

            SimulatedEvolution target =
                FindActiveEvolution(
                    enemy.SaveData.targetMonsterUniqueID
                );

            if (!enemy.SaveData.attractedByAura ||
                target == null)
            {
                enemy.IsAttacking = false;

                enemy.AttackImpactTimer = 0f;

                continue;
            }

            Vector3 targetPosition =
                target.SaveData.evolutionPosition;

            if (enemy.IsAttacking)
            {
                enemy.AttackImpactTimer -= elapsed;

                if (enemy.AttackImpactTimer > 0f)
                    continue;

                enemy.IsAttacking = false;

                if (!OfflineEvolutionCombat.IsInAttackRange(
                    enemy.SaveData.position,
                    targetPosition,
                    enemy.Data.attackRange + 0.15f))
                {
                    continue;
                }

                float damage =
                    OfflineEvolutionCombat
                        .CalculateEvolutionDamage(
                            enemy.Data,
                            target.Monster,
                            target.Data,
                            target.Evolution,
                            random
                        );

                target.Monster.currentHealth =
                    Mathf.Max(
                        0f,
                        target.Monster.currentHealth - damage
                    );

                CheckEvolutionOutcome(target);

                continue;
            }

            enemy.SaveData.position =
                OfflineEvolutionCombat.MoveTowardsTarget(
                    enemy.SaveData.position,
                    targetPosition,
                    enemy.Data.runSpeed,
                    enemy.Data.attackRange,
                    elapsed
                );

            bool inRange =
                OfflineEvolutionCombat.IsInAttackRange(
                    enemy.SaveData.position,
                    targetPosition,
                    enemy.Data.attackRange
                );

            if (!inRange ||
                enemy.SaveData.remainingAttackCooldown > 0f)
            {
                continue;
            }

            enemy.IsAttacking = true;

            enemy.AttackImpactTimer =
                OfflineEvolutionCombat.GetImpactDelay(
                    enemy.Data.speed
                );

            enemy.SaveData.remainingAttackCooldown =
                OfflineEvolutionCombat.GetAttackInterval(
                    enemy.Data.attackCooldown,
                    enemy.Data.speed
                );
        }
    }
    private SimulatedEnemy FindDefenderTarget(
    SimulatedEvolution evolution,
    SimulatedDefender defender)
    {
        if (!string.IsNullOrEmpty(
            defender.TargetEnemyID))
        {
            if (enemies.TryGetValue(
                defender.TargetEnemyID,
                out SimulatedEnemy existing))
            {
                if (!existing.IsDead &&
                    existing.SaveData.attractedByAura &&
                    existing.SaveData.targetMonsterUniqueID ==
                    evolution.Monster.uniqueID)
                {
                    return existing;
                }
            }
        }

        SimulatedEnemy nearest = null;

        float nearestDistance = float.MaxValue;

        foreach (SimulatedEnemy enemy in enemies.Values)
        {
            if (enemy.IsDead ||
                !enemy.SaveData.attractedByAura ||
                enemy.SaveData.targetMonsterUniqueID !=
                evolution.Monster.uniqueID)
            {
                continue;
            }

            float distance = Vector2.Distance(
                defender.SaveData.position,
                enemy.SaveData.position
            );

            if (distance < nearestDistance)
            {
                nearestDistance = distance;

                nearest = enemy;
            }
        }

        defender.TargetEnemyID =
            nearest != null
            ? nearest.SaveData.enemyUniqueID
            : string.Empty;

        return nearest;
    }
    private void UpdateDefenderCombat(float elapsed)
    {
        foreach (SimulatedEvolution evolution
                 in evolutions)
        {
            if (evolution.Finished)
                continue;

            foreach (SimulatedDefender defender
                     in evolution.Defenders)
            {
                if (defender.IsDead)
                    continue;

                defender.SaveData.remainingAttackCooldown =
                    Mathf.Max(
                        0f,
                        defender.SaveData.remainingAttackCooldown
                        - elapsed
                    );

                if (defender.IsAttacking)
                {
                    defender.AttackImpactTimer -= elapsed;

                    if (defender.AttackImpactTimer > 0f)
                        continue;

                    defender.IsAttacking = false;

                    if (string.IsNullOrEmpty(
                        defender.TargetEnemyID))
                    {
                        continue;
                    }

                    if (!enemies.TryGetValue(
                        defender.TargetEnemyID,
                        out SimulatedEnemy attackTarget))
                    {
                        continue;
                    }

                    if (attackTarget.IsDead)
                        continue;

                    if (!OfflineEvolutionCombat.IsInAttackRange(
                        defender.SaveData.position,
                        attackTarget.SaveData.position,
                        defender.Data.attackRange + 0.25f))
                    {
                        continue;
                    }

                    float damage =
                        OfflineEvolutionCombat
                            .CalculateDefenderDamage(
                                defender.Monster,
                                defender.Data,
                                attackTarget.Data,
                                random
                            );

                    attackTarget.SaveData.currentHealth =
                        Mathf.Max(
                            0f,
                            attackTarget.SaveData.currentHealth
                            - damage
                        );

                    if (attackTarget.IsDead)
                    {
                        evolution.DefeatedEnemies++;

                        defender.TargetEnemyID =
                            string.Empty;
                    }

                    continue;
                }

                SimulatedEnemy target =
                    FindDefenderTarget(
                        evolution,
                        defender
                    );

                if (target == null)
                {
                    // Return towards the evolution shrine.
                    defender.SaveData.position =
                        OfflineEvolutionCombat
                            .MoveTowardsTarget(
                                defender.SaveData.position,
                                evolution.SaveData.evolutionPosition,
                                defender.Data.runSpeed,
                                2.5f,
                                elapsed
                            );

                    continue;
                }

                defender.SaveData.position =
                    OfflineEvolutionCombat.MoveTowardsTarget(
                        defender.SaveData.position,
                        target.SaveData.position,
                        defender.Data.runSpeed,
                        defender.Data.attackRange,
                        elapsed
                    );

                bool inRange =
                    OfflineEvolutionCombat.IsInAttackRange(
                        defender.SaveData.position,
                        target.SaveData.position,
                        defender.Data.attackRange
                    );

                if (!inRange ||
                    defender.SaveData.remainingAttackCooldown > 0f)
                {
                    continue;
                }

                defender.IsAttacking = true;

                defender.AttackImpactTimer =
                    OfflineEvolutionCombat.GetImpactDelay(
                        defender.Monster.speed
                    );

                defender.SaveData.remainingAttackCooldown =
                    OfflineEvolutionCombat.GetAttackInterval(
                        defender.Data.attackCooldown,
                        defender.Monster.speed
                    );
            }
        }
    }
    private void RemoveDeadEnemies()
    {
        List<string> deadEnemyIDs = new();

        foreach (var entry in enemies)
        {
            SimulatedEnemy enemy = entry.Value;

            if (!enemy.IsDead)
                continue;

            deadEnemyIDs.Add(entry.Key);

            string spawnerID =
                enemy.SaveData.spawnerID;

            if (!string.IsNullOrEmpty(spawnerID) &&
                spawners.TryGetValue(
                    spawnerID,
                    out SimulatedSpawner spawner))
            {
                spawner.EnemyIDs.Remove(entry.Key);

                spawner.RespawnTimers.Add(
                    Mathf.Max(
                        0.1f,
                        spawner.SaveData.respawnTime
                    )
                );
            }
        }

        foreach (string enemyID in deadEnemyIDs)
        {
            enemies.Remove(enemyID);
        }
    }
    private void UpdateRespawns(float elapsed)
    {
        foreach (SimulatedSpawner spawner
                 in spawners.Values)
        {
            for (int i = spawner.RespawnTimers.Count - 1;
                 i >= 0;
                 i--)
            {
                spawner.RespawnTimers[i] =
                    Mathf.Max(
                        0f,
                        spawner.RespawnTimers[i] - elapsed
                    );

                if (spawner.RespawnTimers[i] > 0f)
                    continue;

                if (spawner.EnemyIDs.Count >=
                    spawner.SaveData.maxMonsters)
                {
                    continue;
                }

                if (SpawnOfflineEnemy(spawner))
                {
                    spawner.RespawnTimers.RemoveAt(i);
                }
                else
                {
                    spawner.RespawnTimers[i] = 1f;
                }
            }
        }
    }
    private bool SpawnOfflineEnemy(
    SimulatedSpawner spawner)
    {
        EvolutionSpawnerSaveData data =
            spawner.SaveData;

        if (data.monsterIDs == null ||
            data.monsterIDs.Count == 0)
        {
            return false;
        }

        int index = random.Next(
            data.monsterIDs.Count
        );

        MonsterData monsterData =
            monsterDatabase.GetMonster(
                data.monsterIDs[index]
            );

        if (monsterData == null)
            return false;
        monsterData.GetWildLevelRange(
            data.minMonsterLevel,
            data.maxMonsterLevel,
            out int minimum,
            out int maximum
        );

        int spawnLevel = random.Next(
            minimum,
            maximum + 1
        );

        monsterData = GetOfflineLevelData(
            monsterData,
            spawnLevel
        );
        float offsetX =
            ((float)random.NextDouble() - 0.5f)
            * data.areaSize.x;

        float offsetY =
            ((float)random.NextDouble() - 0.5f)
            * data.areaSize.y;

        Vector3 spawnPosition =
            data.position +
            new Vector3(offsetX, offsetY, 0f);

        EvolutionEnemySaveData enemyData =
            new EvolutionEnemySaveData
            {
                enemyUniqueID =
                    Guid.NewGuid().ToString("N"),

                spawnerID = data.spawnerID,
                monsterLevel = monsterData.monsterLevel,
                monsterID = monsterData.monsterID,

                position = spawnPosition,

                spawnPosition = spawnPosition,

                currentHealth = monsterData.maxHealth,

                remainingAttackCooldown = 0f,

                attractedByAura = false,

                targetMonsterUniqueID = string.Empty
            };

        SimulatedEnemy enemy =
            RegisterEnemy(enemyData);

        if (enemy == null)
            return false;

        spawner.EnemyIDs.Add(
            enemyData.enemyUniqueID
        );

        return true;
    }
    private void CheckEvolutionOutcome(
    SimulatedEvolution evolution)
    {
        if (evolution.Finished)
            return;

        // Failure has priority over completion.
        if (evolution.Monster.currentHealth <= 0f ||
            evolution.Monster.isDead)
        {
            FinishSimulationEvolution(
                evolution,
                false
            );

            return;
        }

        if (evolution.SaveData.remainingEvolutionTime <= 0f)
        {
            FinishSimulationEvolution(
                evolution,
                true
            );
        }
    }

    private void FinishSimulationEvolution(
        SimulatedEvolution evolution,
        bool successful)
    {
        if (evolution.Finished)
            return;

        evolution.Finished = true;

        evolution.Successful = successful;
        evolution.CompletedAtSeconds = simulatedSeconds;
        evolution.SaveData.remainingAuraDuration = 0f;

        foreach (SimulatedEnemy enemy in enemies.Values)
        {
            if (enemy.SaveData.targetMonsterUniqueID !=
                evolution.Monster.uniqueID)
            {
                continue;
            }

            enemy.SaveData.attractedByAura = false;

            enemy.SaveData.targetMonsterUniqueID =
                string.Empty;

            enemy.IsAttacking = false;

            enemy.AttackImpactTimer = 0f;
        }

        Debug.Log(
            "[Offline Evolution] " +
            evolution.Monster.nickname +
            (successful
                ? " evolution succeeded."
                : " evolution failed.") +
            "\nRemaining HP: " +
            evolution.Monster.currentHealth +
            "\nDefeated enemies: " +
            evolution.DefeatedEnemies
        );
    }

    private OwnedMonsterSaveData ApplyMonsterResult(
    SimulatedEvolution evolution,
    SkillDatabase skillDatabase)
    {
        OwnedMonsterSaveData savedMonster =
            evolution.Monster;

        // Keep the saved health condition consistent.
        savedMonster.isDead =
            savedMonster.currentHealth <= 0f;

        OwnedMonster monster =
            OwnedMonster.RestoreFromSave(
                savedMonster,
                monsterDatabase,
                skillDatabase
            );

        if (evolution.Successful)
        {
            bool success = monster.ApplyEvolution(
                evolution.Evolution.evolvedMonster
            );

            if (!success)
            {
                throw new Exception(
                    "Unable to apply offline evolution: " +
                    monster.nickname
                );
            }
        }
        else
        {
            monster.ApplyEvolutionFailure(
                evolution.Evolution.failureLevelLoss,
                evolution.Evolution.failureHealthPercent
            );
        }

        return monster.CaptureSaveData(
            monsterDatabase,
            skillDatabase
        );
    }

    private void SynchronizeSession(
    SimulatedEvolution evolution)
    {
        EvolutionSessionSaveData session =
            evolution.SaveData;

        session.enemies.Clear();

        session.nearbyEnemies.Clear();

        session.defenders.Clear();

        foreach (SimulatedDefender defender
                 in evolution.Defenders)
        {
            if (defender.IsDead)
                continue;

            session.defenders.Add(
                defender.SaveData
            );
        }

        foreach (SimulatedEnemy enemy
                 in enemies.Values)
        {
            if (enemy.IsDead)
                continue;

            if (enemy.SaveData.attractedByAura)
            {
                if (enemy.SaveData.targetMonsterUniqueID ==
                    evolution.Monster.uniqueID)
                {
                    session.enemies.Add(
                        enemy.SaveData
                    );
                }

                continue;
            }

            float distance = Vector2.Distance(
                enemy.SaveData.position,
                session.evolutionPosition
            );

            if (distance <= evolution.Evolution.auraRadius)
            {
                session.nearbyEnemies.Add(
                    enemy.SaveData
                );
            }
        }
    }
    private void SynchronizeSpawners(
    EvolutionSystemSaveData evolutionData)
{
    evolutionData.spawners.Clear();

    foreach (SimulatedSpawner spawner
             in spawners.Values)
    {
        EvolutionSpawnerSaveData data =
            spawner.SaveData;

        data.remainingRespawnTimes =
            new List<float>(
                spawner.RespawnTimers
            );

        data.livingEnemies.Clear();

        foreach (string enemyID
                 in spawner.EnemyIDs)
        {
            if (!enemies.TryGetValue(
                enemyID,
                out SimulatedEnemy enemy))
            {
                continue;
            }

            if (enemy.IsDead)
                continue;

            data.livingEnemies.Add(
                enemy.SaveData
            );
        }

        evolutionData.spawners.Add(data);
    }
}
    private void SimulateStep(float elapsed)
    {
        UpdateRespawns(elapsed);

        UpdateAuraAttraction();

        UpdateDefenderCombat(elapsed);

        UpdateEnemyCombat(elapsed);

        RemoveDeadEnemies();

        foreach (SimulatedEvolution evolution
                 in evolutions)
        {
            if (evolution.Finished)
                continue;

            CheckEvolutionOutcome(evolution);

            if (evolution.Finished)
                continue;

            float usedTime = Mathf.Min(
                elapsed,
                evolution.SaveData.remainingEvolutionTime
            );

            evolution.SaveData.remainingEvolutionTime =
                Mathf.Max(
                    0f,
                    evolution.SaveData.remainingEvolutionTime
                    - usedTime
                );

            CheckEvolutionOutcome(evolution);

            if (!evolution.Finished)
            {
                OfflineEvolutionClock.AdvanceAura(
                    evolution.SaveData,
                    evolution.Evolution,
                    usedTime
                );
            }
        }
    }
    public void Initialize(
        GameSaveData gameData,
        long currentUtcTicks)
    {
        Dispose();
        ownedMonsters.Clear();
        enemies.Clear();
        spawners.Clear();
        evolutions.Clear();

        ElapsedOfflineSeconds = 0d;
        simulatedSeconds = 0d;
        resultsApplied = false;
        if (gameData == null)
            return;

        EvolutionSystemSaveData evolutionData =
            gameData.evolutionSystem;

        if (evolutionData == null ||
            !evolutionData.hasData ||
            evolutionData.activeEvolutions == null ||
            evolutionData.activeEvolutions.Count == 0)
        {
            return;
        }

        if (gameData.monsterSystem == null)
        {
            throw new Exception(
                "Missing monster save data."
            );
        }

        ElapsedOfflineSeconds =
            OfflineEvolutionClock.GetElapsedSeconds(
                evolutionData.savedUtcTicks,
                currentUtcTicks
            );

        random = new System.Random(
            unchecked((int)evolutionData.savedUtcTicks)
        );

        LoadOwnedMonsters(
            gameData.monsterSystem
        );

        LoadSpawners(evolutionData);

        LoadEvolutions(evolutionData);

        Debug.Log(
            "[Offline Evolution] Initialized" +
            "\nOffline seconds: " +
            ElapsedOfflineSeconds.ToString("F2") +
            "\nActive evolutions: " + EvolutionCount +
            "\nSpawners: " + SpawnerCount +
            "\nUnique enemies: " + EnemyCount
        );
    }

    private void LoadOwnedMonsters(
        MonsterSystemSaveData monsterSystem)
    {
        foreach (OwnedMonsterSaveData monster
                 in monsterSystem.ownedMonsters)
        {
            if (monster == null ||
                string.IsNullOrWhiteSpace(
                    monster.uniqueID))
            {
                throw new Exception(
                    "Invalid owned monster save data."
                );
            }

            if (ownedMonsters.ContainsKey(
                monster.uniqueID))
            {
                throw new Exception(
                    "Duplicate owned monster ID: " +
                    monster.uniqueID
                );
            }

            ownedMonsters.Add(
                monster.uniqueID,
                monster
            );
        }
    }

    private SimulatedEnemy RegisterEnemy(
        EvolutionEnemySaveData enemyData)
    {
        if (enemyData == null ||
            enemyData.currentHealth <= 0f)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(
            enemyData.enemyUniqueID))
        {
            throw new Exception(
                "Missing offline enemy ID."
            );
        }

        if (enemies.TryGetValue(
            enemyData.enemyUniqueID,
            out SimulatedEnemy existing))
        {
            if (existing.SaveData.monsterID !=
                enemyData.monsterID)
            {
                throw new Exception(
                    "Conflicting enemy ID: " +
                    enemyData.enemyUniqueID
                );
            }

            return existing;
        }

        MonsterData data =
            monsterDatabase.GetMonster(
                enemyData.monsterID
            );

        if (data == null)
        {
            throw new Exception(
                "Offline enemy species not found: " +
                enemyData.monsterID
            );
        }
        data = GetOfflineLevelData(
    data,
    enemyData.monsterLevel
);

        enemyData.monsterLevel =
            data.monsterLevel;

        enemyData.currentHealth = Mathf.Min(
            enemyData.currentHealth,
            data.maxHealth
        );
        SimulatedEnemy enemy =
            new SimulatedEnemy
            {
                SaveData = enemyData,
                Data = data
            };

        enemies.Add(
            enemyData.enemyUniqueID,
            enemy
        );

        return enemy;
    }

    private void LoadSpawners(
        EvolutionSystemSaveData evolutionData)
    {
        if (evolutionData.spawners == null)
            return;

        foreach (EvolutionSpawnerSaveData spawnerData
                 in evolutionData.spawners)
        {
            if (spawnerData == null ||
                string.IsNullOrWhiteSpace(
                    spawnerData.spawnerID))
            {
                throw new Exception(
                    "Invalid offline spawner."
                );
            }

            if (spawners.ContainsKey(
                spawnerData.spawnerID))
            {
                throw new Exception(
                    "Duplicate offline spawner: " +
                    spawnerData.spawnerID
                );
            }

            SimulatedSpawner spawner =
                new SimulatedSpawner
                {
                    SaveData = spawnerData
                };

            if (spawnerData.remainingRespawnTimes != null)
            {
                spawner.RespawnTimers.AddRange(
                    spawnerData.remainingRespawnTimes
                );
            }

            if (spawnerData.livingEnemies != null)
            {
                foreach (EvolutionEnemySaveData enemyData
                         in spawnerData.livingEnemies)
                {
                    SimulatedEnemy enemy =
                        RegisterEnemy(enemyData);

                    if (enemy != null)
                    {
                        spawner.EnemyIDs.Add(
                            enemy.SaveData.enemyUniqueID
                        );
                    }
                }
            }

            spawners.Add(
                spawnerData.spawnerID,
                spawner
            );
        }
    }

    private void LoadEvolutions(
        EvolutionSystemSaveData evolutionData)
    {
        HashSet<string> assignedMonsters = new();

        foreach (EvolutionSessionSaveData session
                 in evolutionData.activeEvolutions)
        {
            if (session == null)
                throw new Exception(
                    "Invalid evolution session."
                );

            if (!ownedMonsters.TryGetValue(
                session.monsterUniqueID,
                out OwnedMonsterSaveData monster))
            {
                throw new Exception(
                    "Evolving monster not found: " +
                    session.monsterUniqueID
                );
            }

            MonsterEvolutionData evolution =
                evolutionDatabase.GetEvolution(
                    session.evolutionID
                );

            MonsterData data =
                monsterDatabase.GetMonster(
                    monster.monsterID
                );

            if (evolution == null ||
                data == null ||
                evolution.originalMonster != data)
            {
                throw new Exception(
                    "Invalid saved evolution: " +
                    session.evolutionID
                );
            }

            if (!assignedMonsters.Add(
                monster.uniqueID))
            {
                throw new Exception(
                    "Monster assigned to multiple sessions."
                );
            }

            SimulatedEvolution simulated =
                new SimulatedEvolution
                {
                    SaveData = session,
                    Monster = monster,
                    Data = data,
                    Evolution = evolution
                };

            evolutions.Add(simulated);
        }

        foreach (SimulatedEvolution simulated
                 in evolutions)
        {
            LoadDefenders(
                simulated,
                assignedMonsters
            );

            LoadSessionEnemies(simulated.SaveData);
        }
    }

    private void LoadDefenders(
        SimulatedEvolution evolution,
        HashSet<string> assignedMonsters)
    {
        if (evolution.SaveData.defenders == null)
            return;

        foreach (EvolutionDefenderSaveData defenderData
                 in evolution.SaveData.defenders)
        {
            if (defenderData == null)
                continue;

            if (!ownedMonsters.TryGetValue(
                defenderData.monsterUniqueID,
                out OwnedMonsterSaveData monster))
            {
                throw new Exception(
                    "Evolution defender not found."
                );
            }

            if (monster.isDead ||
                monster.currentHealth <= 0f)
            {
                continue;
            }

            if (!assignedMonsters.Add(
                monster.uniqueID))
            {
                throw new Exception(
                    "Duplicate evolution defender: " +
                    monster.uniqueID
                );
            }

            MonsterData data =
                monsterDatabase.GetMonster(
                    monster.monsterID
                );

            if (data == null)
            {
                throw new Exception(
                    "Defender species not found."
                );
            }

            evolution.Defenders.Add(
                new SimulatedDefender
                {
                    SaveData = defenderData,
                    Monster = monster,
                    Data = data
                }
            );
        }
    }

    private void LoadSessionEnemies(
        EvolutionSessionSaveData session)
    {
        if (session.enemies != null)
        {
            foreach (EvolutionEnemySaveData enemy
                     in session.enemies)
            {
                RegisterEnemy(enemy);
            }
        }

        if (session.nearbyEnemies != null)
        {
            foreach (EvolutionEnemySaveData enemy
                     in session.nearbyEnemies)
            {
                RegisterEnemy(enemy);
            }
        }
    }
}