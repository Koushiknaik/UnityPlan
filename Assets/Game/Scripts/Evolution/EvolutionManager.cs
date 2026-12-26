
using System;
using System.Collections.Generic;
using UnityEngine;

public class EvolutionManager : MonoBehaviour
{
    [Header("Tutorial Evolution")]
    [SerializeField, Min(1f)]
    private float tutorialEvolutionDuration = 15f;
    [Header("System References")]
    [SerializeField] private MonsterSummoner monsterSummoner;
    [SerializeField] private MonsterCollection monsterCollection;
    [SerializeField] private PlayerInventory playerInventory;
    private readonly HashSet<string> trackedSpawnerIDs =
    new HashSet<string>();
    [Header("Evolution Result UI")]
    [SerializeField] private EvolutionResultUI evolutionResultUI;
    [Header("Testing")]
    [SerializeField] private bool consumeMaterials = false;

    [Header("Visual Effects")]
    [SerializeField] private float auraEffectLifetime = 3f;
    [SerializeField] private float resultEffectLifetime = 3f;

    [Header("Debug")]
    [SerializeField] private int activeEvolutionCount;

    private readonly List<EvolutionSession> activeEvolutions =
        new List<EvolutionSession>();

    public IReadOnlyList<EvolutionSession> ActiveEvolutions =>
        activeEvolutions;

    public int ActiveCount => activeEvolutions.Count;

    public bool IsEvolving => ActiveCount > 0;

    public event Action OnEvolutionListChanged;

    public event Action<EvolutionSession> OnAuraReleased;

    public bool IsMonsterEvolving(OwnedMonster monster)
    {
        if (monster == null)
            return false;

        foreach (EvolutionSession session in activeEvolutions)
        {
            if (session.Monster == monster)
                return true;
        }

        return false;
    }

