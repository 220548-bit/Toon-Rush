using System;
using UnityEngine;

/// <summary>One weighted row in <see cref="LootBoxTable"/>.</summary>
[Serializable]
public class LootBoxEntry
{
    public PowerUpKind Kind = PowerUpKind.SpeedBoost;

    [Min(0.01f)] public float Weight = 1f;

    [Tooltip("Duration for timed effects (speed, slow, freeze on others).")]
    public float DurationSeconds = 3f;

    [Tooltip("Speed multiplier (>=1) for SpeedBoost; slow multiplier (<=1) for SlowNearby; extra upward impulse for BigJump.")]
    public float ValueA = 1.5f;

    [Tooltip("Radius for FreezeNearby / SlowNearby.")]
    public float Radius = 8f;
}
