using UnityEngine;

/// <summary>
/// Tunable race flow values. Optional on <see cref="RaceManager"/>; when null, inspector defaults on RaceManager are used.
/// </summary>
[CreateAssetMenu(fileName = "RaceSessionSettings", menuName = "Toon Rush/Race Session Settings", order = 0)]
public class RaceSessionSettings : ScriptableObject
{
    [Min(0.05f)] public float CountdownStepSeconds = 1f;
    [Min(0.05f)] public float HudProgressIntervalSeconds = 0.5f;
    [Min(0f)] public float PreCountdownDelaySeconds = 0.25f;
}
