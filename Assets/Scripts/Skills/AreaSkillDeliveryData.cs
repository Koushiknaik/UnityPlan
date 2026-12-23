using UnityEngine;

public enum SkillAreaShape
{
    Circle,
    Cone,
    Line,
    Ring,
    Box
}

public enum SkillAreaOrigin
{
    Caster,
    SelectedTarget,
    GroundPoint
}

public enum SkillAreaActivation
{
    Instant,
    Repeated,
    OnEnter
}

[CreateAssetMenu(menuName = "Game/Skills/Delivery/Area",
    fileName = "AreaDelivery")]
public sealed class AreaSkillDeliveryData : SkillDeliveryData
{
    public override SkillDeliveryKind Kind => SkillDeliveryKind.Area;

    [Header("World Collision")]
    public LayerMask obstacleLayers;
    [Header("Shape")]
    public SkillAreaShape shape = SkillAreaShape.Circle;
    public SkillAreaOrigin origin = SkillAreaOrigin.Caster;
    [Min(0f)] public float radius = 2f;
    [Min(0f)] public float innerRadius = 0f;
    [Range(0f, 360f)] public float coneAngle = 90f;
    [Min(0f)] public float length = 4f;
    [Min(0f)] public float width = 1f;

    [Header("Timing")]
    public SkillAreaActivation activation = SkillAreaActivation.Instant;
    [Min(0f)] public float delay = 0f;
    [Min(0f)] public float duration = 0f;
    [Min(0.05f)] public float tickInterval = 0.5f;
    public bool followOrigin = false;

    [Header("Expansion")]
    public bool expandOverTime = false;
    [Min(0f)] public float startRadius = 0f;

    [Header("Target rules")]
    [Tooltip("Zero means all valid targets.")]
    [Min(0)] public int maxTargets = 0;
    public bool requireClearPath = true;
}
