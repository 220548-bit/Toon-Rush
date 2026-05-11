using System.Collections;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

/// <summary>
/// <see cref="PhotonNetwork"/> can report <see cref="PhotonNetwork.InRoom"/> false while
/// <see cref="PhotonNetwork.NetworkClientState"/> is still <see cref="ClientState.Leaving"/>.
/// Loading a Unity scene during that gap makes PUN&apos;s sceneLoaded handler call SetLevelInPropsIfSynced,
/// which logs errors when ops are rejected in Leaving state.
/// </summary>
public static class PhotonLeaveRoomSafety
{
    /// <summary>Wait until we're past room-leave transitions safe for <see cref="SceneManager.sceneLoaded"/> with PUN.</summary>
    public static IEnumerator WaitUntilPastRoomLeaving(float timeoutSeconds = 10f)
    {
        float deadline = Time.realtimeSinceStartup + timeoutSeconds;
        while (Time.realtimeSinceStartup < deadline)
        {
            ClientState s = PhotonNetwork.NetworkClientState;
            if (s != ClientState.Leaving && s != ClientState.DisconnectingFromGameServer)
            {
                yield break;
            }

            yield return null;
        }
    }
}