    public bool IsLocationOccupied(EvolutionLocation location)
    {
        if (location == null)
            return false;

        foreach (EvolutionSession session in activeEvolutions)
        {
            if (session.Location == location)
                return true;
        }

        return false;
    }
    public EvolutionSystemSaveData CaptureSaveData(
    EvolutionDatabase evolutionDatabase)
    {
        if (evolutionDatabase == null)
        {
            throw new Exception(
                "Evolution database is missing."
            );
        }

        EvolutionSystemSaveData data =
            new EvolutionSystemSaveData
            {
                hasData = true,
                savedUtcTicks = DateTime.UtcNow.Ticks
            };

        foreach (EvolutionSession session in ActiveEvolutions)
        {
            if (session == null ||
                session.Monster == null ||
                session.Evolution == null ||
                session.Location == null)
            {
                throw new Exception(
                    "Invalid active evolution session."
                );
            }

            EvolutionSessionSaveData sessionData =
                new EvolutionSessionSaveData
                {
                    monsterUniqueID =
                        session.Monster.uniqueID,

                    evolutionID =
                        evolutionDatabase.GetEvolutionID(
                            session.Evolution
                        ),

                    locationID =
                        session.Location.LocationID,
                    totalEvolutionTime =
                        session.TotalEvolutionTime,
                    remainingEvolutionTime =
                        session.RemainingEvolutionTime,

                    remainingAuraTime =
                        session.RemainingAuraTime,

                    remainingAuraDuration =
                        session.RemainingAuraDuration,

                    auraReleaseCount =
                        session.AuraReleaseCount
                };
            sessionData.defenders =
            monsterSummoner.CaptureEvolutionDefenders(
            session.Monster
            );

            sessionData.enemies =
                CaptureEvolutionEnemies(
                    session.Monster
                );

            sessionData.evolutionPosition =
            session.Location.EvolutionPosition;

            sessionData.nearbyEnemies =
                CaptureNearbyEvolutionEnemies(session);
            data.activeEvolutions.Add(sessionData);
        }
        data.spawners = CaptureEvolutionSpawners();
        return data;
    }
    private void RestoreEvolutionSession(
    EvolutionSessionSaveData savedSession,
    EvolutionDatabase evolutionDatabase)
    {
        OwnedMonster monster =
            monsterCollection.GetMonsterByID(
                savedSession.monsterUniqueID
            );

        if (monster == null)
        {
            throw new System.Exception(
                "Saved evolving monster not found."
            );
        }

        MonsterEvolutionData evolution =
            evolutionDatabase.GetEvolution(
                savedSession.evolutionID
            );

        if (evolution == null)
        {
            throw new System.Exception(
                "Saved evolution path not found."
            );
        }

        EvolutionLocation location =
            FindSavedEvolutionLocation(
                savedSession.locationID
            );

        if (location == null ||
            location.EvolutionPoint == null)
        {
            throw new System.Exception(
                "Saved evolution location not found: " +
                savedSession.locationID
            );
        }

        if (monster.monsterData != evolution.originalMonster ||
            monster.isDead ||
            monster.currentHealth <= 0f)
        {
            throw new System.Exception(
                "Invalid evolving monster state."
            );
        }

        if (IsMonsterEvolving(monster) ||
            IsLocationOccupied(location))
        {
            throw new System.Exception(
                "Duplicate saved evolution session."
            );
        }

        if (!IsValidTime(
            savedSession.remainingEvolutionTime))
        {
            throw new System.Exception(
                "Invalid remaining evolution time."
            );
        }

        CompanionController companion =
            monsterSummoner.GetCompanion(monster);

        if (companion == null)
        {
            throw new System.Exception(
                "Unable to find summoned evolving monster: " +
                monster.nickname
            );
        }

        CompanionHealth health =
            companion.GetComponent<CompanionHealth>();

        if (health == null || health.IsDead)
        {
            throw new System.Exception(
                "Invalid evolving companion health."
            );
        }

        Vector2 position =
            location.EvolutionPoint.position;

        if (!companion.BeginEvolution(position))
        {
            throw new System.Exception(
                "Unable to restore monster at shrine: " +
                location.LocationID
            );
        }

        EvolutionSession session =
            new EvolutionSession(
                monster,
                evolution,
                location,
                companion,
                health
            );

        // Restore the simulated timers.
        session.RemainingEvolutionTime =
            savedSession.remainingEvolutionTime;
        session.TotalEvolutionTime = Mathf.Max(
    session.RemainingEvolutionTime,

    IsValidTime(savedSession.totalEvolutionTime)
        ? savedSession.totalEvolutionTime
        : evolution.evolutionDuration
);
        session.RemainingAuraTime =
            Mathf.Max(
                0f,
                savedSession.remainingAuraTime
            );

        session.RemainingAuraDuration =
            Mathf.Clamp(
                savedSession.remainingAuraDuration,
                0f,
                session.RemainingEvolutionTime
            );

        session.AuraReleaseCount =
            savedSession.auraReleaseCount;

        // Restore evolution failure handling.
        session.FailureHandler =
            () => HandleEvolutionFailure(session);

        health.OnEvolutionFailed +=
            session.FailureHandler;

        activeEvolutions.Add(session);

        // Restore guaranteed critical vulnerability.
        health.EnableEvolutionVulnerability(
            evolution.incomingCriticalMultiplier
        );

        // Restore persistent evolution VFX.
        SpawnEvolutionEffect(session);

        // Restore aura VFX without resetting its timer.
        if (session.IsAuraActive &&
            evolution.auraEffectPrefab != null)
        {
            session.ActiveAuraEffect = Instantiate(
                evolution.auraEffectPrefab,
                location.EvolutionPoint.position,
                Quaternion.identity
            );
        }

        Debug.Log(
            "[Evolution Restore] " +
            monster.nickname +
            "\nLocation: " + location.LocationID +
            "\nRemaining time: " +
            session.RemainingEvolutionTime.ToString("F2") +
            "\nCurrent HP: " + monster.currentHealth +
            "\nAura active: " + session.IsAuraActive +
            "\nAura releases: " + session.AuraReleaseCount
        );
    }
    public void RestoreEvolutionSessions(
    EvolutionSystemSaveData saveData,
    EvolutionDatabase evolutionDatabase)
    {
        if (saveData == null ||
            !saveData.hasData ||
            saveData.activeEvolutions == null ||
            saveData.activeEvolutions.Count == 0)
        {
            return;
        }

        if (evolutionDatabase == null)
        {
            throw new System.Exception(
                "Evolution database is missing."
            );
        }

        if (activeEvolutions.Count > 0)
        {
            throw new System.Exception(
                "Evolution sessions already exist."
            );
        }

        try
        {
            foreach (EvolutionSessionSaveData savedSession
                     in saveData.activeEvolutions)
            {
                RestoreEvolutionSession(
                    savedSession,
                    evolutionDatabase
                );
            }

            NotifyListChanged();

            monsterSummoner.RefreshSummonUI();

            Debug.Log(
                "[Evolution Restore] Restored sessions: " +
                activeEvolutions.Count
            );
        }
        catch
        {
            // Remove partially restored sessions.
            while (activeEvolutions.Count > 0)
            {
                RemoveSession(
                    activeEvolutions[
                        activeEvolutions.Count - 1
                    ]
                );
            }

            throw;
        }
    }
    public float GetEvolutionDuration(
    MonsterEvolutionData evolution)
    {
        if (evolution == null)
            return 0f;

        QuestManager manager = QuestManager.Instance;

        if (manager != null &&
            manager.IsTutorialEvolution(evolution))
        {
            return Mathf.Min(
                evolution.evolutionDuration,
                Mathf.Max(1f, tutorialEvolutionDuration)
            );
        }

        return evolution.evolutionDuration;
    }
    public void RestoreEvolutionDefenders(
    EvolutionSystemSaveData saveData)
    {
        if (saveData == null ||
            !saveData.hasData ||
            saveData.activeEvolutions == null)
        {
            return;
        }

        int restoredDefenders = 0;

        HashSet<string> restoredMonsterIDs = new();

        foreach (EvolutionSessionSaveData savedSession
                 in saveData.activeEvolutions)
        {
            OwnedMonster evolvingMonster =
                monsterCollection.GetMonsterByID(
                    savedSession.monsterUniqueID
                );

            if (evolvingMonster == null)
            {
                throw new System.Exception(
                    "Evolving monster not found."
                );
            }

            EvolutionSession session =
                GetSession(evolvingMonster);

            if (session == null)
            {
                throw new System.Exception(
                    "Evolution session not restored."
                );
            }

            if (savedSession.defenders == null)
                continue;

            foreach (EvolutionDefenderSaveData savedDefender
                     in savedSession.defenders)
            {
                if (savedDefender == null)
                    continue;

                OwnedMonster defender =
                    monsterCollection.GetMonsterByID(
                        savedDefender.monsterUniqueID
                    );

                if (defender == null)
                {
                    throw new System.Exception(
                        "Saved defender not found."
                    );
                }

                if (defender.isDead ||
                    defender.currentHealth <= 0f)
                {
                    continue;
                }

                if (!restoredMonsterIDs.Add(
                    defender.uniqueID))
                {
                    throw new System.Exception(
                        "Duplicate saved defender: " +
                        defender.nickname
                    );
                }

                CompanionController companion =
                    monsterSummoner.GetCompanion(defender);

                if (companion == null)
                {
                    throw new System.Exception(
                        "Defender is not summoned: " +
                        defender.nickname
                    );
                }

                bool restored =
                    companion.RestoreEvolutionDefence(
                        savedDefender,
                        session,
                        this
                    );

                if (!restored)
                {
                    throw new System.Exception(
                        "Unable to restore defender: " +
                        defender.nickname
                    );
                }

                restoredDefenders++;
            }
        }

        monsterSummoner.RefreshSummonUI();

        Debug.Log(
            "[Evolution Restore] Defenders restored: " +
            restoredDefenders
        );
    }
    public EvolutionSession GetSessionByMonsterID(
    string monsterUniqueID)
    {
        if (string.IsNullOrWhiteSpace(monsterUniqueID))
            return null;

        foreach (EvolutionSession session
                 in activeEvolutions)
        {
            if (session.Monster == null)
                continue;

            if (session.Monster.uniqueID ==
                monsterUniqueID)
            {
                return session;
            }
        }

        return null;
    }
    public void RestoreEvolutionBattlefield(
    EvolutionSystemSaveData saveData,
    MonsterDatabase monsterDatabase)
    {
        if (saveData == null || !saveData.hasData)
            return;

        if (monsterDatabase == null)
        {
            throw new System.Exception(
                "Monster database is missing."
            );
        }

        EvolutionEnemyRestorer enemyRestorer =
            new EvolutionEnemyRestorer(
                monsterDatabase,
                this
            );

        MonsterSpawner[] sceneSpawners =
            FindObjectsByType<MonsterSpawner>(
                FindObjectsSortMode.None
            );

        Dictionary<string, MonsterSpawner> spawnerLookup =
            new();

        HashSet<string> restoredSpawnerIDs = new();
        var changedLayouts = new HashSet<string>();

        // Register scene spawners.
        foreach (MonsterSpawner spawner in sceneSpawners)
        {
            if (string.IsNullOrWhiteSpace(
                spawner.SpawnerID))
            {
                continue;
            }

            if (!spawnerLookup.TryAdd(
                spawner.SpawnerID,
                spawner))
            {
                throw new System.Exception(
                    "Duplicate spawner ID: " +
                    spawner.SpawnerID
                );
            }
        }

        try
        {
            // Restore spawner-owned enemies first.
            if (saveData.spawners != null)
            {
                foreach (EvolutionSpawnerSaveData savedSpawner
                         in saveData.spawners)
                {
                    if (savedSpawner == null)
                        continue;

                    if (string.IsNullOrWhiteSpace(
                        savedSpawner.spawnerID))
                    {
                        throw new System.Exception(
                            "Saved spawner ID is missing."
                        );
                    }

                    if (!restoredSpawnerIDs.Add(
                        savedSpawner.spawnerID))
                    {
                        throw new System.Exception(
                            "Duplicate saved spawner."
                        );
                    }

                    if (!spawnerLookup.TryGetValue(
                        savedSpawner.spawnerID,
                        out MonsterSpawner spawner))
                    {
                        changedLayouts.Add(savedSpawner.spawnerID);
                        Debug.LogWarning("[Spawn] Skipped missing saved area " + savedSpawner.spawnerID);
                        continue;
                    }

                    // Start fills the current scene population, regardless of load order.
                    if (!spawner.MatchesLayout(savedSpawner))
                    {
                        changedLayouts.Add(savedSpawner.spawnerID);
                        Debug.Log($"[Spawn] {spawner.SpawnerID} changed. Using scene at {spawner.transform.position}.", spawner);
                        continue;
                    }

                    spawner.RestoreEvolutionSpawner(
                        savedSpawner,
                        enemyRestorer
                    );
                    trackedSpawnerIDs.Add(
                        savedSpawner.spawnerID
                    );
                }
            }

            // Restore remaining session enemies.
            if (saveData.activeEvolutions != null)
            {
                foreach (EvolutionSessionSaveData session
                         in saveData.activeEvolutions)
                {
                    RestoreEnemyList(
                        session.enemies,
                        enemyRestorer, changedLayouts
                    );

                    RestoreEnemyList(
                        session.nearbyEnemies,
                        enemyRestorer, changedLayouts
                    );
                }
            }

            Debug.Log(
                "[Battlefield Restore] Completed" +
                "\nSpawners restored: " +
                restoredSpawnerIDs.Count +
                "\nUnique enemies restored: " +
                enemyRestorer.RestoredEnemyCount
            );
        }
        catch
        {
            enemyRestorer.ClearRestoredEnemies();

            throw;
        }
    }
    private void RestoreEnemyList(
    List<EvolutionEnemySaveData> enemies,
    EvolutionEnemyRestorer enemyRestorer,
    HashSet<string> changedLayouts)
    {
        if (enemies == null)
            return;

        foreach (EvolutionEnemySaveData enemy in enemies)
        {
            if (enemy == null ||
                enemy.currentHealth <= 0f)
            {
                continue;
            }

            // Spawner-owned enemies must already exist.
            if (!string.IsNullOrWhiteSpace(
                enemy.spawnerID))
            {
                // An edited camp no longer owns the previous encounter's IDs.
                if (changedLayouts.Contains(enemy.spawnerID)) continue;
                if (enemyRestorer.GetRestoredEnemy(
                    enemy.enemyUniqueID) == null)
                {
                    throw new System.Exception(
                        "Spawner-owned enemy was not restored: " +
                        enemy.enemyUniqueID
                    );
                }

                continue;
            }

            // Restore independent wild enemies.
            enemyRestorer.RestoreEnemy(enemy);
        }
    }
    private EvolutionLocation FindSavedEvolutionLocation(
    string locationID)
    {
        EvolutionLocation[] locations =
            FindObjectsByType<EvolutionLocation>(
                FindObjectsSortMode.None
            );

        EvolutionLocation result = null;

        foreach (EvolutionLocation location in locations)
        {
            if (location.LocationID != locationID)
                continue;

            if (result != null)
            {
                throw new System.Exception(
                    "Duplicate evolution location ID: " +
                    locationID
                );
            }

            result = location;
        }

        return result;
    }

