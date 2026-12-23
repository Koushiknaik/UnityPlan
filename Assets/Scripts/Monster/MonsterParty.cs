using System;
using UnityEngine;

public class MonsterParty : MonoBehaviour
{
    public const int MaxPartySize = 3;

    [SerializeField] private MonsterCollection collection;
    [SerializeField] private MonsterSummoner monsterSummoner;

    private readonly OwnedMonster[] party =
        new OwnedMonster[MaxPartySize];

    public event Action OnPartyChanged;
    public int PartyCount
    {
        get
        {
            int count = 0;

            foreach (OwnedMonster monster in party)
            {
                if (monster != null)
                    count++;
            }

            return count;
        }
    }

    private void Awake()
    {
        if (collection == null)
            collection = GetComponent<MonsterCollection>();
        if (monsterSummoner == null)
            monsterSummoner = GetComponent<MonsterSummoner>();
    }

    public OwnedMonster GetMonster(int index)
    {
        if (index < 0 || index >= MaxPartySize)
            return null;

        return party[index];
    }

    public int GetPartyIndex(OwnedMonster monster)
    {
        if (monster == null)
            return -1;

        for (int i = 0; i < MaxPartySize; i++)
        {
            if (party[i] != null &&
                party[i].uniqueID == monster.uniqueID)
                return i;
        }

        return -1;
    }

    public bool IsEquipped(OwnedMonster monster)
    {
        return GetPartyIndex(monster) >= 0;
    }

    public bool EquipMonster(
        OwnedMonster monster, int index)
    {
        if (monster == null ||
        monster.isDead ||
        monster.currentHealth <= 0f ||
        collection == null ||
        index < 0 ||
        index >= MaxPartySize)
            return false;

        bool owned = false;

        foreach (OwnedMonster entry in collection.OwnedMonsters)
        {
            if (entry == monster)
            {
                owned = true;
                break;
            }
        }

        if (!owned)
            return false;

        int previousIndex = GetPartyIndex(monster);

        if (previousIndex == index)
            return true;
        if (monsterSummoner != null)
        {
            if (monsterSummoner.IsMonsterEvolving(monster) ||
                monsterSummoner.IsMonsterEvolving(party[index]))
            {
                Debug.Log("Cannot change an evolving monster's party slot!");
                return false;
            }
        }
        if (previousIndex >= 0)
        {
            // Swap existing party positions.
            party[previousIndex] = party[index];
        }

        party[index] = monster;

        OnPartyChanged?.Invoke();

        // Report successful equipment to the quest system.
        if (QuestManager.Instance != null &&
            monster.monsterData != null)
        {
            QuestManager.Instance.ReportProgress(
                QuestObjectiveType.EquipMonster,
                monster.monsterData.monsterName,
                1
            );
        }

        return true;
    }

    public void RemoveMonster(int index)
    {
        if (index < 0 || index >= MaxPartySize)
            return;

        if (monsterSummoner != null &&
            monsterSummoner.IsMonsterEvolving(party[index]))
        {
            Debug.Log("Cannot remove an evolving monster!");
            return;
        }

        party[index] = null;

        OnPartyChanged?.Invoke();
    }
    public string[] CaptureSaveData()
    {
        string[] partyIDs =
            new string[MaxPartySize];

        for (int i = 0; i < MaxPartySize; i++)
        {
            partyIDs[i] = party[i] != null
                ? party[i].uniqueID
                : "";
        }

        return partyIDs;
    }
    public void LoadSaveData(string[] partyIDs)
    {
        if (partyIDs == null ||
            partyIDs.Length != MaxPartySize ||
            collection == null)
        {
            throw new Exception(
                "Invalid party save data."
            );
        }

        OwnedMonster[] restoredParty =
            new OwnedMonster[MaxPartySize];

        for (int i = 0; i < MaxPartySize; i++)
        {
            if (string.IsNullOrEmpty(partyIDs[i]))
                continue;

            OwnedMonster monster =
                collection.GetMonsterByID(partyIDs[i]);

            if (monster == null ||
                monster.isDead ||
                monster.currentHealth <= 0f)
            {
                throw new Exception(
                    "Invalid saved party monster: " +
                    partyIDs[i]
                );
            }

            for (int j = 0; j < i; j++)
            {
                if (restoredParty[j] == monster)
                {
                    throw new Exception(
                        "Duplicate monster in saved party."
                    );
                }
            }

            restoredParty[i] = monster;
        }

        for (int i = 0; i < MaxPartySize; i++)
        {
            party[i] = restoredParty[i];
        }

        OnPartyChanged?.Invoke();

        Debug.Log("Monster party loaded.");
    }
}