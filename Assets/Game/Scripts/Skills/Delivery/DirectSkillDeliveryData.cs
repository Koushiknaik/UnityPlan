using UnityEngine;

[CreateAssetMenu(menuName = "Game/Skills/Delivery/Direct",
    fileName = "DirectDelivery")]
public sealed class DirectSkillDeliveryData : SkillDeliveryData
{
    public override SkillDeliveryKind Kind => SkillDeliveryKind.Direct;
}
