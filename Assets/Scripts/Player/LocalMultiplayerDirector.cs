using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

/// <summary>
/// Couch / solo spawns use <see cref="_playerPrefab"/> or, when <see cref="CharacterRegistry"/> resolves, Resources paths per character.
/// </summary>
[DefaultExecutionOrder(-200)]
public class LocalMultiplayerDirector : MonoBehaviour
{
    public static LocalMultiplayerDirector Instance { get; private set; }

    [Tooltip("When off, RaceManager uses the scene solo player. Couch lobby or pending count turns split on for that load.")]
    [SerializeField] private bool _enableSplitScreen;

    [SerializeField] [Range(2, 4)] private int _localPlayerCount = 2;

    [SerializeField] private GameObject _playerPrefab;

    [Tooltip("Optional; uses GameManager.SceneCatalog.CharacterRegistry, then Resources/ToonRush/CharacterRegistry.")]
    [SerializeField]
    private CharacterRegistry _characterRegistry;

    [Tooltip("When using CharacterRegistry for couch/solo, pick a random character per spawned player.")]
    [SerializeField]
    private bool _randomizeOfflineCharacterPerPlayer = true;

    [SerializeField] private Transform[] _spawnPoints = new Transform[4];

    [SerializeField] private Camera _disableMainCameraIfSplit;

    [Tooltip("Instantiated under each slot camera if none is already present (e.g. inactive RaceHud canvas template from the race scene).")]
    [SerializeField] private GameObject _raceHudPrefab;

    private PlayerController[] _players = System.Array.Empty<PlayerController>();

    /// <summary>Per offline slot, the active view camera (reparented to this director — not under the player).</summary>
    private Camera[] _viewCamerasBySlot = System.Array.Empty<Camera>();

    private readonly List<(Collider a, Collider b)> _ignoredPlayerCollisions = new List<(Collider, Collider)>();

    public bool IsSplitActive => _enableSplitScreen && _localPlayerCount >= 2 && _players.Length >= 2;

    public PlayerController[] Players => _players;

    public PlayerController PrimaryPlayer => _players.Length > 0 ? _players[0] : null;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // Joining clients never run menu lobby's SetGameModeOnlineFromMenu — static mode can stay "couch" and spawn split-screen locals without Photon.
        if (PhotonNetwork.InRoom)
        {
            OfflineLocalMatchConfig.SetGameModeOnlineFromMenu();
        }

        if (OfflineLocalMatchConfig.TryConsumeSoloRaceForNextDirectorAwake())
        {
            _enableSplitScreen = false;
            _localPlayerCount = 1;
            SpawnSingleLocalPlayerAtSpawnIndex0();
            return;
        }

        if (OfflineLocalMatchConfig.CurrentGameMode == OfflineLocalMatchConfig.GameMode.OnlineMultiplayer)
        {
            _enableSplitScreen = false;
            return;
        }

        if (OfflineLocalMatchConfig.TryConsumePendingPlayerCount(out int pending))
        {
            _localPlayerCount = Mathf.Clamp(pending, 2, 4);
            _enableSplitScreen = true;
        }

        if (!_enableSplitScreen || _localPlayerCount < 2 || !CanSpawnOfflinePlayers())
        {
            return;
        }

        int n = Mathf.Clamp(_localPlayerCount, 2, 4);
        _players = new PlayerController[n];
        _viewCamerasBySlot = new Camera[n];

        if (_disableMainCameraIfSplit != null)
        {
            _disableMainCameraIfSplit.enabled = false;
        }

        for (int i = 0; i < n; i++)
        {
            Vector3 pos = transform.position;
            Quaternion rot = transform.rotation;
            if (_spawnPoints != null && i < _spawnPoints.Length && _spawnPoints[i] != null)
            {
                pos = _spawnPoints[i].position;
                rot = _spawnPoints[i].rotation;
            }

            GameObject go = InstantiateOfflinePlayerPrefab(pos, rot, i);
            if (go == null)
            {
                continue;
            }

            PlayerController pc = go.GetComponent<PlayerController>()
                                ?? go.GetComponentInChildren<PlayerController>(true);
            if (pc == null)
            {
                Debug.LogError("[LocalMultiplayerDirector] Player prefab must have PlayerController (root or child).");
                Destroy(go);
                continue;
            }

            pc.SetPlayerSlotIndex(i);
            _players[i] = pc;

            Camera cam = SetupCameraForSlot(go.transform, pc, i, n);
            _viewCamerasBySlot[i] = cam;
            WireRaceHudForCamera(cam, pc);
        }

