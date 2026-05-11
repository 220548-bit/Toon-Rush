using UnityEngine;

/// <summary>
/// Stand-in until PUN2: no cloud, no room sync. GameManager can reference this component for a stable API surface.
/// Offline couch matches use <see cref="OfflineLocalMatchConfig"/> only — keep Photon / PUN join and room code separate from that static handshake.
/// </summary>
[DisallowMultipleComponent]
public class OfflineNetworkSession : MonoBehaviour, INetworkGameSession
{
    public bool IsOfflineMode => true;
    public bool IsConnectedToRelay => false;
    public bool IsInRoom => false;
    public bool IsMasterClient => false;
    public int LocalActorNumber => -1;

    public void InitializeForAppLaunch()
    {
    }

    public void ShutdownForAppQuit()
    {
    }

    public void ConnectIfNeeded()
    {
    }

    public void Disconnect()
    {
    }
}
