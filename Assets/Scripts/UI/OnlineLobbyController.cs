using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// In-room lobby: player rows (prefab), master wager, ready/start/back. Assign all UI in the Inspector.
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Toon Rush/UI/Online Lobby Controller")]
public class OnlineLobbyController : MonoBehaviourPunCallbacks
{
    public const string PlayerPropCharIndex = "charIndex";
    public const string PlayerPropIsReady = "isReady";

    [Header("Characters (optional)")]
    [Tooltip("Overrides GameSceneCatalog.CharacterRegistry when set. Otherwise catalog or Resources/ToonRush/CharacterRegistry.")]
    [SerializeField]
    private CharacterRegistry _characterRegistry;

    [Header("Scenes (optional overrides)")]
    [Tooltip("If set, used for PhotonNetwork.LoadLevel instead of GameSceneCatalog.RaceSceneName.")]
    [SerializeField]
    private string _raceSceneNameOverride;

    [Tooltip("If set, used when leaving lobby instead of GameSceneCatalog.MainMenuSceneName.")]
    [SerializeField]
    private string _mainMenuSceneNameOverride;

    [Tooltip("Optional: central catalog. Scene names fall back here when overrides above are empty.")]
    [SerializeField]
    private GameSceneCatalog _gameSceneCatalog;

    [Header("Map (optional)")]
    [Tooltip("If set, overrides GameSceneCatalog.MapRegistry for this lobby UI.")]
    [SerializeField]
    private MapRegistry _mapRegistry;

    [SerializeField] private Button _mapPrevButton;

    [SerializeField] private Button _mapNextButton;

    [SerializeField] private TMP_Text _mapNameText;

    [SerializeField] private Image _mapPreviewImage;

    [Header("Player list")]
    [Tooltip("Parent for row prefab instances (e.g. VerticalLayoutGroup content).")]
    [SerializeField]
    private RectTransform _playerRowsParent;

    [Tooltip("Prefab with OnlineLobbyPlayerRowView (nickname, char label, ready, prev/next if local).")]
    [SerializeField]
    private OnlineLobbyPlayerRowView _playerRowPrefab;

    [Header("Wager")]
    [SerializeField] private TMP_InputField _wagerInputMaster;

    [SerializeField] private TMP_Text _wagerReadoutAll;

    [Header("Actions")]
    [SerializeField] private Button _readyButton;

    [Tooltip("Master only. In compact lobby mode (map popup wired), assign the Start button inside the popup so it stays hidden until Map is opened.")]
    [SerializeField]
    private Button _startRaceButton;

    [SerializeField] private Button _backButton;

    [Header("Master map popup (compact lobby)")]
    [Tooltip("Master-only control. Opens an overlay with map + Start. Assign together with Master Map Popup Root.")]
    [SerializeField]
    private Button _openMasterMapPopupButton;

    [Tooltip("Panel root (inactive in scene recommended). Typically contains map picker + Start Race.")]
    [SerializeField]
    private GameObject _masterMapPopupRoot;

    [SerializeField]
    private Button _closeMasterMapPopupButton;

    private readonly Dictionary<int, OnlineLobbyPlayerRowView> _rowsByActor = new Dictionary<int, OnlineLobbyPlayerRowView>(8);

    private bool _leaveToMainMenuInProgress;

    private bool _masterMapPopupOpen;

    private void Awake()
    {
        OfflineLocalLobbyController offline = GetComponent<OfflineLocalLobbyController>();
        if (offline != null)
        {
            offline.enabled = false;
        }

        EnsureMasterMapPopupInitiallyClosed();
    }

    /// <summary>When using map popup UX, popup starts closed so stray Start race is hidden until opened.</summary>
    private void EnsureMasterMapPopupInitiallyClosed()
    {
        _masterMapPopupOpen = false;
        if (_masterMapPopupRoot != null && UsesMasterMapPopupLayout())
        {
            _masterMapPopupRoot.SetActive(false);
        }
    }

