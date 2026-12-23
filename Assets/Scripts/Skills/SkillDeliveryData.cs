using UnityEngine;

public enum SkillDeliveryKind
{
    Direct,
    Projectile,
    Area,
    Movement,
    Beam,
    Summon
}

// Runtime strategies will dispatch by Kind, not by the skill's name.
public abstract class SkillDeliveryData : ScriptableObject
{
    public abstract SkillDeliveryKind Kind { get; }
}