        IgnoreCollisionsAmongSpawnedPlayers();
    }

    /// <summary>Solo menu path: one prefab at <c>Spawn_P0</c> (spawn index 0), slot 0, full viewport — no split rects.</summary>
    private void SpawnSingleLocalPlayerAtSpawnIndex0()
    {
        const int i = 0;
        Vector3 pos = transform.position;
        Quaternion rot = transform.rotation;
        if (_spawnPoints != null && i < _spawnPoints.Length && _spawnPoints[i] != null)
        {
            pos = _spawnPoints[i].position;
            rot = _spawnPoints[i].rotation;
        }

        GameObject go = InstantiateOfflinePlayerPrefab(pos, rot, i);
        if (go == null)
        {
            return;
        }
        PlayerController pc = go.GetComponent<PlayerController>()
                            ?? go.GetComponentInChildren<PlayerController>(true);
        if (pc == null)
        {
            Debug.LogError("[LocalMultiplayerDirector] Player prefab must have PlayerController (root or child).");
            Destroy(go);
            return;
        }

        pc.SetPlayerSlotIndex(i);
        _players = new PlayerController[] { pc };

        if (_disableMainCameraIfSplit != null)
        {
            _disableMainCameraIfSplit.enabled = false;
        }

        Camera cam = SetupCameraForSlot(go.transform, pc, 0, 1);
        _viewCamerasBySlot = new Camera[1];
        _viewCamerasBySlot[0] = cam;
        WireRaceHudForCamera(cam, pc);
        IgnoreCollisionsAmongSpawnedPlayers();
    }

    /// <summary>
    /// Recovery pass: if any split-screen player slot is missing a camera (e.g. due to a
    /// silent exception during Awake), create the camera and wire the HUD here in Start
    /// after all Awakes and deferred Destroys have settled.
    /// </summary>
    private void Start()
    {
        if (!_enableSplitScreen || _players == null || _players.Length < 2)
        {
            return;
        }

        for (int i = 0; i < _players.Length; i++)
        {
            PlayerController pc = _players[i];
            if (pc == null)
            {
                continue;
            }

            if (_viewCamerasBySlot != null
                && i < _viewCamerasBySlot.Length
                && _viewCamerasBySlot[i] != null)
            {
                continue; // slot already has the view camera from Awake (reparented off the player)
            }

            Debug.LogWarning($"[LocalMultiplayerDirector] Player slot {i} was missing a camera; recovering in Start.", this);
            Camera cam = SetupCameraForSlot(pc.transform, pc, i, _players.Length);
            if (_viewCamerasBySlot != null && i < _viewCamerasBySlot.Length)
            {
                _viewCamerasBySlot[i] = cam;
            }

            WireRaceHudForCamera(cam, pc);
        }
    }

    private bool CanSpawnOfflinePlayers()
    {
        CharacterRegistry reg = ResolveCharacterRegistry();
        if (reg != null && reg.IsValid)
        {
            return true;
        }

        return _playerPrefab != null;
    }

    private CharacterRegistry ResolveCharacterRegistry()
    {
        GameSceneCatalog catalog = GameManager.Instance != null ? GameManager.Instance.SceneCatalog : null;
        return CharacterRegistry.Resolve(_characterRegistry, catalog);
    }

    private GameObject InstantiateOfflinePlayerPrefab(Vector3 pos, Quaternion rot, int slotIndex)
    {
        CharacterRegistry reg = ResolveCharacterRegistry();
        if (reg != null && reg.IsValid)
        {
            int charIndex = _randomizeOfflineCharacterPerPlayer
                ? Random.Range(0, reg.CharacterCount)
                : reg.NormalizeIndex(slotIndex);

            string path = reg.GetNetworkPrefabResourcePath(charIndex);
            if (!string.IsNullOrEmpty(path))
            {
                GameObject prefab = Resources.Load<GameObject>(path);
                if (prefab != null)
                {
                    return Instantiate(prefab, pos, rot);
                }

                Debug.LogWarning($"[LocalMultiplayerDirector] Resources.Load failed for \"{path}\".", this);
            }
        }

        if (_playerPrefab != null)
        {
            return Instantiate(_playerPrefab, pos, rot);
        }

        return null;
    }

    /// <summary>
    /// Online race: registers this client's instantiated racer and sets up fullscreen follow camera + HUD (same pattern as solo).
    /// </summary>
    public void RegisterOnlineLocalPlayer(PlayerController localHuman)
    {
        if (localHuman == null)
        {
            return;
        }

        _enableSplitScreen = false;
        _players = new PlayerController[] { localHuman };

        if (_disableMainCameraIfSplit != null)
        {
            _disableMainCameraIfSplit.enabled = false;
        }

        Camera cam = SetupCameraForSlot(localHuman.transform, localHuman, 0, 1);
        _viewCamerasBySlot = new Camera[1];
        _viewCamerasBySlot[0] = cam;
        WireRaceHudForCamera(cam, localHuman);
    }

    public bool TryGetSpawnPose(int slotIndex, out Vector3 position, out Quaternion rotation)
    {
        position = transform.position;
        rotation = transform.rotation;
        if (_spawnPoints != null && slotIndex >= 0 && slotIndex < _spawnPoints.Length && _spawnPoints[slotIndex] != null)
        {
            position = _spawnPoints[slotIndex].position;
            rotation = _spawnPoints[slotIndex].rotation;
            return true;
        }

        return false;
    }

    private void IgnoreCollisionsAmongSpawnedPlayers()
    {
        var colliders = new List<Collider>(16);
        foreach (PlayerController pc in _players)
        {
            if (pc == null)
            {
                continue;
            }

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
                if (a == null || b == null)
                {
                    continue;
                }

                Physics.IgnoreCollision(a, b, true);
                _ignoredPlayerCollisions.Add((a, b));
            }
        }
    }

    private void OnDestroy()
    {
        foreach ((Collider a, Collider b) in _ignoredPlayerCollisions)
        {
            if (a != null && b != null)
            {
                Physics.IgnoreCollision(a, b, false);
            }
        }

        _ignoredPlayerCollisions.Clear();

        if (Instance == this)
        {
            Instance = null;
        }
    }

    private static Camera SetupCameraForSlot(Transform playerRoot, PlayerController pc, int index, int total)
    {
        // Search includes inactive GameObjects so the camera can be disabled in the prefab
        // (remote network clones keep it inactive; only the local player's is activated here).
        Camera cam = playerRoot.GetComponentInChildren<Camera>(true);
        if (cam == null)
        {
            GameObject camGo = new GameObject("SplitViewCamera");
            camGo.transform.SetParent(playerRoot, false);
            camGo.transform.localPosition = Vector3.zero;
            camGo.transform.localRotation = Quaternion.identity;
            cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>().enabled = index == 0;
            var follow = camGo.AddComponent<PlayerFollowCamera>();
            follow.SetTarget(pc.transform);
        }
        else
        {
            // Activate the embedded camera game object so it actually renders.
            if (!cam.gameObject.activeInHierarchy)
            {
                cam.gameObject.SetActive(true);
            }

            cam.enabled = true;

            // Ensure only one AudioListener is active across all split-screen slots.
            AudioListener al = cam.GetComponent<AudioListener>()
                            ?? cam.GetComponentInChildren<AudioListener>(true);
            if (al != null)
            {
                al.enabled = (index == 0);
            }

            var follow = cam.GetComponent<PlayerFollowCamera>()
                      ?? cam.GetComponentInChildren<PlayerFollowCamera>(true);
            if (follow != null)
            {
                follow.SetTarget(pc.transform);
            }
        }

        cam.rect = GetViewportRect(index, total);
        cam.depth = index;

        ReparentFollowCameraAwayFromRigidbody(cam);

        return cam;
    }

    /// <summary>
    /// Child cameras under an interpolated rigidbody accumulate jitter vs a world-follow script; parent to director (or detach) keeping world pose.
    /// </summary>
    private static void ReparentFollowCameraAwayFromRigidbody(Camera cam)
    {
        if (cam == null)
        {
            return;
        }

        Transform stableRoot = Instance != null ? Instance.transform : null;
        cam.transform.SetParent(stableRoot, worldPositionStays: true);
    }

    private void WireRaceHudForCamera(Camera cam, PlayerController pc)
    {
        if (cam == null || pc == null)
        {
            return;
        }

        // Prefer a non-relay RaceHUD already present under this camera
        // (e.g. Player_LocalMulti.prefab embeds one under its camera child).
        RaceHUD hud = FindNonRelayHud(cam.GetComponentsInChildren<RaceHUD>(true));

        if (hud == null)
        {
            // Instantiate from template. Priority: assigned prefab → non-relay scene HUD → relay scene HUD (converted).
            GameObject template = ResolveHudTemplate();
            if (template == null)
            {
                Debug.LogWarning(
                    "[LocalMultiplayerDirector] No RaceHUD found in scene and _raceHudPrefab is unassigned. "
                    + "Assign _raceHudPrefab (RaceHudCanvasTemplate prefab) in the Inspector.",
                    this);
                return;
            }

            GameObject instance = Instantiate(template, cam.transform, false);
            instance.SetActive(true);

            // If the template was a relay HUD, convert every relay HUD in the clone to a per-player HUD.
            foreach (RaceHUD candidate in instance.GetComponentsInChildren<RaceHUD>(true))
            {
                if (candidate != null && candidate.IsRelay)
                {
                    candidate.ConfigureAsPerPlayerHud();
                }
            }

            hud = FindNonRelayHud(instance.GetComponentsInChildren<RaceHUD>(true));
        }

        if (hud == null)
        {
            Debug.LogWarning(
                "[LocalMultiplayerDirector] HUD template clone has no usable RaceHUD component.",
                this);
            return;
        }

        hud.Initialize(pc, cam);
    }

    /// <summary>Returns the first non-relay <see cref="RaceHUD"/> in <paramref name="candidates"/>, or null.</summary>
    private static RaceHUD FindNonRelayHud(RaceHUD[] candidates)
    {
        foreach (RaceHUD h in candidates)
        {
            if (h != null && !h.IsRelay)
            {
                return h;
            }
        }

        return null;
    }

    /// <summary>
    /// Resolves a template GameObject to clone for per-player HUDs.
    /// Priority: <see cref="_raceHudPrefab"/> → first non-relay scene HUD → relay scene HUD (will be converted after clone).
    /// </summary>
    private GameObject ResolveHudTemplate()
    {
        if (_raceHudPrefab != null)
        {
            return _raceHudPrefab;
        }

        RaceHUD[] sceneHuds = FindObjectsByType<RaceHUD>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        // Prefer a non-relay HUD (already has per-player layout, no conversion needed).
        foreach (RaceHUD h in sceneHuds)
        {
            if (h != null && !h.IsRelay)
            {
                return h.gameObject;
            }
        }

        // Fall back to any HUD in the scene (relay will be converted to per-player after clone).
        foreach (RaceHUD h in sceneHuds)
        {
            if (h != null)
            {
                return h.gameObject;
            }
        }

        return null;
    }

    public void ResetAllPlayersToSpawns()
    {
        if (_players == null || _players.Length == 0)
        {
            return;
        }

        for (int i = 0; i < _players.Length; i++)
        {
            PlayerController pc = _players[i];
            if (pc == null)
            {
                continue;
            }

            pc.ResetMovementState();
            int spawnIdx = Mathf.Clamp(pc.PlayerSlotIndex, 0, 3);
            if (_spawnPoints != null && spawnIdx < _spawnPoints.Length && _spawnPoints[spawnIdx] != null)
            {
                pc.transform.SetPositionAndRotation(_spawnPoints[spawnIdx].position, _spawnPoints[spawnIdx].rotation);
            }
        }
    }

    private static Rect GetViewportRect(int index, int total)
    {
        if (total <= 1)
        {
            return new Rect(0f, 0f, 1f, 1f);
        }

        if (total == 2)
        {
            return index == 0 ? new Rect(0f, 0f, 1f, 0.5f) : new Rect(0f, 0.5f, 1f, 0.5f);
        }

        if (total == 3)
        {
            switch (index)
            {
                case 0:
                    return new Rect(0f, 0.5f, 0.5f, 0.5f);
                case 1:
                    return new Rect(0.5f, 0.5f, 0.5f, 0.5f);
                default:
                    return new Rect(0.25f, 0f, 0.5f, 0.5f);
            }
        }

        // 4 players — quadrants: TL, TR, BL, BR
        switch (index)
        {
            case 0:
                return new Rect(0f, 0.5f, 0.5f, 0.5f);
            case 1:
                return new Rect(0.5f, 0.5f, 0.5f, 0.5f);
            case 2:
                return new Rect(0f, 0f, 0.5f, 0.5f);
            default:
                return new Rect(0.5f, 0f, 0.5f, 0.5f);
        }
    }
}
