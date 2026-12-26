using UnityEngine;

public enum SkillProjectileTrajectory
{
    Straight,
    Homing,
    Arc,
    Returning
}

public enum SkillProjectileHitPolicy
{
    StopOnFirstHit,
    Pierce,
    Ricochet,
    Chain
}

[CreateAssetMenu(menuName = "Game/Skills/Delivery/Projectile",
    fileName = "ProjectileDelivery")]
public sealed class ProjectileSkillDeliveryData : SkillDeliveryData
{
    public override SkillDeliveryKind Kind => SkillDeliveryKind.Projectile;

    [Header("World Collision")]
    public LayerMask obstacleLayers;

    public bool rotateTowardsDirection;
    [Tooltip("Use for artwork drawn along local +X. Unchecked sprites point up.")]
    public bool spriteFacesRight;
    [Header("Projectile")]
    public GameObject projectilePrefab;
    [Min(0.01f)] public float speed = 8f;
    [Min(0.1f)] public float travelDistance = 6f;

    [Tooltip("Zero uses the projectile prefab's legacy collider. A positive value is a world-space sweep radius.")]
    [Min(0f)] public float hitRadius = 0f;
    public Vector2 spawnOffset;

    [Header("Trajectory")]
    public SkillProjectileTrajectory trajectory = SkillProjectileTrajectory.Straight;

    [Tooltip("Used by Homing, in degrees per second.")]
    [Min(0f)] public float turnSpeed = 360f;
    [Tooltip("Used by Arc, in world units.")]
    [Min(0f)] public float arcHeight = 1f;
    [Tooltip("Used by Returning, relative to outbound speed.")]
    [Min(0.01f)] public float returnSpeedMultiplier = 1f;

    [Header("Multiple projectiles")]
    [Min(1)] public int projectileCount = 1;
    [Range(0f, 360f)] public float spreadAngle = 0f;

    [Header("Collision")]
    public SkillProjectileHitPolicy hitPolicy = SkillProjectileHitPolicy.StopOnFirstHit;
    public bool stopOnObstacles = true;

    [Tooltip("Zero means unlimited distinct targets. StopOnFirstHit always terminates at the first valid hit.")]
    [Min(0)] public int maxDistinctTargets = 1;
    [Min(1)] public int maxHitsPerTarget = 1;
    [Min(0f)] public float perTargetHitInterval = 0.25f;

    [Header("Chain / Ricochet")]
    [Min(0)] public int maxRedirects = 2;
    [Min(0f)] public float redirectRange = 3f;

    // Explosions are composed as effects on Impact or Expire, with
    // recipient EnemiesAroundEvent / AlliesAroundEvent and an effect radius.
}
