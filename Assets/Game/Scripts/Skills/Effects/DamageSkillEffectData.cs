using UnityEngine;

public enum SkillDamageScale
{
    CasterAttackPercent,
    Flat,
    TargetMaxHealthPercent
}

[CreateAssetMenu(menuName = "Game/Skills/Effect/Damage", fileName = "DamageEffect")]
public sealed class DamageSkillEffectData : SkillEffectData
{
    public SkillDamageScale scale = SkillDamageScale.CasterAttackPercent;
    [Min(0f)] public float baseAmount = 100f;
    [Min(0f)] public float amountPerLevel = 10f;
    public bool useSkillElement = true;
    public MonsterElement element = MonsterElement.Neutral;
    public bool canCrit = true;
    public bool ignoreDefense = false;
}
