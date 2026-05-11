using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Stacking movement modifiers for pads, hazards, and loot. Environment volumes register/unregister by instance id.
/// </summary>
[DisallowMultipleComponent]
public class PlayerGameplayModifiers : MonoBehaviour
{
    private readonly Dictionary<int, float> _boostSources = new Dictionary<int, float>(4);
    private readonly Dictionary<int, float> _slowSources = new Dictionary<int, float>(4);

    private float _timedForwardMul = 1f;
    private float _timedForwardMulEndTime;

    private float _timedSlowMul = 1f;
    private float _timedSlowMulEndTime;

    private float _frozenUntilTime;
    private float _nextJumpBonusImpulse;

    public bool IsFrozen => Time.time < _frozenUntilTime;

    public float GetForwardSpeedMultiplier()
    {
        if (IsFrozen)
        {
            return 0f;
        }

        float slow = 1f;
        foreach (float m in _slowSources.Values)
        {
            slow = Mathf.Min(slow, m);
        }

        float boost = 1f;
        foreach (float m in _boostSources.Values)
        {
            boost = Mathf.Max(boost, m);
        }

        float timedBoost = Time.time < _timedForwardMulEndTime ? _timedForwardMul : 1f;
        float timedSlow = Time.time < _timedSlowMulEndTime ? _timedSlowMul : 1f;
        return Mathf.Max(0.01f, slow * boost * timedBoost * timedSlow);
    }

    public void RegisterBoostSource(Component source, float multiplier)
    {
        if (source == null || multiplier < 1f)
        {
            return;
        }

        _boostSources[source.GetInstanceID()] = multiplier;
    }

    public void UnregisterBoostSource(Component source)
    {
        if (source == null)
        {
            return;
        }

        _boostSources.Remove(source.GetInstanceID());
    }

    public void RegisterSlowSource(Component source, float multiplier)
    {
        if (source == null || multiplier > 1f)
        {
            return;
        }

        _slowSources[source.GetInstanceID()] = Mathf.Clamp(multiplier, 0.05f, 1f);
    }

    public void UnregisterSlowSource(Component source)
    {
        if (source == null)
        {
            return;
        }

        _slowSources.Remove(source.GetInstanceID());
    }

    public void AddTimedForwardSpeedMultiplier(float multiplier, float durationSeconds)
    {
        multiplier = Mathf.Max(1f, multiplier);
        float end = Time.time + Mathf.Max(0.01f, durationSeconds);
        if (end > _timedForwardMulEndTime)
        {
            _timedForwardMulEndTime = end;
        }

        _timedForwardMul = Mathf.Max(_timedForwardMul, multiplier);
    }

    public void AddTimedSlowMultiplier(float multiplier, float durationSeconds)
    {
        multiplier = Mathf.Clamp(multiplier, 0.05f, 1f);
        float end = Time.time + Mathf.Max(0.01f, durationSeconds);
        if (end > _timedSlowMulEndTime)
        {
            _timedSlowMulEndTime = end;
        }

        _timedSlowMul = Mathf.Min(_timedSlowMul, multiplier);
    }

    public void SetFrozen(float durationSeconds)
    {
        _frozenUntilTime = Mathf.Max(_frozenUntilTime, Time.time + Mathf.Max(0f, durationSeconds));
    }

    public void SetNextJumpBonusImpulse(float bonusUpward)
    {
        _nextJumpBonusImpulse += Mathf.Max(0f, bonusUpward);
    }

    public float ConsumeNextJumpBonusImpulse()
    {
        float v = _nextJumpBonusImpulse;
        _nextJumpBonusImpulse = 0f;
        return v;
    }

    public void ClearForRespawn()
    {
        _boostSources.Clear();
        _slowSources.Clear();
        _timedForwardMul = 1f;
        _timedForwardMulEndTime = 0f;
        _timedSlowMul = 1f;
        _timedSlowMulEndTime = 0f;
        _frozenUntilTime = 0f;
        _nextJumpBonusImpulse = 0f;
    }

    public static void FreezeOthersInRadius(Vector3 center, float radius, float durationSeconds, PlayerController self)
    {
        float r2 = radius * radius;
        foreach (PlayerController p in EnumerateRegisteredRacePlayers())
        {
            if (p == null || p == self || !p.gameObject.activeInHierarchy)
            {
                continue;
            }

            if ((p.transform.position - center).sqrMagnitude <= r2)
            {
                p.GetComponent<PlayerGameplayModifiers>()?.SetFrozen(durationSeconds);
                FireVictimDebuffCue(p, PowerUpKind.FreezeNearby, durationSeconds);
            }
        }
    }

    public static void SlowOthersInRadius(Vector3 center, float radius, float durationSeconds, float slowMul, PlayerController self)
    {
        float r2 = radius * radius;
        foreach (PlayerController p in EnumerateRegisteredRacePlayers())
        {
            if (p == null || p == self || !p.gameObject.activeInHierarchy)
            {
                continue;
            }

            if ((p.transform.position - center).sqrMagnitude > r2)
            {
                continue;
            }

            p.GetComponent<PlayerGameplayModifiers>()?.AddTimedSlowMultiplier(slowMul, durationSeconds);
            FireVictimDebuffCue(p, PowerUpKind.SlowNearby, durationSeconds);
        }
    }

    private static void FireVictimDebuffCue(PlayerController victim, PowerUpKind kind, float durationSeconds)
    {
        if (victim == null)
        {
            return;
        }

        int durMs = Mathf.RoundToInt(Mathf.Max(0f, durationSeconds) * 1000f);
        EventBus.FirePresentationCue(new PresentationCue(
            PresentationCueKind.PowerUpVictimDebuffWorld,
            victim.FeetWorldPosition,
            victim.transform,
            durMs,
            kind));
    }

    private static IEnumerable<PlayerController> EnumerateRegisteredRacePlayers()
    {
        RaceManager rm = RaceManager.Instance;
        if (rm == null)
        {
            yield break;
        }

        IReadOnlyList<PlayerController> list = rm.GetAllPlayers();
        if (list == null)
        {
            yield break;
        }

        for (int i = 0; i < list.Count; i++)
        {
            PlayerController p = list[i];
            if (p != null)
            {
                yield return p;
            }
        }
    }
}
