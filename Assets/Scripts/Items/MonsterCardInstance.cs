using System;
using UnityEngine;

[Serializable]
public class MonsterCardInstance
{
    public string uniqueID;

    public MonsterData monsterData;

    public int level;

    public float maxHealth;
    public float attack;
    public float defense;

    public float speed;
    public float criticalChance;

    public int stars = 1;

    public MonsterCardInstance(
        MonsterData data,
        int monsterLevel,
        float hp,
        float atk,
        float def)
    {
        uniqueID = Guid.NewGuid().ToString();

        monsterData = data;

        level = monsterLevel;

        maxHealth = hp;
        attack = atk;
        defense = def;

        speed = data.speed;
        criticalChance = data.criticalChance;
    }
}