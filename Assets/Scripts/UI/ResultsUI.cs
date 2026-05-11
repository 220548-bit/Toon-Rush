using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Post-race table + rematch ready (local multi). Optional serialized pre-race countdown canvas/panel (3–2–1–GO)
/// for solo, online, and couch split when TMP is assigned; driven by RaceManager/EventBus (<see cref="EventBus.FireCountdownTick"/> / shared HUD channels).
/// </summary>
public class ResultsUI : MonoBehaviour
{
    [SerializeField] private GameObject _panelRoot;

    [SerializeField] private RectTransform _rowsParent;

    [Tooltip("Optional: one row prefab per result. Root must have a component implementing IResultsRowView (e.g. RaceResultRowDisplay or your own). Leave empty to use built-in runtime rows.")]
    [SerializeField] private GameObject _resultRowPrefab;

    [SerializeField] private Button _playAgainButton;

    [SerializeField] private Button _mainMenuButton;

    [SerializeField] private GameSceneCatalog _sceneCatalog;

    [SerializeField] private string _fallbackMainMenuScene = "01_MainMenu";

    [SerializeField] private TMP_FontAsset _fontOverride;

    [Header("Pre-race countdown (shared overlay)")]
    [Tooltip("Separate canvas optional. When TMP is assigned below, RaceManager countdown drives this overlay in solo + online + couch split.")]
    [SerializeField]
    private Canvas _preRaceCountdownCanvas;

    [Tooltip("Optional panel to show/hide with 3-2-1-GO (can sit under the same canvas as results).")]
    [SerializeField]
    private GameObject _preRaceCountdownRoot;

    [Tooltip("TMP for 3, 2, 1, GO!. Required for this overlay; leave null to use per-HUD / relay countdown only.")]
    [SerializeField]
    private TMP_Text _preRaceCountdownText;

    private TMP_FontAsset _font;

    private Coroutine _preRaceCountdownHideRoutine;

    private const float PreRacePostGoHideSeconds = 0.6f;

    private readonly List<int> _participantSlots = new List<int>(4);
    private readonly bool[] _slotRematchReady = new bool[4];
    private bool _listeningForRematch;
    private bool _runtimeMainMenuClone;

    private void Awake()
    {
        _font = _fontOverride != null
            ? _fontOverride
            : Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");

        BootstrapLayoutIfNeeded();

        if (_playAgainButton != null)
        {
            _playAgainButton.onClick.AddListener(OnPlayAgainClicked);
        }

        if (_mainMenuButton != null)
        {
            _mainMenuButton.onClick.AddListener(OnMainMenuClicked);
        }

        Hide();
        HidePreRaceCountdownOverlay();
        PublishPreRaceOverlayConfigToRaceHud();
    }

    private void OnEnable()
    {
        PublishPreRaceOverlayConfigToRaceHud();
        EventBus.OnRaceResultsReady += HandleRaceResultsReady;
        EventBus.OnSharedRaceHudCountdownText += OnPreRaceCountdownText;
        EventBus.OnSharedRaceHudCountdownVisible += OnPreRaceCountdownVisible;
        EventBus.OnCountdownTick += OnPreRaceCountdownTick;
        EventBus.OnRaceStarted += OnPreRaceRaceStarted;
    }

    private void OnDisable()
    {
        RaceHUD.NotifyResultsUiPreRaceOverlayConfigured(false);
        EventBus.OnRaceResultsReady -= HandleRaceResultsReady;
        EventBus.OnSharedRaceHudCountdownText -= OnPreRaceCountdownText;
        EventBus.OnSharedRaceHudCountdownVisible -= OnPreRaceCountdownVisible;
        EventBus.OnCountdownTick -= OnPreRaceCountdownTick;
        EventBus.OnRaceStarted -= OnPreRaceRaceStarted;

        if (_preRaceCountdownHideRoutine != null)
        {
            StopCoroutine(_preRaceCountdownHideRoutine);
            _preRaceCountdownHideRoutine = null;
        }
    }

    private void OnDestroy()
    {
        if (_playAgainButton != null)
        {
            _playAgainButton.onClick.RemoveListener(OnPlayAgainClicked);
        }

        if (_mainMenuButton != null)
        {
            _mainMenuButton.onClick.RemoveListener(OnMainMenuClicked);
        }

        if (_runtimeMainMenuClone && _mainMenuButton != null)
        {
            Destroy(_mainMenuButton.gameObject);
        }
    }