    private List<EvolutionSpawnerSaveData>
     CaptureEvolutionSpawners()
    {
        List<EvolutionSpawnerSaveData> result =
            new List<EvolutionSpawnerSaveData>();

        HashSet<string> usedIDs =
            new HashSet<string>();

        MonsterSpawner[] spawners =
            FindObjectsByType<MonsterSpawner>(
                FindObjectsSortMode.None
            );

        foreach (MonsterSpawner spawner in spawners)
        {
            // Preserve previously tracked spawners.
            bool relevant =
                trackedSpawnerIDs.Contains(
                    spawner.SpawnerID
                );

            // Check current evolution locations.
            foreach (EvolutionSession session
                     in activeEvolutions)
            {
                if (spawner.IsWithinAuraRange(
                    session.Location.EvolutionPosition,
                    session.Evolution.auraRadius))
                {
                    relevant = true;
                    break;
                }
            }

            EvolutionSpawnerSaveData spawnerData =
                spawner.CaptureEvolutionSaveData();

            // Include spawners with attracted enemies.
            foreach (EvolutionEnemySaveData enemy
                     in spawnerData.livingEnemies)
            {
                if (enemy.attractedByAura)
                {
                    relevant = true;
                    break;
                }
            }

            if (!relevant)
                continue;

            if (string.IsNullOrWhiteSpace(
                spawner.SpawnerID))
            {
                throw new Exception(
                    "Missing spawner ID: " +
                    spawner.gameObject.name
                );
            }

            if (!usedIDs.Add(spawner.SpawnerID))
            {
                throw new Exception(
                    "Duplicate spawner ID: " +
                    spawner.SpawnerID
                );
            }

            // Keep tracking this spawner after evolution.
            trackedSpawnerIDs.Add(
                spawner.SpawnerID
            );

            result.Add(spawnerData);
        }

        return result;
    }
    private List<EvolutionEnemySaveData>
    CaptureNearbyEvolutionEnemies(
        EvolutionSession session)
    {
        List<EvolutionEnemySaveData> result =
            new List<EvolutionEnemySaveData>();

        if (session == null ||
            session.Location == null ||
            session.Evolution == null)
        {
            return result;
        }

        Vector2 centre =
            session.Location.EvolutionPosition;

        float radius = session.Evolution.auraRadius;

        MonsterController[] wildMonsters =
            FindObjectsByType<MonsterController>(
                FindObjectsSortMode.None
            );

        foreach (MonsterController enemy in wildMonsters)
        {
            if (enemy == null)
                continue;

            float distance = Vector2.Distance(
                centre,
                enemy.transform.position
            );

            if (distance > radius)
                continue;

            EvolutionEnemySaveData enemyData =
                enemy.CaptureNearbyEnemySaveData();

            if (enemyData == null)
                continue;

            // Already attracted enemies are saved
            // separately in the enemies list.
            if (enemyData.attractedByAura)
                continue;

            result.Add(enemyData);
        }

        return result;
    }

