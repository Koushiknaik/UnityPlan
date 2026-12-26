using System;
using UnityEngine;
using System.Collections.Generic;
[Serializable]
public class GameSaveData
{
    public int saveVersion = 1;

    public long lastSavedUtcTicks;

    public PlayerSaveData player;
    public InventorySaveData inventory;
    public MonsterSystemSaveData monsterSystem;
    public ReconstructionSaveData reconstruction;
    public GroundWorldSaveData groundWorld;
    public EvolutionSystemSaveData evolutionSystem;
    public QuestSystemSaveData questSystem;
    public NPCGuideSaveData npcGuide;
}
[Serializable]
public class GroundWorldSaveData
{
    public bool hasData;

    public List<GroundItemSaveData> groundItems =
        new List<GroundItemSaveData>();
}

[Serializable]
public class GroundItemSaveData
{
    public string itemID;

    public int amount;

    public Vector3 position;

    public Quaternion rotation;

    public long expirationTicks;
}
[Serializable]
public class InventorySaveData
{
    public MarketSaveData market;
    public int unlockedSlots;

    public List<InventorySlotSaveData> slots =
        new List<InventorySlotSaveData>();

    public List<PendingMaterialSaveData> pendingMaterials =
        new List<PendingMaterialSaveData>();
}
[Serializable]
public class MonsterSystemSaveData
{
    public bool hasData;

    public List<OwnedMonsterSaveData> ownedMonsters =
        new List<OwnedMonsterSaveData>();

    public string[] partyMonsterIDs =
        new string[3];

    public bool[] summonedSlots =
        new bool[3];
}

[Serializable]
public class OwnedMonsterSaveData
{
    // Identity
    public string uniqueID;
    public string monsterID;
    public string nickname;

    // Progression
    public int level;
    public int experience;
    public int stars;

    // Individual stats
    public float maxHealth;
    public float currentHealth;
    public float attack;
    public float defense;
    public float speed;
    public float criticalChance;
    public float criticalDamage;

    // Growth and condition
    public string growthRank;
    public int favorability;
    public bool isDead;

    // Skills
    public MonsterSkillLoadoutSaveData skillLoadout;
}

[Serializable]
public class MonsterSkillLoadoutSaveData
{
    public List<MonsterSkillSaveData> learnedActiveSkills =
        new List<MonsterSkillSaveData>();

    public List<MonsterSkillSaveData> learnedPassiveSkills =
        new List<MonsterSkillSaveData>();

    public string[] equippedSkillIDs =
        new string[4];
}

[Serializable]
public class MonsterSkillSaveData
{
    public string skillID;
    public int skillLevel;
}

[Serializable]
public class InventorySlotSaveData
{
    public int slotIndex;

    public string itemID;

    public int quantity;

    public List<long> cardExpirationTicks =
        new List<long>();
}

[Serializable]
public class PendingMaterialSaveData
{
    public string itemID;

    public int quantity;
}
[Serializable]
public class PlayerSaveData
{
    // Player information
    public string playerName;
    public int level;
    public int experience;

    // Health
    public float maxHealth;
    public float currentHealth;

    // Stamina
    public float maxStamina;
    public float currentStamina;

    // World position
    public string sceneName;
    public Vector3 position;

    // Checkpoint
    public bool hasCheckpoint;
    public Vector3 checkpointPosition;
}
[Serializable]
public class ReconstructionSaveData
{
    public bool hasData;

    public bool hasActiveJob;

    public string cardItemID;

    public long startTimeTicks;

    public long finishTimeTicks;
}
[Serializable]
public class QuestSystemSaveData
{
    public bool hasData;
    public string activeQuestID;
    public string tutorialMonsterUniqueID;
    public int objectiveIndex;
    public int currentProgress;
    public bool questCompleted;
    public List<string> completedQuestIDs = new List<string>();
}

[Serializable]
public class NPCGuideSaveData
{
    public bool hasData;
    public Vector3 position;
    public bool isGuiding;
    public string routeID;
    public int waypointIndex;
    public bool isWaitingForPlayer;
}

[Serializable]
public class MarketSaveData
{
    public int gold = 100;
    public List<VeinTimer> veins = new List<VeinTimer>();
}

[Serializable]
public class VeinTimer
{
    public string key;
    public long readyUtc;
}
