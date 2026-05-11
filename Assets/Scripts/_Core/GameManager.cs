using System;
using System.Collections.Generic;
using PlayFab;
using PlayFab.ClientModels;
using UnityEngine;

/// <summary>
/// Global FSM. Persistent across loads. Scene changes are driven by <see cref="GameFlowCoordinator"/> from <see cref="GameSceneCatalog"/>.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    /// <summary>Which <see cref="INetworkGameSession"/> backs <see cref="NetworkSession"/>.</summary>
    public enum NetworkSessionMode
    {
        Offline,
        Photon
    }

    public enum GameState
    {
        Boot,
        Auth,
        MainMenu,
        Lobby,
        Race,
        Results
    }

    [SerializeField] private GameState _initialState = GameState.Race;

    [Tooltip("Optional: scene names for coordinator-driven loads when you add menu/lobby/race scenes to the build.")]
    [SerializeField] private GameSceneCatalog _sceneCatalog;

    [Header("Network session")]
    [Tooltip("Offline = stub only. Photon = PUN2 cloud; requires PhotonNetworkSession on this GameObject.")]
    [SerializeField]
    private NetworkSessionMode _networkSessionMode = NetworkSessionMode.Offline;

    [SerializeField] private OfflineNetworkSession _offlineNetwork;

    [SerializeField] private PhotonNetworkSession _photonNetwork;

    public GameState CurrentState { get; private set; } = GameState.Boot;

    /// <summary>Fired after <see cref="CurrentState"/> updates. (previous, current).</summary>
    public event Action<GameState, GameState> StateChanged;

    public GameSceneCatalog SceneCatalog => _sceneCatalog;

    public NetworkSessionMode ActiveNetworkSessionMode => _networkSessionMode;

    public INetworkGameSession NetworkSession
    {
        get
        {
            if (_networkSessionMode == NetworkSessionMode.Photon && _photonNetwork != null)
            {
                return _photonNetwork;
            }

            return _offlineNetwork;
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (GetComponent<GameFlowCoordinator>() == null)
        {
            gameObject.AddComponent<GameFlowCoordinator>();
        }

        if (_offlineNetwork == null)
        {
            _offlineNetwork = GetComponent<OfflineNetworkSession>();
            if (_offlineNetwork == null)
            {
                _offlineNetwork = gameObject.AddComponent<OfflineNetworkSession>();
            }
        }

        if (_networkSessionMode == NetworkSessionMode.Photon)
        {
            if (_photonNetwork == null)
            {
                _photonNetwork = GetComponent<PhotonNetworkSession>();
            }

            if (_photonNetwork == null)
            {
                Debug.LogError(
                    "[GameManager] Network Session Mode is Photon but no PhotonNetworkSession component found. "
                    + "Add PhotonNetworkSession to this GameObject or switch to Offline. Falling back to Offline.",
                    this);
                _networkSessionMode = NetworkSessionMode.Offline;
            }

            if (_networkSessionMode == NetworkSessionMode.Photon)
            {
                Type roomManagerType = ResolveOnlineRoomManagerType();
                if (roomManagerType == null)
                {
                    Debug.LogError(
                        "[GameManager] OnlineRoomManager type not found. Ensure Assets/Scripts/Networking/OnlineRoomManager.cs is present and compiles.",
                        this);
                }
                else
                {
                    UnityEngine.Object[] existing = UnityEngine.Object.FindObjectsByType(
                        roomManagerType, FindObjectsInactive.Include, FindObjectsSortMode.None);
                    if (existing == null || existing.Length == 0)
                    {
                        const string onlineRoomManagerObjectName = "OnlineRoomManager";
                        GameObject rmGo = new GameObject(onlineRoomManagerObjectName);
                        rmGo.transform.SetParent(transform, false);
                        rmGo.AddComponent(roomManagerType);
                    }

                    EnsureWagerManagerAttached();
                }
            }
        }
    }

    private void EnsureWagerManagerAttached()
    {
        if (GetComponentInChildren<WagerManager>(true) != null)
        {
            return;
        }

        GameObject go = new GameObject("WagerManager");
        go.transform.SetParent(transform, false);
        go.AddComponent<WagerManager>();
    }

    private const string OnlineRoomManagerTypeName = "OnlineRoomManager";

    private static Type ResolveOnlineRoomManagerType()
    {
        Type fromSameAssembly = typeof(GameManager).Assembly.GetType(
            OnlineRoomManagerTypeName, throwOnError: false, ignoreCase: false);
        if (fromSameAssembly != null && typeof(Component).IsAssignableFrom(fromSameAssembly))
        {
            return fromSameAssembly;
        }

        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type t = assembly.GetType(OnlineRoomManagerTypeName, throwOnError: false, ignoreCase: false);
            if (t != null && typeof(Component).IsAssignableFrom(t))
            {
                return t;
            }
        }

        return null;
    }

    private void Start()
    {
        BootstrapCurrencyWhenNoEmailGate();

        GetComponent<GameFlowCoordinator>()?.Bind(this);
        NetworkSession.InitializeForAppLaunch();
        SetState(_initialState);
    }

    /// <summary>
    /// Photon + Title Id relies on email login on the main menu — no silent Custom ID login.
    /// Offline or missing Title Id uses mock currency immediately.
    /// </summary>
    private void BootstrapCurrencyWhenNoEmailGate()
    {
        bool wantsPlayFabEconomyGate =
            ActiveNetworkSessionMode == NetworkSessionMode.Photon
            && !string.IsNullOrWhiteSpace(PlayFabSettings.staticSettings.TitleId);

        if (wantsPlayFabEconomyGate)
        {
            return;
        }

        ICurrencyService currency = CurrencyServiceLocator.Service;
        currency.Bootstrap(err =>
        {
            if (!string.IsNullOrWhiteSpace(err))
            {
                Debug.LogError("[GameManager] Currency bootstrap failed: " + err);
            }
            else
            {
                EventBus.FireCurrencyReady();
            }
        });
    }

    private void OnApplicationQuit()
    {
        NetworkSession.ShutdownForAppQuit();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void SetState(GameState next)
    {
        if (next == CurrentState)
        {
            return;
        }

        GameState previous = CurrentState;
        CurrentState = next;
        if (next == GameState.MainMenu)
        {
            OfflineLocalMatchConfig.ClearPending();
        }

        if (next == GameState.Race)
        {
            OfflineLocalLobbyUiTeardown.DestroyGeneratedLobbyRoots();
        }

        StateChanged?.Invoke(previous, next);
    }
}