    /// <summary>Both <see cref="_openMasterMapPopupButton"/> and <see cref="_masterMapPopupRoot"/> assigned — compact lobby mode.</summary>
    private bool UsesMasterMapPopupLayout()
    {
        return _masterMapPopupRoot != null && _openMasterMapPopupButton != null;
    }

    private void Start()
    {
        StartCoroutine(CoLobbyBootstrapAfterPhoton());
    }

    /// <summary>Online lobby scene loads after <see cref="EventBus.FireOnPhotonRoomJoined"/> — we often miss serialized room/player state for one frame.</summary>
    private System.Collections.IEnumerator CoLobbyBootstrapAfterPhoton()
    {
        ValidateUiAssignment();
        WireButtons();

        for (int warmup = 0; warmup < 3; warmup++)
        {
            yield return null;
        }

        EnsureMapIndexOnRoomIfMaster();

        RefreshLobbyFromPhoton();

        const int retries = 12;
        for (int i = 0; i < retries && PhotonNetwork.InRoom; i++)
        {
            yield return null;
            RefreshLobbyFromPhoton();

            Hashtable props = PhotonNetwork.CurrentRoom != null ? PhotonNetwork.CurrentRoom.CustomProperties : null;
            int wager = PhotonRoomPropReader.ReadNonNegativeInt(props, OnlineRoomManager.RoomPropWager, 0);
            if (PhotonNetwork.PlayerList.Length > 0 || wager > 0)
            {
                break;
            }
        }
    }

    private void RefreshLobbyFromPhoton()
    {
        if (!PhotonNetwork.InRoom)
        {
            return;
        }

        if (!PhotonNetwork.IsMasterClient && _masterMapPopupOpen)
        {
            SetMasterMapPopupOpen(false);
        }

        EnsureMapIndexOnRoomIfMaster();
        RebuildPlayerRows();
        RefreshWagerUi();
        RefreshMapSelectionUi();
        RefreshMasterMapPopupButton();
        RefreshStartButton();
        UpdateWagerInputVisibility();
        UpdateMapNavigationVisibility();
    }

    private void SetMasterMapPopupOpen(bool open)
    {
        if (!PhotonNetwork.IsMasterClient)
        {
            open = false;
        }

        bool usePopup = UsesMasterMapPopupLayout();
        _masterMapPopupOpen = open && usePopup;
        if (_masterMapPopupRoot != null && usePopup)
        {
            _masterMapPopupRoot.SetActive(_masterMapPopupOpen);
        }

        RefreshStartButton();
        UpdateMapNavigationVisibility();
    }

    private void OnOpenMasterMapPopupClicked()
    {
        SetMasterMapPopupOpen(true);
    }

    private void OnCloseMasterMapPopupClicked()
    {
        SetMasterMapPopupOpen(false);
    }

    private void RefreshMasterMapPopupButton()
    {
        if (_openMasterMapPopupButton == null)
        {
            return;
        }

        bool usePopup = UsesMasterMapPopupLayout();
        bool master = PhotonNetwork.InRoom && PhotonNetwork.IsMasterClient;
        _openMasterMapPopupButton.gameObject.SetActive(master && usePopup);
    }

    public override void OnJoinedRoom()
    {
        RefreshLobbyFromPhoton();
    }

    public override void OnLeftRoom()
    {
        if (_playerRowsParent != null)
        {
            for (int i = _playerRowsParent.childCount - 1; i >= 0; i--)
            {
                Destroy(_playerRowsParent.GetChild(i).gameObject);
            }
        }

        _rowsByActor.Clear();
        _masterMapPopupOpen = false;
        if (_masterMapPopupRoot != null)
        {
            _masterMapPopupRoot.SetActive(false);
        }
    }

