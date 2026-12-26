using UnityEngine;

public enum MonsterSkillType
{
    Active,
    Passive
}

public enum MonsterSkillEffect
{
    Damage,
    Heal,
    Shield,
    Buff,
    Debuff
}

public enum MonsterSkillAttackStyle
{
    Stationary,
    Lunge,
    Projectile,
    Area
}

public enum MonsterSkillTarget
{
    SingleEnemy,
    MultipleEnemies,
    Self,
    SingleAlly,
    AllAllies
}

[CreateAssetMenu(
    fileName = "New Monster Skill",
    menuName = "Game/Monsters/Skill Data")]
public class MonsterSkillData : ScriptableObject
{
    [Header("Skill Information")]

    public string skillID;

    public string skillName;

    public Sprite skillIcon;
    [Header("Automatic Skill AI")]

    public bool allowAutomaticCast = true;

    [Range(0f, 5f)]
    public float autoSkillPriority = 1f;

    public bool autoOnlyDuringCombat = false;

    [Range(0f, 100f)]
    public float autoMaxTargetHealthPercent = 100f;

    [Min(1)]
    public int autoMinimumTargets = 1;

    [Range(0.05f, 1f)]
    public float autoRepeatMultiplier = 0.55f;
    [TextArea(3, 8)]
    public string description;
    [Header("Modular Runtime")]
    public bool useModularRuntime;

    public MonsterSkillAttackStyle RuntimeAttackStyle
    {
        get
        {
            if (useModularRuntime)
            {
                if (deliveryProfile is ProjectileSkillDeliveryData)
                    return MonsterSkillAttackStyle.Projectile;

                if (deliveryProfile is AreaSkillDeliveryData)
                    return MonsterSkillAttackStyle.Area;

                if (deliveryProfile is MovementSkillDeliveryData)
                    return MonsterSkillAttackStyle.Lunge;

                if (deliveryProfile is DirectSkillDeliveryData)
                    return MonsterSkillAttackStyle.Stationary;

                if (deliveryProfile is BeamSkillDeliveryData)
                    return MonsterSkillAttackStyle.Stationary;

                if (deliveryProfile is SummonSkillDeliveryData)
                    return MonsterSkillAttackStyle.Stationary;
            }

            return attackStyle;
        }
    }
    public string RuntimeAnimationName =>
        useModularRuntime && presentationProfile != null
            ? presentationProfile.animationName
            : animationName;

    public float RuntimeCastDuration =>
        useModularRuntime && presentationProfile != null
            ? presentationProfile.castDuration
            : castDuration;

    public float RuntimeImpactProgress =>
        useModularRuntime && presentationProfile != null
            ? presentationProfile.impactProgress
            : impactProgress;
    [Header("Modular Skill Definition (Authoring Preview)")]

    public SkillTargetingData targetingProfile;

    public SkillDeliveryData deliveryProfile;

    public SkillEffectBinding[] effectProfiles =
        new SkillEffectBinding[0];

    public SkillPresentationData presentationProfile;
    public MonsterSkillType skillType =
        MonsterSkillType.Active;

    public MonsterElement element =
        MonsterElement.Neutral;

    [Header("Skill Behavior")]

    public MonsterSkillEffect skillEffect =
        MonsterSkillEffect.Damage;

    public MonsterSkillAttackStyle attackStyle =
        MonsterSkillAttackStyle.Stationary;

    public MonsterSkillTarget targetType =
        MonsterSkillTarget.SingleEnemy;

    [Header("Combat Settings")]

    [Min(0f)]
    public float attackRange = 2f;

    [Min(0f)]
    public float cooldown = 3f;

    [Min(0f)]
    public float areaRadius = 2f;

    [Header("Skill Power")]

    [Min(0f)]
    public float basePowerPercent = 100f;

    [Min(0f)]
    public float powerIncreasePerLevel = 10f;

    [Header("Skill Level")]

    [Min(1)]
    public int maxSkillLevel = 5;

    [Header("Animation Settings")]

    public string animationName;

    [Range(0.05f, 0.95f)]
    public float impactProgress = 0.5f;
    [Min(0.1f)]
    public float castDuration = 0.8f;
    [Header("Movement Settings")]

    [Min(0f)]
    public float lungeDistance = 2f;

    [Min(0f)]
    public float lungeStopDistance = 0.65f;

    [Header("Visual Effects")]

    public GameObject skillVFX;

    public GameObject projectilePrefab;

    [Min(0f)]
    public float projectileSpeed = 8f;
    [Header("Projectile Settings")]

    [Min(0.1f)]
    public float projectileTravelDistance = 6f;
    [Header("Healing Settings")]

    [Range(0f, 100f)]
    public float healBasePercent = 20f;

    [Min(0f)]
    public float healPercentPerLevel = 5f;

    [Range(0f, 100f)]
    public float autoHealThresholdPercent = 50f;
    [Header("Projectile Hit Effect")]

    public GameObject hitVFX;

    [Min(0.1f)]
    public float hitEffectDuration = 0.6f;
    [Header("Effect Duration")]

    [Min(0f)]
    public float effectDuration = 3f;

    [Header("Upgrade Settings")]

    [Min(0)]
    public int baseUpgradeCost = 1000;

    public float GetSkillPower(int skillLevel)
    {
        int level = Mathf.Clamp(
            skillLevel,
            1,
            Mathf.Max(1, maxSkillLevel)
        );

        return basePowerPercent +
            (level - 1) * powerIncreasePerLevel;
    }

    public int GetUpgradeCost(int skillLevel)
    {
        if (skillLevel < 1 ||
            skillLevel >= maxSkillLevel)
            return 0;

        return baseUpgradeCost * skillLevel;
    }


}