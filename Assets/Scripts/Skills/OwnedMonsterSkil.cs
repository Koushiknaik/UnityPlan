using System;
using UnityEngine;

[Serializable]
public class OwnedMonsterSkill
{
    public MonsterSkillData skillData;

    [Min(1)]
    public int skillLevel = 1;

    public OwnedMonsterSkill(MonsterSkillData data)
    {
        skillData = data;
        skillLevel = 1;
    }

    public bool IsMaxLevel =>
        skillData != null &&
        skillLevel >= skillData.maxSkillLevel;

    public float CurrentPower =>
        skillData != null
        ? skillData.GetSkillPower(skillLevel)
        : 0f;

    public int UpgradeCost =>
        skillData != null
        ? skillData.GetUpgradeCost(skillLevel)
        : 0;
}