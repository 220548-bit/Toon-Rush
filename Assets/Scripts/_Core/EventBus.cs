using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Decoupled events for gameplay. PUN2/PlayFab will subscribe later without rewiring core race logic.
/// </summary>
public static class EventBus
{
    public static event Action OnRaceStarted;
    public static event Action OnRaceFinished;
    /// <summary>Fired once PlayFab/mock currency login succeeds and cached balance is valid.</summary>
    public static event Action OnCurrencyReady;
    /// <summary>Emitted after VC balance mutations (subtract/add/refresh).</summary>
    public static event Action<int> OnCurrencyBalanceChanged;
    /// <summary>Amount needed vs current balance before a Photon room lock.</summary>
    public static event Action<int, int> OnInsufficientFunds;
    public static event Action<int> OnCountdownTick;
    public static event Action<float> OnRaceProgressUpdated;
    /// <summary>Distinct checkpoints passed this race, and total checkpoint triggers in the scene.</summary>
    public static event Action<int, int> OnCheckpointProgressUpdated;
    public static event Action<PresentationCue> OnPresentationCue;
    public static event Action<string, int> OnLootPickupToast;
    public static event Action<int, float> OnPlayerAFKWarning;
    public static event Action<IReadOnlyList<RaceResultEntry>> OnRaceResultsReady;

    /// <summary>Broadcast from the RaceManager-assigned <see cref="RaceHUD"/> relay so all per-camera HUDs mirror countdown/timer.</summary>
    public static event Action<string> OnSharedRaceHudCountdownText;

    public static event Action<bool> OnSharedRaceHudCountdownVisible;
    public static event Action<bool> OnSharedRaceHudTimerVisible;
    public static event Action<float> OnSharedRaceHudRaceTime;

    /// <summary>Fired when the local client successfully joins a Photon room (after <c>CreateRoom</c> / <c>JoinRoom</c> / <c>JoinRandomRoom</c>).</summary>
    public static event Action OnPhotonRoomJoined;

    /// <summary>Fired when room create or join fails (message from Photon).</summary>
    public static event Action<string> OnPhotonRoomFailed;

    public static void FireRaceStarted() => OnRaceStarted?.Invoke();
    public static void FireRaceFinished() => OnRaceFinished?.Invoke();
    public static void FireCurrencyReady() => OnCurrencyReady?.Invoke();
    public static void FireCurrencyBalanceChanged(int balance) => OnCurrencyBalanceChanged?.Invoke(balance);
    public static void FireInsufficientFunds(int needed, int have) =>
        OnInsufficientFunds?.Invoke(needed, have);
    public static void FireCountdownTick(int value) => OnCountdownTick?.Invoke(value);
    public static void FireRaceProgressUpdated(float progress01) => OnRaceProgressUpdated?.Invoke(progress01);
    public static void FireCheckpointProgressUpdated(int passedCount, int totalCount) =>
        OnCheckpointProgressUpdated?.Invoke(passedCount, totalCount);
    public static void FirePresentationCue(PresentationCue cue) => OnPresentationCue?.Invoke(cue);
    public static void FireLootPickupToast(string message, int playerSlotIndex) =>
        OnLootPickupToast?.Invoke(message, playerSlotIndex);

    public static void FireSharedRaceHudCountdownText(string value) => OnSharedRaceHudCountdownText?.Invoke(value);

    public static void FireSharedRaceHudCountdownVisible(bool visible) =>
        OnSharedRaceHudCountdownVisible?.Invoke(visible);

    public static void FireSharedRaceHudTimerVisible(bool visible) => OnSharedRaceHudTimerVisible?.Invoke(visible);

    public static void FireSharedRaceHudRaceTime(float seconds) => OnSharedRaceHudRaceTime?.Invoke(seconds);

    public static void FireOnPhotonRoomJoined() => OnPhotonRoomJoined?.Invoke();

    public static void FireOnPhotonRoomFailed(string reason) => OnPhotonRoomFailed?.Invoke(reason);

    public static void FirePlayerAFKWarning(int slotIndex, float secondsRemaining) =>
        OnPlayerAFKWarning?.Invoke(slotIndex, secondsRemaining);
    public static void FireRaceResultsReady(IReadOnlyList<RaceResultEntry> results) =>
        OnRaceResultsReady?.Invoke(results);

    public static void ClearAll()
    {
        OnRaceStarted = null;
        OnRaceFinished = null;
        OnCurrencyReady = null;
        OnCurrencyBalanceChanged = null;
        OnInsufficientFunds = null;
        OnCountdownTick = null;
        OnRaceProgressUpdated = null;
        OnCheckpointProgressUpdated = null;
        OnPresentationCue = null;
        OnLootPickupToast = null;
        OnPlayerAFKWarning = null;
        OnRaceResultsReady = null;
        OnSharedRaceHudCountdownText = null;
        OnSharedRaceHudCountdownVisible = null;
        OnSharedRaceHudTimerVisible = null;
        OnSharedRaceHudRaceTime = null;
        OnPhotonRoomJoined = null;
        OnPhotonRoomFailed = null;
    }
}
