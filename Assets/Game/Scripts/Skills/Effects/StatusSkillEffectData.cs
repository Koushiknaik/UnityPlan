using UnityEngine;

public enum SkillStatusKind
{
    Attack,
    Defense,
    MoveSpeed,
    AttackSpeed,
    CriticalChance,
    HealingReceived,
    Shield,
    DamageReduction,
    Invulnerability,
    Poison,
    Burn,
    Regeneration,
    Stun,
    Root,
    Silence,
    Knockback,
    Pull,
    Taunt,
    Cleanse
}

public enum SkillStatusStackRule
{
    RefreshDuration,
    Replace,
    Stack,
    IgnoreIfActive
}

[CreateAssetMenu(menuName = "Game/Skills/Effect/Status", fileName = "StatusEffect")]
public sealed class StatusSkillEffectData : SkillEffectData
{
    [Tooltip("Same status ID shares a stacking rule on the same target.")]
    public string statusID;
    public SkillStatusKind kind = SkillStatusKind.Attack;

    [Tooltip("Signed percentage for stat modifiers; HP for shields and per-tick HP effects; world units for knockback/pull. Not used by binary states.")]
    public float magnitude = 20f;
    public float magnitudePerLevel = 5f;

    [Min(0f)] public float duration = 5f;
    [Min(0.05f)] public float tickInterval = 1f;
    public SkillStatusStackRule stackRule = SkillStatusStackRule.RefreshDuration;
    [Min(1)] public int maxStacks = 1;

    public Sprite statusIcon;
    public GameObject persistentVFX;
}