    private void ValidateUiAssignment()
    {
        if (_playerRowsParent == null)
        {
            Debug.LogError("[OnlineLobbyController] Assign Player Rows Parent.", this);
        }

        if (_playerRowPrefab == null)
        {
            Debug.LogError("[OnlineLobbyController] Assign Player Row Prefab.", this);
        }

        if (_wagerReadoutAll == null)
        {
            Debug.LogError("[OnlineLobbyController] Assign Wager Readout All (TMP_Text).", this);
        }

        if (_wagerInputMaster == null)
        {
            Debug.LogWarning("[OnlineLobbyController] Wager Input not assigned; host cannot change wager in UI.", this);
        }

        if (_readyButton == null || _startRaceButton == null || _backButton == null)
        {
            Debug.LogError("[OnlineLobbyController] Assign Ready, Start Race, and Back buttons.", this);
        }

        if (string.IsNullOrWhiteSpace(ResolveRaceSceneForStart()))
        {
            Debug.LogError(
                "[OnlineLobbyController] No race scene: set Map Registry + maps, Race Scene Name Override, or GameSceneCatalog.RaceSceneName.",
                this);
        }

        if (string.IsNullOrWhiteSpace(ResolveMainMenuSceneName()))
        {
            Debug.LogWarning(
                "[OnlineLobbyController] No main menu scene set; Back may not load a scene. Set Main Menu Scene Name Override or GameSceneCatalog.",
                this);
        }

        CharacterRegistry creg = ResolveCharacterRegistry();
        if (creg == null || !creg.IsValid)
        {
            Debug.LogWarning(
                "[OnlineLobbyController] No CharacterRegistry: assign on catalog, this component, or add Resources/ToonRush/CharacterRegistry. Lobby will show a single default label until configured.",
                this);
        }

        bool hasMapOpenBtn = _openMasterMapPopupButton != null;
        bool hasMapPopupRoot = _masterMapPopupRoot != null;
        if (hasMapOpenBtn ^ hasMapPopupRoot)
        {
            Debug.LogWarning(
                "[OnlineLobbyController] Master map popup: assign both \"Open Master Map Popup\" button and \"Master Map Popup Root\", or leave both empty.",
                this);
        }
    }

    private string ResolveRaceSceneName()
    {
        if (!string.IsNullOrWhiteSpace(_raceSceneNameOverride))
        {
            return _raceSceneNameOverride.Trim();
        }

        if (_gameSceneCatalog != null && !string.IsNullOrWhiteSpace(_gameSceneCatalog.RaceSceneName))
        {
            return _gameSceneCatalog.RaceSceneName.Trim();
        }

        return null;
    }

    private string ResolveMainMenuSceneName()
    {
        if (!string.IsNullOrWhiteSpace(_mainMenuSceneNameOverride))
        {
            return _mainMenuSceneNameOverride.Trim();
        }

        if (_gameSceneCatalog != null && !string.IsNullOrWhiteSpace(_gameSceneCatalog.MainMenuSceneName))
        {
            return _gameSceneCatalog.MainMenuSceneName.Trim();
        }

        return null;
    }

    private MapRegistry ResolveMapRegistry()
    {
        if (_mapRegistry != null)
        {
            return _mapRegistry;
        }

        return _gameSceneCatalog != null ? _gameSceneCatalog.MapRegistry : null;
    }

    private CharacterRegistry ResolveCharacterRegistry()
    {
        return CharacterRegistry.Resolve(_characterRegistry, _gameSceneCatalog);
    }

    private int GetCharacterSelectionCount()
    {
        CharacterRegistry reg = ResolveCharacterRegistry();
        return reg != null && reg.IsValid ? reg.CharacterCount : 1;
    }

    private int GetRoomMapIndex()
    {
        if (!PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom == null)
        {
            return 0;
        }

        return PhotonRoomPropReader.ReadNonNegativeInt(
            PhotonNetwork.CurrentRoom.CustomProperties,
            OnlineRoomManager.RoomPropMapIndex,
            0);
    }

