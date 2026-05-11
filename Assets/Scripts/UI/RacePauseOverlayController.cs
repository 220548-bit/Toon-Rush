using System.Collections;
using Photon.Pun;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Race-scene pause: Escape toggles a panel with Resume / Main Menu. Offline + couch uses <c>Time.timeScale = 0</c>;
/// online keeps time scale (session continues) and only blocks local driving input.
/// Main menu path matches <see cref="ResultsUI"/> (Photon leave + <see cref="PhotonLeaveRoomSafety"/>).
/// </summary>
[DisallowMultipleComponent]
public sealed class RacePauseOverlayController : MonoBehaviour
{
    [SerializeField]
    private GameObject _pausePanelRoot;

    [SerializeField]
    private Button _resumeButton;

    [SerializeField]
    private Button _mainMenuButton;

    [SerializeField]
    private GameSceneCatalog _sceneCatalog;

    [SerializeField]
    private string _fallbackMainMenuScene = "01_MainMenu";

    private bool _paused;
    private float _timeScaleBeforePause = 1f;
    private bool _freezeTimeScaleWhilePaused;
    private bool _wasDrivingSegmentWhenOpened;

    private static bool IsOnlineRace =>
        OfflineLocalMatchConfig.CurrentGameMode == OfflineLocalMatchConfig.GameMode.OnlineMultiplayer;

    private void Awake()
    {
        if (_resumeButton != null)
        {
            _resumeButton.onClick.AddListener(ResumeFromPause);
        }

        if (_mainMenuButton != null)
        {
            _mainMenuButton.onClick.AddListener(OnMainMenuFromPauseClicked);
        }

        if (_pausePanelRoot != null)
        {
            _pausePanelRoot.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (_resumeButton != null)
        {
            _resumeButton.onClick.RemoveListener(ResumeFromPause);
        }

        if (_mainMenuButton != null)
        {
            _mainMenuButton.onClick.RemoveListener(OnMainMenuFromPauseClicked);
        }

        if (_paused && _freezeTimeScaleWhilePaused)
        {
            Time.timeScale = _timeScaleBeforePause > 1e-4f ? _timeScaleBeforePause : 1f;
        }
    }

    private void Update()
    {
        if (_paused
            && GameManager.Instance != null
            && GameManager.Instance.CurrentState != GameManager.GameState.Race)
        {
            InternalClosePause(restoreDriving: false);
        }

        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Race && !_paused)
        {
            return;
        }

        if (!Input.GetKeyDown(KeyCode.Escape))
        {
            return;
        }

        if (_paused)
        {
            ResumeFromPause();
        }
        else
        {
            OpenPause();
        }
    }

    private void OpenPause()
    {
        if (_pausePanelRoot == null || _paused)
        {
            return;
        }

        RaceManager rm = RaceManager.Instance;
        _wasDrivingSegmentWhenOpened = rm != null && rm.IsLocalDrivingPhaseActive;
        rm?.FreezeLocalDrivingForPause();

        _paused = true;
        _freezeTimeScaleWhilePaused = !IsOnlineRace;
        if (_freezeTimeScaleWhilePaused)
        {
            _timeScaleBeforePause = Time.timeScale;
            if (_timeScaleBeforePause < 1e-4f)
            {
                _timeScaleBeforePause = 1f;
            }

            Time.timeScale = 0f;
        }

        _pausePanelRoot.SetActive(true);
    }

    private void ResumeFromPause()
    {
        if (!_paused)
        {
            return;
        }

        InternalClosePause(restoreDriving: true);
    }

    private void InternalClosePause(bool restoreDriving)
    {
        if (!_paused)
        {
            return;
        }

        if (_pausePanelRoot != null)
        {
            _pausePanelRoot.SetActive(false);
        }

        if (_freezeTimeScaleWhilePaused)
        {
            Time.timeScale = _timeScaleBeforePause > 1e-4f ? _timeScaleBeforePause : 1f;
        }

        RaceManager rm = RaceManager.Instance;
        if (restoreDriving && _wasDrivingSegmentWhenOpened && rm != null)
        {
            rm.RestoreLocalDrivingAfterPause();
        }

        _wasDrivingSegmentWhenOpened = false;
        _paused = false;
        _freezeTimeScaleWhilePaused = false;
    }

    private void OnMainMenuFromPauseClicked()
    {
        InternalClosePause(restoreDriving: false);

        if (PhotonNetwork.InRoom)
        {
            StartCoroutine(CoLeaveRoomThenGoToMainMenu());
            return;
        }

        NavigateToMainMenu();
    }

    private IEnumerator CoLeaveRoomThenGoToMainMenu()
    {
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

        NavigateToMainMenu();
    }

    private void NavigateToMainMenu()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetState(GameManager.GameState.MainMenu);
            return;
        }

        string menu =
            (_sceneCatalog != null && SceneLoader.IsSceneInBuild(_sceneCatalog.MainMenuSceneName))
                ? _sceneCatalog.MainMenuSceneName
                : _fallbackMainMenuScene;
        SceneLoader.Load(menu, LoadSceneMode.Single);
    }
}
