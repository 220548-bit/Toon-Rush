using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Offline-only lobby: each slot joins with that slot's Forward key; Start when at least <see cref="_minPlayersToStart"/> have joined.
/// </summary>
[DisallowMultipleComponent]
public class OfflineLocalLobbyController : MonoBehaviour
{
    [SerializeField] private GameSceneCatalog _sceneCatalog;

    [Header("Map selection (optional)")]
    [SerializeField] private MapRegistry _mapRegistry;

    [SerializeField] private Button _mapPrevButton;

    [SerializeField] private Button _mapNextButton;

    [SerializeField] private TMP_Text _mapNameText;

    [SerializeField] private Image _mapPreviewImage;

    [Tooltip("Slot 0 counts as joined from the first frame (host). Other slots join on Forward.")]
    [SerializeField] private bool _autoJoinPlayer1 = true;

    [SerializeField] [Range(2, 4)] private int _minPlayersToStart = 2;

    [SerializeField] private Button _startButton;

    [SerializeField] private Button _backButton;

    [SerializeField] private TMP_Text[] _slotStatusLines = new TMP_Text[4];

    private readonly bool[] _joined = new bool[4];

    private int _mapIndex;

    private void Awake()
    {
        if (GameManager.Instance != null && transform.IsChildOf(GameManager.Instance.transform))
        {
            Debug.LogWarning(
                "[OfflineLocalLobby] This lobby UI is parented under GameManager (DontDestroyOnLoad). " +
                "Reparent '" + gameObject.name + "' to the lobby scene root so it unloads with the scene — otherwise it can appear during the race.",
                this);
        }

        if (_startButton != null)
        {
            _startButton.onClick.AddListener(OnStartClicked);
        }

        if (_backButton != null)
        {
            _backButton.onClick.AddListener(OnBackClicked);
        }

        if (_mapPrevButton != null)
        {
            _mapPrevButton.onClick.AddListener(() => CycleOfflineMap(-1));
        }

        if (_mapNextButton != null)
        {
            _mapNextButton.onClick.AddListener(() => CycleOfflineMap(1));
        }
    }

    private void OnEnable()
    {
        OfflineLocalMatchConfig.ClearSoloRaceIntent();

        for (int i = 0; i < 4; i++)
        {
            _joined[i] = _autoJoinPlayer1 && i == 0;
        }

        OfflineLocalMatchConfig.ClearPending();
        ApplyDefaultOfflineMapSelection();
        RefreshUi();
    }

    private void ApplyDefaultOfflineMapSelection()
    {
        if (_mapRegistry == null || _mapRegistry.maps == null || _mapRegistry.maps.Length == 0)
        {
            OfflineLocalMatchConfig.SetSelectedMap(null);
            return;
        }

        _mapIndex = 0;
        ApplyOfflineMapAtCurrentIndex();
    }

    private void CycleOfflineMap(int delta)
    {
        if (_mapRegistry == null || _mapRegistry.maps == null || _mapRegistry.maps.Length == 0)
        {
            return;
        }

        int n = _mapRegistry.maps.Length;
        _mapIndex = ((_mapIndex + delta) % n + n) % n;
        ApplyOfflineMapAtCurrentIndex();
    }

    private void ApplyOfflineMapAtCurrentIndex()
    {
        if (_mapRegistry == null || _mapRegistry.maps == null || _mapRegistry.maps.Length == 0)
        {
            return;
        }

        _mapIndex = Mathf.Clamp(_mapIndex, 0, _mapRegistry.maps.Length - 1);
        MapData map = _mapRegistry.maps[_mapIndex];
        OfflineLocalMatchConfig.SetSelectedMap(map);
        if (_mapNameText != null)
        {
            _mapNameText.text = map != null ? map.mapName : string.Empty;
        }

        if (_mapPreviewImage != null)
        {
            _mapPreviewImage.sprite = map != null ? map.previewImage : null;
        }
    }

    private void Update()
    {
        int maskBefore = JoinMask();

        for (int slot = 0; slot < 4; slot++)
        {
            if (_joined[slot])
            {
                continue;
            }

            bool previousJoined = true;
            for (int j = 0; j < slot; j++)
            {
                if (!_joined[j])
                {
                    previousJoined = false;
                    break;
                }
            }

            if (!previousJoined)
            {
                continue;
            }

            if (PlayerInputStore.GetKeyDown(slot, PlayerGameAction.Forward))
            {
                _joined[slot] = true;
            }
        }

        if (JoinMask() != maskBefore)
        {
            RefreshUi();
        }
    }

    private int JoinMask()
    {
        int m = 0;
        for (int i = 0; i < 4; i++)
        {
            if (_joined[i])
            {
                m |= 1 << i;
            }
        }

        return m;
    }

    private void RefreshUi()
    {
        int joined = CountJoined();
        if (_startButton != null)
        {
            _startButton.interactable = joined >= _minPlayersToStart;
        }

        for (int i = 0; i < _slotStatusLines.Length && i < 4; i++)
        {
            if (_slotStatusLines[i] == null)
            {
                continue;
            }

            KeyCode k = PlayerInputStore.GetBinding(i, PlayerGameAction.Forward);
            string keyName = k.ToString();
            _slotStatusLines[i].text = _joined[i]
                ? $"Player {i + 1} — Ready ({keyName})"
                : $"Player {i + 1} — Press [{keyName}] to join";
        }
    }

    private int CountJoined()
    {
        int n = 0;
        for (int i = 0; i < 4; i++)
        {
            if (_joined[i])
            {
                n++;
            }
        }

        return n;
    }

    /// <summary>Wired in inspector to Start button.</summary>
    public void OnStartClicked()
    {
        int n = CountJoined();
        if (n < _minPlayersToStart)
        {
            return;
        }

        OfflineLocalMatchConfig.SetPendingPlayerCount(n);
        OfflineLocalLobbyUiTeardown.DestroyGeneratedLobbyRoots();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetState(GameManager.GameState.Race);
            return;
        }

        string catalogRace = _sceneCatalog != null ? _sceneCatalog.RaceSceneName : null;
        string race = OfflineLocalMatchConfig.GetRaceSceneNameOrFallback(catalogRace);
        if (string.IsNullOrWhiteSpace(race) || !SceneLoader.IsSceneInBuild(race))
        {
            race = !string.IsNullOrWhiteSpace(catalogRace) && SceneLoader.IsSceneInBuild(catalogRace)
                ? catalogRace
                : "SampleScene";
        }

        SceneLoader.Load(race, UnityEngine.SceneManagement.LoadSceneMode.Single);
    }

    /// <summary>Wired in inspector to Back button.</summary>
    public void OnBackClicked()
    {
        OfflineLocalMatchConfig.ClearPending();
        OfflineLocalLobbyUiTeardown.DestroyGeneratedLobbyRoots();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetState(GameManager.GameState.MainMenu);
            return;
        }

        string menu = _sceneCatalog != null && SceneLoader.IsSceneInBuild(_sceneCatalog.MainMenuSceneName)
            ? _sceneCatalog.MainMenuSceneName
            : "01_MainMenu";
        SceneLoader.Load(menu, UnityEngine.SceneManagement.LoadSceneMode.Single);
    }
}
