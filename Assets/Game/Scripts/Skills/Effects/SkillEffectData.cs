using System;
using UnityEngine;

public enum SkillEffectTrigger
{
    Cast,
    Hit,
    Impact,
    Tick,
    Expire,
    Return,
    Enter,
    Exit
}

public enum SkillEffectRecipient
{
    DeliveryTarget,
    Caster,
    SelectedTarget,
    EnemiesAroundEvent,
    AlliesAroundEvent,
    EnemiesAroundCaster,
    AlliesAroundCaster
}

// Effect assets contain effect-specific numbers. Bindings determine when
// and where those effects apply, so one delivery can invoke many effects.
public abstract class SkillEffectData : ScriptableObject
{
}

[Serializable]
public sealed class SkillEffectBinding
{
    public SkillEffectData effect;
    public SkillEffectTrigger trigger = SkillEffectTrigger.Hit;
    public SkillEffectRecipient recipient = SkillEffectRecipient.DeliveryTarget;

    [Tooltip("Used only for the AroundEvent and AroundCaster recipients.")]
    [Min(0f)] public float radius = 2f;
    [Tooltip("Used when an area recipient includes the caster's team.")]
    public bool includeCaster = true;
}
