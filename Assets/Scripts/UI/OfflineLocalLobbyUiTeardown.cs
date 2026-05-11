using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Removes offline lobby UI that can survive into the race scene (e.g. parented under DontDestroyOnLoad).
/// Clears the editor selection first so the Inspector does not reference destroyed objects (null errors on Start).
/// </summary>
public static class OfflineLocalLobbyUiTeardown
{
    public const string GeneratedLobbyRootName = "TR_Generated_OfflineLobby";

    public static void DestroyGeneratedLobbyRoots()
    {
#if UNITY_EDITOR
        Selection.objects = new Object[0];
#endif

        OfflineLocalLobbyController[] lobbyRoots =
            Object.FindObjectsByType<OfflineLocalLobbyController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (OfflineLocalLobbyController lobby in lobbyRoots)
        {
            if (lobby != null && lobby.gameObject != null)
            {
                Object.Destroy(lobby.gameObject);
            }
        }

        GameObject[] all = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (GameObject go in all)
        {
            if (go == null || go.name != GeneratedLobbyRootName)
            {
                continue;
            }

            Object.Destroy(go);
        }
    }
}
