using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine;

/// <summary>
/// Photon visibility for the main menu when <see cref="GameManager.NetworkSessionMode"/> is <see cref="GameManager.NetworkSessionMode.Photon"/>.
/// <see cref="MainMenuPlayFabAuthController"/> triggers <see cref="ConnectUsingPlayFabDerivedNickname"/> (no nickname field / manual connect).
/// Flow: hidden during auth suppression → <b>Connecting</b> → only <see cref="_mainMenuPanel"/>.
/// Listens to <see cref="PhotonNetworkSession"/> so UI updates when this lives on an always-active object.
/// </summary>
[DefaultExecutionOrder(55)]
[DisallowMultipleComponent]
public class PhotonMainMenuConnection : MonoBehaviour
{
    public const string NicknamePlayerPrefsKey = "ToonRush_PhotonNickname";

    [Header("Panels (assign your scene objects)")]
    [Tooltip("Shown after Photon reaches master (solo / multiplayer / etc.).")]
    [SerializeField]
    private GameObject _mainMenuPanel;

    [Tooltip("Shown while connecting to Photon after PlayFab login.")]
    [SerializeField]
    private GameObject _connectingRoot;

    [Tooltip("Optional. Photon disconnect reason.")]
    [SerializeField]
    private TMP_Text _statusText;

    private bool _connectInProgress;

    /// <summary>When true, main + connecting stay hidden until <see cref="ConnectUsingPlayFabDerivedNickname"/>.</summary>
    private bool _suppressPhotonMenuPanelsForEmailAuth;

    private void OnEnable()
    {
        PhotonNetworkSession.ConnectedToMaster += HandlePhotonConnectedToMaster;
        PhotonNetworkSession.Disconnected += HandlePhotonDisconnected;

        ApplyVisibilityForNetworkMode();
    }

    private void OnDisable()
    {
        PhotonNetworkSession.ConnectedToMaster -= HandlePhotonConnectedToMaster;
        PhotonNetworkSession.Disconnected -= HandlePhotonDisconnected;
    }

    private void Awake()
    {
        if (UsePhotonMenuGate() && _mainMenuPanel != null)
        {
            _mainMenuPanel.SetActive(false);
        }
    }

    private void Start()
    {
        ApplyVisibilityForNetworkMode();
    }

    private void HandlePhotonConnectedToMaster()
    {
        if (!UsePhotonMenuGate())
        {
            return;
        }

        if (_suppressPhotonMenuPanelsForEmailAuth)
        {
            return;
        }

        if (!HasPhotonPanelRefs())
        {
            return;
        }

        _connectInProgress = false;
        ShowMainMenuOnly();
    }

    private void HandlePhotonDisconnected(DisconnectCause cause)
    {
        if (!UsePhotonMenuGate())
        {
            return;
        }

        if (cause == DisconnectCause.ApplicationQuit)
        {
            return;
        }

        if (_suppressPhotonMenuPanelsForEmailAuth)
        {
            HideAllPhotonGatePanelsQuietly();
            return;
        }

        if (_statusText != null)
        {
            _statusText.text = cause.ToString();
        }

        _connectInProgress = false;
        ShowPhotonDisconnectedIdle();
        // Auth may call SetSuppress next; reconnect uses ConnectUsingPlayFabDerivedNickname again.
    }

    private static bool UsePhotonMenuGate()
    {
        return GameManager.Instance != null
               && GameManager.Instance.ActiveNetworkSessionMode == GameManager.NetworkSessionMode.Photon;
    }

    private bool HasPhotonPanelRefs()
    {
        return _mainMenuPanel != null && _connectingRoot != null;
    }

    /// <summary>Hide main + connecting while PlayFab email auth runs on the scene.</summary>
    public void SetSuppressPhotonMenusForEmailAuthGate(bool suppress)
    {
        _suppressPhotonMenuPanelsForEmailAuth = suppress;
        ApplyVisibilityForNetworkMode();
    }

