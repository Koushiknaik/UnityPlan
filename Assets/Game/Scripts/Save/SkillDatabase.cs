using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(
    fileName = "SkillDatabase",
    menuName = "Game/Save System/Skill Database")]
public class SkillDatabase : ScriptableObject
{
    [SerializeField]
    private List<MonsterSkillData> allSkills =
        new List<MonsterSkillData>();

    private Dictionary<string, MonsterSkillData> lookup;

    public void Initialize()
    {
        lookup =
            new Dictionary<string, MonsterSkillData>();

        foreach (MonsterSkillData skill in allSkills)
        {
            if (skill == null)
                continue;

            if (string.IsNullOrWhiteSpace(skill.skillID))
            {
                throw new Exception(
                    "Missing skill ID: " + skill.name
                );
            }

            if (lookup.ContainsKey(skill.skillID))
            {
                throw new Exception(
                    "Duplicate skill ID: " + skill.skillID
                );
            }

            lookup.Add(skill.skillID, skill);
        }
    }

    public MonsterSkillData GetSkill(string skillID)
    {
        if (lookup == null)
            Initialize();

        if (string.IsNullOrEmpty(skillID))
            return null;

        lookup.TryGetValue(
            skillID,
            out MonsterSkillData skill
        );

        return skill;
    }

    public string GetSkillID(MonsterSkillData skill)
    {
        if (skill == null)
            return "";

        if (GetSkill(skill.skillID) != skill)
        {
            throw new Exception(
                "Skill not registered correctly: " +
                skill.name
            );
        }

        return skill.skillID;
    }
}