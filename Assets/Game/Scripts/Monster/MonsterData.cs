using UnityEngine;

[CreateAssetMenu(
    fileName = "New Monster",
    menuName = "Game/Monsters/Monster Data")]
public class MonsterData : ScriptableObject
{
    [Header("Monster Rarity")]
    public MonsterRarity rarity = MonsterRarity.Common;

    [Header("Defense")]
    [Min(0f)]
    public float defense = 5f;

    [Header("Monster Information")]
    public string monsterID;
    public string monsterName;
    [TextArea] public string description;
    public Sprite icon;
    public GameObject monsterPrefab;

    [Header("Monster Stats")]
    public int monsterLevel = 1;
    public float maxHealth = 100f;
    public float damage = 10f;

    [Header("Movement")]
    public float walkSpeed = 1.2f;
    public float runSpeed = 3.5f;
    public float moveSpeed = 2f;
    public float detectionRange = 5f;
    public float attackRange = 1f;

    [Header("Combat")]
    [Tooltip("Extra recovery after attack animation finishes.")]
    [Min(0f)]
    public float attackCooldown = 0f;

    [Range(0.05f, 0.95f)]
    public float attackImpactProgress = 0.5f;

    [Range(0f, 0.4f)]
    public float attackPreparationProgress = 0.2f;

    [Min(0f)]
    public float lungeStopDistance = 0.65f;

    [Header("Attack Style")]
    public MonsterAttackStyle attackStyle =
        MonsterAttackStyle.Stationary;

    [Header("Lunge Settings")]
    public float lungeDistance = 2f;

    [Header("Patrol")]
    public float patrolRadius = 3f;
    public float patrolWaitTime = 2f;

    [Header("Monster Card Drop")]
    public GameObject monsterCardPrefab;
    public ItemData monsterCardItem;

    [Header("Card Expiration Settings")]

    [Tooltip("Total card lifetime in real-world seconds.")]
    [Min(1f)]
    public float cardLifetime = 600f;
    [Header("Material Drop Table")]

    public MonsterMaterialDrop[] materialDropTable =
    new MonsterMaterialDrop[0];
    [Header("Monster Display")]
    public Sprite displaySprite;

    [Header("Monster Display Background")]
    public Sprite displayBackground;
    [Header("Monster Classification")]
    public MonsterElement element = MonsterElement.Neutral;
    public string monsterType = "Beast";
    public string growthRank = "C";

    [Header("Additional Stats")]
    public float speed = 10f;

    [Range(0f, 100f)]
    public float criticalChance = 5f;
    [Min(100f)]
    public float criticalDamage = 150f;

    [Header("Level Information")]
    public int maxLevel = 20;
    public int requiredExperience = 100;

    [Header("Skill Information")]
    [TextArea(3, 6)]
    public string skillDescription;

    [Header("Monster Skill System")]

    public MonsterSkillUnlock[] learnableSkills =
    new MonsterSkillUnlock[0];
    [Header("Companion Settings")]
    public GameObject companionPrefab;
    [Header("Monster Evolution")]

    public MonsterEvolutionData[] evolutionPaths =
    new MonsterEvolutionData[0];

    public bool CanReturnCard(ItemData card)
    {
        if (card == null || card.itemType != ItemType.MonsterCard || card.monsterData == null)
            return false;

        MonsterData source = card.monsterData;
        if (source == this)
            return true;

        // A branch can return its base form's card only through a declared evolution.
        if (source.monsterCardItem != card || source.evolutionPaths == null)
            return false;

        foreach (MonsterEvolutionData path in source.evolutionPaths)
        {
            if (path != null && path.originalMonster == source && path.evolvedMonster == this)
                return true;
        }

        return false;
    }

    [Header("Wild Monster Level Scaling")]
    [Min(0f)]
    public float wildStatGrowthPercent = 10f;

    public int ClampWildLevel(int level)
    {
        if (level <= 0)
            level = monsterLevel;

        return Mathf.Clamp(
            level,
            1,
            Mathf.Max(1, maxLevel)
        );
    }

    public void GetWildLevelRange(
        int minimumLevel,
        int maximumLevel,
        out int minimum,
        out int maximum)
    {
        minimum = ClampWildLevel(minimumLevel);

        maximum = Mathf.Max(
            minimum,
            ClampWildLevel(maximumLevel)
        );
    }

    public MonsterData CreateWildLevelData(int level)
    {
        level = ClampWildLevel(level);

        if (level == monsterLevel)
            return this;

        float multiplier = Mathf.Pow(
            1f + wildStatGrowthPercent / 100f,
            level - Mathf.Max(1, monsterLevel)
        );

        MonsterData runtimeData = Instantiate(this);

        runtimeData.hideFlags = HideFlags.DontSave;

        runtimeData.monsterLevel = level;

        runtimeData.maxHealth =
            Mathf.Max(1f, maxHealth * multiplier);

        runtimeData.damage =
            damage * multiplier;

        runtimeData.defense =
            defense * multiplier;

        return runtimeData;
    }
}

public enum MonsterAttackStyle
{
    Stationary,
    Lunge,
    Projectile
}

public enum MonsterRarity
{
    Common,
    Uncommon,
    Rare,
    Epic,
    Legendary,
    Mythical
}

public enum MonsterElement
{
    Neutral,
    Fire,
    Water,
    Earth,
    Lightning,
    Light,
    Dark
}