    private void EnsureMapIndexOnRoomIfMaster()
    {
        if (!PhotonNetwork.IsMasterClient || !PhotonNetwork.InRoom)
        {
            return;
        }

        MapRegistry reg = ResolveMapRegistry();
        if (reg == null || reg.maps == null || reg.maps.Length == 0)
        {
            return;
        }

        if (PhotonNetwork.CurrentRoom.CustomProperties != null
            && PhotonNetwork.CurrentRoom.CustomProperties.ContainsKey(OnlineRoomManager.RoomPropMapIndex))
        {
            return;
        }

        var h = new Hashtable { { OnlineRoomManager.RoomPropMapIndex, 0 } };
        PhotonNetwork.CurrentRoom.SetCustomProperties(h);
    }

    private void RefreshMapSelectionUi()
    {
        MapRegistry reg = ResolveMapRegistry();
        if (reg == null || reg.maps == null || reg.maps.Length == 0)
        {
            if (_mapNameText != null)
            {
                _mapNameText.text = string.Empty;
            }

            if (_mapPreviewImage != null)
            {
                _mapPreviewImage.sprite = null;
            }

            return;
        }

        int idx = GetRoomMapIndex();
        idx = Mathf.Clamp(idx, 0, reg.maps.Length - 1);
        MapData md = reg.maps[idx];
        if (_mapNameText != null)
        {
            _mapNameText.text = md != null ? md.mapName : string.Empty;
        }

        if (_mapPreviewImage != null)
        {
            _mapPreviewImage.sprite = md != null ? md.previewImage : null;
        }
    }

    private void UpdateMapNavigationVisibility()
    {
        MapRegistry mr = ResolveMapRegistry();
        bool master = PhotonNetwork.IsMasterClient;
        bool hasMaps = mr != null && mr.maps != null && mr.maps.Length > 0;
        bool usePopup = UsesMasterMapPopupLayout();
        bool navVisible = master && hasMaps && (!usePopup || _masterMapPopupOpen);

        if (_mapPrevButton != null)
        {
            _mapPrevButton.gameObject.SetActive(navVisible);
        }

        if (_mapNextButton != null)
        {
            _mapNextButton.gameObject.SetActive(navVisible);
        }
    }

    private void OnMapPrevClicked()
    {
        DeltaRoomMap(-1);
    }

    private void OnMapNextClicked()
    {
        DeltaRoomMap(1);
    }

    private void DeltaRoomMap(int delta)
    {
        MapRegistry reg = ResolveMapRegistry();
        if (!PhotonNetwork.IsMasterClient || reg == null || reg.maps == null || reg.maps.Length == 0)
        {
            return;
        }

        int idx = GetRoomMapIndex();
        int n = reg.maps.Length;
        idx = ((idx + delta) % n + n) % n;
        var h = new Hashtable { { OnlineRoomManager.RoomPropMapIndex, idx } };
        PhotonNetwork.CurrentRoom.SetCustomProperties(h);
    }

    private string ResolveRaceSceneForStart()
    {
        MapRegistry reg = ResolveMapRegistry();
        if (reg != null && reg.maps != null && reg.maps.Length > 0)
        {
            int idx = GetRoomMapIndex();
            idx = Mathf.Clamp(idx, 0, reg.maps.Length - 1);
            MapData md = reg.maps[idx];
            if (md != null && !string.IsNullOrWhiteSpace(md.sceneName))
            {
                return md.sceneName.Trim();
            }
        }

        return ResolveRaceSceneName();
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        RefreshLobbyFromPhoton();
    }

    private void UpdateWagerInputVisibility()
    {
        if (_wagerInputMaster == null)
        {
            return;
        }

        bool master = PhotonNetwork.IsMasterClient;
        _wagerInputMaster.gameObject.SetActive(master);
        bool soloLobby = PhotonNetwork.InRoom && PhotonNetwork.PlayerList.Length <= 1;
        _wagerInputMaster.interactable = master && soloLobby;
    }

