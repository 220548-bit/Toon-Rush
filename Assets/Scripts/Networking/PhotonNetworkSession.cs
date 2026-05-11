using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

/// <summary>
/// PUN2-backed <see cref="INetworkGameSession"/> for cloud multiplayer. Add to the same <c>DontDestroyOnLoad</c> object as
/// <see cref="GameManager"/> when using <see cref="GameManager.NetworkSessionMode.Photon"/>. Room join / lobby UI call
/// <see cref="ConnectIfNeeded"/>; <see cref="InitializeForAppLaunch"/> only applies global Photon settings.
/// </summary>
[DisallowMultipleComponent]
public class PhotonNetworkSession : MonoBehaviourPunCallbacks, INetworkGameSession
{
    /// <summary>Fired when the client reaches the master server successfully. UI should subscribe (e.g. main menu) — not tied to any child panel being active.</summary>
    public static event System.Action ConnectedToMaster;

    /// <summary>Fired when the client disconnects (except when cause is application quit).</summary>
    public static event System.Action<DisconnectCause> Disconnected;

    public bool IsOfflineMode => PhotonNetwork.OfflineMode;

    public bool IsConnectedToRelay => PhotonNetwork.IsConnected && !PhotonNetwork.OfflineMode;

    public bool IsInRoom => PhotonNetwork.InRoom;

    public bool IsMasterClient => PhotonNetwork.InRoom && PhotonNetwork.IsMasterClient;

    public int LocalActorNumber =>
        PhotonNetwork.LocalPlayer != null && PhotonNetwork.InRoom ? PhotonNetwork.LocalPlayer.ActorNumber : -1;

    public void InitializeForAppLaunch()
    {
        PhotonNetwork.AutomaticallySyncScene = true;
    }

    public void ShutdownForAppQuit()
    {
        if (PhotonNetwork.IsConnected)
        {
            PhotonNetwork.Disconnect();
        }
    }

    public void ConnectIfNeeded()
    {
        if (PhotonNetwork.OfflineMode)
        {
            return;
        }

        if (PhotonNetwork.IsConnected)
        {
            return;
        }

        PhotonNetwork.ConnectUsingSettings();
    }

    public void Disconnect()
    {
        if (PhotonNetwork.IsConnected)
        {
            PhotonNetwork.Disconnect();
        }
    }

    public override void OnConnectedToMaster()
    {
        base.OnConnectedToMaster();
        Debug.Log("[PhotonNetworkSession] Connected to Master server.");
        ConnectedToMaster?.Invoke();
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        base.OnDisconnected(cause);
        if (cause != DisconnectCause.ApplicationQuit)
        {
            Debug.Log($"[PhotonNetworkSession] Disconnected: {cause}");
            Disconnected?.Invoke(cause);
        }
    }
}
