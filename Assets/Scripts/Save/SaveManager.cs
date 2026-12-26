using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Collections.Generic;

[DefaultExecutionOrder(-100)]
public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { get; private set; }
    private bool startupSavePending;
    private bool lastSaveSuccessful;
    private bool loadAttempted;
    [Header("Player References")]
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private PlayerStamina playerStamina;
    [SerializeField] private PlayerDeath playerDeath;
    [SerializeField] private PlayerController playerController;
    [Header("Laboratory References")]
    [SerializeField]
    private ReconstructionChamber reconstructionChamber;

    [Header("Evolution References")]

    [SerializeField]
    private EvolutionManager evolutionManager;

    [SerializeField]
    private EvolutionDatabase evolutionDatabase;
    [Header("Ground Item References")]
    [SerializeField]
    private GroundItemSaveSystem groundItemSaveSystem;
    [Header("Inventory References")]
    [SerializeField]
    private PlayerInventory playerInventory;

    [SerializeField]
    private ItemDatabase itemDatabase;

    [Header("Monster References")]

    [SerializeField]
    private MonsterCollection monsterCollection;

    [SerializeField]
    private MonsterParty monsterParty;

    [SerializeField]
    private MonsterSummoner monsterSummoner;

    [SerializeField]
    private MonsterDatabase monsterDatabase;

    [SerializeField]
    private SkillDatabase skillDatabase;
    [Header("Quest References")]
    [SerializeField] private QuestManager questManager;
    [SerializeField] private NPCQuestGuide npcQuestGuide;

    // Successful offline evolutions are reconciled after the save is restored.
    private readonly List<string> offlineCompletedEvolutionIDs =
        new List<string>();

    [Header("Autosave Settings")]
    [SerializeField] private bool enableAutosave = true;

    [SerializeField, Min(5f)]
    private float autosaveInterval = 60f;

    [SerializeField, Min(0.1f)]
    private float queuedSaveDelay = 2f;


    private bool evolutionRestorePending;

    private EvolutionSystemSaveData loadedEvolutionData;

    public EvolutionSystemSaveData LoadedEvolutionData =>
        loadedEvolutionData;

    public bool IsEvolutionRestorePending =>
        evolutionRestorePending;
    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    private const int CurrentSaveVersion = 1;

    private string savePath;
    private string backupPath;
    private string temporaryPath;

    private float nextAutosaveTime;
    private float queuedSaveTime;

    private bool saveQueued;
    private bool isInitialized;
    private bool isLoading;
    private bool isSaving;

    public bool IsSaving => isSaving;
    public bool IsLoading => isLoading;

    public event Action OnSaveStarted;
    public event Action OnSaveCompleted;
    public event Action OnSaveFailed;
    public event Action OnLoadCompleted;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // The expedition copy is playable directly from the editor, with independent saves.
        string prefix = gameObject.scene.name == "StarfallVillage" ? "starfall_" : "";
        savePath = Path.Combine(
            Application.persistentDataPath,
            prefix + "savegame.json"
        );

        backupPath = Path.Combine(
            Application.persistentDataPath,
            prefix + "savegame_backup.json"
        );

        temporaryPath = Path.Combine(
            Application.persistentDataPath,
            prefix + "savegame_temp.json"
        );
    }

    private void Start()
    {
        if (!ValidateReferences())
            return;

        SubscribeEvents();

        isLoading = true;

        bool existingSave =
            File.Exists(savePath) ||
            File.Exists(backupPath);

        if (existingSave)
        {
            if (!LoadGame())
            {
                isLoading = false;
                isInitialized = false;
                evolutionRestorePending = true;

                Debug.LogError(
                    "Save loading failed. " +
                    "Existing progress is protected."
                );

                return;
            }
        }

        startupSavePending = true;

        Debug.Log(
            "[SaveManager] Waiting for startup initialization."
        );
    }
    private bool ValidateReferences()
    {
        if (playerStats == null ||
            playerStamina == null ||
            playerDeath == null ||
            playerController == null ||
            playerInventory == null ||
            itemDatabase == null ||
            monsterCollection == null ||
            monsterParty == null ||
            monsterSummoner == null ||
            monsterDatabase == null ||
            skillDatabase == null ||
            reconstructionChamber == null ||
           groundItemSaveSystem == null ||
evolutionManager == null ||
evolutionDatabase == null ||
            questManager == null ||
            npcQuestGuide == null)
        {
            Debug.LogError(
                "SaveManager: Missing references!"
            );

            return false;
        }

        try
        {
            itemDatabase.Initialize();
            monsterDatabase.Initialize();
            skillDatabase.Initialize();
            evolutionDatabase.Initialize();
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "Save database error: " +
                exception.Message
            );

            return false;
        }

        return true;
    }
    private void SubscribeEvents()
    {
        playerStats.OnLevelChanged += HandleLevelChanged;

        playerDeath.OnCheckpointChanged += RequestSave;

        playerDeath.OnRespawnCompleted += RequestSave;

        playerInventory.OnInventoryChanged += RequestSave;

        monsterCollection.OnCollectionChanged += RequestSave;

        monsterParty.OnPartyChanged += RequestSave;

        monsterSummoner.OnSummonChanged += RequestSave;
        reconstructionChamber.OnChamberChanged += RequestSave;
        evolutionManager.OnEvolutionListChanged += RequestSave;
        questManager.OnQuestUpdated += RequestSave;
    }
    private void OnDestroy()
    {
        if (Instance != this)
            return;

        if (playerStats != null)
        {
            playerStats.OnLevelChanged -=
                HandleLevelChanged;
        }

        if (playerDeath != null)
        {
            playerDeath.OnCheckpointChanged -=
                RequestSave;

            playerDeath.OnRespawnCompleted -=
                RequestSave;
        }

        if (playerInventory != null)
        {
            playerInventory.OnInventoryChanged -=
                RequestSave;
        }

        if (monsterCollection != null)
        {
            monsterCollection.OnCollectionChanged -=
                RequestSave;
        }

        if (monsterParty != null)
        {
            monsterParty.OnPartyChanged -=
                RequestSave;
        }

        if (monsterSummoner != null)
        {
            monsterSummoner.OnSummonChanged -=
                RequestSave;
        }
        if (reconstructionChamber != null)
        {
            reconstructionChamber.OnChamberChanged -=
                RequestSave;
        }
        if (evolutionManager != null)
        {
            evolutionManager.OnEvolutionListChanged -=
                RequestSave;
        }
        if (questManager != null)
            questManager.OnQuestUpdated -= RequestSave;

        Instance = null;
    }

    private void Update()
    {
        if (!isInitialized ||
            !enableAutosave ||
            isLoading ||
            isSaving)
            return;

        // Process queued saves.
        if (saveQueued &&
            Time.unscaledTime >= queuedSaveTime)
        {
            SaveGame();
            return;
        }

        // Periodic autosave.
        if (Time.unscaledTime >= nextAutosaveTime)
        {
            SaveGame();
        }
    }

    private void LateUpdate()
    {
        if (!startupSavePending)
            return;

        startupSavePending = false;

        if (evolutionRestorePending)
        {
            Debug.LogError(
                "Cannot finalize startup. " +
                "Evolution restoration is incomplete."
            );

            return;
        }

        isLoading = false;
        isInitialized = true;

        ResetAutosaveTimer();

        // Only confirmed offline evolution successes may advance this objective.
        foreach (string originalMonsterID in offlineCompletedEvolutionIDs)
        {
            if (questManager.IsCurrentObjective(
                    QuestObjectiveType.CompleteEvolution,
                    originalMonsterID))
            {
                questManager.ReportProgress(
                    QuestObjectiveType.CompleteEvolution, originalMonsterID, 1);
            }
        }
        offlineCompletedEvolutionIDs.Clear();

        questManager.NotifyQuestRestored();

        // Commit restored offline progress.
        SaveGame();

        if (!lastSaveSuccessful)
        {
            Debug.LogError(
                "[SaveManager] Initial save failed. " +
                "Offline progress has not been committed."
            );

            RequestSave();
        }
        else
        {
            Debug.Log(
                "[SaveManager] Initial save completed."
            );
        }

        OnLoadCompleted?.Invoke();

        Log("Save system initialized.");
        Log("Save location: " + savePath);
    }

    private MonsterSystemSaveData CaptureMonsterData()
    {
        return new MonsterSystemSaveData
        {
            hasData = true,

            ownedMonsters =
                monsterCollection.CaptureSaveData(
                    monsterDatabase,
                    skillDatabase
                ),

            partyMonsterIDs =
                monsterParty.CaptureSaveData(),

            summonedSlots =
                monsterSummoner.CaptureSummonedState()
        };
    }
    private void HandleLevelChanged(int level)
    {
        RequestSave();
    }

    public void RequestSave()
    {
        if (!isInitialized ||
            !enableAutosave ||
            isLoading)
            return;

        if (saveQueued)
            return;

        saveQueued = true;

        queuedSaveTime =
            Time.unscaledTime + queuedSaveDelay;
    }

    private void ResetAutosaveTimer()
    {
        nextAutosaveTime =
            Time.unscaledTime + autosaveInterval;
    }

    private GameSaveData CaptureGameData()
    {
        bool playerDead =
            playerStats.IsDead ||
            playerDeath.IsRespawning;

        PlayerSaveData playerData = new PlayerSaveData
        {
            playerName = playerStats.PlayerName,

            level = playerStats.PlayerLevel,

            experience = playerStats.CurrentExperience,

            maxHealth = playerStats.MaxHealth,

            currentHealth = playerDead
                ? playerStats.MaxHealth
                : playerStats.CurrentHealth,

            maxStamina = playerStamina.MaxStamina,

            currentStamina = playerDead
                ? playerStamina.MaxStamina
                : playerStamina.CurrentStamina,

            sceneName =
                SceneManager.GetActiveScene().name,

            position = playerDead
                ? playerDeath.GetRespawnPosition()
                : playerStats.transform.position,

            hasCheckpoint = playerDeath.HasCheckpoint,

            checkpointPosition =
                playerDeath.GetRespawnPosition()
        };

        return new GameSaveData
        {
            saveVersion = CurrentSaveVersion,

            lastSavedUtcTicks =
              DateTime.UtcNow.Ticks,

            player = playerData,

            inventory =
              playerInventory.CaptureSaveData(
                  itemDatabase
              ),

            monsterSystem =
              CaptureMonsterData(),

            reconstruction =
              reconstructionChamber.CaptureSaveData(
                  itemDatabase
              ),

            groundWorld =
            groundItemSaveSystem.CaptureSaveData(
                itemDatabase
            ),

            evolutionSystem =
            evolutionManager.CaptureSaveData(
                evolutionDatabase
            ),

            questSystem = questManager.CaptureSaveData(),
            npcGuide = npcQuestGuide.CaptureSaveData()
        };
    }

    public bool TrySaveForMenu()
    {
        // SaveGame can defer a save during a transition. Never carry a prior
        // success into this request or unload the scene on a deferred save.
        if (isLoading || isSaving || !isInitialized || evolutionRestorePending ||
            (ScreenTransition.Instance && ScreenTransition.Instance.IsTransitioning))
            return false;

        lastSaveSuccessful = false;
        SaveGame();
        return lastSaveSuccessful;
    }

    public void SaveGame()
    {
        if (!isInitialized ||
       isLoading ||
       isSaving ||
       evolutionRestorePending)
        {
            return;
        }

        // Keep player, chief and teleport objective in the same save snapshot.
        // If the game closes during a fade, keep the previous valid save.
        if (ScreenTransition.Instance != null &&
            ScreenTransition.Instance.IsTransitioning)
        {
            RequestSave();
            return;
        }

        isSaving = true;
        lastSaveSuccessful = false;

        try
        {
            OnSaveStarted?.Invoke();

            GameSaveData data = CaptureGameData();
            if (data.evolutionSystem != null &&
            loadedEvolutionData != null &&
            loadedEvolutionData.pendingResults != null)
            {
                data.evolutionSystem.pendingResults =
                    loadedEvolutionData.pendingResults;
            }
            string json = JsonUtility.ToJson(
                data,
                true
            );

            Directory.CreateDirectory(
                Application.persistentDataPath
            );

            // Write the new data to a temporary file.
            File.WriteAllText(
                temporaryPath,
                json
            );

            // Validate the temporary file.
            GameSaveData verifiedData =
                ReadSaveFile(temporaryPath);

            if (verifiedData == null)
            {
                throw new Exception(
                    "Temporary save validation failed."
                );
            }

            // Keep the previous valid save as backup.
            if (File.Exists(savePath))
            {
                if (ReadSaveFile(savePath) != null)
                {
                    File.Copy(
                        savePath,
                        backupPath,
                        true
                    );
                }
            }

            // Replace the primary save.
            File.Copy(
                temporaryPath,
                savePath,
                true
            );
            File.Delete(temporaryPath);

            lastSaveSuccessful = true;
            saveQueued = false;
            Log("Game saved successfully.");

            OnSaveCompleted?.Invoke();
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "Save failed: " + exception.Message
            );

            // Retry later instead of every frame.
            saveQueued = false;

            OnSaveFailed?.Invoke();
        }
        finally
        {
            isSaving = false;

            ResetAutosaveTimer();
        }
    }
    public void CompleteEvolutionRestoration()
    {
        evolutionRestorePending = false;

        Debug.Log(
            "[SaveManager] Evolution restoration completed."
        );


    }
    private GameSaveData ProcessOfflineEvolution(
    GameSaveData originalData)
    {
        if (originalData == null)
        {
            throw new Exception(
                "Game save data is missing."
            );
        }

        EvolutionSystemSaveData evolutionData =
            originalData.evolutionSystem;

        if (evolutionData == null ||
            !evolutionData.hasData ||
            evolutionData.activeEvolutions == null ||
            evolutionData.activeEvolutions.Count == 0)
        {
            return originalData;
        }

        // Work on a temporary copy.
        string json = JsonUtility.ToJson(originalData);

        GameSaveData workingData =
            JsonUtility.FromJson<GameSaveData>(json);

        long currentUtcTicks =
            DateTime.UtcNow.Ticks;

        using OfflineEvolutionSimulator simulator =
    new OfflineEvolutionSimulator(
        monsterDatabase,
        evolutionDatabase
    );

        simulator.Initialize(
            workingData,
            currentUtcTicks
        );

        simulator.Simulate();

        simulator.ApplyResults(
            workingData,
            skillDatabase,
            currentUtcTicks
        );

        if (!ValidateSaveData(workingData))
        {
            throw new Exception(
                "Offline evolution save validation failed."
            );
        }

        Debug.Log(
            "[SaveManager] Offline evolution processed." +
            "\nOffline time: " +
            simulator.ElapsedOfflineSeconds.ToString("F2") +
            "\nSuccessful: " +
            simulator.SuccessfulEvolutions +
            "\nFailed: " +
            simulator.FailedEvolutions
        );

        RecordOfflineQuestEvolutionSuccesses(originalData, workingData);

        return workingData;
    }

    private void RecordOfflineQuestEvolutionSuccesses(
        GameSaveData before, GameSaveData after)
    {
        if (before.monsterSystem == null ||
            before.monsterSystem.ownedMonsters == null ||
            after.monsterSystem == null ||
            after.monsterSystem.ownedMonsters == null ||
            before.evolutionSystem == null ||
            before.evolutionSystem.activeEvolutions == null)
            return;

        foreach (EvolutionSessionSaveData session in
                 before.evolutionSystem.activeEvolutions)
        {
            if (session == null)
                continue;

            MonsterEvolutionData evolution =
                evolutionDatabase.GetEvolution(session.evolutionID);

            if (evolution == null ||
                evolution.originalMonster == null ||
                evolution.evolvedMonster == null)
                continue;

            // Check that this exact owned monster changed from its original
            // form to its intended evolved form during offline simulation.
            OwnedMonsterSaveData oldMonster =
                before.monsterSystem.ownedMonsters.Find(
                    m => m != null && m.uniqueID == session.monsterUniqueID);
            OwnedMonsterSaveData newMonster =
                after.monsterSystem.ownedMonsters.Find(
                    m => m != null && m.uniqueID == session.monsterUniqueID);

            if (oldMonster == null || newMonster == null ||
                oldMonster.monsterID != evolution.originalMonster.monsterID ||
                newMonster.monsterID != evolution.evolvedMonster.monsterID)
                continue;

            bool stillEvolving = false;
            if (after.evolutionSystem != null &&
                after.evolutionSystem.activeEvolutions != null)
            {
                foreach (EvolutionSessionSaveData remaining in
                         after.evolutionSystem.activeEvolutions)
                {
                    if (remaining != null &&
                        remaining.monsterUniqueID == session.monsterUniqueID)
                    {
                        stillEvolving = true;
                        break;
                    }
                }
            }

            if (!stillEvolving)
                offlineCompletedEvolutionIDs.Add(
                    evolution.originalMonster.monsterID);
        }
    }

    private bool LoadGame()
    {
        if (loadAttempted)
        {
            Debug.LogWarning(
                "[SaveManager] Loading has already been " +
                "attempted in this game session."
            );

            return false;
        }

        loadAttempted = true;
        GameSaveData data = ReadSaveFile(savePath);

        // Try the backup if the primary save is invalid.
        if (data == null)
        {
            Log("Trying backup save.");

            data = ReadSaveFile(backupPath);
        }

        if (data == null)
            return false;

        string currentScene =
            SceneManager.GetActiveScene().name;

        if (data.player.sceneName != currentScene)
        {
            Debug.LogError(
                "Save belongs to another scene: " +
                data.player.sceneName
            );

            return false;
        }

        try
        {
            // Block saving until loading finishes.
            evolutionRestorePending = true;

            // Calculate offline evolution.
            data = ProcessOfflineEvolution(data);

            loadedEvolutionData =
                data.evolutionSystem;

            // Restore normal game data.
            ApplyGameData(data);

            if (loadedEvolutionData != null &&
                loadedEvolutionData.hasData)
            {
                // Restore unfinished evolution sessions.
                evolutionManager.RestoreEvolutionSessions(
                    loadedEvolutionData,
                    evolutionDatabase
                );

                // Restore defending companions.
                evolutionManager.RestoreEvolutionDefenders(
                    loadedEvolutionData
                );

                // Restore enemies and spawners.
                evolutionManager.RestoreEvolutionBattlefield(
                    loadedEvolutionData,
                    monsterDatabase
                );
            }

            // All restoration steps have finished.
            CompleteEvolutionRestoration();

            Log("Game loaded successfully.");

            return true;
        }
        catch (Exception exception)
        {
            evolutionRestorePending = true;

            Debug.LogError(
                "Load failed: " + exception
            );

            return false;
        }
    }

    private GameSaveData ReadSaveFile(string path)
    {
        if (!File.Exists(path))
            return null;

        try
        {
            string json = File.ReadAllText(path);

            if (string.IsNullOrWhiteSpace(json))
                return null;

            GameSaveData data =
                JsonUtility.FromJson<GameSaveData>(json);

            if (!ValidateSaveData(data))
                return null;

            return data;
        }
        catch (Exception exception)
        {
            Debug.LogWarning(
                "Unable to read save: " +
                exception.Message
            );

            return null;
        }
    }

    private bool ValidateSaveData(GameSaveData data)
    {
        if (data == null || data.player == null)
            return false;

        if (data.saveVersion != CurrentSaveVersion)
            return false;

        PlayerSaveData player = data.player;

        if (player.level < 1 ||
            player.experience < 0)
            return false;

        if (!IsFinite(player.maxHealth) ||
            !IsFinite(player.currentHealth) ||
            !IsFinite(player.maxStamina) ||
            !IsFinite(player.currentStamina))
            return false;

        if (player.maxHealth <= 0f ||
            player.currentHealth <= 0f ||
            player.currentHealth > player.maxHealth)
            return false;

        if (player.maxStamina <= 0f ||
            player.currentStamina < 0f ||
            player.currentStamina > player.maxStamina)
            return false;

        if (!IsValidPosition(player.position) ||
            !IsValidPosition(player.checkpointPosition))
            return false;

        if (string.IsNullOrEmpty(player.sceneName))
            return false;

        return true;
    }

    private bool IsFinite(float value)
    {
        return !float.IsNaN(value) &&
               !float.IsInfinity(value);
    }

    private bool IsValidPosition(Vector3 position)
    {
        return IsFinite(position.x) &&
               IsFinite(position.y) &&
               IsFinite(position.z);
    }

    private void ApplyGameData(GameSaveData data)
    {
        if (data.questSystem == null || !data.questSystem.hasData)
        {
            Debug.LogWarning(
                "[SaveManager] Old save has no quest progress. " +
                "Quest progress cannot be recovered from this file.");
        }

        // Restore objective state before anything can report progress.
        questManager.LoadSaveData(data.questSystem);

        // Restore inventory.
        if (data.inventory != null)
        {
            playerInventory.LoadSaveData(
                data.inventory,
                itemDatabase
            );
        }

        // Restore player.
        PlayerSaveData player = data.player;

        playerStats.LoadSaveData(player);

        playerStamina.LoadSaveData(player);

        playerDeath.LoadCheckpoint(
            player.hasCheckpoint,
            player.checkpointPosition
        );

        playerController.StopMovement();

        Transform playerTransform =
            playerStats.transform;

        Rigidbody2D rb =
            playerStats.GetComponent<Rigidbody2D>();

        playerTransform.position = player.position;

        if (rb != null)
        {
            rb.position = (Vector2)player.position;

            rb.linearVelocity = Vector2.zero;

            rb.angularVelocity = 0f;
        }

        playerController.ResetAfterRespawn();

        Physics2D.SyncTransforms();

        // Restore monsters after player position.
        RestoreMonsterData(data.monsterSystem);
        reconstructionChamber.LoadSaveData(
        data.reconstruction,
        itemDatabase
        );
        groundItemSaveSystem.LoadSaveData(
        data.groundWorld,
        itemDatabase
        );

        npcQuestGuide.LoadSaveData(data.npcGuide);
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused && enableAutosave)
            SaveGame();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus && enableAutosave)
            SaveGame();
    }

    private void OnApplicationQuit()
    {
        if (enableAutosave)
            SaveGame();
    }

    public bool HasSaveFile()
    {
        return File.Exists(savePath) ||
               File.Exists(backupPath);
    }

    private void Log(string message)
    {
        if (showDebugLogs)
        {
            Debug.Log("[SaveManager] " + message);
        }
    }

    [ContextMenu("Test Save Game")]
    private void TestSaveGame()
    {
        if (Application.isPlaying)
            SaveGame();
    }

    [ContextMenu("Print Save Location")]
    private void PrintSaveLocation()
    {
        Debug.Log(
            Application.persistentDataPath
        );
    }

    private void RestoreMonsterData(
    MonsterSystemSaveData data)
    {
        // Compatibility with previous save files.
        if (data == null || !data.hasData)
            return;

        monsterSummoner.RecallAll();

        monsterCollection.LoadSaveData(
            data.ownedMonsters,
            monsterDatabase,
            skillDatabase
        );

        monsterParty.LoadSaveData(
            data.partyMonsterIDs
        );

        monsterSummoner.RestoreSummonedState(
        data.summonedSlots,
        loadedEvolutionData
    );

        Debug.Log(
            "Monster save data restored successfully."
        );
    }
}