    private void BootstrapLayoutIfNeeded()
    {
        if (_panelRoot == null)
        {
            return;
        }

        Transform bg = _panelRoot.transform.childCount > 0 ? _panelRoot.transform.GetChild(0) : null;
        if (bg == null)
        {
            return;
        }

        Transform summary = bg.Find("Summary");
        if (summary != null)
        {
            summary.gameObject.SetActive(false);
        }

        if (_rowsParent == null)
        {
            Transform existing = bg.Find("ResultsRows");
            if (existing != null)
            {
                _rowsParent = existing as RectTransform;
            }
            else
            {
                GameObject rowsGo = new GameObject("ResultsRows", typeof(RectTransform));
                rowsGo.transform.SetParent(bg, false);
                RectTransform rt = rowsGo.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.04f, 0.28f);
                rt.anchorMax = new Vector2(0.96f, 0.72f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                _rowsParent = rt;
            }
        }

        if (_mainMenuButton == null && _playAgainButton != null)
        {
            Button cloneBtn = Instantiate(_playAgainButton.gameObject, bg).GetComponent<Button>();
            if (cloneBtn != null)
            {
                cloneBtn.name = "MainMenuBtn";
                RectTransform crt = cloneBtn.GetComponent<RectTransform>();
                crt.anchorMin = new Vector2(0.5f, 0f);
                crt.anchorMax = new Vector2(0.5f, 0f);
                crt.pivot = new Vector2(0.5f, 0f);
                crt.anchoredPosition = new Vector2(140f, 51f);
                crt.sizeDelta = new Vector2(200f, 50f);
                cloneBtn.onClick.RemoveAllListeners();
                cloneBtn.onClick.AddListener(OnMainMenuClicked);
                TMP_Text[] tmps = cloneBtn.GetComponentsInChildren<TMP_Text>(true);
                for (int i = 0; i < tmps.Length; i++)
                {
                    tmps[i].text = "Main Menu";
                }

                _mainMenuButton = cloneBtn;
                _runtimeMainMenuClone = true;
            }
        }

        RectTransform prt = _playAgainButton != null ? _playAgainButton.GetComponent<RectTransform>() : null;
        if (prt != null)
        {
            prt.anchoredPosition = new Vector2(-140f, 51f);
        }
    }

    private void Update()
    {
        if (!_listeningForRematch || _panelRoot == null || !_panelRoot.activeSelf)
        {
            return;
        }

        for (int i = 0; i < _participantSlots.Count; i++)
        {
            int slot = _participantSlots[i];
            if (slot < 0 || slot > 3)
            {
                continue;
            }

            if (PlayerInputStore.GetKeyDown(slot, PlayerGameAction.Forward))
            {
                _slotRematchReady[slot] = true;
            }
        }
    }

    private bool HasPreRaceCountdownText()
    {
        return _preRaceCountdownText != null;
    }

    private void PublishPreRaceOverlayConfigToRaceHud()
    {
        RaceHUD.NotifyResultsUiPreRaceOverlayConfigured(HasPreRaceCountdownText());
    }

    private void HidePreRaceCountdownOverlay()
    {
        if (_preRaceCountdownCanvas != null)
        {
            _preRaceCountdownCanvas.enabled = false;
        }

        if (_preRaceCountdownRoot != null)
        {
            _preRaceCountdownRoot.SetActive(false);
        }
        else if (_preRaceCountdownText != null)
        {
            _preRaceCountdownText.gameObject.SetActive(false);
        }

        if (_preRaceCountdownText != null)
        {
            _preRaceCountdownText.text = string.Empty;
        }
    }

    private void SetPreRaceCountdownOverlayActive(bool visible)
    {
        if (_preRaceCountdownCanvas != null)
        {
            _preRaceCountdownCanvas.enabled = visible;
        }

        if (_preRaceCountdownRoot != null)
        {
            _preRaceCountdownRoot.SetActive(visible);
        }
        else if (_preRaceCountdownText != null)
        {
            _preRaceCountdownText.gameObject.SetActive(visible);
        }
    }

    private void OnPreRaceCountdownText(string value)
    {
        if (!HasPreRaceCountdownText())
        {
            return;
        }

        _preRaceCountdownText.text = value;
    }

    private void OnPreRaceCountdownVisible(bool visible)
    {
        if (!HasPreRaceCountdownText())
        {
            return;
        }

        if (_preRaceCountdownRoot != null)
        {
            _preRaceCountdownRoot.SetActive(visible);
        }
        else
        {
            _preRaceCountdownText.gameObject.SetActive(visible);
        }

        SetPreRaceCountdownOverlayActive(visible);

        if (!visible)
        {
            _preRaceCountdownText.text = string.Empty;
        }
    }

