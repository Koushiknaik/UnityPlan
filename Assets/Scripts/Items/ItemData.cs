using UnityEngine;

[CreateAssetMenu(fileName = "New Item", menuName = "Game/Items/Item Data")]
public class ItemData : ScriptableObject
{
    [Header("Item Information")]
    public string itemName;
    [TextArea] public string description;
    public Sprite icon;
    public string itemID;
    [Header("Item Settings")]
    public bool stackable = true;
    public int maxStack = 99;

    [Header("Ground Pickup")]
    public GameObject groundPickupPrefab;
    [Header("Monster Reconstruction")]
    public MonsterData monsterData;

    [Min(1f)]
    public float reconstructionTime = 120f;


    [Header("Recovery Settings")]
    public RecoveryType recoveryType = RecoveryType.None;

    public RecoveryTarget recoveryTarget =
        RecoveryTarget.PlayerAndMonster;

    [Range(0f, 100f)]
    public float recoveryPercent = 20f;

    [Header("Item Type")]
    public ItemType itemType;

    [Header("Item Permissions")]
    public bool canUse = false;
    public bool canDiscard = true;


    [Header("Item Rarity")]
    public ItemRarity rarity = ItemRarity.Common;


}


public enum ItemType
{
    Consumable,
    Material,
    MonsterCard,
    QuestItem,
    Equipment
}


public enum RecoveryType
{
    None,
    Health,
    Stamina
}

public enum RecoveryTarget
{
    PlayerOnly,
    MonsterOnly,
    PlayerAndMonster
}
public enum ItemRarity
{
    Common,
    Uncommon,
    Rare,
    Epic,
    Legendary,
    Mythical
}