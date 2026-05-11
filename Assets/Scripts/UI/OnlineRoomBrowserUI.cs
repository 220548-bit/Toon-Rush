using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Main-menu Photon room flow: create panel, browse panel with prefab rows, join by name, then loads <see cref="GameSceneCatalog.OnlineLobbyScene"/> on <see cref="EventBus.OnPhotonRoomJoined"/>.
/// Assign all UI in the Inspector — no runtime-generated layout.
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Toon Rush/UI/Online Room Browser UI")]
public class OnlineRoomBrowserUI : MonoBehaviourPunCallbacks
{
    [Header("Data")]
    [SerializeField] private GameSceneCatalog _gameSceneCatalog;

    [Header("Main actions (after connect)")]
    [Tooltip("Opens the create-room panel.")]
    [SerializeField]
    private Button _createRoomScreenButton;

    [Tooltip("Opens the browse / join-room panel and joins the Photon lobby for room list updates.")]
    [SerializeField]
    private Button _joinRoomScreenButton;

    [Header("Create room panel")]
    [SerializeField] private GameObject _createRoomPanel;

    [SerializeField] private TMP_InputField _createRoomNameInput;

    [SerializeField] private TMP_InputField _createRoomWagerInput;

    [Tooltip("Creates the room using name + wager, then closes the panel.")]
    [SerializeField]
    private Button _createRoomConfirmButton;

    [Header("Browse / join room panel")]
    [SerializeField] private GameObject _browseRoomsPanel;

    [Tooltip("Parent for instantiated row prefabs (e.g. ScrollRect content).")]
    [SerializeField]
    private RectTransform _roomListContent;

    [Tooltip("Prefab with OnlineRoomListRowView (room name, player count, join).")]
    [SerializeField]
    private OnlineRoomListRowView _roomRowPrefab;

    [SerializeField] private Button _refreshRoomListButton;

    [SerializeField] private TMP_InputField _joinByRoomNameInput;

    [SerializeField] private Button _joinRoomByNameButton;

    [SerializeField] private Button _joinRandomRoomButton;

    [Tooltip("Optional one-line message when create/join rejected for low balance.")]
    [SerializeField]
    private TMP_Text _optionalInsufficientFundsBanner;

    private readonly List<OnlineRoomListRowView> _rowPool = new List<OnlineRoomListRowView>(16);

    private bool _pendingRejoinLobbyForRefresh;

    private void Awake()
    {
        if (_createRoomScreenButton != null)
        {
            _createRoomScreenButton.onClick.AddListener(OpenCreateRoomPanel);
        }

        if (_joinRoomScreenButton != null)
        {
            _joinRoomScreenButton.onClick.AddListener(OpenBrowseRoomsPanel);
        }

        if (_createRoomConfirmButton != null)
        {
            _createRoomConfirmButton.onClick.AddListener(OnConfirmCreateRoom);
        }

        if (_refreshRoomListButton != null)
        {
            _refreshRoomListButton.onClick.AddListener(RefreshRoomList);
        }

        if (_joinRoomByNameButton != null)
        {
            _joinRoomByNameButton.onClick.AddListener(OnJoinRoomByNameClicked);
        }

        if (_joinRandomRoomButton != null)
        {
            _joinRandomRoomButton.onClick.AddListener(OnJoinRandomClicked);
        }
    }

    private void OnDestroy()
    {
        EventBus.OnPhotonRoomJoined -= HandlePhotonRoomJoined;
        EventBus.OnPhotonRoomFailed -= HandlePhotonRoomFailed;
        EventBus.OnInsufficientFunds -= OnGlobalInsufficientFundsBanner;
    }

    private void Start()
    {
        if (_gameSceneCatalog == null)
        {
            _gameSceneCatalog = FindFirstObjectByType<GameSceneCatalog>();
        }

        if (_createRoomPanel != null)
        {
            _createRoomPanel.SetActive(false);
        }

        if (_browseRoomsPanel != null)
        {
            _browseRoomsPanel.SetActive(false);
        }

        if (_optionalInsufficientFundsBanner != null)
        {
            _optionalInsufficientFundsBanner.gameObject.SetActive(false);
        }

        EventBus.OnPhotonRoomJoined += HandlePhotonRoomJoined;
        EventBus.OnPhotonRoomFailed += HandlePhotonRoomFailed;
        EventBus.OnInsufficientFunds += OnGlobalInsufficientFundsBanner;
    }

