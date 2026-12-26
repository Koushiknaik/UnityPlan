
using UnityEngine;
using System.Collections.Generic;

public class MonsterSpawner : MonoBehaviour
{
    [Header("Monster Settings")]
    [SerializeField] private MonsterData[] monsterTypes;
    [SerializeField] private int maxMonsters = 5;

    [Header("Save Identity")]
    [SerializeField] private string spawnerID;
    [SerializeField] private bool streamWithTerrain;
    private bool restoredFromSave;
    public string SpawnerID => spawnerID;
    [Header("Spawn Area")]
    [SerializeField]
    private Vector2 areaSize =
        new Vector2(10f, 10f);

    [Header("Respawn Settings")]
    [SerializeField] private bool spawnOnStart = true;
    [SerializeField] private float respawnTime = 10f;

    [Header("Spawn Restrictions")]
    [SerializeField] private Transform player;
    [SerializeField] private float minPlayerDistance = 3f;
    [SerializeField] private float spawnCheckRadius = 0.5f;
    [SerializeField] private LayerMask blockedLayers;
    [SerializeField] private int maxSpawnAttempts = 20;
    [Header("Spawn Level Settings")]
    [SerializeField, Min(1)]
    private int minMonsterLevel = 1;

    [SerializeField, Min(1)]
    private int maxMonsterLevel = 1;
    [Header("Runtime Information")]
    [SerializeField]
    private List<GameObject> spawnedMonsters =
        new List<GameObject>();

    private readonly List<float> respawnQueue =
        new List<float>();

    public int AliveMonsterCount
    {
        get
        {
            int count = 0;

            foreach (GameObject monster in spawnedMonsters)
            {
                if (monster != null)
                    count++;
            }

            return count;
        }
    }

    private void Start()
    {
        ResolvePlayer();
        if (restoredFromSave)
            return;

        QueuePopulation();
    }

    private void ResolvePlayer()
    {
        if (player != null) return;
        var target = GameObject.FindGameObjectWithTag("Player");
        if (target != null) player = target.transform;
    }

    private void QueuePopulation()
    {
        bool nearby = !streamWithTerrain || PlayerNearby();
        for (int i = 0; i < maxMonsters; i++)
        {
            if (!nearby)
            {
                respawnQueue.Add(Time.time);
                continue;
            }
            if (spawnOnStart && SpawnMonster())
                continue;

            respawnQueue.Add(
                Time.time + respawnTime
            );
        }
    }

    // The scene defines where and what to spawn. Only reuse a population
    // snapshot if it belongs to the same encounter layout.
    public bool MatchesLayout(EvolutionSpawnerSaveData saved)
    {
        if (saved.position != transform.position || saved.areaSize != areaSize ||
            saved.maxMonsters != maxMonsters || saved.minMonsterLevel != minMonsterLevel ||
            saved.maxMonsterLevel != maxMonsterLevel || saved.monsterIDs == null ||
            monsterTypes == null) return false;

        int index = 0;
        foreach (var species in monsterTypes)
        {
            if (!species || !species.monsterPrefab) continue;
            if (index >= saved.monsterIDs.Count || saved.monsterIDs[index++] != species.monsterID)
                return false;
        }
        if (index == 0 || index != saved.monsterIDs.Count) return false;
        if (saved.livingEnemies != null)
            foreach (var enemy in saved.livingEnemies)
                if (enemy != null && enemy.currentHealth > 0f &&
                    (!saved.monsterIDs.Contains(enemy.monsterID) ||
                     !IsWithinAuraRange(enemy.spawnPosition, 0.01f))) return false;
        return true;
    }