/// <summary>Authoritative VC on PlayFab client API or mocked for empty title config.</summary>
public interface ICurrencyService
{
    bool UsesPlayFabBackend { get; }
    bool IsLoggedIn { get; }
    int CachedBalance { get; }

    void Bootstrap(Action<string> errorOrNull);

    void RefreshBalance(Action errorOrNull);

    /// <param name="onSuccess">Called only after VC is subtracted locally / on server.</param>
    /// <param name="insufficient">PlayFab insufficient funds — not called alongside onSuccess.</param>
    /// <param name="onFailure">Optional: other failures (permission, not logged in, network).</param>
    void Subtract(int amount, Action onSuccess, Action<int, int> insufficient, Action<string> onFailure);

    void Add(int amount, Action<string> errorOrNull);

    /// <summary>Clears local balance cache after PlayFab logout; fires <see cref="EventBus.FireCurrencyBalanceChanged"/>.</summary>
    void NotifyLocalLogout();
}

/// <summary>Selects Mock vs PlayFab-backed <see cref="ICurrencyService"/> using Title ID from PlayFab Shared Settings only.</summary>
public static class CurrencyServiceLocator
{
    /// <summary>Must match the virtual currency code in PlayFab Economy.</summary>
    public const string VirtualCurrencyCode = "GO";

    /// <summary>Wager clamp in online lobby (&lt;= 0 = only capped by cached balance).</summary>
    public const int MaxLobbyWager = 5000;

    private static ICurrencyService _service;

    public static ICurrencyService Service =>
        _service ??= CreateDefaultService();

    private static ICurrencyService CreateDefaultService()
    {
        string titleId = PlayFabSettings.staticSettings.TitleId;
        if (string.IsNullOrWhiteSpace(titleId))
        {
            Debug.LogWarning(
                "[CurrencyServiceLocator] PlayFab Title Id is empty in Resources/PlayFabSharedSettings — using mock currency for local testing.");
            return new MockCurrencyService();
        }

        return new PlayFabCurrencyService();
    }
}

/// <summary>Balances only in-memory when Title ID is not configured in PlayFab Shared Settings.</summary>
public sealed class MockCurrencyService : ICurrencyService
{
    public const int DefaultMockBalance = 100000;

    public MockCurrencyService()
    {
        CachedBalance = DefaultMockBalance;
    }

    public bool UsesPlayFabBackend => false;

    public bool IsLoggedIn => true;

    public int CachedBalance { get; private set; }

    public void Bootstrap(Action<string> errorOrNull)
    {
        errorOrNull?.Invoke(null);
    }

    public void RefreshBalance(Action errorOrNull)
    {
        errorOrNull?.Invoke();
    }

    public void Subtract(int amount, Action onSuccess, Action<int, int> insufficient, Action<string> onFailure)
    {
        amount = Mathf.Max(0, amount);
        if (amount == 0)
        {
            onSuccess?.Invoke();
            return;
        }

        if (CachedBalance < amount)
        {
            insufficient?.Invoke(amount, CachedBalance);
            EventBus.FireInsufficientFunds(amount, CachedBalance);
            return;
        }

        CachedBalance -= amount;
        EventBus.FireCurrencyBalanceChanged(CachedBalance);
        onSuccess?.Invoke();
    }

