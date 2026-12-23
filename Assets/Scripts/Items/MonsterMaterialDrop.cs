using System;
using UnityEngine;

[Serializable]
public class MonsterMaterialDrop
{
    public ItemData materialItem;

    [Range(0f, 100f)]
    public float dropChance = 100f;

    [Min(1)]
    public int minQuantity = 1;

    [Min(1)]
    public int maxQuantity = 1;
}