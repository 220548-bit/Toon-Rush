using UnityEngine;

/// <summary>
/// Couch / offline-only handshake between <see cref="OfflineLocalLobbyController"/> and <see cref="LocalMultiplayerDirector"/>.
/// Photon / PUN entry points should ignore this and never depend on it — online flows use <see cref="INetworkGameSession"/> instead.
/// </summary>
public static class OfflineLocalMatchConfig
{
    public enum GameMode
    {
        Solo,
        LocalMultiplayer,
        OnlineMultiplayer
    }

    private static int? _pendingPlayerCount;

    private static GameMode _currentGameMode = GameMode.Solo;

    private static MapData _selectedMap;

    /// <summary>Last committed mode for <see cref="LocalMultiplayerDirector"/> and flow diagnostics.</summary>
    public static GameMode CurrentGameMode => _currentGameMode;

    /// <summary>When true, next <see cref="LocalMultiplayerDirector"/> Awake runs solo (no split spawn) and consumes this flag.</summary>
    private static bool _soloRaceForNextDirectorAwake;

    /// <summary>True after lobby commits a start until the race scene director consumes the count.</summary>
    public static bool HasPendingPlayerCount => _pendingPlayerCount.HasValue;

    /// <summary>Call from main menu before opening the offline couch lobby.</summary>
    public static void SetGameModeLocalMultiplayerFromMenu()
    {
        _currentGameMode = GameMode.LocalMultiplayer;
    }

    /// <summary>Call before loading the race scene from an online Photon lobby (host start). Clears couch/solo handshake flags.</summary>
    public static void SetGameModeOnlineFromMenu()
    {
        _pendingPlayerCount = null;
        _soloRaceForNextDirectorAwake = false;
        _selectedMap = null;
        _currentGameMode = GameMode.OnlineMultiplayer;
    }

    /// <summary>Call from main menu solo path before loading / switching to the race scene.</summary>
    public static void RequestSoloRaceForNextDirectorAwake()
    {
        _pendingPlayerCount = null;
        _soloRaceForNextDirectorAwake = true;
        _currentGameMode = GameMode.Solo;
    }

    /// <summary>Call from lobby when opening so a stale solo flag cannot disable a couch race.</summary>
    public static void ClearSoloRaceIntent()
    {
        _soloRaceForNextDirectorAwake = false;
    }

    /// <summary>Call from offline lobby when Start is pressed (typically 2–4).</summary>
    public static void SetPendingPlayerCount(int playerCount)
    {
        _soloRaceForNextDirectorAwake = false;
        _pendingPlayerCount = Mathf.Clamp(playerCount, 2, 4);
        _currentGameMode = GameMode.LocalMultiplayer;
    }

    /// <summary>Race scene <see cref="LocalMultiplayerDirector"/> calls this once in Awake.</summary>
    public static bool TryConsumePendingPlayerCount(out int playerCount)
    {
        if (!_pendingPlayerCount.HasValue)
        {
            playerCount = 0;
            return false;
        }

        playerCount = _pendingPlayerCount.Value;
        _pendingPlayerCount = null;
        return true;
    }

    /// <summary>Discard pending selection (e.g. main menu solo play, or abandoning lobby before start).</summary>
    public static void ClearPending()
    {
        _pendingPlayerCount = null;
        _selectedMap = null;
    }

    /// <summary>Currently selected map for offline couch / solo (when set from UI). Cleared on <see cref="ClearPending"/> and online menu entry.</summary>
    public static MapData SelectedMap => _selectedMap;

    /// <summary>Call from offline lobby map UI when cycling maps.</summary>
    public static void SetSelectedMap(MapData map)
    {
        _selectedMap = map;
    }

    /// <summary>Race scene from <see cref="SelectedMap"/> if set; otherwise <paramref name="catalogRaceSceneName"/>.</summary>
    public static string GetRaceSceneNameOrFallback(string catalogRaceSceneName)
    {
        if (_selectedMap != null && !string.IsNullOrWhiteSpace(_selectedMap.sceneName))
        {
            return _selectedMap.sceneName.Trim();
        }

        return string.IsNullOrWhiteSpace(catalogRaceSceneName) ? null : catalogRaceSceneName.Trim();
    }

    /// <summary>Consumed once by <see cref="LocalMultiplayerDirector"/> in Awake.</summary>
    public static bool TryConsumeSoloRaceForNextDirectorAwake()
    {
        if (!_soloRaceForNextDirectorAwake)
        {
            return false;
        }

        _soloRaceForNextDirectorAwake = false;
        return true;
    }
}
