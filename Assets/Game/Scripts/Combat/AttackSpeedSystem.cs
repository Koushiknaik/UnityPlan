using UnityEngine;

public static class AttackSpeedSystem
{
    public const float ReferenceSpeed = 10f;

    public static float GetMultiplier(float speed)
    {
        return Mathf.Clamp(
            speed / ReferenceSpeed,
            0.5f,
            3f
        );
    }
}