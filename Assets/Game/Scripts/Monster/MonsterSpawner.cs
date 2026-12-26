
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
        if (player == null)
        {
            GameObject playerObject =
                GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
                player = playerObject.transform;
        }

        // Do not create fresh monsters if this
        // spawner has already been restored.
        if (restoredFromSave)
            return;

        for (int i = 0; i < maxMonsters; i++)
        {
            if (streamWithTerrain && !PlayerNearby())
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

    private bool PlayerNearby()
    {
        return player != null &&
            (player.position - transform.position).sqrMagnitude < 42f * 42f;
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

    private bool SpawnMonster()
    {
        if (monsterTypes == null ||
            monsterTypes.Length == 0)
        {
            return false;
        }

        MonsterData selectedMonster =
            monsterTypes[Random.Range(
                0, monsterTypes.Length)];

        if (selectedMonster == null ||
            selectedMonster.monsterPrefab == null)
        {
            return false;
        }

        if (!TryGetSpawnPosition(out Vector3 spawnPosition))
            return false;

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
