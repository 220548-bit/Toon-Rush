using System.Collections;
using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

/// <summary>
/// Master-client authoritative finish collection and results broadcast for online races.
/// Uses <see cref="PhotonNetwork.RaiseEvent"/> instead of RPCs so no scene <see cref="PhotonView"/>
/// is required — <see cref="RaceManager"/> adds this component at runtime when online.
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Toon Rush/Networking/Networked Race Coordinator")]
public class NetworkedRaceCoordinator : MonoBehaviourPunCallbacks, IOnEventCallback
{
    // Custom event codes — must not clash with Photon internal codes (< 200).
    private const byte EvFinishReport = 81;
    private const byte EvBroadcastResults = 82;
    private const byte EvCountdown = 83;

    // Flat object[] broadcast format: [ n (int), actor0, time0, status0, actor1, ... ]
    // Using a flat array avoids Hashtable round-trip ambiguity across Photon versions.
    private const int BroadcastHeaderSize = 1; // element 0 = count

    public static NetworkedRaceCoordinator Instance { get; private set; }

    [Tooltip("Wall-clock seconds from GO before all remaining racers are marked DNF.")]
    [SerializeField] private float _raceTimeLimitSeconds = 180f;

    private readonly Dictionary<int, (float photonTime, FinishStatus status)> _masterFinishes = new();
    private bool _masterResultsSent;
    private double _goPhotonTime;
    private Coroutine _masterTimeoutRoutine;
    private Coroutine _masterCountdownRoutine;

    // ---- UNITY LIFECYCLE ----

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public override void OnEnable()
    {
        base.OnEnable(); // registers this as IOnEventCallback with PhotonNetwork
        EventBus.OnRaceStarted += HandleRaceStarted;
    }

