using UnityEngine;

public enum SkillMovementPattern
{
    LungeReturn,
    Charge,
    DashThrough,
    Leap,
    Teleport
}

[CreateAssetMenu(menuName = "Game/Skills/Delivery/Movement",
    fileName = "MovementDelivery")]
public sealed class MovementSkillDeliveryData : SkillDeliveryData
{
    public override SkillDeliveryKind Kind => SkillDeliveryKind.Movement;

    public SkillMovementPattern pattern = SkillMovementPattern.LungeReturn;
    [Min(0f)] public float distance = 2f;
    [Min(0f)] public float stopDistance = 0.65f;
    [Min(0f)] public float hitRadius = 0.3f;
    [Min(0f)] public float leapHeight = 1f;
    public bool stopOnObstacles = true;
    [Header("World Collision")]
    public LayerMask obstacleLayers;
}
