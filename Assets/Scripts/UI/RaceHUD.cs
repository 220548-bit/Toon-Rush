using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class RaceHUD : MonoBehaviour
{
    [Header("RaceManager relay (optional)")]
    [Tooltip("If true, RaceManager drives this instance for countdown/timer only; values are broadcast to all player HUDs via EventBus. No Canvas / tracked player.")]
    [SerializeField] private bool _raceManagerBroadcastRelay;

    [SerializeField] private TMP_Text _countdownText;
    [SerializeField] private TMP_Text _timerText;
    [SerializeField] private TMP_Text _progressText;
    [SerializeField] private TMP_Text _checkpointText;
    [SerializeField] private TMP_Text _speedText;
    [SerializeField] private TMP_Text _positionText;
    [SerializeField] private GameObject _countdownRoot;

    [Header("Loot pickup toast (optional)")]
    [Tooltip("Shows power-up name for a few seconds after opening a loot box.")]
    [SerializeField] private TMP_Text _lootPickupToastText;

    [SerializeField] private GameObject _lootPickupToastRoot;

    [SerializeField] private float _lootToastVisibleSeconds = 2.75f;

    [Header("Canvas (per-player HUD)")]
    [Tooltip("Sort order for Screen Space — Camera HUDs. High values can draw behind world geometry depending on camera / URP setup.")]
    [SerializeField]
    private int _screenSpaceCameraSortOrder = 1;

    private PlayerController _trackedPlayer;
    private Rigidbody _trackedBody;
    private Canvas _canvas;
    private CheckpointSystem _checkpointSystem;
    private Coroutine _lootToastRoutine;
    private Coroutine _postGoCountdownHideRoutine;
    private float _progressPollTimer;
    private const float ProgressPollInterval = 0.5f;

    private static readonly HashSet<RaceHUD> TrackedHudInstances = new HashSet<RaceHUD>();

    /// <summary>Used so per-player HUDs wired after countdown starts still show the latest number.</summary>
    private static bool _stickyCountdownCaptured;

    private static string _stickyCountdownText = string.Empty;
    private static bool _stickyCountdownVisible;

    /// <summary>Fullscreen RaceManager relay HUD is driving 3–2–1-GO; per-player canvases skip drawing it.</summary>
    private static bool s_relayHudOwnsFullscreenCountdown;

    /// <summary>True when serialized Results pre-race countdown TMP exists (solo/online/couch).</summary>
    private static bool s_resultsUiPreRaceOverlayConfigured;

    /// <summary>Reserved by <see cref="ResultsUI"/> so relay HUD disables and duplicates are skipped.</summary>
    public static void NotifyResultsUiPreRaceOverlayConfigured(bool configured)
    {
        s_resultsUiPreRaceOverlayConfigured = configured;
    }

    /// <summary>Couch overlay, fullscreen relay countdown, or Results pre-race panel owns countdown.</summary>
    private static bool SkipPerPlayerCountdownPanelsDueToSharedSource()
    {
        if (UseSharedCenterCountdown())
        {
            return true;
        }

        return s_relayHudOwnsFullscreenCountdown || s_resultsUiPreRaceOverlayConfigured;
    }

    public static void PublishStickyOnlineCountdownSnapshot(string text, bool visible)
    {
        _stickyCountdownCaptured = true;
        _stickyCountdownText = text ?? string.Empty;
        _stickyCountdownVisible = visible;
    }

    public static void ClearStickyOnlineCountdownSnapshot()
    {
        _stickyCountdownCaptured = false;
        _stickyCountdownText = string.Empty;
        _stickyCountdownVisible = false;
    }

    /// <summary>
    /// True when this instance is the <see cref="RaceManager"/> broadcast relay (fires shared EventBus events only;
    /// not wired to any individual player). Used by <see cref="LocalMultiplayerDirector"/> to skip relay HUDs
    /// when searching for a suitable per-player template.
    /// </summary>
    public bool IsRelay => _raceManagerBroadcastRelay;

    /// <summary>
    /// Couch split: per-slot HUD skips countdown (handled by overlay). Otherwise: fullscreen relay HUD when ResultsUI did not reserve the pre-race overlay.
    /// </summary>
    public void ApplyRelayCanvasVisibilityPolicy()
    {
        if (!_raceManagerBroadcastRelay || _canvas == null)
        {
            return;
        }

        bool relayDrawsFullscreenCountdown =
            !UseSharedCenterCountdown() && !s_resultsUiPreRaceOverlayConfigured;
        _canvas.enabled = relayDrawsFullscreenCountdown;
        s_relayHudOwnsFullscreenCountdown = relayDrawsFullscreenCountdown;
    }

    private static bool UseSharedCenterCountdown()
    {
        // Couch split only: suppress per-HUD countdown in favour of ResultsUI overlay.
        // Online always uses each client's own HUD; never treat as "split" via Players.Length alone.
        if (OfflineLocalMatchConfig.CurrentGameMode == OfflineLocalMatchConfig.GameMode.OnlineMultiplayer)
        {
            return false;
        }

        LocalMultiplayerDirector d = LocalMultiplayerDirector.Instance;
        return d != null && d.IsSplitActive;
    }

    private void Awake()
    {
        // Canvas may be on the same GameObject or on a parent (e.g. RaceHUD script
        // placed on a child panel inside the canvas root). Search both directions so
        // we always find it regardless of the prefab's exact hierarchy.
        _canvas = GetComponent<Canvas>()
               ?? GetComponentInParent<Canvas>(true);

        // Relay starts hidden until <see cref="ApplyRelayCanvasVisibilityPolicy"/> (solo/online enable fullscreen; couch split stays off).
        if (_raceManagerBroadcastRelay && _canvas != null)
        {
            _canvas.enabled = false;
        }
    }

    /// <summary>
    /// Call immediately after <c>Instantiate</c> when you have cloned a relay HUD
    /// to use as a per-player display. Clears the relay flag and re-enables the canvas.
    /// </summary>
    public void ConfigureAsPerPlayerHud()
    {
        _raceManagerBroadcastRelay = false;
        if (_canvas != null)
        {
            _canvas.enabled = true;
        }
    }

    /// <summary>
    /// Wires this HUD to a spawned player. Pass <paramref name="hudCamera"/> (the slot’s split camera) so the canvas
    /// renders into that viewport only; otherwise overlays can stack on the full screen.
    /// </summary>
    public void Initialize(PlayerController player, Camera hudCamera = null)
    {
        if (_raceManagerBroadcastRelay)
        {
            return;
        }

        UnregisterTrackedInstance();
        _trackedPlayer = player;
        _trackedBody = player != null ? player.GetComponent<Rigidbody>() : null;

        if (_trackedPlayer != null)
        {
            TrackedHudInstances.Add(this);
        }

        // Re-fetch canvas in case Awake ran before this object was parented under the canvas root.
        if (_canvas == null)
        {
            _canvas = GetComponent<Canvas>() ?? GetComponentInParent<Canvas>(true);
        }

        if (_canvas != null)
        {
            Camera cam = hudCamera != null ? hudCamera : GetComponentInParent<Camera>(true);
            if (cam != null)
            {
                _canvas.renderMode = RenderMode.ScreenSpaceCamera;
                _canvas.worldCamera = cam;
                _canvas.planeDistance = 1f;
                _canvas.overrideSorting = true;
                _canvas.sortingOrder = _screenSpaceCameraSortOrder;

                // Ensure the CanvasScaler uses Scale With Screen Size so the HUD layout
                // adapts correctly whether this is a full-screen, half-screen (2-player),
                // or quarter-screen (4-player) viewport. Match towards height so that
                // horizontal splits (top/bottom) preserve the intended font sizes.
                var scaler = _canvas.GetComponent<UnityEngine.UI.CanvasScaler>();
                if (scaler != null)
                {
                    scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    if (scaler.referenceResolution == Vector2.zero)
                    {
                        scaler.referenceResolution = new Vector2(1920f, 1080f);
                    }
                    scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                    // Match height: keeps top/bottom-anchored elements inside any horizontal
                    // split (full / half / quarter height viewport) at a consistent visual size.
                    scaler.matchWidthOrHeight = 1f;
                }
            }
            else
            {
                Debug.LogWarning(
                    "[RaceHUD] No Camera for this HUD (parent chain has no Camera and hudCamera was null). "
                    + "Screen Space — Camera UI will not map to a split viewport.",
                    this);
            }
        }

        if (_checkpointSystem == null)
        {
            _checkpointSystem = FindFirstObjectByType<CheckpointSystem>();
        }

        if (!_raceManagerBroadcastRelay && _stickyCountdownCaptured)
        {
            ApplyCountdownVisible(_stickyCountdownVisible);
            ApplyCountdownText(_stickyCountdownText);
        }
    }

    private void OnDestroy()
    {
        UnregisterTrackedInstance();

        if (_raceManagerBroadcastRelay)
        {
            s_relayHudOwnsFullscreenCountdown = false;
        }
    }

    private void UnregisterTrackedInstance()
    {
        TrackedHudInstances.Remove(this);
    }

    /// <summary>Disables every per-player race HUD canvas (split / solo). Call before showing full-screen results.</summary>
    public static void SetAllPerPlayerHudCanvasesActive(bool active)
    {
        foreach (RaceHUD hud in TrackedHudInstances)
        {
            if (hud == null || hud._raceManagerBroadcastRelay)
            {
                continue;
            }

            if (hud._canvas != null)
            {
                hud._canvas.enabled = active;
            }
        }
    }

    private void OnEnable()
    {
        EventBus.OnCheckpointProgressUpdated += OnCheckpointProgressUpdated;
        EventBus.OnLootPickupToast += OnLootPickupToast;
        EventBus.OnPlayerAFKWarning += OnPlayerAFKWarning;

        if (!_raceManagerBroadcastRelay)
        {
            EventBus.OnSharedRaceHudCountdownText += ApplyCountdownText;
            EventBus.OnSharedRaceHudCountdownVisible += ApplyCountdownVisible;
            EventBus.OnSharedRaceHudTimerVisible += ApplyTimerVisible;
            EventBus.OnSharedRaceHudRaceTime += ApplyRaceTime;
            EventBus.OnCountdownTick += OnCountdownTick;
            EventBus.OnRaceStarted += OnRaceStarted;
        }
    }

    private void OnDisable()
    {
        EventBus.OnCheckpointProgressUpdated -= OnCheckpointProgressUpdated;
        EventBus.OnLootPickupToast -= OnLootPickupToast;
        EventBus.OnPlayerAFKWarning -= OnPlayerAFKWarning;

        if (!_raceManagerBroadcastRelay)
        {
            EventBus.OnSharedRaceHudCountdownText -= ApplyCountdownText;
            EventBus.OnSharedRaceHudCountdownVisible -= ApplyCountdownVisible;
            EventBus.OnSharedRaceHudTimerVisible -= ApplyTimerVisible;
            EventBus.OnSharedRaceHudRaceTime -= ApplyRaceTime;
            EventBus.OnCountdownTick -= OnCountdownTick;
            EventBus.OnRaceStarted -= OnRaceStarted;
        }

        if (_postGoCountdownHideRoutine != null)
        {
            StopCoroutine(_postGoCountdownHideRoutine);
            _postGoCountdownHideRoutine = null;
        }

        if (_lootToastRoutine != null)
        {
            StopCoroutine(_lootToastRoutine);
            _lootToastRoutine = null;
        }
    }

    private void Update()
    {
        if (_raceManagerBroadcastRelay || _trackedPlayer == null)
        {
            return;
        }

        if (_speedText != null && _trackedBody != null)
        {
            Vector3 v = _trackedBody.velocity;
            v.y = 0f;
            _speedText.text = $"{v.magnitude:F1} m/s";
        }

        _progressPollTimer += Time.deltaTime;
        if (_progressPollTimer < ProgressPollInterval)
        {
            return;
        }

        _progressPollTimer = 0f;
        if (_progressText != null && _checkpointSystem != null)
        {
            float p = _checkpointSystem.GetRaceProgress01ForPlayer(_trackedPlayer);
            _progressText.text = $"{Mathf.RoundToInt(Mathf.Clamp01(p) * 100f)}% track";
        }

        if (_positionText != null && _checkpointSystem != null)
        {
            RaceManager rm = RaceManager.Instance;
            if (rm == null || !rm.TryGetHudStandings(_trackedPlayer, _checkpointSystem, out int place, out int total))
            {
                _positionText.text = string.Empty;
            }
            else if (place <= 0)
            {
                _positionText.text = $"—/{total}";
            }
            else
            {
                _positionText.text = $"{place}/{total}";
            }
        }
    }

    private void OnCountdownTick(int value)
    {
        if (_raceManagerBroadcastRelay)
        {
            return;
        }

        if (SkipPerPlayerCountdownPanelsDueToSharedSource())
        {
            return;
        }

        ApplyCountdownVisible(true);
        if (value >= 1)
        {
            ApplyCountdownText(value.ToString());
        }
        else
        {
            ApplyCountdownText("GO!");
        }
    }

    private void OnRaceStarted()
    {
        if (_raceManagerBroadcastRelay)
        {
            return;
        }

        if (SkipPerPlayerCountdownPanelsDueToSharedSource())
        {
            return;
        }

        if (_postGoCountdownHideRoutine != null)
        {
            StopCoroutine(_postGoCountdownHideRoutine);
        }

        _postGoCountdownHideRoutine = StartCoroutine(HideCountdownAfterPostGoDelay());
    }

    private IEnumerator HideCountdownAfterPostGoDelay()
    {
        yield return new WaitForSeconds(0.6f);
        ApplyCountdownVisible(false);
        _postGoCountdownHideRoutine = null;
    }

    private void OnPlayerAFKWarning(int slotIndex, float secondsRemaining)
    {
        if (_raceManagerBroadcastRelay || _trackedPlayer == null || slotIndex != _trackedPlayer.PlayerSlotIndex)
        {
            return;
        }

        // Reserved for future AFK line on HUD; slot filter is required so only the warned player reacts.
    }

    private void OnLootPickupToast(string message, int playerSlotIndex)
    {
        if (_raceManagerBroadcastRelay || _trackedPlayer == null || playerSlotIndex != _trackedPlayer.PlayerSlotIndex)
        {
            return;
        }

        if (_lootPickupToastText == null)
        {
            return;
        }

        if (_lootToastRoutine != null)
        {
            StopCoroutine(_lootToastRoutine);
        }

        if (_lootPickupToastRoot != null)
        {
            _lootPickupToastRoot.SetActive(true);
        }

        _lootPickupToastText.text = message;
        _lootToastRoutine = StartCoroutine(HideLootToastAfterDelay());
    }

    private IEnumerator HideLootToastAfterDelay()
    {
        yield return new WaitForSeconds(_lootToastVisibleSeconds);
        if (_lootPickupToastText != null)
        {
            _lootPickupToastText.text = string.Empty;
        }

        if (_lootPickupToastRoot != null)
        {
            _lootPickupToastRoot.SetActive(false);
        }

        _lootToastRoutine = null;
    }

    private void OnCheckpointProgressUpdated(int passed, int total)
    {
        if (_raceManagerBroadcastRelay || _checkpointText == null)
        {
            return;
        }

        _checkpointText.text = $"Checkpoints: {passed} / {total}";
    }

    private void ApplyCountdownText(string value)
    {
        if (UseSharedCenterCountdown())
        {
            return;
        }

        if (!_raceManagerBroadcastRelay && SkipPerPlayerCountdownPanelsDueToSharedSource())
        {
            return;
        }

        if (_countdownText != null)
        {
            _countdownText.text = value;
        }
    }

    private void ApplyCountdownVisible(bool visible)
    {
        if (UseSharedCenterCountdown())
        {
            return;
        }

        if (!_raceManagerBroadcastRelay && SkipPerPlayerCountdownPanelsDueToSharedSource())
        {
            return;
        }

        if (_countdownRoot != null)
        {
            _countdownRoot.SetActive(visible);
        }
        else if (_countdownText != null)
        {
            _countdownText.gameObject.SetActive(visible);
        }

        if (!visible)
        {
            ApplyCountdownText(string.Empty);
        }
    }

    private void ApplyTimerVisible(bool visible)
    {
        if (!_raceManagerBroadcastRelay && s_relayHudOwnsFullscreenCountdown)
        {
            return;
        }

        if (_timerText != null)
        {
            _timerText.gameObject.SetActive(visible);
        }
    }

    private void ApplyRaceTime(float seconds)
    {
        if (!_raceManagerBroadcastRelay && s_relayHudOwnsFullscreenCountdown)
        {
            return;
        }

        if (_timerText != null)
        {
            _timerText.text = $"Time: {seconds:F2}s";
        }
    }

    public void SetCountdownText(string value)
    {
        // Apply on relay too: ApplyCountdownText no-ops when couch split uses ResultsUI center countdown.
        ApplyCountdownText(value);

        EventBus.FireSharedRaceHudCountdownText(value);
    }

    public void SetCountdownVisible(bool visible)
    {
        ApplyCountdownVisible(visible);

        EventBus.FireSharedRaceHudCountdownVisible(visible);
    }

    public void SetTimerVisible(bool visible)
    {
        ApplyTimerVisible(visible);

        EventBus.FireSharedRaceHudTimerVisible(visible);
    }

    public void SetRaceTime(float seconds)
    {
        ApplyRaceTime(seconds);

        EventBus.FireSharedRaceHudRaceTime(seconds);
    }
}