    public override void OnDisable()
    {
        base.OnDisable(); // unregisters IOnEventCallback
        EventBus.OnRaceStarted -= HandleRaceStarted;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    // ---- PUBLIC API ----

    /// <summary>Called by <see cref="FinishLine"/> for the owning client only (online).</summary>
    public void ReportFinishFromOwnerPlayer(PlayerController player)
    {
        if (player == null)
        {
            return;
        }

        if (OfflineLocalMatchConfig.CurrentGameMode != OfflineLocalMatchConfig.GameMode.OnlineMultiplayer
            || !PhotonNetwork.InRoom)
        {
            return;
        }

        var data = new object[]
        {
            PhotonNetwork.LocalPlayer.ActorNumber,
            (float)PhotonNetwork.Time
        };

        PhotonNetwork.RaiseEvent(
            EvFinishReport,
            data,
            new RaiseEventOptions { Receivers = ReceiverGroup.MasterClient },
            SendOptions.SendReliable);
    }

    // ---- PHOTON EVENT HANDLER ----

    /// <summary>Receives both finish-report and broadcast-results events.</summary>
    public void OnEvent(EventData photonEvent)
    {
        switch (photonEvent.Code)
        {
            case EvFinishReport:
                HandleFinishReport(photonEvent);
                break;
            case EvBroadcastResults:
                HandleBroadcastResults(photonEvent);
                break;
            case EvCountdown:
                HandleCountdownEvent(photonEvent);
                break;
        }
    }

    /// <summary>Master only: broadcast 3,2,1,0 to all clients (including self) for synchronized HUD.</summary>
    public void BeginMasterOnlineCountdownBroadcast(float stepSeconds)
    {
        if (!PhotonNetwork.IsMasterClient || !PhotonNetwork.InRoom)
        {
            return;
        }

        if (_masterCountdownRoutine != null)
        {
            StopCoroutine(_masterCountdownRoutine);
        }

        _masterCountdownRoutine = StartCoroutine(CoMasterOnlineCountdown(stepSeconds));
    }

    private IEnumerator CoMasterOnlineCountdown(float stepSeconds)
    {
        var ticks = new[] { 3, 2, 1, 0 };
        for (int i = 0; i < ticks.Length; i++)
        {
            var payload = new object[] { ticks[i] };
            PhotonNetwork.RaiseEvent(
                EvCountdown,
                payload,
                new RaiseEventOptions { Receivers = ReceiverGroup.All },
                SendOptions.SendReliable);

            if (ticks[i] > 0 && stepSeconds > 0f)
            {
                yield return new WaitForSeconds(stepSeconds);
            }
        }

        _masterCountdownRoutine = null;
    }

    private static void HandleCountdownEvent(EventData photonEvent)
    {
        if (OfflineLocalMatchConfig.CurrentGameMode != OfflineLocalMatchConfig.GameMode.OnlineMultiplayer)
        {
            return;
        }

        int tick = 0;
        if (photonEvent.CustomData is object[] arr && arr.Length > 0)
        {
            tick = System.Convert.ToInt32(arr[0]);
        }
        else if (photonEvent.CustomData != null)
        {
            tick = System.Convert.ToInt32(photonEvent.CustomData);
        }

        RaceManager.Instance?.HandleCountdownTickFromCoordinator(tick);
    }

    // ---- PRIVATE HELPERS ----

    private void HandleRaceStarted()
    {
        _goPhotonTime = PhotonNetwork.Time;
        ResetMasterStateForNewRace();

        if (!PhotonNetwork.IsMasterClient || !isActiveAndEnabled)
        {
            return;
        }

        if (_masterTimeoutRoutine != null)
        {
            StopCoroutine(_masterTimeoutRoutine);
        }

        _masterTimeoutRoutine = StartCoroutine(MasterWatchTimeLimitRoutine());
    }

    private void ResetMasterStateForNewRace()
    {
        _masterFinishes.Clear();
        _masterResultsSent = false;

        if (_masterTimeoutRoutine != null)
        {
            StopCoroutine(_masterTimeoutRoutine);
            _masterTimeoutRoutine = null;
        }
    }

    private void HandleFinishReport(EventData photonEvent)
    {
        if (!PhotonNetwork.IsMasterClient || _masterResultsSent)
        {
            return;
        }

        if (photonEvent.CustomData is not object[] data || data.Length < 2)
        {
            return;
        }

        int actorNumber;
        float finishPhotonTime;
        try
        {
            actorNumber = (int)data[0];
            finishPhotonTime = (float)data[1];
        }
        catch
        {
            return;
        }

        // Validate that the event actually came from the actor it claims to represent.
        if (photonEvent.Sender != actorNumber)
        {
            return;
        }

        if (_masterFinishes.ContainsKey(actorNumber))
        {
            return;
        }

        _masterFinishes[actorNumber] = (finishPhotonTime, FinishStatus.Finished);
        TryFinalizeAndBroadcastOnMaster();
    }

    private IEnumerator MasterWatchTimeLimitRoutine()
    {
        while (!_masterResultsSent && PhotonNetwork.IsMasterClient && PhotonNetwork.InRoom)
        {
            if (PhotonNetwork.Time >= _goPhotonTime + _raceTimeLimitSeconds)
            {
                double cutoff = _goPhotonTime + _raceTimeLimitSeconds;
                foreach (Photon.Realtime.Player p in PhotonNetwork.PlayerList)
                {
                    if (p != null && !_masterFinishes.ContainsKey(p.ActorNumber))
                    {
                        _masterFinishes[p.ActorNumber] = ((float)cutoff, FinishStatus.DNF);
                    }
                }

                TryFinalizeAndBroadcastOnMaster();
                yield break;
            }

            yield return null;
        }

        _masterTimeoutRoutine = null;
    }

    private void TryFinalizeAndBroadcastOnMaster()
    {
        if (!PhotonNetwork.IsMasterClient || _masterResultsSent || !PhotonNetwork.InRoom)
        {
            return;
        }

        int expected = PhotonNetwork.CurrentRoom != null ? PhotonNetwork.CurrentRoom.PlayerCount : 0;
        if (expected <= 0 || _masterFinishes.Count < expected)
        {
            return;
        }

        _masterResultsSent = true;

        var rows = new List<(int actor, float photonTime, FinishStatus status)>(_masterFinishes.Count);
        foreach (KeyValuePair<int, (float photonTime, FinishStatus status)> kv in _masterFinishes)
        {
            rows.Add((kv.Key, kv.Value.photonTime, kv.Value.status));
        }

        rows.Sort((a, b) =>
        {
            int sa = StatusSortKey(a.status);
            int sb = StatusSortKey(b.status);
            if (sa != sb)
            {
                return sa.CompareTo(sb);
            }

            return a.photonTime.CompareTo(b.photonTime);
        });

        int n = rows.Count;
        int[] actorNumbers = new int[n];
        float[] finishTimes = new float[n];
        int[] statuses = new int[n];
        for (int i = 0; i < n; i++)
        {
            actorNumbers[i] = rows[i].actor;
            finishTimes[i] = Mathf.Max(0f, (float)(rows[i].photonTime - _goPhotonTime));
            statuses[i] = (int)rows[i].status;
        }

        // Flat layout: [ n, actor0, time0, status0, actor1, time1, status1, ... ]
        var payload = new object[BroadcastHeaderSize + n * 3];
        payload[0] = n;
        for (int i = 0; i < n; i++)
        {
            payload[BroadcastHeaderSize + i * 3] = actorNumbers[i];
            payload[BroadcastHeaderSize + i * 3 + 1] = finishTimes[i];
            payload[BroadcastHeaderSize + i * 3 + 2] = statuses[i];
        }

        PhotonNetwork.RaiseEvent(
            EvBroadcastResults,
            payload,
            new RaiseEventOptions { Receivers = ReceiverGroup.All },
            SendOptions.SendReliable);
    }

    private void HandleBroadcastResults(EventData photonEvent)
    {
        if (photonEvent.CustomData is not object[] payload || payload.Length < BroadcastHeaderSize)
        {
            return;
        }

        int n = System.Convert.ToInt32(payload[0]);
        if (n <= 0 || payload.Length < BroadcastHeaderSize + n * 3)
        {
            return;
        }

        int[] actorNumbers = new int[n];
        float[] finishTimes = new float[n];
        int[] statuses = new int[n];
        for (int i = 0; i < n; i++)
        {
            // Use Convert to safely unbox regardless of how Photon serialized the primitives
            // (e.g. byte, short, or int are all valid wire representations for small integers).
            actorNumbers[i] = System.Convert.ToInt32(payload[BroadcastHeaderSize + i * 3]);
            finishTimes[i] = System.Convert.ToSingle(payload[BroadcastHeaderSize + i * 3 + 1]);
            statuses[i] = System.Convert.ToInt32(payload[BroadcastHeaderSize + i * 3 + 2]);
        }

        int roomWager = ResolveCurrentRoomWager();

        var list = new List<RaceResultEntry>(n);
        for (int i = 0; i < n; i++)
        {
            int actor = actorNumbers[i];
            FinishStatus status = (FinishStatus)statuses[i];
            int slot = PlayerController.ComputeRaceSlotForPhotonActor(actor);

            list.Add(new RaceResultEntry
            {
                slotIndex = slot,
                playerName = ResolveDisplayName(actor, slot),
                placement = i + 1,
                finishTime = finishTimes[i],
                distancePercent = ResolveDistancePercentForActor(actor, status),
                status = status,
                coinsDelta = RaceEconomy.ComputeOnlineCoinsDelta(status, i + 1, n, roomWager)
            });
        }

        list.Sort((a, b) =>
        {
            int sa = StatusSortKey(a.status);
            int sb = StatusSortKey(b.status);
            if (sa != sb)
            {
                return sa.CompareTo(sb);
            }

            return a.placement.CompareTo(b.placement);
        });

        // Unblock the local RaceManager race loop.
        RaceManager rm = RaceManager.Instance;
        rm?.NotifyOnlineCoordinatorFinishedRaceExternally();

        IReadOnlyList<RaceResultEntry> sorted = list;
        EventBus.FireRaceFinished();
        EventBus.FireRaceResultsReady(sorted);
        GameManager.Instance?.SetState(GameManager.GameState.Results);

        // ResultsUI.HandleRaceResultsReady (subscribed to OnRaceResultsReady) shows the panel.
        // We call BeginPostRaceRematchListen with null so the results panel populates
        // without starting the forward-key rematch polling (ResultsUI gates that on online mode).
        ResultsUI ui = rm != null ? rm.GetResultsUiIfAssignedForCoordinator() : null;
        ui?.BeginPostRaceRematchListen(sorted);
    }

    // ---- STATIC UTILITIES ----

    private static float ResolveDistancePercentForActor(int actorNumber, FinishStatus status)
    {
        if (status == FinishStatus.Finished)
        {
            return 100f;
        }

        CheckpointSystem cs = CheckpointSystem.Instance;
        RaceManager rm = RaceManager.Instance;
        if (cs == null || rm == null)
        {
            return 0f;
        }

        IReadOnlyList<PlayerController> all = rm.GetAllPlayers();
        if (all == null)
        {
            return 0f;
        }

        for (int i = 0; i < all.Count; i++)
        {
            PlayerController pc = all[i];
            if (pc == null)
            {
                continue;
            }

            PhotonView pv = pc.GetComponent<PhotonView>();
            if (pv != null && pv.OwnerActorNr == actorNumber)
            {
                return Mathf.Clamp01(cs.GetRaceProgress01ForPlayer(pc)) * 100f;
            }
        }

        return 0f;
    }

    private static string ResolveDisplayName(int actorNumber, int slotIndex)
    {
        Photon.Realtime.Player p = PhotonNetwork.CurrentRoom != null
            ? PhotonNetwork.CurrentRoom.GetPlayer(actorNumber)
            : null;

        if (p != null && !string.IsNullOrWhiteSpace(p.NickName))
        {
            return p.NickName;
        }

        return $"Player {slotIndex + 1}";
    }

    private static int StatusSortKey(FinishStatus s)
    {
        return s switch
        {
            FinishStatus.Finished => 0,
            FinishStatus.DNF => 1,
            FinishStatus.AFK => 2,
            FinishStatus.Disconnected => 3,
            _ => 9
        };
    }

    private static int ResolveCurrentRoomWager()
    {
        if (!PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom == null)
        {
            return 0;
        }

        return PhotonRoomPropReader.ReadNonNegativeInt(
            PhotonNetwork.CurrentRoom.CustomProperties,
            OnlineRoomManager.RoomPropWager,
            0);
    }
}
