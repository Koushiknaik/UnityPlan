using UnityEngine;

[CreateAssetMenu(menuName = "Game/Skills/Delivery/Summon",
    fileName = "SummonDelivery")]
public sealed class SummonSkillDeliveryData : SkillDeliveryData
{
    public override SkillDeliveryKind Kind => SkillDeliveryKind.Summon;

    [Tooltip("A temporary entity prefab, not an OwnedMonster or permanent party summon.")]
    public GameObject summonedPrefab;
    [Min(1)] public int count = 1;
    [Min(0f)] public float spawnRadius = 1.5f;
    [Min(0.1f)] public float lifetime = 10f;
    [Header("Summon Behaviour")]

    [Min(0.1f)]
    public float pulseRange = 4f;

    [Min(0.05f)]
    public float pulseInterval = 1f;

    [Header("World Collision")]
    public LayerMask obstacleLayers;
}