    private void OpenCreateRoomPanel()
    {
        if (_browseRoomsPanel != null)
        {
            _browseRoomsPanel.SetActive(false);
        }

        if (_createRoomPanel != null)
        {
            _createRoomPanel.SetActive(true);
        }
    }

    private void OpenBrowseRoomsPanel()
    {
        if (_createRoomPanel != null)
        {
            _createRoomPanel.SetActive(false);
        }

        if (_browseRoomsPanel != null)
        {
            _browseRoomsPanel.SetActive(true);
        }

        TryJoinLobby();
    }

    private void HandlePhotonRoomJoined()
    {
        StartCoroutine(LoadOnlineLobbyAfterJoinWhenReady());
    }

    /// <summary>Let room CustomProperties/player list settle before loading lobby UI.</summary>
    private System.Collections.IEnumerator LoadOnlineLobbyAfterJoinWhenReady()
    {
        if (_gameSceneCatalog == null || string.IsNullOrWhiteSpace(_gameSceneCatalog.OnlineLobbyScene))
        {
            Debug.LogError("[OnlineRoomBrowserUI] Assign GameSceneCatalog with OnlineLobbyScene.");
            yield break;
        }

        if (!SceneLoader.IsSceneInBuild(_gameSceneCatalog.OnlineLobbyScene))
        {
            Debug.LogError($"[OnlineRoomBrowserUI] Scene \"{_gameSceneCatalog.OnlineLobbyScene}\" is not in Build Settings.");
            yield break;
        }

        for (int i = 0; i < 5 && PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null; i++)
        {
            yield return null;
        }

        SceneLoader.Load(_gameSceneCatalog.OnlineLobbyScene, UnityEngine.SceneManagement.LoadSceneMode.Single);
    }

    private void HandlePhotonRoomFailed(string reason)
    {
        Debug.LogWarning("[OnlineRoomBrowserUI] " + reason);
    }

    private void TryJoinLobby()
    {
        if (!PhotonNetwork.IsConnected || PhotonNetwork.NetworkClientState != ClientState.ConnectedToMasterServer)
        {
            return;
        }

        if (PhotonNetwork.InRoom)
        {
            return;
        }

        if (!PhotonNetwork.InLobby)
        {
            PhotonNetwork.JoinLobby();
        }
    }

    /// <summary>Leave lobby (if needed) and rejoin so <see cref="OnRoomListUpdate"/> fires again.</summary>
    private void RefreshRoomList()
    {
        if (!PhotonNetwork.IsConnected || PhotonNetwork.NetworkClientState != ClientState.ConnectedToMasterServer)
        {
            return;
        }

        if (PhotonNetwork.InRoom)
        {
            return;
        }

        if (!PhotonNetwork.InLobby)
        {
            TryJoinLobby();
            return;
        }

        _pendingRejoinLobbyForRefresh = true;
        PhotonNetwork.LeaveLobby();
    }

    public override void OnConnectedToMaster()
    {
        base.OnConnectedToMaster();
        if (_browseRoomsPanel != null && _browseRoomsPanel.activeSelf)
        {
            TryJoinLobby();
        }
    }

    public override void OnLeftLobby()
    {
        base.OnLeftLobby();
        if (_pendingRejoinLobbyForRefresh)
        {
            _pendingRejoinLobbyForRefresh = false;
            TryJoinLobby();
        }
    }

    public override void OnJoinedLobby()
    {
        base.OnJoinedLobby();
    }

