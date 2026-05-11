using System.Collections;
using System.Collections.Generic;
using Hashtable = ExitGames.Client.Photon.Hashtable;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

/// <summary>
/// Photon room create/join + failure notifications via <see cref="EventBus"/>. Prefer one instance (e.g. child of <see cref="GameManager"/> DDOL).
/// </summary>
[DisallowMultipleComponent]
public class OnlineRoomManager : MonoBehaviourPunCallbacks
{
    public const string RoomPropWager = "wager";
    public const string RoomPropMapIndex = "mapIndex";
    public const string RoomPropStatus = "status";
    public const string RoomStatusWaiting = "waiting";

    public static OnlineRoomManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public bool CreateRoom(string roomName, int wager)
    {
        if (string.IsNullOrWhiteSpace(roomName))
        {
            Debug.LogWarning("[OnlineRoomManager] CreateRoom: empty room name.");
            EventBus.FireOnPhotonRoomFailed("Empty room name.");
            return false;
        }

        var opts = new RoomOptions
        {
            MaxPlayers = 5,
            CustomRoomProperties = new Hashtable
            {
                { RoomPropWager, wager },
                { RoomPropMapIndex, 0 },
                { RoomPropStatus, RoomStatusWaiting },
            },
            CustomRoomPropertiesForLobby = new[] { RoomPropWager, RoomPropMapIndex, RoomPropStatus },
        };

        return PhotonNetwork.CreateRoom(roomName.Trim(), opts, TypedLobby.Default);
    }

    public bool JoinRoom(string roomName)
    {
        if (string.IsNullOrWhiteSpace(roomName))
        {
            EventBus.FireOnPhotonRoomFailed("Empty room name.");
            return false;
        }

        return PhotonNetwork.JoinRoom(roomName.Trim());
    }

    public bool JoinRandomRoom()
    {
        return PhotonNetwork.JoinRandomRoom();
    }

    public override void OnJoinedRoom()
    {
        base.OnJoinedRoom();

        PhotonNetwork.AutomaticallySyncScene = true;

        EventBus.FireOnPhotonRoomJoined();
    }

    public override void OnLeftRoom()
    {
        WagerManager.Instance?.NotifyLeftPhotonRoomBeforeHandling();

        base.OnLeftRoom();

        // Do NOT set AutomaticallySyncScene here — ClientState may still be Leaving when this runs.
        // Re-enable in OnJoinedRoom when entering the next Photon room so race LoadLevel stays synced.
        // Leaving it false between menu transitions avoids SetLevelInPropsIfSynced on menu scene load.
    }

    public override void OnCreateRoomFailed(short returnCode, string message)
    {
        base.OnCreateRoomFailed(returnCode, message);
        string reason = $"CreateRoom failed ({returnCode}): {message}";
        Debug.LogWarning("[OnlineRoomManager] " + reason);
        EventBus.FireOnPhotonRoomFailed(reason);
    }

    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        base.OnJoinRoomFailed(returnCode, message);
        string reason = $"JoinRoom failed ({returnCode}): {message}";
        Debug.LogWarning("[OnlineRoomManager] " + reason);
        EventBus.FireOnPhotonRoomFailed(reason);
    }

    public override void OnJoinRandomFailed(short returnCode, string message)
    {
        base.OnJoinRandomFailed(returnCode, message);
        string reason = $"JoinRandom failed ({returnCode}): {message}";
        Debug.LogWarning("[OnlineRoomManager] " + reason);
        EventBus.FireOnPhotonRoomFailed(reason);
    }
}

/// <summary>
/// Photon online: subtract room wager after join (lock), refund if lobby exit before GO, payout after results.
/// </summary>
[DisallowMultipleComponent]
public sealed class WagerManager : MonoBehaviour
{
    public static WagerManager Instance { get; private set; }

    private bool _raceStartedForLock;

    /// <summary>True after successful VC subtract matching current room wager.</summary>
    private bool _hasLockedFunds;

    private int _lockedWager;
    private bool _committedRacePayoutAttempt;
    private bool _waitingEconomyReadyToLockFunds;

    /// <summary>Retries reading <see cref="OnlineRoomManager.RoomPropWager"/> after join until PlayFab login or props arrive.</summary>
    private Coroutine _wagerLockCoroutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void OnEnable()
    {
        EventBus.OnPhotonRoomJoined += HandlePhotonRoomJoinedInternal;
        EventBus.OnRaceStarted += HandleRaceStartedInternal;
        EventBus.OnRaceResultsReady += HandleRaceResultsReadyInternal;
        EventBus.OnCurrencyReady += TryApplyPendingEconomyRoomLock;
    }

    private void OnDisable()
    {
        if (_wagerLockCoroutine != null)
        {
            StopCoroutine(_wagerLockCoroutine);
            _wagerLockCoroutine = null;
        }

        EventBus.OnPhotonRoomJoined -= HandlePhotonRoomJoinedInternal;
        EventBus.OnRaceStarted -= HandleRaceStartedInternal;
        EventBus.OnRaceResultsReady -= HandleRaceResultsReadyInternal;
        EventBus.OnCurrencyReady -= TryApplyPendingEconomyRoomLock;
    }

    /// <summary>Call from <see cref="OnlineRoomManager.OnLeftRoom"/> only.</summary>
    public void NotifyLeftPhotonRoomBeforeHandling()
    {
        if (_raceStartedForLock || !_hasLockedFunds)
        {
            return;
        }

        RefundLockedInternal();
    }

