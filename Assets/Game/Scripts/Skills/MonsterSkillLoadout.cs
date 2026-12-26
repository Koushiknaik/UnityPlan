using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class MonsterSkillLoadout
{
    public const int MaxActiveSkills = 4;

    [Header("Learned Active Skills")]
    [SerializeField]
    private List<OwnedMonsterSkill> learnedActiveSkills =
        new List<OwnedMonsterSkill>();

    [Header("Equipped Active Skills")]
    [SerializeField]
    private MonsterSkillData[] equippedActiveSkills =
        new MonsterSkillData[MaxActiveSkills];

    [Header("Learned Passive Skills")]
    [SerializeField]
    private List<OwnedMonsterSkill> learnedPassiveSkills =
        new List<OwnedMonsterSkill>();

    public IReadOnlyList<OwnedMonsterSkill> LearnedActiveSkills =>
        learnedActiveSkills;

    public IReadOnlyList<OwnedMonsterSkill> LearnedPassiveSkills =>
        learnedPassiveSkills;

    public IReadOnlyList<MonsterSkillData> EquippedActiveSkills =>
        equippedActiveSkills;

    public void Initialize(
        MonsterData monsterData,
        int monsterLevel)
    {
        UnlockAvailableSkills(
            monsterData,
            monsterLevel
        );
    }

    public void UnlockAvailableSkills(
        MonsterData monsterData,
        int monsterLevel)
    {
        if (monsterData == null ||
            monsterData.learnableSkills == null)
            return;

        foreach (MonsterSkillUnlock unlock
            in monsterData.learnableSkills)
        {
            if (unlock == null ||
                unlock.skillData == null)
                continue;

            if (monsterLevel <
                unlock.requiredMonsterLevel)
                continue;

            LearnSkill(unlock.skillData);
        }
    }

    private bool LearnSkill(MonsterSkillData skillData)
    {
        if (skillData == null)
            return false;

        if (HasLearnedSkill(skillData))
            return false;

        OwnedMonsterSkill newSkill =
            new OwnedMonsterSkill(skillData);

        if (skillData.skillType ==
            MonsterSkillType.Passive)
        {
            learnedPassiveSkills.Add(newSkill);
        }
        else
        {
            learnedActiveSkills.Add(newSkill);

            AutoEquipSkill(skillData);
        }

        Debug.Log(
            "New skill learned: " +
            skillData.skillName
        );

        return true;
    }

    private void AutoEquipSkill(
        MonsterSkillData skillData)
    {
        for (int i = 0; i < MaxActiveSkills; i++)
        {
            if (equippedActiveSkills[i] == null)
            {
                equippedActiveSkills[i] = skillData;
                return;
            }
        }
    }

    public bool HasLearnedSkill(
        MonsterSkillData skillData)
    {
        return GetLearnedSkill(skillData) != null;
    }

    public OwnedMonsterSkill GetLearnedSkill(
        MonsterSkillData skillData)
    {
        if (skillData == null)
            return null;

        foreach (OwnedMonsterSkill skill
            in learnedActiveSkills)
        {
            if (skill.skillData == skillData)
                return skill;
        }

        foreach (OwnedMonsterSkill skill
            in learnedPassiveSkills)
        {
            if (skill.skillData == skillData)
                return skill;
        }

        return null;
    }

    public OwnedMonsterSkill GetEquippedSkill(
        int slotIndex)
    {
        if (slotIndex < 0 ||
            slotIndex >= MaxActiveSkills)
            return null;

        MonsterSkillData skillData =
            equippedActiveSkills[slotIndex];

        return GetLearnedSkill(skillData);
    }

    public bool IsSkillEquipped(
        MonsterSkillData skillData)
    {
        if (skillData == null)
            return false;

        foreach (MonsterSkillData equipped
            in equippedActiveSkills)
        {
            if (equipped == skillData)
                return true;
        }

        return false;
    }

    public bool EquipSkill(
    int slotIndex,
    MonsterSkillData skillData)
    {
        if (!CanEquipSkill(slotIndex, skillData))
            return false;

        equippedActiveSkills[slotIndex] = skillData;

        SaveManager.Instance?.RequestSave();

        return true;
    }

    public bool UnequipSkill(int slotIndex)
    {
        if (slotIndex < 0 ||
            slotIndex >= MaxActiveSkills)
            return false;

        if (equippedActiveSkills[slotIndex] == null)
            return false;

        equippedActiveSkills[slotIndex] = null;

        SaveManager.Instance?.RequestSave();

        return true;
    }
    public void RebuildSkills(
    MonsterData monsterData,
    int monsterLevel)
    {
        if (monsterData == null)
            return;

        // Remove unavailable active skills.
        learnedActiveSkills.RemoveAll(skill =>
            skill == null ||
            !IsSkillAvailable(
                skill.skillData,
                monsterData,
                monsterLevel
            )
        );

        // Remove unavailable passive skills.
        learnedPassiveSkills.RemoveAll(skill =>
            skill == null ||
            !IsSkillAvailable(
                skill.skillData,
                monsterData,
                monsterLevel
            )
        );

        // Clear unavailable equipped skills.
        for (int i = 0; i < MaxActiveSkills; i++)
        {
            if (!HasLearnedSkill(equippedActiveSkills[i]))
            {
                equippedActiveSkills[i] = null;
            }
        }

        // Learn newly available skills.
        UnlockAvailableSkills(
            monsterData,
            monsterLevel
        );

        // Fill empty skill slots.
        foreach (OwnedMonsterSkill skill
            in learnedActiveSkills)
        {
            if (!IsSkillEquipped(skill.skillData))
            {
                AutoEquipSkill(skill.skillData);
            }
        }
    }
    private bool IsSkillAvailable(
    MonsterSkillData skillData,
    MonsterData monsterData,
    int monsterLevel)
    {
        if (skillData == null ||
            monsterData == null ||
            monsterData.learnableSkills == null)
        {
            return false;
        }

        foreach (MonsterSkillUnlock unlock
            in monsterData.learnableSkills)
        {
            if (unlock == null)
                continue;

            if (unlock.skillData == skillData &&
                monsterLevel >= unlock.requiredMonsterLevel)
            {
                return true;
            }
        }

        return false;
    }
    public bool CanEquipSkill(
    int slotIndex,
    MonsterSkillData skillData)
    {
        if (slotIndex < 0 ||
            slotIndex >= MaxActiveSkills)
            return false;

        if (skillData == null ||
            skillData.skillType != MonsterSkillType.Active)
            return false;

        if (!HasLearnedSkill(skillData))
            return false;

        // Prevent equipping the same skill twice.
        for (int i = 0; i < MaxActiveSkills; i++)
        {
            if (i == slotIndex)
                continue;

            if (equippedActiveSkills[i] == skillData)
                return false;
        }

        return true;
    }
    public int GetEquippedSkillCount()
    {
        int count = 0;

        for (int i = 0; i < MaxActiveSkills; i++)
        {
            if (equippedActiveSkills[i] != null)
            {
                count++;
            }
        }

        return count;
    }


    private void RestoreLearnedSkill(
 MonsterSkillSaveData savedSkill,
 MonsterSkillType expectedType,
 SkillDatabase database)
    {
        if (savedSkill == null)
        {
            throw new Exception(
                "Missing saved skill data."
            );
        }

        MonsterSkillData skill =
            database.GetSkill(savedSkill.skillID);

        if (skill == null)
        {
            throw new Exception(
                "Saved skill not found: " +
                savedSkill.skillID
            );
        }

        if (skill.skillType != expectedType)
        {
            throw new Exception(
                "Invalid skill type: " +
                savedSkill.skillID
            );
        }

        if (HasLearnedSkill(skill))
        {
            throw new Exception(
                "Duplicate learned skill: " +
                savedSkill.skillID
            );
        }

        if (savedSkill.skillLevel < 1 ||
            savedSkill.skillLevel > skill.maxSkillLevel)
        {
            throw new Exception(
                "Invalid saved skill level: " +
                savedSkill.skillID
            );
        }

        OwnedMonsterSkill restoredSkill =
            new OwnedMonsterSkill(skill);

        restoredSkill.skillLevel =
            savedSkill.skillLevel;

        if (expectedType == MonsterSkillType.Passive)
        {
            learnedPassiveSkills.Add(restoredSkill);
        }
        else
        {
            learnedActiveSkills.Add(restoredSkill);
        }
    }
    public void LoadSaveData(
    MonsterSkillLoadoutSaveData data,
    SkillDatabase database)
    {
        if (data == null ||
            data.learnedActiveSkills == null ||
            data.learnedPassiveSkills == null ||
            data.equippedSkillIDs == null ||
            data.equippedSkillIDs.Length != MaxActiveSkills)
        {
            throw new Exception(
                "Invalid monster skill save data."
            );
        }

        learnedActiveSkills.Clear();
        learnedPassiveSkills.Clear();

        equippedActiveSkills =
            new MonsterSkillData[MaxActiveSkills];

        foreach (MonsterSkillSaveData savedSkill
            in data.learnedActiveSkills)
        {
            RestoreLearnedSkill(
                savedSkill,
                MonsterSkillType.Active,
                database
            );
        }

        foreach (MonsterSkillSaveData savedSkill
            in data.learnedPassiveSkills)
        {
            RestoreLearnedSkill(
                savedSkill,
                MonsterSkillType.Passive,
                database
            );
        }

        for (int i = 0; i < MaxActiveSkills; i++)
        {
            string skillID = data.equippedSkillIDs[i];

            if (string.IsNullOrEmpty(skillID))
                continue;

            MonsterSkillData skill =
                database.GetSkill(skillID);

            if (!CanEquipSkill(i, skill))
            {
                throw new Exception(
                    "Invalid equipped skill: " + skillID
                );
            }

            equippedActiveSkills[i] = skill;
        }
    }
    public MonsterSkillLoadoutSaveData CaptureSaveData(
    SkillDatabase database)
    {
        MonsterSkillLoadoutSaveData data =
            new MonsterSkillLoadoutSaveData();

        foreach (OwnedMonsterSkill skill
            in learnedActiveSkills)
        {
            if (skill == null || skill.skillData == null)
                continue;

            data.learnedActiveSkills.Add(
                new MonsterSkillSaveData
                {
                    skillID = database.GetSkillID(
                        skill.skillData
                    ),

                    skillLevel = skill.skillLevel
                }
            );
        }

        foreach (OwnedMonsterSkill skill
            in learnedPassiveSkills)
        {
            if (skill == null || skill.skillData == null)
                continue;

            data.learnedPassiveSkills.Add(
                new MonsterSkillSaveData
                {
                    skillID = database.GetSkillID(
                        skill.skillData
                    ),

                    skillLevel = skill.skillLevel
                }
            );
        }

        for (int i = 0; i < MaxActiveSkills; i++)
        {
            data.equippedSkillIDs[i] =
                database.GetSkillID(
                    equippedActiveSkills[i]
                );
        }

        return data;
    }
}