    public void Add(int amount, Action<string> errorOrNull)
    {
        amount = Mathf.Max(0, amount);
        CachedBalance = Mathf.Clamp(CachedBalance + amount, 0, int.MaxValue);
        EventBus.FireCurrencyBalanceChanged(CachedBalance);
        errorOrNull?.Invoke(null);
    }

    public void NotifyLocalLogout()
    {
        CachedBalance = DefaultMockBalance;
        EventBus.FireCurrencyBalanceChanged(CachedBalance);
    }
}

/// <summary>PlayFab VC after email/password login — Title Id from PlayFab Shared Settings only.</summary>
public sealed class PlayFabCurrencyService : ICurrencyService
{
    private readonly string _code = CurrencyServiceLocator.VirtualCurrencyCode;

    public bool UsesPlayFabBackend => true;

    public bool IsLoggedIn =>
        PlayFabClientAPI.IsClientLoggedIn();

    public int CachedBalance { get; private set; }

    /// <summary>Unused for Photon builds (email gate on main menu). Offline bootstrap may call this.</summary>
    public void Bootstrap(Action<string> errorOrNull)
    {
        if (!IsLoggedIn)
        {
            errorOrNull?.Invoke(null);
            return;
        }

        SynchronizeEconomyAfterPlayFabSession(errorOrNull);
    }

    /// <summary>After LoginWithEmailAddress / Register succeeds and PlayFab SDK has a session, pull VC GO balance.</summary>
    public void SynchronizeEconomyAfterPlayFabSession(Action<string> errorOrNull)
    {
        if (!IsLoggedIn)
        {
            errorOrNull?.Invoke("Not logged into PlayFab.");
            return;
        }

        PlayFabClientAPI.GetUserInventory(
            new GetUserInventoryRequest(),
            r =>
            {
                CachedBalance = ReadBalanceFromInventory(r.VirtualCurrency);
                EventBus.FireCurrencyBalanceChanged(CachedBalance);
                errorOrNull?.Invoke(null);
            },
            e => errorOrNull?.Invoke(e.GenerateErrorReport()));
    }

    public void RefreshBalance(Action errorOrNull)
    {
        PlayFabClientAPI.GetUserInventory(
            new GetUserInventoryRequest(),
            r =>
            {
                CachedBalance = ReadBalanceFromInventory(r.VirtualCurrency);
                EventBus.FireCurrencyBalanceChanged(CachedBalance);
                errorOrNull?.Invoke();
            },
            _ => errorOrNull?.Invoke());
    }

    public void Subtract(int amount, Action onSuccess, Action<int, int> insufficient, Action<string> onFailure)
    {
        amount = Mathf.Max(0, amount);
        if (!IsLoggedIn)
        {
            const string msg = "[PlayFabCurrencyService] Subtract called before login.";
            Debug.LogWarning(msg);
            onFailure?.Invoke(msg);
            return;
        }

        if (amount == 0)
        {
            onSuccess?.Invoke();
            return;
        }

        PlayFabClientAPI.SubtractUserVirtualCurrency(
            new SubtractUserVirtualCurrencyRequest
            {
                Amount = amount,
                VirtualCurrency = _code,
            },
            ok =>
            {
                CachedBalance = ok.Balance;
                EventBus.FireCurrencyBalanceChanged(CachedBalance);
                onSuccess?.Invoke();
            },
            e =>
            {
                if (e.Error == PlayFabErrorCode.InsufficientFunds)
                {
                    insufficient?.Invoke(amount, CachedBalance);
                    EventBus.FireInsufficientFunds(amount, CachedBalance);
                    return;
                }

                Debug.LogWarning("[PlayFabCurrencyService] Subtract failed: " + e.GenerateErrorReport());
                onFailure?.Invoke(e.GenerateErrorReport());
            });
    }

    public void Add(int amount, Action<string> errorOrNull)
    {
        amount = Mathf.Max(0, amount);
        if (amount == 0)
        {
            errorOrNull?.Invoke(null);
            return;
        }

        if (!IsLoggedIn)
        {
            errorOrNull?.Invoke("Not logged into PlayFab.");
            return;
        }

        PlayFabClientAPI.AddUserVirtualCurrency(
            new AddUserVirtualCurrencyRequest
            {
                Amount = amount,
                VirtualCurrency = _code,
            },
            ok =>
            {
                CachedBalance = ok.Balance;
                EventBus.FireCurrencyBalanceChanged(CachedBalance);
                errorOrNull?.Invoke(null);
            },
            e => errorOrNull?.Invoke(e.GenerateErrorReport()));
    }

    public void NotifyLocalLogout()
    {
        CachedBalance = 0;
        EventBus.FireCurrencyBalanceChanged(0);
    }

    private int ReadBalanceFromCombinedInfo(Dictionary<string, int> dict)
    {
        if (dict == null || string.IsNullOrWhiteSpace(_code))
        {
            return 0;
        }

        return dict.TryGetValue(_code, out int bal) ? bal : 0;
    }

    private int ReadBalanceFromInventory(Dictionary<string, int> dict)
    {
        return ReadBalanceFromCombinedInfo(dict);
    }

}