    private void OnPreRaceCountdownTick(int value)
    {
        if (!HasPreRaceCountdownText())
        {
            return;
        }

        SetPreRaceCountdownOverlayActive(true);
        if (_preRaceCountdownRoot != null)
        {
            _preRaceCountdownRoot.SetActive(true);
        }

        _preRaceCountdownText.text = value >= 1 ? value.ToString() : "GO!";
    }

    private void OnPreRaceRaceStarted()
    {
        if (!HasPreRaceCountdownText())
        {
            return;
        }

        if (_preRaceCountdownHideRoutine != null)
        {
            StopCoroutine(_preRaceCountdownHideRoutine);
        }

        _preRaceCountdownHideRoutine = StartCoroutine(HidePreRaceCountdownAfterDelay());
    }

    private IEnumerator HidePreRaceCountdownAfterDelay()
    {
        yield return new WaitForSeconds(PreRacePostGoHideSeconds);
        HidePreRaceCountdownOverlay();
        _preRaceCountdownHideRoutine = null;
    }

    private void HandleRaceResultsReady(IReadOnlyList<RaceResultEntry> results)
    {
        HidePreRaceCountdownOverlay();
        RaceHUD.SetAllPerPlayerHudCanvasesActive(false);
        ClearRows();
        BuildRows(results);

        bool isOnline = OfflineLocalMatchConfig.CurrentGameMode ==
                        OfflineLocalMatchConfig.GameMode.OnlineMultiplayer;

        // Online: only "Main Menu" is meaningful; hide Play Again to avoid confusion.
        if (_playAgainButton != null)
        {
            _playAgainButton.gameObject.SetActive(!isOnline);
        }

        if (_panelRoot != null)
        {
            _panelRoot.SetActive(true);
        }
    }

    /// <summary>Call from <see cref="RaceManager"/> after results are fired so rematch polling matches participants.
    /// In online mode this is a no-op — players return to the main menu via the button.</summary>
    public void BeginPostRaceRematchListen(IReadOnlyList<RaceResultEntry> results)
    {
        // Online races don't support rematch; the Main Menu button handles navigation.
        if (OfflineLocalMatchConfig.CurrentGameMode == OfflineLocalMatchConfig.GameMode.OnlineMultiplayer)
        {
            return;
        }

        _participantSlots.Clear();
        for (int i = 0; i < 4; i++)
        {
            _slotRematchReady[i] = false;
        }

        if (results != null)
        {
            var seen = new bool[4];
            for (int i = 0; i < results.Count; i++)
            {
                int s = Mathf.Clamp(results[i].slotIndex, 0, 3);
                if (!seen[s])
                {
                    seen[s] = true;
                    _participantSlots.Add(s);
                }
            }
        }

        _listeningForRematch = true;
    }

    public bool AreAllRematchReady()
    {
        if (_participantSlots.Count == 0)
        {
            return true;
        }

        for (int i = 0; i < _participantSlots.Count; i++)
        {
            int s = _participantSlots[i];
            if (s < 0 || s > 3 || !_slotRematchReady[s])
            {
                return false;
            }
        }

        return true;
    }

    public void ConsumeRematchAndClearReady()
    {
        _listeningForRematch = false;
        for (int i = 0; i < 4; i++)
        {
            _slotRematchReady[i] = false;
        }

        _participantSlots.Clear();
    }

    public void ResetRematchState()
    {
        ConsumeRematchAndClearReady();
    }

    private void OnPlayAgainClicked()
    {
        _slotRematchReady[0] = true;
    }

    private void OnMainMenuClicked()
    {
        _listeningForRematch = false;

        if (PhotonNetwork.InRoom)
        {
            // LeaveRoom is async. Loading the next scene while still in state "Leaving"
            // causes PhotonHandler.NewSceneLoaded to call SetLevelInPropsIfSynced on a
            // room we are disconnecting from, which throws a harmless but noisy error.
            // Wait until the client has fully left before navigating.
            StartCoroutine(LeaveRoomThenNavigateToMainMenu());
            return;
        }

        NavigateToMainMenu();
    }

    private System.Collections.IEnumerator LeaveRoomThenNavigateToMainMenu()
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

        yield return StartCoroutine(PhotonLeaveRoomSafety.WaitUntilPastRoomLeaving());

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