    public void RestoreEvolutionSpawner(
    EvolutionSpawnerSaveData savedData,
    EvolutionEnemyRestorer enemyRestorer)
    {
        if (savedData == null ||
            enemyRestorer == null)
        {
            throw new System.Exception(
                "Invalid spawner restoration data."
            );
        }

        if (savedData.spawnerID != SpawnerID)
        {
            throw new System.Exception(
                "Spawner ID mismatch."
            );
        }

        if (restoredFromSave)
        {
            throw new System.Exception(
                "Spawner already restored: " + SpawnerID
            );
        }

        // Validate saved respawn timers.
        if (savedData.remainingRespawnTimes != null)
        {
            foreach (float remainingTime
                     in savedData.remainingRespawnTimes)
            {
                if (float.IsNaN(remainingTime) ||
                    float.IsInfinity(remainingTime) ||
                    remainingTime < 0f)
                {
                    throw new System.Exception(
                        "Invalid saved respawn timer."
                    );
                }
            }
        }

        // Remove existing spawned monsters.
        foreach (GameObject monster in spawnedMonsters)
        {
            if (monster == null)
                continue;

            monster.SetActive(false);
            Destroy(monster);
        }

        spawnedMonsters.Clear();
        respawnQueue.Clear();

        HashSet<string> enemyIDs = new();

        // Restore surviving enemies.
        if (savedData.livingEnemies != null)
        {
            foreach (EvolutionEnemySaveData savedEnemy
                     in savedData.livingEnemies)
            {
                if (savedEnemy == null ||
                    savedEnemy.currentHealth <= 0f)
                {
                    continue;
                }

                if (savedEnemy.spawnerID != SpawnerID)
                {
                    throw new System.Exception(
                        "Enemy belongs to another spawner."
                    );
                }

                if (!enemyIDs.Add(
                    savedEnemy.enemyUniqueID))
                {
                    throw new System.Exception(
                        "Duplicate enemy in spawner."
                    );
                }

                MonsterController controller =
                    enemyRestorer.RestoreEnemy(
                        savedEnemy
                    );

                if (controller != null)
                {
                    spawnedMonsters.Add(
                        controller.gameObject
                    );
                }
            }
        }

        // Restore remaining respawn timers.
        if (savedData.remainingRespawnTimes != null)
        {
            foreach (float remainingTime
                     in savedData.remainingRespawnTimes)
            {
                respawnQueue.Add(
                    Time.time + remainingTime
                );
            }
        }

        // Fill any missing population slots
        // through the normal respawn system.
        while (spawnedMonsters.Count +
               respawnQueue.Count < maxMonsters)
        {
            respawnQueue.Add(
                Time.time + respawnTime
            );
        }

        restoredFromSave = true;

        Debug.Log(
            "[Spawner Restore] " + SpawnerID +
            "\nLiving enemies: " +
            spawnedMonsters.Count +
            "\nPending respawns: " +
            respawnQueue.Count
        );
    }
    public void BindRoadPlayer(Transform traveller)
    {
        if (streamWithTerrain) player = traveller;
    }

    private float nextPlayerSearch;
    private bool PlayerNearby()
    {
        if (!player && Time.unscaledTime >= nextPlayerSearch)
        {
            nextPlayerSearch = Time.unscaledTime + 1f;
            ResolvePlayer();
        }
        return player && IsWithinAuraRange(player.position, 42f);
    }
    private void Update()
    {
        if (streamWithTerrain && !PlayerNearby()) return;
        CheckDeadMonsters();
        ProcessRespawnQueue();
    }

    private void CheckDeadMonsters()
    {
        for (int i = spawnedMonsters.Count - 1; i >= 0; i--)
        {
            if (spawnedMonsters[i] != null)
                continue;

            spawnedMonsters.RemoveAt(i);

            respawnQueue.Add(
                Time.time + respawnTime
            );
        }
    }

    private void ProcessRespawnQueue()
    {
        for (int i = respawnQueue.Count - 1; i >= 0; i--)
        {
            if (spawnedMonsters.Count >= maxMonsters)
                break;

            if (Time.time < respawnQueue[i])
                continue;

            if (SpawnMonster())
            {
                respawnQueue.RemoveAt(i);
            }
            else
            {
                // Retry later if no safe position exists.
                respawnQueue[i] = Time.time + 1f;
            }
        }
    }

    private bool warned;
    private bool Failed(string reason)
    {
        if (!warned)
            Debug.LogWarning($"[Spawn] {spawnerID} at {transform.position}: {reason}. Retrying.", this);
        warned = true;
        return false;
    }