    public override void OnRoomListUpdate(List<RoomInfo> roomList)
    {
        if (_roomListContent == null || _roomRowPrefab == null)
        {
            return;
        }

        if (_browseRoomsPanel != null && !_browseRoomsPanel.activeSelf)
        {
            return;
        }

        ClearRoomRows();

        for (int i = 0; i < roomList.Count; i++)
        {
            RoomInfo info = roomList[i];
            if (!info.IsOpen || info.RemovedFromList)
            {
                continue;
            }

            OnlineRoomListRowView row = Instantiate(_roomRowPrefab, _roomListContent);
            row.gameObject.SetActive(true);
            string capturedName = info.Name;
            int capturedWager = ResolveRoomListWagerOrNegativeOne(info);
            row.Bind(
                info.Name,
                info.PlayerCount,
                info.MaxPlayers,
                capturedWager,
                () => TryJoinRoom(capturedName, capturedWager));
            _rowPool.Add(row);
        }
    }

    private void ClearRoomRows()
    {
        for (int i = 0; i < _rowPool.Count; i++)
        {
            if (_rowPool[i] != null)
            {
                Destroy(_rowPool[i].gameObject);
            }
        }

        _rowPool.Clear();
    }

    private void TryJoinRoom(string roomName, int wagerFromListOrNegativeOne = -1)
    {
        if (OnlineRoomManager.Instance == null)
        {
            Debug.LogError("[OnlineRoomBrowserUI] OnlineRoomManager missing.");
            return;
        }

        if (wagerFromListOrNegativeOne >= 0)
        {
            ICurrencyService cur = CurrencyServiceLocator.Service;
            if (cur.CachedBalance < wagerFromListOrNegativeOne)
            {
                EventBus.FireInsufficientFunds(wagerFromListOrNegativeOne, cur.CachedBalance);
                Debug.LogWarning("[OnlineRoomBrowserUI] Not enough currency to match this room wager.");
                ShowInsufficientBanner(wagerFromListOrNegativeOne, cur.CachedBalance);
                return;
            }
        }

        OnlineRoomManager.Instance.JoinRoom(roomName);
    }

    private void OnConfirmCreateRoom()
    {
        if (OnlineRoomManager.Instance == null)
        {
            Debug.LogError("[OnlineRoomBrowserUI] OnlineRoomManager missing.");
            return;
        }

        string name = _createRoomNameInput != null ? _createRoomNameInput.text.Trim() : string.Empty;
        int wager = 0;
        if (_createRoomWagerInput != null && int.TryParse(_createRoomWagerInput.text.Trim(), out int w))
        {
            wager = Mathf.Max(0, w);
        }

        ICurrencyService cur = CurrencyServiceLocator.Service;
        if (wager > 0 && cur.CachedBalance < wager)
        {
            EventBus.FireInsufficientFunds(wager, cur.CachedBalance);
            Debug.LogWarning("[OnlineRoomBrowserUI] Cannot create room: insufficient currency for wager.");
            ShowInsufficientBanner(wager, cur.CachedBalance);
            return;
        }

        OnlineRoomManager.Instance.CreateRoom(name, wager);
        if (_createRoomPanel != null)
        {
            _createRoomPanel.SetActive(false);
        }
    }

    private void OnJoinRoomByNameClicked()
    {
        string name = _joinByRoomNameInput != null ? _joinByRoomNameInput.text.Trim() : string.Empty;
        TryJoinRoom(name, wagerFromListOrNegativeOne: -1);
    }

    private void OnJoinRandomClicked()
    {
        if (OnlineRoomManager.Instance != null)
        {
            OnlineRoomManager.Instance.JoinRandomRoom();
        }
    }

    private static int ResolveRoomListWagerOrNegativeOne(RoomInfo info)
    {
        if (info.CustomProperties == null ||
            !info.CustomProperties.TryGetValue(OnlineRoomManager.RoomPropWager, out object o))
        {
            return -1;
        }

        try
        {
            return Mathf.Max(0, System.Convert.ToInt32(o));
        }
        catch
        {
            return -1;
        }
    }

    private void OnGlobalInsufficientFundsBanner(int need, int have)
    {
        ShowInsufficientBanner(need, have);
    }

    private void ShowInsufficientBanner(int need, int have)
    {
        if (_optionalInsufficientFundsBanner == null)
        {
            return;
        }

        _optionalInsufficientFundsBanner.gameObject.SetActive(true);
        _optionalInsufficientFundsBanner.text = $"Need {need:N0}, have {have:N0}";
    }
}