        string menu = _sceneCatalog != null && SceneLoader.IsSceneInBuild(_sceneCatalog.MainMenuSceneName)
            ? _sceneCatalog.MainMenuSceneName
            : _fallbackMainMenuScene;
        SceneLoader.Load(menu, LoadSceneMode.Single);
        Hide();
    }

    public void Hide()
    {
        RaceHUD.SetAllPerPlayerHudCanvasesActive(true);
        ClearRows();
        if (_panelRoot != null)
        {
            _panelRoot.SetActive(false);
        }
    }

    private void ClearRows()
    {
        Transform parent = RowsContainer();
        if (parent == null)
        {
            return;
        }

        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Destroy(parent.GetChild(i).gameObject);
        }
    }

    private Transform RowsContainer()
    {
        if (_rowsParent != null)
        {
            return _rowsParent;
        }

        return _panelRoot != null ? _panelRoot.transform : null;
    }

    private void BuildRows(IReadOnlyList<RaceResultEntry> results)
    {
        Transform parent = RowsContainer();
        if (parent == null || results == null)
        {
            return;
        }

        if (_resultRowPrefab == null)
        {
            var vlg = parent.GetComponent<VerticalLayoutGroup>();
            if (vlg == null)
            {
                vlg = parent.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.spacing = 6f;
                vlg.childAlignment = TextAnchor.UpperCenter;
                vlg.childControlHeight = true;
                vlg.childForceExpandHeight = false;
                vlg.childControlWidth = true;
                vlg.childForceExpandWidth = true;
            }
        }

        for (int i = 0; i < results.Count; i++)
        {
            if (_resultRowPrefab != null)
            {
                CreateResultRowFromPrefab(parent, results[i]);
            }
            else
            {
                CreateResultRowProgrammatic(parent, results[i]);
            }
        }
    }

    private void CreateResultRowFromPrefab(Transform parent, RaceResultEntry e)
    {
        GameObject instance = Instantiate(_resultRowPrefab, parent, false);
        instance.name = $"Row_P{e.slotIndex}";
        IResultsRowView binder = FindRowBinder(instance);
        if (binder == null)
        {
            Debug.LogWarning(
                "[ResultsUI] Result row prefab has no IResultsRowView (add RaceResultRowDisplay or your own binder). Destroying instance.",
                instance);
            Destroy(instance);
            return;
        }

        binder.Bind(e);
    }

    private static IResultsRowView FindRowBinder(GameObject instance)
    {
        MonoBehaviour[] roots = instance.GetComponents<MonoBehaviour>();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i] is IResultsRowView view)
            {
                return view;
            }
        }

        MonoBehaviour[] all = instance.GetComponentsInChildren<MonoBehaviour>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] is IResultsRowView view)
            {
                return view;
            }
        }

        return null;
    }

    private void CreateResultRowProgrammatic(Transform parent, RaceResultEntry e)
    {
        GameObject row = new GameObject($"Row_P{e.slotIndex}", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        row.transform.SetParent(parent, false);
        row.GetComponent<LayoutElement>().preferredHeight = 36f;
        HorizontalLayoutGroup h = row.GetComponent<HorizontalLayoutGroup>();
        h.spacing = 10f;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = false;
        h.childForceExpandWidth = false;
        h.childControlHeight = true;
        h.childForceExpandHeight = true;

        string medal = RaceResultRowDisplay.FormatMedalOrPlacement(e.placement, e.status);
        AddTmp(row.transform, "Medal", medal, 26f, TextAlignmentOptions.Left, 44f, FontStyles.Bold);
        AddTmp(row.transform, "Name", e.playerName, 22f, TextAlignmentOptions.Left, 120f, FontStyles.Normal);
        AddTmp(row.transform, "TimeOrDist", RaceResultRowDisplay.FormatTimeOrDistance(e), 20f, TextAlignmentOptions.Left, 160f, FontStyles.Normal);
        AddTmp(row.transform, "Status", RaceResultRowDisplay.FormatStatusBadge(e.status), 18f, TextAlignmentOptions.Center, 100f, FontStyles.Bold);
        AddTmp(row.transform, "Coins", RaceResultRowDisplay.FormatCoins(e.coinsDelta), 20f, TextAlignmentOptions.Right, 90f, FontStyles.Bold, RaceResultRowDisplay.ColorForCoins(e.coinsDelta));
    }

    private void AddTmp(
        Transform parent,
        string name,
        string text,
        float fontSize,
        TextAlignmentOptions align,
        float minWidth,
        FontStyles style,
        Color? colorOverride = null)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.minWidth = minWidth;
        le.preferredWidth = minWidth;
        le.flexibleWidth = name == "TimeOrDist" ? 1f : 0f;
        TMP_Text tmp = go.GetComponent<TextMeshProUGUI>();
        if (_font != null)
        {
            tmp.font = _font;
        }

        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.alignment = align;
        tmp.text = text;
        tmp.color = colorOverride ?? Color.white;
    }
}
