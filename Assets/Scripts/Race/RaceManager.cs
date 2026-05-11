using System.Collections;
using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using UnityEngine;

public class RaceManager : MonoBehaviour
{
    public static RaceManager Instance { get; private set; }

    private const string RoomPropRaceStartAt = "raceStartAt";

    [Header("References")]
    [SerializeField] private PlayerController _player;

    [Tooltip("Used when LocalMultiplayerDirector split is off, or as fallback spawn for player 0.")]
    [SerializeField] private Transform _playerSpawn;

    [SerializeField] private CheckpointSystem _checkpointSystem;
    [SerializeField] private RaceHUD _raceHud;
    [SerializeField] private ResultsUI _resultsUi;
    [SerializeField] private PlayerFollowCamera _followCamera;

    [Header("Flow")]
    [SerializeField] private float _countdownStepSeconds = 1f;
    [SerializeField] private float _hudProgressInterval = 0.5f;
    [SerializeField] private float _preCountdownDelaySeconds = 0.25f;

    [Tooltip("Wall-clock limit from race start; unfinished racers become DNF when it elapses.")]
    [SerializeField] private float _raceTimeLimit = 180f;

    [Tooltip("Optional: centralize countdown / HUD tick tuning.")]
    [SerializeField] private RaceSessionSettings _sessionSettings;

    private bool _raceActive;
    private bool _finished;
    private float _raceStartTime;
    private float _hudTimer;

    private readonly List<PlayerController> _registeredPlayers = new List<PlayerController>(4);
    private readonly List<RaceResultEntry> _results = new List<RaceResultEntry>(8);

    private readonly bool[] _raceParticipantSlot = new bool[4];
    private readonly bool[] _slotStillRacing = new bool[4];
    private readonly PlayerController[] _playerBySlot = new PlayerController[4];

    private int _nextPlacement = 1;
    private Coroutine _inactivityRoutine;
    private Coroutine _timeLimitRoutine;
    private readonly bool[] _afkWarningInProgress = new bool[4];

    /// <summary>Latch set when online coordinator broadcasts countdown tick 0 (race GO).</summary>
    private volatile bool _onlineRaceGoLatch;