    private bool SpawnMonster()
    {
        if (monsterTypes == null ||
            monsterTypes.Length == 0)
        {
            return Failed("No monster types assigned");
        }

        MonsterData selectedMonster =
            monsterTypes[Random.Range(
                0, monsterTypes.Length)];

        if (selectedMonster == null ||
            selectedMonster.monsterPrefab == null)
        {
            return Failed("Missing MonsterData or wild prefab");
        }

        if (!TryGetSpawnPosition(out Vector3 spawnPosition))
            return Failed($"No clear point for {selectedMonster.monsterName} in {areaSize} after {maxSpawnAttempts} attempts. Check player distance, spacing and blocked layers {blockedLayers.value}");

        GameObject monster = Instantiate(
            selectedMonster.monsterPrefab,
            spawnPosition,
            Quaternion.identity
        );
        if (streamWithTerrain) monster.transform.SetParent(transform, true);
        MonsterController controller =
        monster.GetComponent<MonsterController>();

        if (controller != null)
        {
            selectedMonster.GetWildLevelRange(
                minMonsterLevel,
                maxMonsterLevel,
                out int minimum,
                out int maximum
            );

            int spawnLevel = Random.Range(
                minimum,
                maximum + 1
            );

            controller.SetSpawnLevel(spawnLevel);

            controller.SetEvolutionSpawnerID(spawnerID);
        }
#if UNITY_EDITOR
        if (spawnedMonsters.Count == 0)
            Debug.Log($"[Spawn] {spawnerID} spawned {selectedMonster.monsterName} at {spawnPosition} (area centre {transform.position}).", this);
#endif
        spawnedMonsters.Add(monster);

        return true;
    }
    public bool IsWithinAuraRange(
    Vector2 centre,
    float radius)
    {
        Vector2 areaCentre = transform.position;

        Vector2 halfSize = areaSize * 0.5f;

        Vector2 closestPoint = new Vector2(
            Mathf.Clamp(
                centre.x,
                areaCentre.x - halfSize.x,
                areaCentre.x + halfSize.x
            ),

            Mathf.Clamp(
                centre.y,
                areaCentre.y - halfSize.y,
                areaCentre.y + halfSize.y
            )
        );

        return Vector2.Distance(
            centre,
            closestPoint
        ) <= radius;
    }
    private bool TryGetSpawnPosition(
        out Vector3 spawnPosition)
    {
        for (int i = 0; i < maxSpawnAttempts; i++)
        {
            Vector3 randomPosition =
                transform.position + new Vector3(
                    Random.Range(
                        -areaSize.x / 2f,
                         areaSize.x / 2f),

                    Random.Range(
                        -areaSize.y / 2f,
                         areaSize.y / 2f),

                    0f
                );

            // Avoid spawning near the player.
            if (player != null)
            {
                float distance = Vector2.Distance(
                    randomPosition,
                    player.position
                );

                if (distance < minPlayerDistance)
                    continue;
            }

            // Avoid walls, trees and other monsters.
            Collider2D obstacle =
                Physics2D.OverlapCircle(
                    randomPosition,
                    spawnCheckRadius,
                    blockedLayers
                );

            if (obstacle != null)
                continue;

            // Additional spacing between spawned monsters.
            bool tooClose = false;

            foreach (GameObject monster in spawnedMonsters)
            {
                if (monster == null)
                    continue;

                if (Vector2.Distance(
                    randomPosition,
                    monster.transform.position)
                    < spawnCheckRadius * 2f)
                {
                    tooClose = true;
                    break;
                }
            }

            if (tooClose)
                continue;

            spawnPosition = randomPosition;
            return true;
        }

        spawnPosition = Vector3.zero;
        return false;
    }

    private void OnDrawGizmos()
    {
        Vector3 size = new Vector3(
            areaSize.x,
            areaSize.y,
            0.1f
        );

        // Transparent spawn area.
        Gizmos.color = new Color(
            0f, 1f, 0f, 0.08f
        );

        Gizmos.DrawCube(transform.position, size);

        // Spawn area boundary.
        Gizmos.color = Color.green;

        Gizmos.DrawWireCube(
            transform.position,
            size
        );

        Gizmos.DrawSphere(
            transform.position,
            0.12f
        );
    }
    public EvolutionSpawnerSaveData CaptureEvolutionSaveData()
    {
        EvolutionSpawnerSaveData data =
            new EvolutionSpawnerSaveData
            {
                spawnerID = spawnerID,

                position = transform.position,

                areaSize = areaSize,

                maxMonsters = maxMonsters,
                minMonsterLevel = minMonsterLevel,
                maxMonsterLevel = maxMonsterLevel,
                respawnTime = respawnTime
            };

        // Save available monster species.
        if (monsterTypes != null)
        {
            foreach (MonsterData monster in monsterTypes)
            {
                if (monster == null ||
                    monster.monsterPrefab == null)
                    continue;

                data.monsterIDs.Add(monster.monsterID);
            }
        }

        // Save remaining respawn timers.
        foreach (float respawnAt in respawnQueue)
        {
            data.remainingRespawnTimes.Add(
                Mathf.Max(0f, respawnAt - Time.time)
            );
        }

        // Save living monsters.
        foreach (GameObject monster in spawnedMonsters)
        {
            if (monster == null)
            {
                data.remainingRespawnTimes.Add(
                    respawnTime
                );

                continue;
            }

            MonsterController controller =
                monster.GetComponent<MonsterController>();

            if (controller == null)
                continue;

            EvolutionEnemySaveData enemy =
                controller.CaptureNearbyEnemySaveData();

            if (enemy != null)
            {
                data.livingEnemies.Add(enemy);
            }
            else
            {
                data.remainingRespawnTimes.Add(
                    respawnTime
                );
            }
        }

        return data;
    }
}