    private void HandlePhotonRoomJoinedInternal()
    {
        if (_wagerLockCoroutine != null)
        {
            StopCoroutine(_wagerLockCoroutine);
            _wagerLockCoroutine = null;
        }

        _raceStartedForLock = false;
        _hasLockedFunds = false;
        _lockedWager = 0;
        _committedRacePayoutAttempt = false;
        _waitingEconomyReadyToLockFunds = false;

        ICurrencyService cur = CurrencyServiceLocator.Service;
        if (cur.UsesPlayFabBackend && !cur.IsLoggedIn)
        {
            _waitingEconomyReadyToLockFunds = true;
        }

        _wagerLockCoroutine = StartCoroutine(CoEnsureRoomWagerLock());
    }

    private void TryApplyPendingEconomyRoomLock()
    {
        if (!_waitingEconomyReadyToLockFunds || !PhotonNetwork.InRoom)
        {
            return;
        }

        ICurrencyService cur = CurrencyServiceLocator.Service;
        if (cur.UsesPlayFabBackend && !cur.IsLoggedIn)
        {
            return;
        }

        _waitingEconomyReadyToLockFunds = false;

        if (_wagerLockCoroutine != null)
        {
            StopCoroutine(_wagerLockCoroutine);
            _wagerLockCoroutine = null;
        }

        _wagerLockCoroutine = StartCoroutine(CoEnsureRoomWagerLock());
    }

    private IEnumerator CoEnsureRoomWagerLock()
    {
        const int maxFrames = 180;
        for (int f = 0; f < maxFrames && PhotonNetwork.InRoom; f++)
        {
            if (_hasLockedFunds || _raceStartedForLock)
            {
                _wagerLockCoroutine = null;
                yield break;
            }

            ICurrencyService cur = CurrencyServiceLocator.Service;
            if (_waitingEconomyReadyToLockFunds || (cur.UsesPlayFabBackend && !cur.IsLoggedIn))
            {
                yield return null;
                continue;
            }

            int wager = Mathf.Max(0, ReadJoinedRoomWager());
            if (wager > 0)
            {
                SubtractRoomWager(wager);
                _wagerLockCoroutine = null;
                yield break;
            }

            yield return null;
        }

        _wagerLockCoroutine = null;
    }

    private void SubtractRoomWager(int wager)
    {
        ICurrencyService cur = CurrencyServiceLocator.Service;

        cur.Subtract(
            wager,
            () =>
            {
                _lockedWager = wager;
                _hasLockedFunds = true;
                _committedRacePayoutAttempt = false;
                Debug.Log($"[WagerManager] Locked wager {wager} GO for room.");
            },
            (need, have) =>
            {
                Debug.LogWarning($"[WagerManager] Cannot afford wager {need} (have {have}). Leaving room.");
                KickFromPhotonRoomIfStable();
                EventBus.FireOnPhotonRoomFailed("Not enough currency for this room wager.");
            },
            err =>
            {
                if (!string.IsNullOrWhiteSpace(err))
                {
                    Debug.LogWarning("[WagerManager] Failed to deduct wager via PlayFab: " + err);
                }

                KickFromPhotonRoomIfStable();
                EventBus.FireOnPhotonRoomFailed(
                    "Could not lock wager (PlayFab). Enable SubtractUserVirtualCurrency in Title API settings.");
            });
    }

    private static void KickFromPhotonRoomIfStable()
    {
        if (!PhotonNetwork.InRoom || PhotonNetwork.NetworkClientState != ClientState.Joined)
        {
            return;
        }

        PhotonNetwork.LeaveRoom();
    }

    private static int ReadJoinedRoomWager()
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

    private void HandleRaceStartedInternal()
    {
        _raceStartedForLock = true;
    }

    private void HandleRaceResultsReadyInternal(IReadOnlyList<RaceResultEntry> results)
    {
        if (!_hasLockedFunds || results == null || _committedRacePayoutAttempt)
        {
            return;
        }

        _committedRacePayoutAttempt = true;

        int gross = ResolveLocalRowGrossPayout(results);

        ICurrencyService cur = CurrencyServiceLocator.Service;
        cur.Add(gross, err =>
        {
            if (!string.IsNullOrWhiteSpace(err))
            {
                Debug.LogWarning("[WagerManager] Payout failed: " + err);
                _committedRacePayoutAttempt = false;
                return;
            }

            ResetLockAfterSettleSuccess();
        });
    }

    private void ResetLockAfterSettleSuccess()
    {
        _hasLockedFunds = false;
        _lockedWager = 0;
    }

    private int ResolveLocalRowGrossPayout(IReadOnlyList<RaceResultEntry> results)
    {
        if (!_hasLockedFunds || PhotonNetwork.LocalPlayer == null)
        {
            return 0;
        }

        int slot = PlayerController.ComputeRaceSlotForPhotonActor(
            PhotonNetwork.LocalPlayer.ActorNumber);

        for (int i = 0; i < results.Count; i++)
        {
            RaceResultEntry e = results[i];
            if (e.slotIndex == slot)
            {
                int gross = Mathf.Max(0, e.coinsDelta + _lockedWager);
                return gross;
            }
        }

        return 0;
    }

    private void RefundLockedInternal()
    {
        if (!_hasLockedFunds)
        {
            return;
        }

        _hasLockedFunds = false;

        ICurrencyService cur = CurrencyServiceLocator.Service;
        int refund = Mathf.Max(0, _lockedWager);
        _lockedWager = 0;

        if (refund <= 0)
        {
            return;
        }

        cur.Add(refund, err =>
        {
            if (!string.IsNullOrWhiteSpace(err))
            {
                Debug.LogWarning("[WagerManager] Refund failed: " + err);
            }
        });
    }
}
