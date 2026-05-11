/// <summary>
/// Abstraction for online session (Photon PUN2). Offline prototype uses <see cref="OfflineNetworkSession"/>.
/// Keep gameplay and UI behind this boundary so PUN wiring stays in one place.
/// Couch / offline-local match flow uses <see cref="OfflineLocalMatchConfig"/> only — do not read it from Photon join or room sync code.
/// </summary>
public interface INetworkGameSession
{
    bool IsOfflineMode { get; }

    /// <summary>True when connected to Photon cloud (not <see cref="IsOfflineMode"/> test mode).</summary>
    bool IsConnectedToRelay { get; }

    bool IsInRoom { get; }

    bool IsMasterClient { get; }

    /// <summary>Photon actor number when in a room; -1 when not applicable (offline stub or not in room).</summary>
    int LocalActorNumber { get; }

    void InitializeForAppLaunch();

    void ShutdownForAppQuit();

    /// <summary>Connects to Photon using <c>PhotonServerSettings</c> if not already connected (no-op when offline test mode).</summary>
    void ConnectIfNeeded();

    /// <summary>Disconnects from Photon (safe to call when already disconnected).</summary>
    void Disconnect();
}
