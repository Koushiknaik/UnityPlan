using UnityEngine;

[CreateAssetMenu(menuName = "Game/Skills/Delivery/Beam",
    fileName = "BeamDelivery")]
public sealed class BeamSkillDeliveryData : SkillDeliveryData
{
    public override SkillDeliveryKind Kind => SkillDeliveryKind.Beam;

    [Min(0f)] public float range = 5f;
    [Min(0f)] public float width = 0.5f;
    [Min(0.1f)] public float duration = 2f;
    [Min(0.05f)] public float tickInterval = 0.25f;
    public bool trackTarget = true;
    public bool stopOnObstacles = true;
    public bool pierceTargets = true;
    [Header("Beam Visual")]
    public LineRenderer linePrefab;

    [Header("Collision")]
    public LayerMask obstacleLayers;
}
