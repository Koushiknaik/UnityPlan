using System;
using System.Collections.Generic;
using UnityEngine;

public class MonsterCollection : MonoBehaviour
{
    [SerializeField] private int maxMonsters = 10;

    [SerializeField]
    private List<OwnedMonster> ownedMonsters =
        new List<OwnedMonster>();
    [SerializeField] private MonsterSummoner monsterSummoner;
    public IReadOnlyList<OwnedMonster> OwnedMonsters =>
        ownedMonsters;

    public int MaxMonsters => maxMonsters;

    public bool HasSpace =>
        ownedMonsters.Count < maxMonsters;

    public event Action OnCollectionChanged;
    public bool RemoveMonster(OwnedMonster monster)
    {
        if (monster == null)
            return false;

        if (monsterSummoner != null &&
            monsterSummoner.IsMonsterEvolving(monster))
        {
            Debug.Log("Cannot remove an evolving monster from collection!");
            return false;
        }

        if (!ownedMonsters.Remove(monster))
            return false;

        OnCollectionChanged?.Invoke();

        return true;
    }
    public bool AddMonster(MonsterData data)
    {
        if (data == null || !HasSpace)
            return false;

        OwnedMonster newMonster = new OwnedMonster(data);

        ownedMonsters.Add(newMonster);

        OnCollectionChanged?.Invoke();

        return true;
    }
    public void RefreshCollection()
    {
        OnCollectionChanged?.Invoke();
    }
    public OwnedMonster GetMonsterByID(string uniqueID)
    {
        return ownedMonsters.Find(
            monster => monster.uniqueID == uniqueID
        );
    }
    public List<OwnedMonsterSaveData> CaptureSaveData(
    MonsterDatabase monsterDatabase,
    SkillDatabase skillDatabase)
    {
        List<OwnedMonsterSaveData> result =
            new List<OwnedMonsterSaveData>();

        HashSet<string> usedIDs =
            new HashSet<string>();

        foreach (OwnedMonster monster in ownedMonsters)
        {
            if (monster == null)
                continue;

            if (string.IsNullOrWhiteSpace(monster.uniqueID) ||
                !usedIDs.Add(monster.uniqueID))
            {
                throw new Exception(
                    "Invalid or duplicate monster unique ID."
                );
            }

            result.Add(
                monster.CaptureSaveData(
                    monsterDatabase,
                    skillDatabase
                )
            );
        }

        return result;
    }
    public void LoadSaveData(
    List<OwnedMonsterSaveData> data,
    MonsterDatabase monsterDatabase,
    SkillDatabase skillDatabase)
    {
        if (data == null ||
            data.Count > maxMonsters)
        {
            throw new Exception(
                "Invalid monster collection save data."
            );
        }

        List<OwnedMonster> restoredMonsters =
            new List<OwnedMonster>();

        HashSet<string> usedIDs =
            new HashSet<string>();

        foreach (OwnedMonsterSaveData savedMonster in data)
        {
            OwnedMonster monster =
                OwnedMonster.RestoreFromSave(
                    savedMonster,
                    monsterDatabase,
                    skillDatabase
                );

            if (!usedIDs.Add(monster.uniqueID))
            {
                throw new Exception(
                    "Duplicate saved monster unique ID."
                );
            }

            restoredMonsters.Add(monster);
        }

        ownedMonsters = restoredMonsters;

        OnCollectionChanged?.Invoke();

        Debug.Log(
            "Loaded " + ownedMonsters.Count +
            " owned monsters."
        );
    }
}