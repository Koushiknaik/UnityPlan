using UnityEngine;

public enum SkillAimMode
{
    Self,
    Actor,
    Owner,
    GroundPoint,
    Direction
}

public enum SkillTargetTeam
{
    Enemies,
    Allies,
    SelfOnly,
    AllLiving
}

public enum SkillTargetPriority
{
    CurrentTarget,
    Nearest,
    LowestHealthPercent,
    HighestHealthPercent,
    HighestAttack,
    LowestAttack,
    Random
}

[CreateAssetMenu(menuName = "Game/Skills/Targeting Profile",
    fileName = "TargetingProfile")]
public sealed class SkillTargetingData : ScriptableObject
{
    [Header("Aim and valid recipients")]
    public SkillAimMode aimMode = SkillAimMode.Actor;
    public SkillTargetTeam targetTeam = SkillTargetTeam.Enemies;
    public SkillTargetPriority priority = SkillTargetPriority.CurrentTarget;

    [Min(0f)] public float castRange = 2f;
    public bool requiresLineOfSight = true;
    public bool includeCaster = false;

    [Tooltip("Allow a manual cast with no actor selected, using the facing direction or caster position.")]
    public bool allowCastWithoutTarget = true;
}