    private List<EvolutionEnemySaveData> CaptureEvolutionEnemies(
    OwnedMonster evolvingMonster)
    {
        List<EvolutionEnemySaveData> result =
            new List<EvolutionEnemySaveData>();

        if (evolvingMonster == null)
            return result;

        MonsterController[] wildMonsters =
            FindObjectsByType<MonsterController>(
                FindObjectsSortMode.None
            );

        foreach (MonsterController enemy in wildMonsters)
        {
            if (enemy == null)
                continue;

            EvolutionEnemySaveData enemyData =
                enemy.CaptureEvolutionEnemySaveData(
                    evolvingMonster
                );

            if (enemyData != null)
            {
                result.Add(enemyData);
            }
        }

        return result;
    }
    public EvolutionSession GetSession(OwnedMonster monster)
    {
        foreach (EvolutionSession session in activeEvolutions)
        {
            if (session.Monster == monster)
                return session;
        }

        return null;
    }

    public bool CanStartEvolution(
        OwnedMonster monster,
        MonsterEvolutionData evolution,
        EvolutionLocation location,
        out string reason)
    {
        reason = "";

        if (monsterSummoner == null ||
            monsterCollection == null ||
            playerInventory == null)
        {
            reason = "Evolution references missing.";
            return false;
        }

        if (!EvolutionRequirementChecker.CanEvolve(
            monster,
            evolution,
            location,
            playerInventory,
            monsterCollection,
            out reason))
        {
            return false;
        }

        if (IsMonsterEvolving(monster))
        {
            reason = "This monster is already evolving!";
            return false;
        }

        if (IsLocationOccupied(location))
        {
            reason = "This shrine is occupied!";
            return false;
        }

        if (location.EvolutionPoint == null)
        {
            reason = "Evolution point is missing.";
            return false;
        }

        if (!IsValidTime(evolution.evolutionDuration) ||
            !IsValidTime(evolution.auraInterval))
        {
            reason = "Invalid evolution timer settings.";
            return false;
        }

        CompanionController companion =
            monsterSummoner.GetCompanion(monster);

        if (companion == null ||
            !companion.isActiveAndEnabled ||
            companion.IsEvolving)
        {
            reason = "Summon the monster first!";
            return false;
        }

        CompanionHealth health =
            companion.GetComponent<CompanionHealth>();

        if (health == null || health.IsDead)
        {
            reason = "Monster is unavailable.";
            return false;
        }
        if (evolution.auraDuration <= 0f ||
    float.IsNaN(evolution.auraDuration) ||
    float.IsInfinity(evolution.auraDuration))
        {
            reason = "Invalid aura duration!";
            return false;
        }
        if (!monsterSummoner.CanSpawnEvolvedMonster(
    evolution.evolvedMonster,
    out reason))
        {
            return false;
        }

        reason = "Ready to evolve!";
        return true;
    }
    public EvolutionSession FindNearbyAura(Vector2 position)
    {
        EvolutionSession nearestSession = null;

        float nearestDistance = float.MaxValue;

        foreach (EvolutionSession session in activeEvolutions)
        {
            if (!session.IsAuraActive)
                continue;

            if (session.Companion == null ||
                session.Health == null ||
                session.Health.IsDead ||
                !session.Companion.IsEvolving)
                continue;

            float distance = Vector2.Distance(
                position,
                session.Companion.transform.position
            );

            if (distance > session.Evolution.auraRadius)
                continue;

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestSession = session;
            }
        }