    private void OnDestroy()
    {
        if (_readyButton != null)
        {
            _readyButton.onClick.RemoveListener(OnReadyClicked);
        }

        if (_startRaceButton != null)
        {
            _startRaceButton.onClick.RemoveListener(OnStartRaceClicked);
        }

        if (_backButton != null)
        {
            _backButton.onClick.RemoveListener(OnBackClicked);
        }

        if (_wagerInputMaster != null)
        {
            _wagerInputMaster.onEndEdit.RemoveListener(OnWagerEndEdit);
        }

        if (_mapPrevButton != null)
        {
            _mapPrevButton.onClick.RemoveListener(OnMapPrevClicked);
        }

        if (_mapNextButton != null)
        {
            _mapNextButton.onClick.RemoveListener(OnMapNextClicked);
        }

        if (_openMasterMapPopupButton != null)
        {
            _openMasterMapPopupButton.onClick.RemoveListener(OnOpenMasterMapPopupClicked);
        }

        if (_closeMasterMapPopupButton != null)
        {
            _closeMasterMapPopupButton.onClick.RemoveListener(OnCloseMasterMapPopupClicked);
        }
    }

    private void WireButtons()
    {
        if (_readyButton != null)
        {
            _readyButton.onClick.AddListener(OnReadyClicked);
        }

        if (_startRaceButton != null)
        {
            _startRaceButton.onClick.AddListener(OnStartRaceClicked);
        }

        if (_backButton != null)
        {
            _backButton.onClick.AddListener(OnBackClicked);
        }

        if (_wagerInputMaster != null)
        {
            _wagerInputMaster.onEndEdit.AddListener(OnWagerEndEdit);
        }

        if (_mapPrevButton != null)
        {
            _mapPrevButton.onClick.AddListener(OnMapPrevClicked);
        }

        if (_mapNextButton != null)
        {
            _mapNextButton.onClick.AddListener(OnMapNextClicked);
        }

        if (_openMasterMapPopupButton != null)
        {
            _openMasterMapPopupButton.onClick.AddListener(OnOpenMasterMapPopupClicked);
        }

        if (_closeMasterMapPopupButton != null)
        {
            _closeMasterMapPopupButton.onClick.AddListener(OnCloseMasterMapPopupClicked);
        }

        UpdateWagerInputVisibility();
        UpdateMapNavigationVisibility();
    }

    private void OnReadyClicked()
    {
        if (!PhotonNetwork.InRoom || !PhotonNetwork.IsMessageQueueRunning)
        {
            return;
        }

        bool current = false;
        if (PhotonNetwork.LocalPlayer.CustomProperties.TryGetValue(PlayerPropIsReady, out object v) && v is bool b)
        {
            current = b;
        }

        var h = new Hashtable { { PlayerPropIsReady, !current } };
        PhotonNetwork.LocalPlayer.SetCustomProperties(h);
    }

    private void OnWagerEndEdit(string _)
    {
        if (!PhotonNetwork.IsMasterClient || !PhotonNetwork.InRoom || _wagerInputMaster == null)
        {
            return;
        }

        if (PhotonNetwork.PlayerList.Length > 1)
        {
            RefreshWagerUi();
            return;
        }

        if (!int.TryParse(_wagerInputMaster.text.Trim(), out int wager) || wager < 0)
        {
            wager = 0;
        }

        wager = ClampWagerToPolicy(wager);

        var h = new Hashtable { { OnlineRoomManager.RoomPropWager, wager } };
        PhotonNetwork.CurrentRoom.SetCustomProperties(h);
    }

    private static int ClampWagerToPolicy(int wager)
    {
        wager = Mathf.Max(0, wager);

        ICurrencyService cur = CurrencyServiceLocator.Service;
        int capByBalance = Mathf.Max(0, cur.CachedBalance);

        if (CurrencyServiceLocator.MaxLobbyWager > 0)
        {
            capByBalance = Mathf.Min(capByBalance, CurrencyServiceLocator.MaxLobbyWager);
        }

        return Mathf.Min(wager, capByBalance);
    }

