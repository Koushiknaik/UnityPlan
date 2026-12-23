using UnityEngine;

public enum SkillHealScale
{
    TargetMaxHealthPercent,
    CasterAttackPercent,
    Flat,
    CasterMaxHealthPercent
}

[CreateAssetMenu(menuName = "Game/Skills/Effect/Heal", fileName = "HealEffect")]
public sealed class HealSkillEffectData : SkillEffectData
{
    public SkillHealScale scale = SkillHealScale.TargetMaxHealthPercent;
    [Min(0f)] public float baseAmount = 20f;
    [Min(0f)] public float amountPerLevel = 5f;
    [Range(0f, 100f)] public float autoHealThresholdPercent = 50f;
}