        return nearestSession;
    }
    private bool IsValidTime(float value)
    {
        return value > 0f &&
               !float.IsNaN(value) &&
               !float.IsInfinity(value);
    }

    public bool TryStartEvolution(
        OwnedMonster monster,
        MonsterEvolutionData evolution,
        EvolutionLocation location,
        out string reason)
    {
        if (!CanStartEvolution(
            monster,
            evolution,
            location,
            out reason))
        {
            return false;
        }

        CompanionController companion =
            monsterSummoner.GetCompanion(monster);

        CompanionHealth health =
            companion.GetComponent<CompanionHealth>();

        Vector2 position =
            location.EvolutionPoint.position;

        if (!companion.IsPositionFree(position))
        {
            reason = "Evolution platform is blocked!";
            return false;
        }

        if (!companion.BeginEvolution(position))
        {
            reason = "Unable to place monster.";
            return false;
        }

        EvolutionSession session =
            new EvolutionSession(
                monster,
                evolution,
                location,
                companion,
                health
            );
        session.TotalEvolutionTime =
    GetEvolutionDuration(evolution);

        session.RemainingEvolutionTime =
            session.TotalEvolutionTime;
        session.FailureHandler =
            () => HandleEvolutionFailure(session);

        health.OnEvolutionFailed +=
            session.FailureHandler;

        activeEvolutions.Add(session);
        session.Health.EnableEvolutionVulnerability(
    session.Evolution.incomingCriticalMultiplier
);
        if (consumeMaterials &&
            !playerInventory.TryConsumeEvolutionMaterials(
                evolution.requiredMaterials))
        {
            RemoveSession(session);

            reason = "Unable to consume materials.";
            return false;
        }

        SpawnEvolutionEffect(session);
        QuestManager.Instance?.RememberTutorialMonster(
    monster,
    evolution
);
        // Play evolution start sound.
        AudioManager.Instance?.PlaySoundAtPosition(
            SoundType.EvolutionStart,
            session.Location.EvolutionPosition
        );
        NotifyListChanged();

        Debug.Log(
            monster.nickname +
            " started evolution!"
        );

        reason = "Evolution started!";

        // Report quest progress.
        QuestManager.Instance?.ReportProgress(
            QuestObjectiveType.StartEvolution,
            evolution.originalMonster.monsterID,
            1
        );

        return true;
    }

    private void Update()
    {
        if (SaveManager.Instance != null &&
            (SaveManager.Instance.IsLoading ||
             SaveManager.Instance.IsEvolutionRestorePending))
            return;

        for (int i = activeEvolutions.Count - 1;
             i >= 0;
             i--)
        {
            UpdateSession(activeEvolutions[i]);
        }
    }

    private void UpdateSession(EvolutionSession session)
    {
        if (session.Monster == null ||
            session.Companion == null ||
            session.Health == null ||
            session.Location == null)
        {
            Debug.LogError(
                "Evolution session references missing."
            );

            RemoveSession(session);
            return;
        }

        if (session.Monster.isDead ||
            session.Monster.currentHealth <= 0f)
        {
            HandleEvolutionFailure(session);
            return;
        }

        float deltaTime = Time.deltaTime;

        float elapsed = Mathf.Min(
      Time.deltaTime,
      session.RemainingEvolutionTime
  );

        session.RemainingEvolutionTime -= elapsed;

        if (session.RemainingEvolutionTime <= 0f)
        {
            CompleteEvolution(session);
            return;
        }

        UpdateAura(session, elapsed);
    }

    private void SpawnEvolutionEffect(
        EvolutionSession session)
    {
        GameObject prefab =
            session.Evolution.evolutionEffectPrefab;

        if (prefab == null)
            return;

        session.EvolutionEffect = Instantiate(
            prefab,
            session.Location.EvolutionPoint.position,
            Quaternion.identity
        );
    }
    private void UpdateAura(
    EvolutionSession session,
    float elapsed
)
    {
        while (elapsed > 0f)
        {
            if (session.IsAuraActive)
            {
                float used = Mathf.Min(
                    elapsed,
                    session.RemainingAuraDuration
                );

                session.RemainingAuraDuration -= used;
                elapsed -= used;

                if (session.RemainingAuraDuration <= 0f)
                {
                    StopAura(session);

                    session.RemainingAuraTime =
                        session.Evolution.auraInterval;
                }
            }
            else
            {
                float used = Mathf.Min(
                    elapsed,
                    session.RemainingAuraTime
                );

                session.RemainingAuraTime -= used;
                elapsed -= used;

                if (session.RemainingAuraTime <= 0f)
                {
                    ReleaseAura(session);

                    if (!activeEvolutions.Contains(session))
                        return;
                }
            }
        }
    }
    private void ReleaseAura(EvolutionSession session)
    {
        session.RemainingAuraDuration = Mathf.Min(
            session.Evolution.auraDuration,
            session.RemainingEvolutionTime
        );

        session.AuraReleaseCount++;

        // Play aura release sound.
        AudioManager.Instance?.PlaySoundAtPosition(
            SoundType.EvolutionAura,
            session.Location.EvolutionPosition
        );

        if (session.Evolution.auraEffectPrefab != null)
        {
            session.ActiveAuraEffect = Instantiate(
                session.Evolution.auraEffectPrefab,
                session.Location.EvolutionPoint.position,
                Quaternion.identity
            );
        }

        Debug.Log(
            session.Monster.nickname +
            " started releasing aura for " +
            session.RemainingAuraDuration +
            " seconds."
        );

        OnAuraReleased?.Invoke(session);
    }
    private void StopAura(EvolutionSession session)
    {
        session.RemainingAuraDuration = 0f;

        if (session.ActiveAuraEffect != null)
        {
            session.ActiveAuraEffect.SetActive(false);

            Destroy(session.ActiveAuraEffect);

            session.ActiveAuraEffect = null;
        }
    }
    private void CompleteEvolution(EvolutionSession session)
    {
        if (session == null ||
            !activeEvolutions.Contains(session))
        {
            return;
        }

        OwnedMonster monster = session.Monster;

        if (monster == null ||
            session.Health == null ||
            session.Health.IsDead)
        {
            HandleEvolutionFailure(session);
            return;
        }

        MonsterData evolvedData =
            session.Evolution.evolvedMonster;

        Vector3 effectPosition =
            session.Companion.transform.position;

        // Validate evolved monster configuration.
        if (!monsterSummoner.CanSpawnEvolvedMonster(
            evolvedData,
            out string reason))
        {
            Debug.LogError(reason);
            RemoveSession(session);
            return;
        }

        // Apply new species, stats and skills.
        if (!monster.ApplyEvolution(evolvedData))
        {
            Debug.LogError("Unable to apply evolution!");

            RemoveSession(session);
            return;
        }

        // Remove evolution state before replacing prefab.
        RemoveSession(session);

        // Replace the original companion.
        monsterSummoner.ReplaceEvolvedCompanion(monster);

        AudioManager.Instance?.PlaySoundAtPosition(
    SoundType.EvolutionSuccess,
    session.Location.EvolutionPosition
);
        // Play successful evolution effect.
        if (session.Evolution.successEffectPrefab != null)
        {
            GameObject effect = Instantiate(
                session.Evolution.successEffectPrefab,
                effectPosition,
                Quaternion.identity
            );

            Destroy(effect, resultEffectLifetime);
        }

        // Refresh monster collection and HUD.
        monsterCollection.RefreshCollection();

        monsterSummoner.RefreshSummonUI();

        // Save updated monster.
        SaveManager.Instance?.RequestSave();
        Debug.Log(
       "[EVOLUTION QUEST CHECK] Monster ID: " +
       session.Evolution.originalMonster.monsterID
   );

        // Complete the quest objective.
        QuestManager.Instance?.ReportProgress(
            QuestObjectiveType.CompleteEvolution,
            session.Evolution.originalMonster.monsterID,
            1
        );

        // Display the result panel.
        if (evolutionResultUI != null)
        {
            evolutionResultUI.Show(
                monster,
                session.Evolution.originalMonster,
                session.Evolution.evolvedMonster,
                monsterSummoner
            );
        }
        else
        {
            Debug.LogError("Evolution Result UI is not assigned!");
        }
 

    }
    private void HandleEvolutionFailure(
       EvolutionSession session)
    {
        if (session == null ||
            !activeEvolutions.Contains(session))
        {
            return;
        }

        OwnedMonster monster = session.Monster;

        if (monster == null)
        {
            RemoveSession(session);
            return;
        }

        Vector3 effectPosition =
            session.Location.EvolutionPosition;

        if (session.Companion != null)
        {
            effectPosition =
                session.Companion.transform.position;
        }

        // Apply level loss and HP recovery.
        monster.ApplyEvolutionFailure(
            session.Evolution.failureLevelLoss,
            session.Evolution.failureHealthPercent
        );

        // Reset the companion death state.
        if (session.Health != null)
        {
            session.Health.ResetAfterEvolutionFailure();
        }

        // Stop evolution and restore normal behaviour.
        RemoveSession(session);
        AudioManager.Instance?.PlaySoundAtPosition(
    SoundType.EvolutionFailure,
    session.Location.EvolutionPosition
);
        // Play failure effect.
        if (session.Evolution.failureEffectPrefab != null)
        {
            GameObject effect = Instantiate(
                session.Evolution.failureEffectPrefab,
                effectPosition,
                Quaternion.identity
            );

            Destroy(effect, resultEffectLifetime);
        }

        // Refresh monster collection and HUD.
        monsterCollection.RefreshCollection();

        monsterSummoner.RefreshSummonUI();

        // Save the reduced level and stats.
        SaveManager.Instance?.RequestSave();
        evolutionResultUI?.ShowFailure(
    monster,
    monsterSummoner
);
        Debug.Log(
            "Evolution failed: " +
            monster.nickname +
            " | Current level: " +
            monster.level
        );
    }

    private void SpawnTemporaryEffect(
        GameObject prefab,
        Vector3 position,
        float lifetime)
    {
        if (prefab == null)
            return;

        GameObject effect = Instantiate(
            prefab,
            position,
            Quaternion.identity
        );

        Destroy(effect, lifetime);
    }

    private void RemoveSession(EvolutionSession session)
    {
        if (!activeEvolutions.Remove(session))
            return;
        if (session.Health != null)
        {
            session.Health.DisableEvolutionVulnerability();
        }
        if (session.Health != null)
        {
            session.Health.OnEvolutionFailed -=
                session.FailureHandler;
        }

        if (session.Companion != null)
        {
            session.Companion.EndEvolution();
        }

        if (session.EvolutionEffect != null)
        {
            Destroy(session.EvolutionEffect);
        }
        StopAura(session);
        NotifyListChanged();
    }

    private void NotifyListChanged()
    {
        activeEvolutionCount = activeEvolutions.Count;

        OnEvolutionListChanged?.Invoke();
    }
}
