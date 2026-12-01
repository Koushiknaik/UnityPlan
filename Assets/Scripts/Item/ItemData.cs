using UnityEngine;

[CreateAssetMenu(fileName = "New Item", menuName = "Game/Items/Item Data")]
public class ItemData : ScriptableObject
{
    [Header("Item Information")]
    public string itemName;
    [TextArea] public string description;
    public Sprite icon;

    [Header("Item Settings")]
    public bool stackable = true;
    public int maxStack = 99;

    [Header("Item Type")]
    public ItemType itemType;

}

public enum ItemType
{
    Consumable,
    Material,
    MonsterCard,
    QuestItem,
    Equipment
}