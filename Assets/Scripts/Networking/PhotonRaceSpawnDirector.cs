using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

/// <summary>
/// When <see cref="OfflineLocalMatchConfig.GameMode.OnlineMultiplayer"/>, instantiates the player via
/// <see cref="PhotonNetwork.Instantiate"/> (Resources prefab) at <see cref="LocalMultiplayerDirector"/> spawn slots
/// and wires the local HUD/camera through the director.
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Toon Rush/Networking/Photon Race Spawn Director")]
[DefaultExecutionOrder(-100)]
public class PhotonRaceSpawnDirector : MonoBehaviour
{
    [Tooltip("Optional. If null, uses GameSceneCatalog on GameManager, then Resources/ToonRush/CharacterRegistry.")]
    [SerializeField]
    private CharacterRegistry _characterRegistry;

    [Tooltip("Used when CharacterRegistry is missing or the selected entry has no path.")]
    [SerializeField]
    private string _networkPlayerResourcesPath = "ToonRush/NetworkPlayer";

    [SerializeField]
    private LocalMultiplayerDirector _localDirector;

    [Tooltip("Frames to wait after load so all clients finish Instantiate before we ignore collisions among racers.")]
    [SerializeField]
    private int _pairwiseIgnoreDelayFrames = 4;

    private void Awake()
    {
        if (_localDirector == null)
        {
            _localDirector = GetComponent<LocalMultiplayerDirector>();
        }

        if (!PhotonNetwork.InRoom || _localDirector == null)
        {
            return;
        }

        OfflineLocalMatchConfig.SetGameModeOnlineFromMenu();

        int slot = PlayerController.ComputeRaceSlotForPhotonActor(PhotonNetwork.LocalPlayer.ActorNumber);
        Vector3 pos;
        Quaternion rot;
        if (!_localDirector.TryGetSpawnPose(slot, out pos, out rot))
        {
            Debug.LogWarning("[PhotonRaceSpawnDirector] Missing spawn for slot " + slot + "; using director transform.", this);
            pos = _localDirector.transform.position;
            rot = _localDirector.transform.rotation;
        }

        GameSceneCatalog catalog = GameManager.Instance != null ? GameManager.Instance.SceneCatalog : null;
        CharacterRegistry reg = CharacterRegistry.Resolve(_characterRegistry, catalog);
        int charIdx = GetLocalCharIndexFromPlayerProps();
        if (reg != null && reg.IsValid)
        {
            charIdx = reg.NormalizeIndex(charIdx);
        }

        string path = reg != null && reg.IsValid ? reg.GetNetworkPrefabResourcePath(charIdx) : null;
        if (string.IsNullOrEmpty(path))
        {
            path = _networkPlayerResourcesPath;
        }

        GameObject instance = PhotonNetwork.Instantiate(path, pos, rot, 0);
        if (instance == null)
        {
            return;
        }

        PlayerController pc = instance.GetComponent<PlayerController>()
                             ?? instance.GetComponentInChildren<PlayerController>(true);
        if (pc == null)
        {
            Debug.LogError("[PhotonRaceSpawnDirector] Network player prefab needs a PlayerController component (root or child).", instance);
            return;
        }

        PhotonView pv = instance.GetComponent<PhotonView>();
        if (pv == null || !pv.IsMine)
        {
            Debug.LogError(
                "[PhotonRaceSpawnDirector] Expected PhotonNetwork.Instantiate to return a locally-owned instance. "
                + "Skipping camera/HUD setup.",
                instance);
            return;
        }

        _localDirector.RegisterOnlineLocalPlayer(pc);
        StartCoroutine(PairwiseIgnoreAfterDelay());
    }

    private IEnumerator PairwiseIgnoreAfterDelay()
    {
        for (int i = 0; i < _pairwiseIgnoreDelayFrames; i++)
        {
            yield return null;
        }

        PairwiseIgnoreNetworkedRacers();
    }

    private static int GetLocalCharIndexFromPlayerProps()
    {
        if (PhotonNetwork.LocalPlayer == null)
        {
            return 0;
        }

        if (PhotonNetwork.LocalPlayer.CustomProperties.TryGetValue(OnlineLobbyController.PlayerPropCharIndex, out object v))
        {
            if (v is int i)
            {
                return i;
            }

            if (v is byte b)
            {
                return b;
            }
        }

        return 0;
    }

    private static void PairwiseIgnoreNetworkedRacers()
    {
        var list = new List<PlayerController>(8);
        foreach (PlayerController pc in Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
        {
            if (pc != null && pc.GetComponent<PhotonView>() != null)
            {
                list.Add(pc);
            }
        }

        var colliders = new List<Collider>(32);
        foreach (PlayerController pc in list)
        {
            foreach (Collider c in pc.GetComponentsInChildren<Collider>(false))
            {
                if (c != null && !c.isTrigger && c.enabled)
                {
                    colliders.Add(c);
                }
            }
        }

        for (int i = 0; i < colliders.Count; i++)
        {
            for (int j = i + 1; j < colliders.Count; j++)
            {
                Collider a = colliders[i];
                Collider b = colliders[j];
                if (a != null && b != null)
                {
                    Physics.IgnoreCollision(a, b, true);
                }
            }
        }
    }
}
