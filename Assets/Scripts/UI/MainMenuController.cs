using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Wires scene-built menu buttons (no runtime UI generation). Generate once with <b>Toon Rush → UI → Generate Main Menu UI</b>, then edit in the scene.
/// </summary>
[DisallowMultipleComponent]
public class MainMenuController : MonoBehaviour
{
    [SerializeField] private GameSceneCatalog _sceneCatalog;

    [SerializeField] private string _fallbackLobbyScene = "02_Lobby";

    [SerializeField] private string _fallbackRaceScene = "SampleScene";

    [SerializeField] private Button _soloRaceButton;

    [SerializeField] private Button _localMultiplayerButton;

    [SerializeField] private Button _openControlsButton;

    [SerializeField] private GameObject _controlsOverlayRoot;

    [SerializeField] private ControlRebindingPanel _rebindingPanel;

    [SerializeField] private Button _quitButton;

    private void Awake()
    {
        EnsureEventSystem();

        if (_soloRaceButton != null)
        {
            _soloRaceButton.onClick.AddListener(OnSoloRaceClicked);
        }

        if (_localMultiplayerButton != null)
        {
            _localMultiplayerButton.onClick.AddListener(OnLocalMultiplayerClicked);
        }

        if (_openControlsButton != null)
        {
            _openControlsButton.onClick.AddListener(OpenControls);
        }

        if (_quitButton != null)
        {
            _quitButton.onClick.AddListener(OnQuitClicked);
        }

        if (_controlsOverlayRoot != null)
        {
            _controlsOverlayRoot.SetActive(false);
        }
    }

    private static void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null)
        {
            return;
        }

        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
    }

    private void OnSoloRaceClicked()
    {
        OfflineLocalMatchConfig.ClearPending();
        OfflineLocalMatchConfig.RequestSoloRaceForNextDirectorAwake();

        if (GameManager.Instance != null)
        {
            if (_sceneCatalog != null && SceneLoader.IsSceneInBuild(_sceneCatalog.RaceSceneName))
            {
                GameManager.Instance.SetState(GameManager.GameState.Race);
                return;
            }
        }

        string race = ResolveRaceSceneName();
        SceneLoader.Load(race, LoadSceneMode.Single);
    }

    private void OnLocalMultiplayerClicked()
    {
        OfflineLocalMatchConfig.ClearSoloRaceIntent();
        OfflineLocalMatchConfig.ClearPending();
        OfflineLocalMatchConfig.SetGameModeLocalMultiplayerFromMenu();

        if (GameManager.Instance != null)
        {
            if (_sceneCatalog != null && SceneLoader.IsSceneInBuild(_sceneCatalog.LobbySceneName))
            {
                GameManager.Instance.SetState(GameManager.GameState.Lobby);
                return;
            }
        }

        string lobby = ResolveLobbySceneName();
        SceneLoader.Load(lobby, LoadSceneMode.Single);
    }

    private void OpenControls()
    {
        if (_controlsOverlayRoot != null)
        {
            _controlsOverlayRoot.SetActive(true);
        }
    }

    private string ResolveLobbySceneName()
    {
        if (_sceneCatalog != null && SceneLoader.IsSceneInBuild(_sceneCatalog.LobbySceneName))
        {
            return _sceneCatalog.LobbySceneName;
        }

        return _fallbackLobbyScene;
    }

    private string ResolveRaceSceneName()
    {
        if (_sceneCatalog != null && SceneLoader.IsSceneInBuild(_sceneCatalog.RaceSceneName))
        {
            return _sceneCatalog.RaceSceneName;
        }

        return _fallbackRaceScene;
    }

    private void OnQuitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
