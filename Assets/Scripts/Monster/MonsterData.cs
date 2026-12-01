using UnityEngine;

[CreateAssetMenu(fileName = "New Monster", menuName = "Game/Monsters/Monster Data")]
public class MonsterData : ScriptableObject
{
    [Header("Monster Information")]
    public string monsterName;
    [TextArea] public string description;
    public Sprite icon;
    public GameObject monsterPrefab;

    [Header("Monster Stats")]
    public int monsterLevel = 1;
    public float maxHealth = 100f;
    public float damage = 10f;

    [Header("Movement")]
    public float moveSpeed = 2f;
    public float detectionRange = 5f;
    public float attackRange = 1f;

    [Header("Combat")]
    public float attackCooldown = 1.5f;

}