    private void OnStartRaceClicked()
    {
        if (!PhotonNetwork.IsMasterClient || !AllPlayersReady())
        {
            return;
        }

        string raceScene = ResolveRaceSceneForStart();
        if (string.IsNullOrWhiteSpace(raceScene))
        {
            Debug.LogError("[OnlineLobbyController] Race scene name not set.");
            return;
        }

        OfflineLocalMatchConfig.SetGameModeOnlineFromMenu();
        PhotonNetwork.LoadLevel(raceScene);
    }

    private void OnBackClicked()
    {
        if (_leaveToMainMenuInProgress)
        {
            return;
        }

        StartCoroutine(CoLeaveRoomThenGoToMainMenu());
    }

    private System.Collections.IEnumerator CoLeaveRoomThenGoToMainMenu()
    {
        _leaveToMainMenuInProgress = true;
        if (_backButton != null)
        {
            _backButton.interactable = false;
        }

        PhotonNetwork.AutomaticallySyncScene = false;

        if (PhotonNetwork.InRoom)
        {
            PhotonNetwork.LeaveRoom();
            while (PhotonNetwork.InRoom)
            {
                yield return null;
            }
        }

        yield return PhotonLeaveRoomSafety.WaitUntilPastRoomLeaving();

        yield return null;

        NavigateToMainMenuAfterRoomLeft();

        _leaveToMainMenuInProgress = false;
        if (_backButton != null)
        {
            _backButton.interactable = true;
        }
    }

    /// <summary>
    /// Online lobby is loaded from <see cref="OnlineRoomBrowserUI"/> via <see cref="SceneLoader.Load"/> without always changing <see cref="GameManager.GameState"/>.
    /// If we're already marked <see cref="GameManager.GameState.MainMenu"/>, <see cref="GameManager.SetState"/> is a no-op — still load the menu scene explicitly.
    /// </summary>
    private void NavigateToMainMenuAfterRoomLeft()
    {
        if (GameManager.Instance != null)
        {
            GameManager gm = GameManager.Instance;
            if (gm.CurrentState != GameManager.GameState.MainMenu)
            {
                gm.SetState(GameManager.GameState.MainMenu);
                return;
            }

            LoadMainMenuSceneIfConfigured();
            return;
        }

        LoadMainMenuSceneIfConfigured();
    }

    private void LoadMainMenuSceneIfConfigured()
    {
        string mainMenu = ResolveMainMenuSceneName();
        if (string.IsNullOrWhiteSpace(mainMenu))
        {
            Debug.LogWarning("[OnlineLobbyController] Main menu scene not configured; assign GameSceneCatalog or Main Menu Scene Name Override.", this);
            return;
        }

        if (!SceneLoader.IsSceneInBuild(mainMenu))
        {
            Debug.LogWarning($"[OnlineLobbyController] Main menu scene \"{mainMenu}\" is not in Build Settings.", this);
            return;
        }

        SceneLoader.Load(mainMenu, LoadSceneMode.Single);
    }

    private bool AllPlayersReady()
    {
        if (!PhotonNetwork.InRoom || PhotonNetwork.PlayerList.Length == 0)
        {
            return false;
        }

        for (int i = 0; i < PhotonNetwork.PlayerList.Length; i++)
        {
            Player p = PhotonNetwork.PlayerList[i];
            if (!p.CustomProperties.TryGetValue(PlayerPropIsReady, out object r) || r is not bool ok || !ok)
            {
                return false;
            }
        }

        return true;
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        RebuildPlayerRows();
        RefreshWagerUi();
        RefreshStartButton();
        UpdateWagerInputVisibility();
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        RebuildPlayerRows();
        RefreshWagerUi();
        RefreshStartButton();
        UpdateWagerInputVisibility();
    }

