using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class OwnedMonster
{
    [Header("Identity")]
    public string uniqueID;
    public MonsterData monsterData;
    public string nickname;

    [Header("Progression")]
    public int level;
    public int experience = 0;
    public int stars = 1;

    [Header("Individual Stats")]
    public float maxHealth;
    public float currentHealth;
    public float attack;
    public float defense;
    public float speed;
    public float criticalChance;
    public float criticalDamage = 150f;

    [Header("Growth")]
    public string growthRank;

    [Header("Monster Condition")]
    public int favorability = 20;
    public bool isDead = false;
    [Header("Monster Skills")]

    public MonsterSkillLoadout skillLoadout =
    new MonsterSkillLoadout();

    [NonSerialized]
    private Dictionary<MonsterSkillData, float>
    skillCooldowns =
        new Dictionary<MonsterSkillData, float>();
    public CompanionCombatMode combatMode =
    CompanionCombatMode.Normal;
    private OwnedMonster()
    {
    }
    public OwnedMonster(MonsterData data)
    {
        uniqueID = Guid.NewGuid().ToString();

        monsterData = data;
        nickname = data.monsterName;
        level = 1;

        GenerateStats();

        currentHealth = maxHealth;

        // Create individual monster skills.
        skillLoadout = new MonsterSkillLoadout();

        skillLoadout.Initialize(
            monsterData,
            level
        );
    }
    public int RequiredExperience =>
       Mathf.Max(
           1,
           monsterData != null
               ? monsterData.requiredExperience
               : 100
       ) * Mathf.Max(1, level);
    public float GetSkillRemainingCooldown(
    MonsterSkillData skill)
    {
        if (skill == null || skillCooldowns == null)
            return 0f;

        if (!skillCooldowns.TryGetValue(
            skill, out float finishTime))
            return 0f;

        float remaining = Mathf.Max(
            0f,
            finishTime - Time.time
        );

        if (remaining <= 0f)
        {
            skillCooldowns.Remove(skill);
        }

        return remaining;
    }
    public void StartSkillCooldown(
    MonsterSkillData skill)
    {
        if (skill == null)
            return;

        if (skillCooldowns == null)
        {
            skillCooldowns =
                new Dictionary<MonsterSkillData, float>();
        }

        skillCooldowns[skill] =
            Time.time + Mathf.Max(0f, skill.cooldown);
    }
    public void AddExperience(int amount)
    {
        if (amount <= 0 ||
            isDead ||
            currentHealth <= 0 ||
            monsterData == null)
            return;

        if (level >= monsterData.maxLevel)
            return;

        experience += amount;

        while (experience >= RequiredExperience &&
               level < monsterData.maxLevel)
        {
            experience -= RequiredExperience;

            LevelUp();
        }

        if (level >= monsterData.maxLevel)
        {
            experience = 0;
        }
        SaveManager.Instance?.RequestSave();
    }
    private float GetGrowthMultiplier()
    {
        switch (growthRank)
        {
            case "S": return 1.12f;
            case "A": return 1.10f;
            case "B": return 1.08f;
            case "C": return 1.06f;
            case "D": return 1.04f;

            default: return 1.06f;
        }
    }

    private void LevelUp()
    {
        level++;

        float multiplier = GetGrowthMultiplier();

        float previousMaxHealth = maxHealth;

        maxHealth *= multiplier;
        attack *= multiplier;
        defense *= multiplier;
        speed *= multiplier;

        float healthIncrease =
            maxHealth - previousMaxHealth;

        currentHealth = Mathf.Min(
            maxHealth,
            currentHealth + healthIncrease
        );

        // Unlock newly available skills.
        RefreshLearnedSkills();

        Debug.Log(
            nickname + " LEVEL UP!" +
            " | Level: " + level +
            " | HP: " + maxHealth.ToString("F1") +
            " | ATK: " + attack.ToString("F1") +
            " | DEF: " + defense.ToString("F1") +
            " | SPD: " + speed.ToString("F1")
        );
    }
    public void RefreshLearnedSkills()
    {
        if (monsterData == null)
            return;

        if (skillLoadout == null)
        {
            skillLoadout = new MonsterSkillLoadout();
        }

        skillLoadout.UnlockAvailableSkills(
            monsterData,
            level
        );
    }
    private void GenerateStats()
    {
        maxHealth = Mathf.Max(1f, Mathf.Round(
            monsterData.maxHealth *
            UnityEngine.Random.Range(0.9f, 1.2f)));

        attack = Mathf.Round(
            monsterData.damage *
            UnityEngine.Random.Range(0.9f, 1.2f));

        defense = Mathf.Round(
            monsterData.defense *
            UnityEngine.Random.Range(0.8f, 1.2f));

        speed = Mathf.Round(
            monsterData.speed *
            UnityEngine.Random.Range(0.9f, 1.2f));

        criticalChance = Mathf.Clamp(
            monsterData.criticalChance *
            UnityEngine.Random.Range(0.9f, 1.2f),
            0f, 100f);
                criticalDamage = Mathf.Max(
            100f,
            Mathf.Round(
                monsterData.criticalDamage *
                UnityEngine.Random.Range(0.9f, 1.2f)
            )
        );
        growthRank = GenerateGrowthRank();
    }

    private string GenerateGrowthRank()
    {
        int roll = UnityEngine.Random.Range(0, 100);

        if (roll < 2) return "S";
        if (roll < 10) return "A";
        if (roll < 30) return "B";
        if (roll < 70) return "C";

        return "D";
    }


    public OwnedMonsterSaveData CaptureSaveData(
    MonsterDatabase monsterDatabase,
    SkillDatabase skillDatabase)
    {
        if (skillLoadout == null)
        {
            throw new Exception(
                "Monster skill loadout is missing: " +
                nickname
            );
        }

        return new OwnedMonsterSaveData
        {
            uniqueID = uniqueID,

            monsterID =
                monsterDatabase.GetMonsterID(monsterData),

            nickname = nickname,

            level = level,
            experience = experience,
            stars = stars,

            maxHealth = maxHealth,
            currentHealth = currentHealth,

            attack = attack,
            defense = defense,
            speed = speed,

            criticalChance = criticalChance,
            criticalDamage = criticalDamage,

            growthRank = growthRank,
            favorability = favorability,
            isDead = isDead,

            skillLoadout =
                skillLoadout.CaptureSaveData(skillDatabase)
        };
    }
    public static OwnedMonster RestoreFromSave(
    OwnedMonsterSaveData data,
    MonsterDatabase monsterDatabase,
    SkillDatabase skillDatabase)
    {
        if (data == null ||
            string.IsNullOrWhiteSpace(data.uniqueID))
        {
            throw new Exception(
                "Invalid owned monster save data."
            );
        }

        MonsterData species =
            monsterDatabase.GetMonster(data.monsterID);

        if (species == null)
        {
            throw new Exception(
                "Saved monster not found: " +
                data.monsterID
            );
        }

        if (data.level < 1 ||
            data.level > species.maxLevel ||
            data.experience < 0 ||
            data.stars < 1)
        {
            throw new Exception(
                "Invalid monster progression."
            );
        }

        if (!IsValidSavedStat(data.maxHealth) ||
            !IsValidSavedStat(data.currentHealth) ||
            !IsValidSavedStat(data.attack) ||
            !IsValidSavedStat(data.defense) ||
            !IsValidSavedStat(data.speed) ||
            !IsValidSavedStat(data.criticalChance) ||
            !IsValidSavedStat(data.criticalDamage))
        {
            throw new Exception(
                "Invalid saved monster stats."
            );
        }

        if (data.maxHealth <= 0f ||
            data.currentHealth > data.maxHealth ||
            data.criticalChance > 100f ||
            data.criticalDamage < 100f)
        {
            throw new Exception(
                "Invalid monster stat range."
            );
        }

        if (data.isDead != (data.currentHealth <= 0f))
        {
            throw new Exception(
                "Invalid monster health condition."
            );
        }

        // Do not generate random stats.
        OwnedMonster monster = new OwnedMonster();

        monster.uniqueID = data.uniqueID;
        monster.monsterData = species;
        monster.nickname = data.nickname;

        monster.level = data.level;
        monster.experience = data.experience;
        monster.stars = data.stars;

        monster.maxHealth = data.maxHealth;
        monster.currentHealth = data.currentHealth;

        monster.attack = data.attack;
        monster.defense = data.defense;
        monster.speed = data.speed;

        monster.criticalChance = data.criticalChance;
        monster.criticalDamage = data.criticalDamage;

        monster.growthRank = data.growthRank;
        monster.favorability = data.favorability;
        monster.isDead = data.isDead;

        monster.skillLoadout =
            new MonsterSkillLoadout();

        monster.skillLoadout.LoadSaveData(
            data.skillLoadout,
            skillDatabase
        );

        // Grant level unlocks added since this save without replacing equipped skills.
        monster.RefreshLearnedSkills();

        return monster;
    }
    private float ConvertEvolutionStat(
    float currentStat,
    float oldBaseStat,
    float newBaseStat,
    float growthMultiplier)
    {
        if (oldBaseStat <= 0f)
            return newBaseStat * growthMultiplier;

        return currentStat *
            (newBaseStat / oldBaseStat);
    }
    public bool ApplyEvolution(MonsterData evolvedData)
    {
        if (evolvedData == null ||
            monsterData == null ||
            isDead ||
            currentHealth <= 0f)
        {
            return false;
        }

        if (level > evolvedData.maxLevel)
            return false;

        MonsterData oldData = monsterData;

        float healthPercent = Mathf.Clamp01(
            currentHealth / Mathf.Max(1f, maxHealth)
        );

        float growth = Mathf.Pow(
            GetGrowthMultiplier(),
            level - 1
        );

        maxHealth = Mathf.Max(
            1f,
            ConvertEvolutionStat(
                maxHealth,
                oldData.maxHealth,
                evolvedData.maxHealth,
                growth
            )
        );

        attack = ConvertEvolutionStat(
            attack,
            oldData.damage,
            evolvedData.damage,
            growth
        );

        defense = ConvertEvolutionStat(
            defense,
            oldData.defense,
            evolvedData.defense,
            growth
        );

        speed = ConvertEvolutionStat(
            speed,
            oldData.speed,
            evolvedData.speed,
            growth
        );

        criticalChance = Mathf.Clamp(
            ConvertEvolutionStat(
                criticalChance,
                oldData.criticalChance,
                evolvedData.criticalChance,
                1f
            ),
            0f,
            100f
        );

        criticalDamage = Mathf.Max(
            100f,
            ConvertEvolutionStat(
                criticalDamage,
                oldData.criticalDamage,
                evolvedData.criticalDamage,
                1f
            )
        );

        // Update default name but preserve custom nicknames.
        if (nickname == oldData.monsterName)
        {
            nickname = evolvedData.monsterName;
        }

        monsterData = evolvedData;

        currentHealth = Mathf.Clamp(
            maxHealth * healthPercent,
            0.01f,
            maxHealth
        );

        isDead = false;

        RebuildEvolutionSkills();

        Debug.Log(
            nickname + " evolved successfully!"
        );

        return true;
    }
    public void ApplyEvolutionFailure(
    int levelLoss,
    float recoveryPercent)
    {
        int previousLevel = level;

        level = Mathf.Max(
            1,
            level - Mathf.Max(0, levelLoss)
        );

        int lostLevels = previousLevel - level;

        float growthReduction = Mathf.Pow(
            GetGrowthMultiplier(),
            lostLevels
        );

        maxHealth = Mathf.Max(
            1f,
            maxHealth / growthReduction
        );

        attack /= growthReduction;
        defense /= growthReduction;
        speed /= growthReduction;

        if (lostLevels > 0)
        {
            experience = 0;
        }

        isDead = false;

        currentHealth = Mathf.Clamp(
            maxHealth *
            (Mathf.Clamp(recoveryPercent, 0f, 100f) / 100f),
            0.01f,
            maxHealth
        );
        RebuildEvolutionSkills();
        Debug.Log(
            nickname +
            " failed evolution!" +
            " | Levels lost: " + lostLevels +
            " | Current level: " + level
        );
    }
    public void RebuildEvolutionSkills()
    {
        if (monsterData == null)
            return;

        if (skillLoadout == null)
        {
            skillLoadout = new MonsterSkillLoadout();
        }

        skillLoadout.RebuildSkills(
            monsterData,
            level
        );
    }
    private static bool IsValidSavedStat(float value)
    {
        return !float.IsNaN(value) &&
               !float.IsInfinity(value) &&
               value >= 0f;
    }
}