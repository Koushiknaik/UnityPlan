using System;
using UnityEngine;

[Serializable]
public class MonsterSkillUnlock
{
    public MonsterSkillData skillData;

    [Min(1)]
    public int requiredMonsterLevel = 1;
}