    public override void OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps)
    {
        if (changedProps == null)
        {
            return;
        }

        if (changedProps.ContainsKey(PlayerPropCharIndex) || changedProps.ContainsKey(PlayerPropIsReady))
        {
            if (_rowsByActor.TryGetValue(targetPlayer.ActorNumber, out OnlineLobbyPlayerRowView row))
            {
                row.Refresh(targetPlayer);
            }
        }

        RefreshStartButton();
    }

    public override void OnRoomPropertiesUpdate(Hashtable propertiesThatChanged)
    {
        if (propertiesThatChanged == null)
        {
            return;
        }

        if (propertiesThatChanged.ContainsKey(OnlineRoomManager.RoomPropWager))
        {
            RefreshWagerUi();
        }

        if (propertiesThatChanged.ContainsKey(OnlineRoomManager.RoomPropMapIndex))
        {
            RefreshMapSelectionUi();
            UpdateMapNavigationVisibility();
        }
    }

    private void RebuildPlayerRows()
    {
        if (_playerRowsParent == null || _playerRowPrefab == null)
        {
            return;
        }

        for (int i = _playerRowsParent.childCount - 1; i >= 0; i--)
        {
            Destroy(_playerRowsParent.GetChild(i).gameObject);
        }

        _rowsByActor.Clear();

        List<Player> list = new List<Player>(PhotonNetwork.PlayerList);
        list.Sort((a, b) => a.ActorNumber.CompareTo(b.ActorNumber));

        CharacterRegistry reg = ResolveCharacterRegistry();

        for (int i = 0; i < list.Count; i++)
        {
            Player p = list[i];
            OnlineLobbyPlayerRowView row = Instantiate(_playerRowPrefab, _playerRowsParent);
            row.gameObject.SetActive(true);
            row.Bind(this, p, reg);
            _rowsByActor[p.ActorNumber] = row;
        }
    }

    private void RefreshWagerUi()
    {
        Hashtable props = PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null
            ? PhotonNetwork.CurrentRoom.CustomProperties
            : null;

        int wager = PhotonRoomPropReader.ReadNonNegativeInt(props, OnlineRoomManager.RoomPropWager, 0);

        int players = PhotonNetwork.InRoom ? PhotonNetwork.PlayerList.Length : 1;
        int pool = Mathf.Max(0, wager) * Mathf.Max(1, players);

        if (_wagerReadoutAll != null)
        {
            _wagerReadoutAll.text = PhotonNetwork.InRoom
                ? $"Entry: {wager} • Pool: {pool}"
                : "Entry: — • Pool: —";
        }

        if (_wagerInputMaster != null && PhotonNetwork.IsMasterClient)
        {
            _wagerInputMaster.SetTextWithoutNotify(wager.ToString());
        }

        UpdateWagerInputVisibility();
    }

    private void RefreshStartButton()
    {
        if (_startRaceButton == null)
        {
            return;
        }

        bool master = PhotonNetwork.IsMasterClient;
        bool usePopup = UsesMasterMapPopupLayout();
        bool showStart = master && (!usePopup || _masterMapPopupOpen);
        _startRaceButton.gameObject.SetActive(showStart);
        _startRaceButton.interactable = showStart && AllPlayersReady();
    }

    /// <summary>Called from <see cref="OnlineLobbyPlayerRowView"/> for the local player only.</summary>
    public void RequestCharDelta(Player forPlayer, int delta)
    {
        if (!forPlayer.IsLocal || !PhotonNetwork.InRoom)
        {
            return;
        }

        int idx = 0;
        if (forPlayer.CustomProperties.TryGetValue(PlayerPropCharIndex, out object v))
        {
            if (v is int i)
            {
                idx = i;
            }
            else if (v is byte b)
            {
                idx = b;
            }
        }

        int n = GetCharacterSelectionCount();
        idx = ((idx + delta) % n + n) % n;
        var h = new Hashtable { { PlayerPropCharIndex, idx } };
        forPlayer.SetCustomProperties(h);
    }
}
