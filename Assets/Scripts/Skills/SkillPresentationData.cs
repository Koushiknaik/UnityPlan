using UnityEngine;

[CreateAssetMenu(menuName = "Game/Skills/Presentation Profile",
    fileName = "PresentationProfile")]
public sealed class SkillPresentationData : ScriptableObject
{
    public string animationName;
    [Min(0.1f)] public float castDuration = 0.8f;
    [Range(0.05f, 0.95f)] public float impactProgress = 0.5f;

    public GameObject castVFX;
    [Min(0f)] public float castVFXDuration = 3f;
    public GameObject hitVFX;
    [Min(0.1f)] public float hitVFXDuration = 0.6f;
    public GameObject expireVFX;

    public AudioClip castSound;
    public AudioClip hitSound;
    public AudioClip expireSound;
}
