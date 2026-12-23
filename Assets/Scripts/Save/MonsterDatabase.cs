using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(
    fileName = "MonsterDatabase",
    menuName = "Game/Save System/Monster Database")]
public class MonsterDatabase : ScriptableObject
{
    [SerializeField]
    private List<MonsterData> allMonsters =
        new List<MonsterData>();

    private Dictionary<string, MonsterData> lookup;

    public void Initialize()
    {
        lookup = new Dictionary<string, MonsterData>();

        foreach (MonsterData monster in allMonsters)
        {
            if (monster == null)
                continue;

            if (string.IsNullOrWhiteSpace(monster.monsterID))
            {
                throw new Exception(
                    "Missing monster ID: " + monster.name
                );
            }

            if (lookup.ContainsKey(monster.monsterID))
            {
                throw new Exception(
                    "Duplicate monster ID: " +
                    monster.monsterID
                );
            }

            lookup.Add(monster.monsterID, monster);
        }
    }

    public MonsterData GetMonster(string monsterID)
    {
        if (lookup == null)
            Initialize();

        if (string.IsNullOrEmpty(monsterID))
            return null;

        lookup.TryGetValue(
            monsterID,
            out MonsterData monster
        );

        return monster;
    }

    public string GetMonsterID(MonsterData monster)
    {
        if (monster == null)
            throw new Exception("Monster data is missing.");

        if (GetMonster(monster.monsterID) != monster)
        {
            throw new Exception(
                "Monster not registered correctly: " +
                monster.name
            );
        }

        return monster.monsterID;
    }
}