    /// <summary>Set <see cref="PhotonNetwork.NickName"/> (from PlayFab username) then connect.</summary>
    public void ConnectUsingPlayFabDerivedNickname(string photonNickname)
    {
        if (!UsePhotonMenuGate())
        {
            return;
        }

        if (!HasPhotonPanelRefs())
        {
            Debug.LogError(
                "[PhotonMainMenuConnection] Photon mode requires Main Menu Panel and Connecting Root.",
                this);
            return;
        }

        _suppressPhotonMenuPanelsForEmailAuth = false;

        string nick = string.IsNullOrWhiteSpace(photonNickname) ? "Player" : photonNickname.Trim();
        PhotonNetwork.NickName = nick;
        PlayerPrefs.SetString(NicknamePlayerPrefsKey, nick);
        PlayerPrefs.Save();

        ClearStatus();
        _connectInProgress = true;
        ShowConnectingOnly();

        GameManager.Instance.NetworkSession.ConnectIfNeeded();

        if (IsPhotonReadyForMainMenu())
        {
            _connectInProgress = false;
            ShowMainMenuOnly();
        }
    }

    private void ApplyVisibilityForNetworkMode()
    {
        if (!UsePhotonMenuGate())
        {
            if (_mainMenuPanel != null)
            {
                _mainMenuPanel.SetActive(true);
            }

            if (_connectingRoot != null)
            {
                _connectingRoot.SetActive(false);
            }

            ClearStatus();
            _connectInProgress = false;
            return;
        }

        if (_suppressPhotonMenuPanelsForEmailAuth)
        {
            HideAllPhotonGatePanelsQuietly();
            _connectInProgress = false;
            return;
        }

        if (!HasPhotonPanelRefs())
        {
            Debug.LogError("[PhotonMainMenuConnection] Photon mode requires Main Menu Panel and Connecting Root.", this);
            ShowPhotonDisconnectedIdle();
            return;
        }

        if (IsPhotonReadyForMainMenu())
        {
            ShowMainMenuOnly();
            return;
        }

        if (_connectInProgress)
        {
            ShowConnectingOnly();
            return;
        }

        ShowPhotonDisconnectedIdle();
    }

    /// <summary>Use after returning to the menu scene while still connected.</summary>
    public void RefreshPhotonMenuVisibility()
    {
        ApplyVisibilityForNetworkMode();
    }

    /// <summary>Photon is usable for menus (lobby/game too). Prefer <see cref="IsPhotonAtMainMenuCloudIdle"/> for main-menu-only layout.</summary>
    public static bool IsPhotonReadyForMainMenu()
    {
        if (!PhotonNetwork.IsConnected || PhotonNetwork.OfflineMode)
        {
            return false;
        }

        switch (PhotonNetwork.NetworkClientState)
        {
            case ClientState.ConnectedToMasterServer:
            case ClientState.JoiningLobby:
            case ClientState.JoinedLobby:
            case ClientState.ConnectingToGameServer:
            case ClientState.ConnectedToGameServer:
            case ClientState.Joining:
            case ClientState.Joined:
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// True when the cloud client is settled for the main-menu scene: connected, not offline, not in a game room (browse lobby is OK).
    /// Avoids flashing main menu UI while still in an online race room during scene transitions.
    /// </summary>
    public static bool IsPhotonAtMainMenuCloudIdle()
    {
        if (!IsPhotonReadyForMainMenu() || PhotonNetwork.InRoom || PhotonNetwork.OfflineMode)
        {
            return false;
        }

        ClientState state = PhotonNetwork.NetworkClientState;
        return state == ClientState.ConnectedToMasterServer
               || state == ClientState.JoiningLobby
               || state == ClientState.JoinedLobby;
    }

    private void ShowMainMenuOnly()
    {
        if (_mainMenuPanel != null)
        {
            _mainMenuPanel.SetActive(true);
        }

        if (_connectingRoot != null)
        {
            _connectingRoot.SetActive(false);
        }

        ClearStatus();
        _connectInProgress = false;
    }

    /// <summary>Neither main menu nor connecting (auth UI owns the screen).</summary>
    private void ShowPhotonDisconnectedIdle()
    {
        if (_mainMenuPanel != null)
        {
            _mainMenuPanel.SetActive(false);
        }

        if (_connectingRoot != null)
        {
            _connectingRoot.SetActive(false);
        }
    }

    private void ShowConnectingOnly()
    {
        if (_mainMenuPanel != null)
        {
            _mainMenuPanel.SetActive(false);
        }

        if (_connectingRoot != null)
        {
            _connectingRoot.SetActive(true);
        }
    }

    private void HideAllPhotonGatePanelsQuietly()
    {
        ShowPhotonDisconnectedIdle();
        ClearStatus();
        _connectInProgress = false;
    }

    private void ClearStatus()
    {
        if (_statusText != null)
        {
            _statusText.text = string.Empty;
        }
    }
}