    private bool _onlineCoordinatorEndedRaceWithRpc;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        ApplySessionSettings();
    }

    private void ApplySessionSettings()
    {
        if (_sessionSettings == null)
        {
            return;
        }

        _countdownStepSeconds = _sessionSettings.CountdownStepSeconds;
        _hudProgressInterval = _sessionSettings.HudProgressIntervalSeconds;
        _preCountdownDelaySeconds = _sessionSettings.PreCountdownDelaySeconds;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }

        _registeredPlayers.Clear();
    }

    public void RegisterPlayer(PlayerController player)
    {
        if (player == null || _registeredPlayers.Contains(player))
        {
            return;
        }

        _registeredPlayers.Add(player);
    }

    public IReadOnlyList<PlayerController> GetAllPlayers()
    {
        return _registeredPlayers;
    }

    /// <summary>Lets <see cref="NetworkedRaceCoordinator"/> hook Results rematch without a serialized cross-reference.</summary>
    public ResultsUI GetResultsUiIfAssignedForCoordinator()
    {
        return _resultsUi;
    }

    /// <summary>Online: coordinator already fired race-finished + results; unblocks <see cref="RunCountdownAndRace"/> loop without duplicating local results.</summary>
    public void NotifyOnlineCoordinatorFinishedRaceExternally()
    {
        if (OfflineLocalMatchConfig.CurrentGameMode != OfflineLocalMatchConfig.GameMode.OnlineMultiplayer)
        {
            return;
        }

        _onlineCoordinatorEndedRaceWithRpc = true;
        _finished = true;
    }

    /// <summary>
    /// Invoked from <see cref="NetworkedRaceCoordinator"/> on every client when master broadcasts countdown ticks (3–0).
    /// </summary>
    public void HandleCountdownTickFromCoordinator(int tick)
    {
        if (OfflineLocalMatchConfig.CurrentGameMode != OfflineLocalMatchConfig.GameMode.OnlineMultiplayer)
        {
            return;
        }

        if (tick >= 1)
        {
            string txt = tick.ToString();
            RaceHUD.PublishStickyOnlineCountdownSnapshot(txt, true);
            EventBus.FireCountdownTick(tick);
            EventBus.FirePresentationCue(new PresentationCue(PresentationCueKind.UiCountdownNumber, default, null, tick));
            _raceHud?.SetCountdownText(txt);
            return;
        }

        // tick == 0 : GO — start race clock and movement on all clients together.
        RaceHUD.PublishStickyOnlineCountdownSnapshot("GO!", true);
        EventBus.FireCountdownTick(0);
        EventBus.FirePresentationCue(new PresentationCue(PresentationCueKind.UiCountdownGo));
        _raceHud?.SetCountdownText("GO!");
        _raceStartTime = Time.time;
        _raceActive = true;

        SetAllRaceInputEnabled(true);
        BeginRaceTracking();

        EventBus.FireRaceStarted();
        PlayerController h = HudLeader();
        Vector3 anchor = h != null ? h.transform.position : Vector3.zero;
        EventBus.FirePresentationCue(new PresentationCue(PresentationCueKind.RaceStartedWorld, anchor));

        _onlineRaceGoLatch = true;
    }

    private void RebuildRegisteredPlayers()
    {
        _registeredPlayers.Clear();
        if (OfflineLocalMatchConfig.CurrentGameMode == OfflineLocalMatchConfig.GameMode.OnlineMultiplayer)
        {
            foreach (PlayerController p in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
            {
                if (p != null && p.GetComponent<PhotonView>() != null)
                {
                    RegisterPlayer(p);
                }
            }

            return;
        }

        LocalMultiplayerDirector dir = LocalMultiplayerDirector.Instance;
        if (dir != null && dir.Players != null && dir.Players.Length > 0)
        {
            foreach (PlayerController p in dir.Players)
            {
                if (p != null)
                {
                    RegisterPlayer(p);
                }
            }

            return;
        }

        RegisterPlayer(_player);
    }

    private PlayerController HudLeader()
    {
        LocalMultiplayerDirector dir = LocalMultiplayerDirector.Instance;
        if (dir != null && dir.PrimaryPlayer != null)
        {
            return dir.PrimaryPlayer;
        }

        return _player;
    }

    private bool IsOurRacer(PlayerController player)
    {
        if (player == null)
        {
            return false;
        }

        if (OfflineLocalMatchConfig.CurrentGameMode == OfflineLocalMatchConfig.GameMode.OnlineMultiplayer)
        {
            return _registeredPlayers.Contains(player);
        }

        LocalMultiplayerDirector dir = LocalMultiplayerDirector.Instance;
        if (dir != null && dir.Players != null && dir.Players.Length > 0)
        {
            foreach (PlayerController p in dir.Players)
            {
                if (p == player)
                {
                    return true;
                }
            }

            return false;
        }

        return player == _player;
    }

    private void SetAllRaceInputEnabled(bool enabled)
    {
        if (OfflineLocalMatchConfig.CurrentGameMode == OfflineLocalMatchConfig.GameMode.OnlineMultiplayer)
        {
            foreach (PlayerController p in _registeredPlayers)
            {
                if (p == null)
                {
                    continue;
                }

                PhotonView pv = p.GetComponent<PhotonView>();
                if (pv != null && !pv.IsMine)
                {
                    continue;
                }

                p.InputEnabled = enabled;
            }

            return;
        }

        LocalMultiplayerDirector dir = LocalMultiplayerDirector.Instance;
        if (dir != null && dir.Players != null && dir.Players.Length > 0)
        {
            foreach (PlayerController p in dir.Players)
            {
                if (p != null)
                {
                    p.InputEnabled = enabled;
                }
            }

            return;
        }

        if (_player != null)
        {
            _player.InputEnabled = enabled;
        }
    }

    /// <summary>True between GO and local race finish (before <see cref="GameManager"/> may switch to Results).</summary>
    public bool IsLocalDrivingPhaseActive => _raceActive && !_finished;

    /// <summary>Pause overlay: disables local race input (all couch players or online IsMine racers).</summary>
    public void FreezeLocalDrivingForPause()
    {
        SetAllRaceInputEnabled(false);
    }

    /// <summary>Restores driving input only if the timed race segment is still active (not countdown, not finished).</summary>
    public void RestoreLocalDrivingAfterPause()
    {
        if (!_raceActive || _finished)
        {
            return;
        }

        if (OfflineLocalMatchConfig.CurrentGameMode == OfflineLocalMatchConfig.GameMode.OnlineMultiplayer)
        {
            foreach (PlayerController p in _registeredPlayers)
            {
                if (p == null)
                {
                    continue;
                }

                PhotonView pv = p.GetComponent<PhotonView>();
                if (pv != null && !pv.IsMine)
                {
                    continue;
                }

                int s = Mathf.Clamp(p.PlayerSlotIndex, 0, 3);
                p.InputEnabled = _raceParticipantSlot[s] && _slotStillRacing[s];
            }

            return;
        }

        LocalMultiplayerDirector dir = LocalMultiplayerDirector.Instance;
        if (dir != null && dir.Players != null && dir.Players.Length > 0)
        {
            foreach (PlayerController p in dir.Players)
            {
                if (p == null)
                {
                    continue;
                }

                int s = Mathf.Clamp(p.PlayerSlotIndex, 0, 3);
                p.InputEnabled = _raceParticipantSlot[s] && _slotStillRacing[s];
            }

            return;
        }

        if (_player != null)
        {
            int s = Mathf.Clamp(_player.PlayerSlotIndex, 0, 3);
            _player.InputEnabled = _raceParticipantSlot[s] && _slotStillRacing[s];
        }
    }

    /// <summary>Online: show countdown chrome + sticky snapshot before room sync so late-spawned HUDs inherit visibility.</summary>
    private void PrepareOnlineHudBeforePhotonSyncPhase()
    {
        RaceHUD.ClearStickyOnlineCountdownSnapshot();
        _raceHud?.SetTimerVisible(true);
        RaceHUD.PublishStickyOnlineCountdownSnapshot(string.Empty, true);
        _raceHud?.SetCountdownVisible(true);
        _raceHud?.SetCountdownText(string.Empty);
    }

    /// <summary>Online: every local Photon owner keeps input off until <see cref="HandleCountdownTickFromCoordinator"/> GO.</summary>
    private static void FreezeOnlineLocalActorsBestEffort()
    {
        if (OfflineLocalMatchConfig.CurrentGameMode != OfflineLocalMatchConfig.GameMode.OnlineMultiplayer)
        {
            return;
        }

        foreach (PlayerController p in FindObjectsByType<PlayerController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (p == null)
            {
                continue;
            }

            PhotonView pv = p.GetComponent<PhotonView>();
            if (pv != null && pv.IsMine)
            {
                p.InputEnabled = false;
            }
        }
    }

    private void Start()
    {
        // Add the online race coordinator if we are in a Photon room and one does not
        // already exist. The coordinator uses RaiseEvent (no PhotonView required), so
        // AddComponent is enough — no scene setup is needed.
        if (OfflineLocalMatchConfig.CurrentGameMode == OfflineLocalMatchConfig.GameMode.OnlineMultiplayer
            && NetworkedRaceCoordinator.Instance == null)
        {
            gameObject.AddComponent<NetworkedRaceCoordinator>();
        }

        RebuildRegisteredPlayers();

        if (OfflineLocalMatchConfig.CurrentGameMode != OfflineLocalMatchConfig.GameMode.OnlineMultiplayer)
        {
            LocalMultiplayerDirector dir = LocalMultiplayerDirector.Instance;
            if (dir == null || !dir.IsSplitActive)
            {
                PlayerController followTarget = dir != null && dir.PrimaryPlayer != null ? dir.PrimaryPlayer : _player;
                if (_followCamera != null && followTarget != null)
                {
                    _followCamera.SetTarget(followTarget.transform);
                }
            }
        }

        StartCoroutine(RaceFlowRoutine());
    }

    private void Update()
    {
        PlayerController leader = HudLeader();
        if (!_raceActive || leader == null || _checkpointSystem == null)
        {
            return;
        }

        _hudTimer += Time.deltaTime;
        if (_hudTimer >= _hudProgressInterval)
        {
            _hudTimer = 0f;
            float p = _checkpointSystem.GetRaceProgress01ForPlayer(leader);
            EventBus.FireRaceProgressUpdated(p);
        }
    }

    private IEnumerator RaceFlowRoutine()
    {
        while (true)
        {
            yield return RunCountdownAndRace();
            if (_resultsUi == null)
            {
                Debug.LogError("[RaceManager] Assign ResultsUI for the prototype loop (countdown → finish → restart).");
                yield break;
            }

            yield return WaitForRestart();
        }
    }

    private IEnumerator WaitForNetworkedRacers()
    {
        if (!PhotonNetwork.InRoom)
        {
            yield break;
        }

        for (int warm = 0; warm < 8; warm++)
        {
            yield return null;
        }

        int expected = Mathf.Max(1, PhotonNetwork.PlayerList != null ? PhotonNetwork.PlayerList.Length : 1);
        for (int guard = 0; guard < 600; guard++)
        {
            RebuildRegisteredPlayers();
            FreezeOnlineLocalActorsBestEffort();
            if (_registeredPlayers.Count >= expected)
            {
                yield break;
            }

            yield return null;
        }

        Debug.LogWarning(
            "[RaceManager] Timed out waiting for all Photon racers to register. Have "
            + _registeredPlayers.Count
            + ", expected "
            + expected
            + ".");
    }

    private IEnumerator WaitForRoomRaceStartAtSync()
    {
        if (OfflineLocalMatchConfig.CurrentGameMode != OfflineLocalMatchConfig.GameMode.OnlineMultiplayer)
        {
            yield break;
        }

        if (!PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom == null)
        {
            yield break;
        }

        if (PhotonNetwork.IsMasterClient)
        {
            var ht = new ExitGames.Client.Photon.Hashtable { { RoomPropRaceStartAt, PhotonNetwork.Time + 4.0 } };
            PhotonNetwork.CurrentRoom.SetCustomProperties(ht);
        }

        while (PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null)
        {
            RebuildRegisteredPlayers();
            FreezeOnlineLocalActorsBestEffort();

            ExitGames.Client.Photon.Hashtable props = PhotonNetwork.CurrentRoom.CustomProperties;
            if (props != null
                && props.TryGetValue(RoomPropRaceStartAt, out object raceStartAtObj)
                && raceStartAtObj is double raceStartAt)
            {
                if (PhotonNetwork.Time >= raceStartAt)
                {
                    yield break;
                }
            }

            yield return null;
        }
    }

    private IEnumerator RunCountdownAndRace()
    {
        // Let ResultsUI (and similar) Awake/OnEnable publish overlay config before relay canvas policy runs.
        yield return null;

        bool online = OfflineLocalMatchConfig.CurrentGameMode == OfflineLocalMatchConfig.GameMode.OnlineMultiplayer;

        // Enable RaceManager relay canvas only when couch split overlay or serialized Results TMP is not owning countdown.
        _raceHud?.ApplyRelayCanvasVisibilityPolicy();

        if (online)
        {
            // HUD + inputs before Photon sync waits (players used to roam with no countdown for raceStartAt skew).
            PrepareOnlineHudBeforePhotonSyncPhase();
            FreezeOnlineLocalActorsBestEffort();
            yield return WaitForNetworkedRacers();
            yield return WaitForRoomRaceStartAtSync();
        }

        RebuildRegisteredPlayers();

        _raceHud?.ApplyRelayCanvasVisibilityPolicy();

        _finished = false;
        _raceActive = false;
        ResetPlayerForRace();

        SetAllRaceInputEnabled(false);

        _resultsUi?.Hide();
        _resultsUi?.ResetRematchState();

        RaceHUD.ClearStickyOnlineCountdownSnapshot();

        _raceHud?.SetCountdownVisible(true);
        _raceHud?.SetTimerVisible(true);

        if (online)
        {
            // Per-player canvases instantiate after Photon sync; refresh sticky shell after clearing rematch/remnants.
            RaceHUD.PublishStickyOnlineCountdownSnapshot(string.Empty, true);
        }

        yield return new WaitForSeconds(_preCountdownDelaySeconds);

        if (!online)
        {
            for (int i = 3; i >= 1; i--)
            {
                EventBus.FireCountdownTick(i);
                EventBus.FirePresentationCue(new PresentationCue(PresentationCueKind.UiCountdownNumber, default, null, i));
                _raceHud?.SetCountdownText(i.ToString());
                yield return new WaitForSeconds(_countdownStepSeconds);
            }

            EventBus.FireCountdownTick(0);
            EventBus.FirePresentationCue(new PresentationCue(PresentationCueKind.UiCountdownGo));
            _raceHud?.SetCountdownText("GO!");
            _raceStartTime = Time.time;
            _raceActive = true;

            SetAllRaceInputEnabled(true);

            BeginRaceTracking();

            EventBus.FireRaceStarted();
            PlayerController h2 = HudLeader();
            Vector3 anchor2 = h2 != null ? h2.transform.position : Vector3.zero;
            EventBus.FirePresentationCue(new PresentationCue(PresentationCueKind.RaceStartedWorld, anchor2));
        }
        else
        {
            _onlineRaceGoLatch = false;
            NetworkedRaceCoordinator coord = NetworkedRaceCoordinator.Instance;
            coord?.BeginMasterOnlineCountdownBroadcast(_countdownStepSeconds);

            float safety = (_countdownStepSeconds * 5f) + 10f;
            float waited = 0f;
            while (!_onlineRaceGoLatch && waited < safety)
            {
                waited += Time.deltaTime;
                yield return null;
            }

            if (!_onlineRaceGoLatch)
            {
                Debug.LogWarning("[RaceManager] Online countdown latch never received tick 0.");
            }
        }

        yield return new WaitForSeconds(0.6f);
        _raceHud?.SetCountdownVisible(false);
        RaceHUD.ClearStickyOnlineCountdownSnapshot();

        if (OfflineLocalMatchConfig.CurrentGameMode == OfflineLocalMatchConfig.GameMode.OnlineMultiplayer)
        {
            _inactivityRoutine = StartCoroutine(InactivityWatchRoutine());
        }

        _timeLimitRoutine = StartCoroutine(RaceTimeLimitRoutine());

        while (!_finished)
        {
            if (_raceHud != null && _raceActive)
            {
                _raceHud.SetRaceTime(Time.time - _raceStartTime);
            }

            yield return null;
        }

        StopRaceSideCoroutines();

        _raceActive = false;
        SetAllRaceInputEnabled(false);

        if (_onlineCoordinatorEndedRaceWithRpc)
        {
            _onlineCoordinatorEndedRaceWithRpc = false;
        }
        else
        {
            EventBus.FireRaceFinished();
            PlayerController end = HudLeader();
            Vector3 endAnchor = end != null ? end.transform.position : Vector3.zero;
            EventBus.FirePresentationCue(new PresentationCue(PresentationCueKind.RaceFinishedWorld, endAnchor));

            IReadOnlyList<RaceResultEntry> sorted = BuildSortedResultsCopy();
            EventBus.FireRaceResultsReady(sorted);
            GameManager.Instance?.SetState(GameManager.GameState.Results);
            _resultsUi?.BeginPostRaceRematchListen(sorted);
        }
    }

    private IEnumerator RaceTimeLimitRoutine()
    {
        while (_raceActive && !_finished)
        {
            if (Time.time - _raceStartTime >= _raceTimeLimit)
            {
                ApplyTimeExpiredDnfForRemaining();
                TrySetRaceFinishedIfAllSlotsResolved();
                yield break;
            }

            yield return null;
        }
    }

    private void ApplyTimeExpiredDnfForRemaining()
    {
        if (!HasAnyRaceParticipant())
        {
            _finished = true;
            return;
        }

        float t = Time.time - _raceStartTime;
        for (int s = 0; s < 4; s++)
        {
            if (!_raceParticipantSlot[s] || !_slotStillRacing[s])
            {
                continue;
            }

            PlayerController pc = _playerBySlot[s];
            AppendResultForSlot(s, pc, FinishStatus.DNF, t);
            _slotStillRacing[s] = false;
            if (pc != null)
            {
                pc.InputEnabled = false;
            }
        }
    }

    private IEnumerator InactivityWatchRoutine()
    {
        var anchor = new Vector3[4];
        var anchorValid = new bool[4];
        var lowMotionSeconds = new float[4];

        while (_raceActive && !_finished)
        {
            yield return new WaitForSeconds(10f);

            for (int s = 0; s < 4; s++)
            {
                if (!_raceParticipantSlot[s] || !_slotStillRacing[s] || _afkWarningInProgress[s])
                {
                    continue;
                }

                PlayerController pc = _playerBySlot[s];
                if (pc == null)
                {
                    continue;
                }

                Vector3 cur = pc.transform.position;
                if (!anchorValid[s])
                {
                    anchor[s] = cur;
                    anchorValid[s] = true;
                    lowMotionSeconds[s] = 0f;
                    continue;
                }

                float dist = Vector3.Distance(cur, anchor[s]);
                if (dist < 2f)
                {
                    lowMotionSeconds[s] += 10f;
                }
                else
                {
                    lowMotionSeconds[s] = 0f;
                    anchor[s] = cur;
                }

                if (lowMotionSeconds[s] >= 15f && !_afkWarningInProgress[s])
                {
                    StartCoroutine(AfkWarningAndDisqualifyRoutine(s, pc));
                    lowMotionSeconds[s] = 0f;
                    anchorValid[s] = false;
                }
            }
        }
    }

    private IEnumerator AfkWarningAndDisqualifyRoutine(int slot, PlayerController pc)
    {
        if (_afkWarningInProgress[slot] || pc == null || !_slotStillRacing[slot])
        {
            yield break;
        }

        _afkWarningInProgress[slot] = true;
        Vector3 warnAnchor = pc.transform.position;

        for (int sec = 5; sec >= 1; sec--)
        {
            if (!_raceActive || _finished || !_slotStillRacing[slot])
            {
                _afkWarningInProgress[slot] = false;
                yield break;
            }

            if (Vector3.Distance(pc.transform.position, warnAnchor) > 2f)
            {
                _afkWarningInProgress[slot] = false;
                yield break;
            }

            EventBus.FirePlayerAFKWarning(slot, sec);
            yield return new WaitForSeconds(1f);
        }

        if (!_raceActive || !_slotStillRacing[slot] || pc == null)
        {
            _afkWarningInProgress[slot] = false;
            yield break;
        }

        float t = Time.time - _raceStartTime;
        AppendResultForSlot(slot, pc, FinishStatus.AFK, t);
        _slotStillRacing[slot] = false;
        pc.InputEnabled = false;
        _afkWarningInProgress[slot] = false;
        TrySetRaceFinishedIfAllSlotsResolved();
    }

    private void StopRaceSideCoroutines()
    {
        if (_inactivityRoutine != null)
        {
            StopCoroutine(_inactivityRoutine);
            _inactivityRoutine = null;
        }

        if (_timeLimitRoutine != null)
        {
            StopCoroutine(_timeLimitRoutine);
            _timeLimitRoutine = null;
        }
    }

    private void BeginRaceTracking()
    {
        _results.Clear();
        _nextPlacement = 1;
        for (int i = 0; i < 4; i++)
        {
            _raceParticipantSlot[i] = false;
            _slotStillRacing[i] = false;
            _playerBySlot[i] = null;
            _afkWarningInProgress[i] = false;
        }

        foreach (PlayerController p in _registeredPlayers)
        {
            if (p == null)
            {
                continue;
            }

            int s = Mathf.Clamp(p.PlayerSlotIndex, 0, 3);
            _raceParticipantSlot[s] = true;
            _slotStillRacing[s] = true;
            _playerBySlot[s] = p;
        }

        if (!HasAnyRaceParticipant())
        {
            PlayerController fallback = HudLeader();
            if (fallback != null)
            {
                int s = Mathf.Clamp(fallback.PlayerSlotIndex, 0, 3);
                _raceParticipantSlot[s] = true;
                _slotStillRacing[s] = true;
                _playerBySlot[s] = fallback;
            }
        }
    }

    private bool HasAnyRaceParticipant()
    {
        for (int i = 0; i < 4; i++)
        {
            if (_raceParticipantSlot[i])
            {
                return true;
            }
        }

        return false;
    }

    private void AppendResultForSlot(int slot, PlayerController pc, FinishStatus status, float finishTimeSeconds)
    {
        float distPct;
        if (status == FinishStatus.Finished)
        {
            distPct = 100f;
        }
        else if (_checkpointSystem != null && pc != null)
        {
            distPct = Mathf.Clamp01(_checkpointSystem.GetRaceProgress01ForPlayer(pc)) * 100f;
        }
        else
        {
            distPct = 0f;
        }

        int placement = _nextPlacement++;
        int coins = ComputeCoinsDelta(status, placement);
        var entry = new RaceResultEntry
        {
            slotIndex = slot,
            playerName = $"Player {slot + 1}",
            placement = placement,
            finishTime = finishTimeSeconds,
            distancePercent = distPct,
            status = status,
            coinsDelta = coins
        };
        _results.Add(entry);
    }

    private static int ComputeCoinsDelta(FinishStatus status, int placement)
    {
        switch (status)
        {
            case FinishStatus.Finished:
                return Mathf.Max(0, 130 - placement * 25);
            case FinishStatus.DNF:
                return -25;
            case FinishStatus.AFK:
                return -40;
            case FinishStatus.Disconnected:
                return -15;
            default:
                return 0;
        }
    }

    private IReadOnlyList<RaceResultEntry> BuildSortedResultsCopy()
    {
        var copy = new List<RaceResultEntry>(_results);
        copy.Sort(CompareResultsForDisplay);
        return copy;
    }

    private static int CompareResultsForDisplay(RaceResultEntry a, RaceResultEntry b)
    {
        int sa = StatusSortKey(a.status);
        int sb = StatusSortKey(b.status);
        if (sa != sb)
        {
            return sa.CompareTo(sb);
        }

        return a.placement.CompareTo(b.placement);
    }

    private static int StatusSortKey(FinishStatus s)
    {
        switch (s)
        {
            case FinishStatus.Finished:
                return 0;
            case FinishStatus.DNF:
                return 1;
            case FinishStatus.AFK:
                return 2;
            case FinishStatus.Disconnected:
                return 3;
            default:
                return 9;
        }
    }

    private void TrySetRaceFinishedIfAllSlotsResolved()
    {
        if (!HasAnyRaceParticipant())
        {
            return;
        }

        for (int s = 0; s < 4; s++)
        {
            if (_raceParticipantSlot[s] && _slotStillRacing[s])
            {
                return;
            }
        }

        _finished = true;
    }

    private IEnumerator WaitForRestart()
    {
        // Online: ResultsUI shows a "Main Menu" button; rematch is not supported.
        // Spin here until the scene is unloaded (the Main Menu button calls
        // PhotonNetwork.LeaveRoom + GameManager.SetState(MainMenu)).
        if (OfflineLocalMatchConfig.CurrentGameMode == OfflineLocalMatchConfig.GameMode.OnlineMultiplayer)
        {
            while (true)
            {
                yield return null;
            }
        }

        // Offline: wait for all participating slots to press Forward (rematch polling).
        while (_resultsUi != null && !_resultsUi.AreAllRematchReady())
        {
            yield return null;
        }

        _resultsUi?.ConsumeRematchAndClearReady();
        GameManager.Instance?.SetState(GameManager.GameState.Race);
    }

    public void NotifyPlayerFinished(PlayerController player)
    {
        if (!_raceActive || _finished || !IsOurRacer(player))
        {
            return;
        }

        int s = Mathf.Clamp(player.PlayerSlotIndex, 0, 3);
        if (!_raceParticipantSlot[s] || !_slotStillRacing[s])
        {
            return;
        }

        float t = Time.time - _raceStartTime;
        if (player != null && player.HasLocalMovementAuthority)
        {
            player.InputEnabled = false;
        }

        AppendResultForSlot(s, player, FinishStatus.Finished, t);
        _slotStillRacing[s] = false;
        TrySetRaceFinishedIfAllSlotsResolved();
    }

    /// <summary>True from first GO frame until the race is finished (HUD may use for standings).</summary>
    public bool IsRaceActiveForHud => _raceActive;

    /// <summary>How many racers are in this run (participants when tracking has started, otherwise registered count).</summary>
    public int GetHudFieldSize()
    {
        int n = 0;
        for (int s = 0; s < 4; s++)
        {
            if (_raceParticipantSlot[s] && _playerBySlot[s] != null)
            {
                n++;
            }
        }

        if (n > 0)
        {
            return n;
        }

        return Mathf.Max(1, _registeredPlayers.Count);
    }

    /// <summary>
    /// Live order: finished slots keep official placement; everyone still racing is ranked by track progress
    /// after all finished drivers (e.g. 2 finished → leader on track is 3/<see cref="GetHudFieldSize"/>).
    /// </summary>
    public bool TryGetHudStandings(PlayerController player, CheckpointSystem checkpointSystem, out int place, out int total)
    {
        place = 1;
        total = GetHudFieldSize();

        if (player == null || checkpointSystem == null)
        {
            return false;
        }

        if (!_raceActive)
        {
            place = 0;
            return true;
        }

        if (!TryResolveTrackedSlot(player, out int slot) || !_raceParticipantSlot[slot])
        {
            return TryGetHudStandingsAmongRegistered(player, checkpointSystem, out place, out total);
        }

        if (!_slotStillRacing[slot])
        {
            place = GetLatestPlacementForSlot(slot);
            return true;
        }

        int finishedCount = 0;
        for (int s = 0; s < 4; s++)
        {
            if (_raceParticipantSlot[s] && !_slotStillRacing[s])
            {
                finishedCount++;
            }
        }

        var racing = new List<(int s, float prog)>(4);
        for (int s = 0; s < 4; s++)
        {
            if (!_raceParticipantSlot[s] || !_slotStillRacing[s])
            {
                continue;
            }

            PlayerController pc = _playerBySlot[s];
            if (pc == null)
            {
                continue;
            }

            racing.Add((s, checkpointSystem.GetRaceProgress01ForPlayer(pc)));
        }

        racing.Sort((a, b) => b.prog.CompareTo(a.prog));
        for (int i = 0; i < racing.Count; i++)
        {
            if (racing[i].s != slot)
            {
                continue;
            }

            place = finishedCount + i + 1;
            return true;
        }

        place = finishedCount + Mathf.Max(1, racing.Count);
        return true;
    }

    private bool TryResolveTrackedSlot(PlayerController player, out int slot)
    {
        int hinted = Mathf.Clamp(player.PlayerSlotIndex, 0, 3);
        if (_playerBySlot[hinted] == player)
        {
            slot = hinted;
            return true;
        }

        for (int s = 0; s < 4; s++)
        {
            if (_playerBySlot[s] == player)
            {
                slot = s;
                return true;
            }
        }

        slot = -1;
        return false;
    }

    private int GetLatestPlacementForSlot(int slot)
    {
        for (int i = _results.Count - 1; i >= 0; i--)
        {
            if (_results[i].slotIndex == slot)
            {
                return Mathf.Max(1, _results[i].placement);
            }
        }

        return 1;
    }

    private bool TryGetHudStandingsAmongRegistered(
        PlayerController player,
        CheckpointSystem checkpointSystem,
        out int place,
        out int total)
    {
        var list = new List<PlayerController>(_registeredPlayers.Count);
        for (int i = 0; i < _registeredPlayers.Count; i++)
        {
            PlayerController p = _registeredPlayers[i];
            if (p != null)
            {
                list.Add(p);
            }
        }

        total = Mathf.Max(1, list.Count);
        var rows = new List<(PlayerController p, float prog)>(list.Count);
        for (int i = 0; i < list.Count; i++)
        {
            PlayerController p = list[i];
            rows.Add((p, checkpointSystem.GetRaceProgress01ForPlayer(p)));
        }

        rows.Sort((a, b) => b.prog.CompareTo(a.prog));
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i].p != player)
            {
                continue;
            }

            place = i + 1;
            return true;
        }

        place = 1;
        return true;
    }

    private void ResetPlayerForRace()
    {
        _checkpointSystem?.ResetProgress();

        LocalMultiplayerDirector dir = LocalMultiplayerDirector.Instance;
        if (dir != null && dir.Players != null && dir.Players.Length > 0)
        {
            dir.ResetAllPlayersToSpawns();
            return;
        }

        if (_player == null || _playerSpawn == null)
        {
            return;
        }

        _player.ResetMovementState();
        _player.transform.SetPositionAndRotation(_playerSpawn.position, _playerSpawn.rotation);
    }
}
