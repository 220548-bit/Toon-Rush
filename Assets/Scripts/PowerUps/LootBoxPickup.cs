using UnityEngine;

/// <summary>
/// Trigger pickup: rolls <see cref="LootBoxTable"/> and applies to the collecting player (and nearby for some kinds).
/// </summary>
[RequireComponent(typeof(Collider))]
public class LootBoxPickup : MonoBehaviour
{
    [SerializeField] private LootBoxTable _table;

    [SerializeField] private bool _consumeOnPickup = true;

    [Tooltip("Mesh / loot prop parent to hide once collected. If unset, all Renderers under this pickup are disabled.")]
    [SerializeField] private Transform _visualRootToHideAfterPickup;

    [Tooltip("Log why pickups fire or skip (turn off when stable).")]
    [SerializeField] private bool _debugLogs = false;

    private bool _used;

    private void Log(string msg)
    {
        if (_debugLogs)
        {
            Debug.Log($"[LootBox:{name}] {msg}", this);
        }
    }

    private void LogWarn(string msg)
    {
        if (_debugLogs)
        {
            Debug.LogWarning($"[LootBox:{name}] {msg}", this);
        }
    }

    private void Awake()
    {
        Collider c = GetComponent<Collider>();
        if (c != null && !c.isTrigger && _debugLogs)
        {
            LogWarn("Collider is NOT a trigger — turn on Is Trigger or loot will never fire.");
        }
    }

    private void Reset()
    {
        var c = GetComponent<Collider>();
        c.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_debugLogs)
        {
            Debug.Log($"[LootBox:{name}] OnTriggerEnter from '{other.name}' (layer={LayerMask.LayerToName(other.gameObject.layer)})", this);
        }

        if (_used)
        {
            Log("Skip: already used (Consume On Pickup).");
            return;
        }

        if (_table == null)
        {
            LogWarn("Skip: Loot Table is not assigned on this component.");
            return;
        }

        PlayerController pc = other.GetComponentInParent<PlayerController>();
        if (pc == null)
        {
            Log($"Skip: no PlayerController on '{other.name}' or its parents.");
            return;
        }

        if (!pc.InputEnabled)
        {
            LogWarn($"Skip: player '{pc.name}' has InputEnabled=false (e.g. during countdown or results).");
            return;
        }

        if (!_table.TryRoll(out LootBoxEntry entry) || entry == null)
        {
            LogWarn($"Skip: TryRoll failed — check Loot Box Table '{_table.name}' has Entries with Weight > 0.");
            return;
        }

        Log($"Applying {entry.Kind} (duration={entry.DurationSeconds}, valueA={entry.ValueA}, radius={entry.Radius}).");
        Apply(pc, entry);
        RaiseLootPresentation(transform.position, pc, entry);
        EventBus.FireLootPickupToast(BuildToastMessage(entry), pc.PlayerSlotIndex);

        if (_consumeOnPickup)
        {
            _used = true;
            var col = GetComponent<Collider>();
            if (col != null)
            {
                col.enabled = false;
            }

            HideLootVisualAfterPickup();
            Log("Pickup consumed; collider disabled.");
        }
    }

    /// <summary>Client-facing audio/VFX hooks for crate open, grant burst, freeze/slow radial cast.</summary>
    private static void RaiseLootPresentation(Vector3 lootWorldPosition, PlayerController collector, LootBoxEntry entry)
    {
        if (collector == null || entry == null)
        {
            return;
        }

        EventBus.FirePresentationCue(
            new PresentationCue(PresentationCueKind.LootBoxOpenedWorld, lootWorldPosition, null, 0, entry.Kind));

        switch (entry.Kind)
        {
            case PowerUpKind.SpeedBoost:
            case PowerUpKind.BigJump:
                EventBus.FirePresentationCue(
                    new PresentationCue(PresentationCueKind.PowerUpBuffGrantedSelf, collector.FeetWorldPosition, collector.transform, 0, entry.Kind));
                break;
            case PowerUpKind.FreezeNearby:
            case PowerUpKind.SlowNearby:
                EventBus.FirePresentationCue(new PresentationCue(
                    PresentationCueKind.PowerUpAreaCastWorld,
                    collector.FeetWorldPosition,
                    null,
                    0,
                    entry.Kind));
                break;
        }
    }

    private void HideLootVisualAfterPickup()
    {
        if (_visualRootToHideAfterPickup != null)
        {
            _visualRootToHideAfterPickup.gameObject.SetActive(false);
            return;
        }

        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            if (r != null)
            {
                r.enabled = false;
            }
        }
    }

    public static string BuildToastMessage(LootBoxEntry entry)
    {
        if (entry == null)
        {
            return string.Empty;
        }

        switch (entry.Kind)
        {
            case PowerUpKind.SpeedBoost:
                return $"Loot: Speed boost\n×{entry.ValueA:F1} for {entry.DurationSeconds:F1}s";
            case PowerUpKind.BigJump:
                return $"Loot: Big jump\n+{entry.ValueA:F0} next jump";
            case PowerUpKind.FreezeNearby:
                return $"Loot: Freeze blast\nRivals within {entry.Radius:F0}m for {entry.DurationSeconds:F1}s";
            case PowerUpKind.SlowNearby:
                return $"Loot: Slow wave\nRivals within {entry.Radius:F0}m ({entry.ValueA:P0} speed) for {entry.DurationSeconds:F1}s";
            default:
                return $"Loot: {entry.Kind}";
        }
    }

    public static void Apply(PlayerController player, LootBoxEntry entry)
    {
        if (player == null || entry == null)
        {
            return;
        }

        PlayerGameplayModifiers mods = player.GetComponent<PlayerGameplayModifiers>();
        if (mods == null)
        {
            Debug.LogWarning($"[LootBox] Apply skipped: no PlayerGameplayModifiers on '{player.name}'.", player);
            return;
        }

        switch (entry.Kind)
        {
            case PowerUpKind.SpeedBoost:
                mods.AddTimedForwardSpeedMultiplier(entry.ValueA, entry.DurationSeconds);
                break;
            case PowerUpKind.BigJump:
                mods.SetNextJumpBonusImpulse(entry.ValueA);
                break;
            case PowerUpKind.FreezeNearby:
                PlayerGameplayModifiers.FreezeOthersInRadius(player.transform.position, entry.Radius, entry.DurationSeconds, player);
                break;
            case PowerUpKind.SlowNearby:
                PlayerGameplayModifiers.SlowOthersInRadius(
                    player.transform.position,
                    entry.Radius,
                    entry.DurationSeconds,
                    Mathf.Clamp(entry.ValueA, 0.05f, 1f),
                    player);
                break;
        }
    }
}
