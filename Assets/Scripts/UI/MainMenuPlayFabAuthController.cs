using System.Collections;
using System.Collections.Generic;
using System.Text;
using PlayFab;
using PlayFab.ClientModels;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Photon + PlayFab gate: hub (sign in vs sign up) → form panels → VC sync → <see cref="EventBus.FireCurrencyReady"/> → Photon connect.
/// Hides auth after success so only <see cref="PhotonMainMenuConnection"/> shows connecting, then main menu.
/// </summary>
/// <remarks>
/// Click listeners attach in <see cref="Start"/> so <see cref="GameManager.Instance"/> exists before we gate/wire (Awake alone is unreliable).
/// </remarks>
[DefaultExecutionOrder(50)]
[DisallowMultipleComponent]
public sealed class MainMenuPlayFabAuthController : MonoBehaviour
{
    private const int MinUsernameLength = 3;
    private const int MaxUsernameLength = 20;

    private const int MinPasswordLength = 6;
    private const int MaxPasswordLength = 100;

    /// <summary>Automatic hide for informational BusyStat overlays (errors, validation) — Escape / outside-click also dismiss.</summary>
    private const float AuthOverlayAutoDismissSeconds = 7f;

    [SerializeField]
    private PhotonMainMenuConnection _photonMainMenu;

    [Header("Panels")]
    [Tooltip("Landing: buttons to open Sign In vs Sign Up forms.")]
    [SerializeField]
    private GameObject _signInAndUpHubPanel;

    [SerializeField]
    private GameObject _signInFormPanel;

    [SerializeField]
    private GameObject _signUpFormPanel;

    [Header("Hub")]
    [SerializeField]
    private Button _hubOpenSignInButton;

    [SerializeField]
    private Button _hubOpenSignUpButton;

    [Header("Submit")]
    [SerializeField]
    private Button _signInSubmitButton;

    [SerializeField]
    private Button _signUpSubmitButton;

    [Tooltip("Optional. Return from sign-in form to hub.")]
    [SerializeField]
    private Button _backSignInToHubButton;

    [Tooltip("Optional. Return from sign-up form to hub.")]
    [SerializeField]
    private Button _backSignUpToHubButton;

    [Header("Signed-in main menu")]
    [Tooltip("Optional. Clears saved credentials, PlayFab session, Photon, and returns to the auth hub.")]
    [SerializeField]
    private Button _signOutButton;

    [Header("Sign in")]
    [SerializeField]
    private TMP_InputField _signInEmail;

    [SerializeField]
    private TMP_InputField _signInPassword;

    [Header("Sign up")]
    [SerializeField]
    private TMP_InputField _signUpUsername;

    [SerializeField]
    private TMP_InputField _signUpEmail;

    [SerializeField]
    private TMP_InputField _signUpPassword;

    [SerializeField]
    private TMP_InputField _signUpPasswordConfirm;

    [Tooltip("Shown under forms (optional).")]
    [SerializeField]
    private TMP_Text _authStatusText;

    [Tooltip("Root to hide after successful auth (typically entire SignInSignUp hierarchy).")]
    [SerializeField]
    private GameObject _hideAfterSuccessfulAuthRoot;

    [Tooltip("Objects to enable after VC sync (e.g. currency readout root under MainPanel).")]
    [SerializeField]
    private GameObject[] _activateAfterEconomySynced;

    [Header("Busy / status overlay")]
    [Tooltip("Optional full-screen or modal panel with message (Hierarchy: Status). Shown during async Sign in / Sign up / Sync.")]
    [SerializeField]
    private GameObject _busyStatusPanel;

    [Tooltip("TMP on the overlay (child of Busy Status Panel). Falls back to Auth Status Text if null.")]
    [SerializeField]
    private TMP_Text _busyStatusOverlayText;

    [Tooltip("Optional. Closes the busy overlay when shown for auth errors (wire a button on BusyStat).")]
    [SerializeField]
    private Button _dismissAuthOverlayButton;

    [Tooltip(
        "Optional. Inner BusyStat panel (message box). Pointer clicks on BusyStat BUT outside this rect dismiss the overlay when not in async-sign-in.")]
    [SerializeField]
    private RectTransform _busyOverlayInteractableIsland;

    [Header("Main menu exclusivity")]
    [Tooltip(
        "When signed in & on cloud main idle: these are deactivated (MainPanel stays managed by Photon). E.g. SignBtnPanel, SignInPanel, SignUpPanel, RootAuth. Do not assign Busy Status Panel here — async auth controls that overlay separately.")]
    [SerializeField]
    private GameObject[] _panelsToHideWhenShowingAuthenticatedMain;

    [Tooltip("Optional extras to turn ON with main menu (e.g. Title under Canvas — leave empty if Title is inside MainPanel).")]
    [SerializeField]
    private GameObject[] _extrasToActivateWithAuthenticatedMainMenu;

    [SerializeField, Tooltip("Log once why auth did not activate (Photon / Title Id / refs). Debug only.")]
    private bool _logAuthSkippedReasonOnce = true;

    [Header("Persistent sign-in")]
    [Tooltip(
        "After a successful email sign-in or sign-up, save email + password encrypted (device-scoped key) in PlayerPrefs for automatic sign-in next launch.")]
    [SerializeField]
    private bool _persistEncryptedCredentialsAfterAuth = true;

    private bool _busyDuringAsync;
    private bool _authSucceededAndPhotonConnectStarted;

    private Coroutine _dismissAuthOverlayCo;

    private readonly List<RaycastResult> _uiRaycasts = new List<RaycastResult>(24);

    /// <summary>True after listeners are attached.</summary>
    private bool _listenersWired;

    private enum AuthUiStep
    {
        SignIn,
        SignUp,
        PostRegisterLogin,
    }

    private void OnDestroy()
    {
        if (!_listenersWired)
        {
            return;
        }

        if (_hubOpenSignInButton != null)
        {
            _hubOpenSignInButton.onClick.RemoveListener(ShowSignInFlowPanelOnly);
        }

        if (_hubOpenSignUpButton != null)
        {
            _hubOpenSignUpButton.onClick.RemoveListener(ShowSignUpFlowPanelOnly);
        }

        if (_signInSubmitButton != null)
        {
            _signInSubmitButton.onClick.RemoveListener(OnSignInSubmitClicked);
        }

        if (_signUpSubmitButton != null)
        {
            _signUpSubmitButton.onClick.RemoveListener(OnSignUpSubmitClicked);
        }

        if (_backSignInToHubButton != null)
        {
            _backSignInToHubButton.onClick.RemoveListener(ShowHubOnly);
        }

        if (_backSignUpToHubButton != null)
        {
            _backSignUpToHubButton.onClick.RemoveListener(ShowHubOnly);
        }

        if (_signOutButton != null)
        {
            _signOutButton.onClick.RemoveListener(OnSignOutClicked);
        }

        CancelScheduledAuthOverlayDismiss();

        if (_dismissAuthOverlayButton != null)
        {
            _dismissAuthOverlayButton.onClick.RemoveListener(DismissAuthFailureOverlayManual);
        }
    }

    private void OnEnable()
    {
        if (!ShouldGateWithPlayFabEmail())
        {
            return;
        }

        PhotonNetworkSession.Disconnected += OnPhotonDisconnectedForAuthRecovery;
    }

    private void OnDisable()
    {
        PhotonNetworkSession.Disconnected -= OnPhotonDisconnectedForAuthRecovery;
    }

    private void Update()
    {
        if (!ShouldGateWithPlayFabEmail() || !_listenersWired)
        {
            return;
        }

        if (!AuthOverlayAllowsPlayerDismissShortcuts())
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            DismissAuthFailureOverlayManual();
            return;
        }

        if (_busyOverlayInteractableIsland != null
            && TryGetPrimaryPointerPressedScreenPosition(out Vector2 screenPt))
        {
            TryDismissBusyOverlayFromClickOutsideIsland(screenPt);
        }
    }

    private bool AuthOverlayAllowsPlayerDismissShortcuts()
    {
        return _busyStatusPanel != null && _busyStatusPanel.activeInHierarchy && !_busyDuringAsync;
    }

    private static bool TryGetPrimaryPointerPressedScreenPosition(out Vector2 screenPt)
    {
        if (Input.touchCount > 0)
        {
            Touch t = Input.GetTouch(0);
            if (t.phase == TouchPhase.Began)
            {
                screenPt = t.position;
                return true;
            }

            screenPt = default;
            return false;
        }

        if (Input.GetMouseButtonDown(0))
        {
            screenPt = Input.mousePosition;
            return true;
        }

        screenPt = default;
        return false;
    }

    private void TryDismissBusyOverlayFromClickOutsideIsland(Vector2 screenPt)
    {
        EventSystem sys = EventSystem.current;
        if (sys == null || _busyStatusPanel == null || _busyOverlayInteractableIsland == null)
        {
            return;
        }

        var ped = new PointerEventData(sys) { position = screenPt };
        _uiRaycasts.Clear();
        sys.RaycastAll(ped, _uiRaycasts);
        if (_uiRaycasts.Count == 0)
        {
            return;
        }

        Transform topHit = _uiRaycasts[0].gameObject.transform;
        Transform busy = _busyStatusPanel.transform;
        Transform island = _busyOverlayInteractableIsland;

        if (!IsTransformUnderAncestor(topHit, busy))
        {
            return;
        }

        // Click landed on BusyStat — dismiss unless it was on the inner "dialog" island.
        if (!island.gameObject.activeInHierarchy || IsTransformUnderAncestor(topHit, island))
        {
            return;
        }

        DismissAuthFailureOverlayManual();
    }

    private static bool IsTransformUnderAncestor(Transform t, Transform ancestor)
    {
        if (t == null || ancestor == null)
        {
            return false;
        }

        for (Transform walk = t; walk != null; walk = walk.parent)
        {
            if (walk == ancestor)
            {
                return true;
            }
        }

        return false;
    }

    private void Start()
    {
        if (!ShouldGateWithPlayFabEmail())
        {
            LogWhyAuthSkippedOnce();
            return;
        }

        WireListenersOnce();

        if (TryRestoreReturningPlayerLayout())
        {
            return;
        }

        if (AttemptAutoLoginFromStoredEncryptedCredentials())
        {
            return;
        }

        if (_photonMainMenu != null)
        {
            _photonMainMenu.SetSuppressPhotonMenusForEmailAuthGate(true);
        }

        HideBusyOverlay();
        ShowHubOnly();
        EndAsyncAuthUx();
        FormStatusHint(string.Empty);
    }

    private bool AttemptAutoLoginFromStoredEncryptedCredentials()
    {
        if (!_persistEncryptedCredentialsAfterAuth || !CredentialPrefsVault.HasStoredCredentials())
        {
            return false;
        }

        if (!CredentialPrefsVault.TryLoadCredentials(out string email, out string password))
        {
            return false;
        }

        string titleId = PlayFabSettings.staticSettings.TitleId;
        if (string.IsNullOrWhiteSpace(titleId))
        {
            return false;
        }

        if (_photonMainMenu != null)
        {
            _photonMainMenu.SetSuppressPhotonMenusForEmailAuthGate(true);
        }

        BeginAsyncAuthPhase("Signing in…");

        LoginWithEmail(
            email,
            password,
            lr =>
            {
                string nickname = ResolvePreferredPhotonNickname(
                    ResolveNicknameFromLogin(lr),
                    fallback: ResolveStoredPhotonNickname());

                if (string.IsNullOrWhiteSpace(nickname))
                {
                    nickname = "Player";
                }

                CompleteEconomyThenPhotonConnect(nickname.Trim());
            },
            VaultAutoLoginFailed);

        return true;
    }

    private void VaultAutoLoginFailed(PlayFabError error)
    {
        CancelScheduledAuthOverlayDismiss();
        UnlockAuthInteractionOnly();
        HideBusyOverlay();

        if (VaultAutoLoginFailureShouldClearStoredCredentials(error))
        {
            CredentialPrefsVault.Clear();
        }

        if (_photonMainMenu != null)
        {
            _photonMainMenu.SetSuppressPhotonMenusForEmailAuthGate(false);
        }

        ShowHubOnly();
        ReportPlayFabFailure(error, AuthUiStep.SignIn);
    }

    private static bool VaultAutoLoginFailureShouldClearStoredCredentials(PlayFabError error)
    {
        if (error == null)
        {
            return false;
        }

        return error.Error switch
        {
            PlayFabErrorCode.InvalidUsernameOrPassword or PlayFabErrorCode.InvalidEmailOrPassword
                or PlayFabErrorCode.AccountNotFound or PlayFabErrorCode.AccountDeleted => true,
            _ => false,
        };
    }

    private void PersistEncryptedCredentialsIfEnabled(string normalizedEmail, string passwordPlain)
    {
        if (!_persistEncryptedCredentialsAfterAuth)
        {
            return;
        }

        CredentialPrefsVault.TrySaveCredentials(normalizedEmail, passwordPlain);
    }

    private void FinishEmailPasswordLoginSuccessThenEconomy(
        LoginResult loginResult,
        string normalizedEmail,
        string passwordPlainForVault,
        string nicknameFallback)
    {
        PersistEncryptedCredentialsIfEnabled(normalizedEmail, passwordPlainForVault);
        string nickname = ResolvePreferredPhotonNickname(
            ResolveNicknameFromLogin(loginResult),
            fallback: nicknameFallback);

        CompleteEconomyThenPhotonConnect(nickname);
    }

    private void WireListenersOnce()
    {
        if (_listenersWired)
        {
            return;
        }

        _listenersWired = true;

        if (_hubOpenSignInButton != null)
        {
            _hubOpenSignInButton.onClick.AddListener(ShowSignInFlowPanelOnly);
        }

        if (_hubOpenSignUpButton != null)
        {
            _hubOpenSignUpButton.onClick.AddListener(ShowSignUpFlowPanelOnly);
        }

        if (_signInSubmitButton != null)
        {
            _signInSubmitButton.onClick.AddListener(OnSignInSubmitClicked);
        }

        if (_signUpSubmitButton != null)
        {
            _signUpSubmitButton.onClick.AddListener(OnSignUpSubmitClicked);
        }

        if (_backSignInToHubButton != null)
        {
            _backSignInToHubButton.onClick.AddListener(ShowHubOnly);
        }

        if (_backSignUpToHubButton != null)
        {
            _backSignUpToHubButton.onClick.AddListener(ShowHubOnly);
        }

        if (_signOutButton != null)
        {
            _signOutButton.onClick.AddListener(OnSignOutClicked);
        }

        if (_dismissAuthOverlayButton != null)
        {
            _dismissAuthOverlayButton.onClick.AddListener(DismissAuthFailureOverlayManual);
        }

        WarnIfMissingUiBindings();
    }

    private bool _loggedAuthSkip;

    private void LogWhyAuthSkippedOnce()
    {
        if (!_logAuthSkippedReasonOnce || _loggedAuthSkip)
        {
            return;
        }

        _loggedAuthSkip = true;

        if (GameManager.Instance == null)
        {
            Debug.LogWarning("[MainMenuPlayFabAuthController] GameManager.Instance is null.", this);
            return;
        }

        if (GameManager.Instance.ActiveNetworkSessionMode != GameManager.NetworkSessionMode.Photon)
        {
            Debug.LogWarning(
                "[MainMenuPlayFabAuthController] Network Session Mode is not Photon — email auth stays inactive.",
                this);
            return;
        }

        if (!string.IsNullOrWhiteSpace(PlayFabSettings.staticSettings.TitleId))
        {
            return;
        }

        Debug.LogWarning(
            "[MainMenuPlayFabAuthController] Photon mode but PlayFab Title Id is empty — set it in Window → PlayFab → Edit Settings. Email auth stays inactive.",
            this);
    }

    private void WarnIfMissingUiBindings()
    {
        bool miss =
            (_hubOpenSignInButton == null || _hubOpenSignUpButton == null)
            || (_signInSubmitButton == null || _signUpSubmitButton == null)
            || (_signInAndUpHubPanel == null || _signInFormPanel == null || _signUpFormPanel == null);

        if (miss)
        {
            Debug.LogWarning(
                "[MainMenuPlayFabAuthController] Some UI refs are missing (hub/sign-in/sign-up panels or hub/submit buttons). Assign them in the inspector.",
                this);
        }
    }

    private bool TryRestoreReturningPlayerLayout()
    {
        if (!PlayFabClientAPI.IsClientLoggedIn())
        {
            return false;
        }

        string nickFromPrefs = ResolveStoredPhotonNickname();

        if (PhotonNetwork.IsConnected && PhotonMainMenuConnection.IsPhotonAtMainMenuCloudIdle())
        {
            if (_photonMainMenu != null)
            {
                _photonMainMenu.SetSuppressPhotonMenusForEmailAuthGate(false);
            }

            ApplyExclusiveAuthenticatedMainPanels();

            HideBusyOverlay();
            EndAsyncAuthUx();

            RefreshEconomyIfPlayFabQuiet();
            _authSucceededAndPhotonConnectStarted = true;
            NotifyProfileReadouts();
            FormStatusHint(string.Empty);
            _photonMainMenu?.RefreshPhotonMenuVisibility();
            return true;
        }

        if (string.IsNullOrEmpty(nickFromPrefs))
        {
            return false;
        }

        if (_photonMainMenu != null)
        {
            _photonMainMenu.SetSuppressPhotonMenusForEmailAuthGate(false);
        }

        ApplyExclusiveAuthenticatedMainPanels();

        HideBusyOverlay();
        EndAsyncAuthUx();

        RefreshEconomyIfPlayFabQuiet();
        _authSucceededAndPhotonConnectStarted = true;
        NotifyProfileReadouts();
        FormStatusHint(string.Empty);
        ConnectPhotonSafe(nickFromPrefs);
        return true;
    }

    private static string ResolveStoredPhotonNickname()
    {
        if (!string.IsNullOrWhiteSpace(PhotonNetwork.NickName))
        {
            return PhotonNetwork.NickName.Trim();
        }

        string p = PlayerPrefs.GetString(PhotonMainMenuConnection.NicknamePlayerPrefsKey, string.Empty);
        return string.IsNullOrWhiteSpace(p) ? string.Empty : p.Trim();
    }

    private void FinishAuthenticationFlowUiPrereqsThenConnect(string photonNickname)
    {
        ActivatePostAuthExtras();
        ApplyExclusiveAuthenticatedMainPanels();

        EndAsyncAuthUx();
        FormStatusHint(string.Empty);

        NotifyProfileReadouts();

        SignalAuthSuccessAndConnectPhoton(photonNickname);
    }

    private void RefreshEconomyIfPlayFabQuiet()
    {
        if (CurrencyServiceLocator.Service is PlayFabCurrencyService pf)
        {
            pf.SynchronizeEconomyAfterPlayFabSession(err =>
            {
                if (!string.IsNullOrWhiteSpace(err))
                {
                    Debug.LogWarning("[MainMenuPlayFabAuthController] Balance refresh failed: " + err, this);
                    return;
                }

                EventBus.FireCurrencyReady();
                NotifyProfileReadouts();
            });
        }
        else
        {
            EventBus.FireCurrencyReady();
            NotifyProfileReadouts();
        }
    }

    private static void NotifyProfileReadouts()
    {
        MainMenuProfileReadout[] profiles = UnityEngine.Object.FindObjectsByType<MainMenuProfileReadout>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);

        for (int i = 0; i < profiles.Length; i++)
        {
            if (profiles[i] != null)
            {
                profiles[i].RefreshUsername();
            }
        }
    }

    private static void NotifyProfileReadoutsSignedOut()
    {
        MainMenuProfileReadout[] profiles = UnityEngine.Object.FindObjectsByType<MainMenuProfileReadout>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);

        for (int i = 0; i < profiles.Length; i++)
        {
            if (profiles[i] != null)
            {
                profiles[i].RefreshUsername();
                profiles[i].ApplyPostLogoutCurrencyDisplay();
            }
        }
    }

    private void ApplyExclusiveAuthenticatedMainPanels()
    {
        ToggleArray(_extrasToActivateWithAuthenticatedMainMenu, true);

        ToggleAuthenticatedShellPanels(false);
    }

    /// <summary>Opposite of authenticated main + <see cref="ActivatePostAuthExtras"/> — restores sign-in hub layout.</summary>
    private void RevertToPreAuthExclusiveMainPanels()
    {
        if (_activateAfterEconomySynced != null)
        {
            for (int i = 0; i < _activateAfterEconomySynced.Length; ++i)
            {
                GameObject go = _activateAfterEconomySynced[i];
                if (go != null)
                {
                    go.SetActive(false);
                }
            }
        }

        ToggleArray(_extrasToActivateWithAuthenticatedMainMenu, false);
        ToggleAuthenticatedShellPanels(true);

        if (_hideAfterSuccessfulAuthRoot != null)
        {
            _hideAfterSuccessfulAuthRoot.SetActive(true);
        }

        HideBusyOverlay();
    }

    /// <summary>
    /// Drives hub / sign-in / sign-up / RootAuth visibility for logged-out vs signed-in main. Never toggles
    /// <see cref="_busyStatusPanel"/> — that overlay is only for async sign-in &amp; economy sync.
    /// </summary>
    private void ToggleAuthenticatedShellPanels(bool visibleForLoggedOutLayout)
    {
        if (_panelsToHideWhenShowingAuthenticatedMain == null)
        {
            return;
        }

        for (int i = 0; i < _panelsToHideWhenShowingAuthenticatedMain.Length; i++)
        {
            GameObject go = _panelsToHideWhenShowingAuthenticatedMain[i];
            if (go == null)
            {
                continue;
            }

            if (_busyStatusPanel != null && ReferenceEquals(go, _busyStatusPanel))
            {
                continue;
            }

            go.SetActive(visibleForLoggedOutLayout);
        }
    }

    private static void ToggleArray(GameObject[] list, bool active)
    {
        if (list == null)
        {
            return;
        }

        for (int i = 0; i < list.Length; i++)
        {
            GameObject go = list[i];
            if (go != null)
            {
                go.SetActive(active);
            }
        }
    }

    private void ShowBusyOverlayAndMessage(string overlayMessage)
    {
        overlayMessage ??= string.Empty;

        if (_busyStatusPanel != null)
        {
            _busyStatusPanel.SetActive(true);
        }

        // Prefer dedicated overlay label; reuse form hint when absent.
        if (_busyStatusOverlayText != null)
        {
            _busyStatusOverlayText.text = overlayMessage;
        }
        else if (_authStatusText != null)
        {
            _authStatusText.text = overlayMessage;
        }
        else if (!string.IsNullOrEmpty(overlayMessage))
        {
            Debug.Log("[MainMenuPlayFabAuthController] " + overlayMessage, this);
        }
    }

    private void HideBusyOverlay()
    {
        if (_busyStatusPanel != null)
        {
            _busyStatusPanel.SetActive(false);
        }
    }

    private void BeginAsyncAuthPhase(string overlayUserMessage)
    {
        CancelScheduledAuthOverlayDismiss();
        _busyDuringAsync = true;
        FreezeAuthUiInputs(true);
        ShowBusyOverlayAndMessage(overlayUserMessage);
    }

    private void FreezeAuthUiInputs(bool freeze)
    {
        bool allow = !freeze;
        SetInteractable(_hubOpenSignInButton, allow);
        SetInteractable(_hubOpenSignUpButton, allow);
        SetInteractable(_signInSubmitButton, allow);
        SetInteractable(_signUpSubmitButton, allow);
        SetInteractable(_backSignInToHubButton, allow);
        SetInteractable(_backSignUpToHubButton, allow);
        SetInteractable(_signOutButton, allow);
    }

    private void EndAsyncAuthUx()
    {
        CancelScheduledAuthOverlayDismiss();
        _busyDuringAsync = false;
        FreezeAuthUiInputs(false);
        HideBusyOverlay();
    }

    private void UnlockAuthInteractionOnly()
    {
        _busyDuringAsync = false;
        FreezeAuthUiInputs(false);
    }

    private void CancelScheduledAuthOverlayDismiss()
    {
        if (_dismissAuthOverlayCo != null)
        {
            StopCoroutine(_dismissAuthOverlayCo);
            _dismissAuthOverlayCo = null;
        }
    }

    private void ScheduleDismissAuthOverlay(float seconds)
    {
        CancelScheduledAuthOverlayDismiss();
        if (seconds <= 0f || !isActiveAndEnabled)
        {
            return;
        }

        _dismissAuthOverlayCo = StartCoroutine(CoDismissAuthOverlayAfterDelay(seconds));
    }

    private IEnumerator CoDismissAuthOverlayAfterDelay(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        HideBusyOverlay();
        _dismissAuthOverlayCo = null;
    }

    private void FormStatusHint(string message)
    {
        if (_authStatusText != null)
        {
            _authStatusText.text = message ?? string.Empty;
        }
        else if (!string.IsNullOrEmpty(message))
        {
            Debug.Log("[MainMenuPlayFabAuthController] " + message, this);
        }
    }

    private static bool ShouldGateWithPlayFabEmail()
    {
        if (GameManager.Instance == null)
        {
            return false;
        }

        if (GameManager.Instance.ActiveNetworkSessionMode != GameManager.NetworkSessionMode.Photon)
        {
            return false;
        }

        return !string.IsNullOrWhiteSpace(PlayFabSettings.staticSettings.TitleId);
    }

    private void OnPhotonDisconnectedForAuthRecovery(DisconnectCause cause)
    {
        if (cause == DisconnectCause.ApplicationQuit)
        {
            return;
        }

        if (!_authSucceededAndPhotonConnectStarted)
        {
            return;
        }

        _authSucceededAndPhotonConnectStarted = false;
        EndAsyncAuthUx();

        if (_photonMainMenu != null)
        {
            _photonMainMenu.SetSuppressPhotonMenusForEmailAuthGate(true);
        }

        if (_hideAfterSuccessfulAuthRoot != null)
        {
            _hideAfterSuccessfulAuthRoot.SetActive(true);
        }

        HideBusyOverlay();
        ShowHubOnly();
        FormStatusHint("Disconnected (" + cause + "). You can Sign in again to reconnect.");
    }

    private void ShowHubOnly()
    {
        SafeSetActive(_signInAndUpHubPanel, true);
        SafeSetActive(_signInFormPanel, false);
        SafeSetActive(_signUpFormPanel, false);
    }

    private void OnSignOutClicked()
    {
        if (_busyDuringAsync || !ShouldGateWithPlayFabEmail())
        {
            return;
        }

        _authSucceededAndPhotonConnectStarted = false;

        CredentialPrefsVault.Clear();
        PlayerPrefs.DeleteKey(PhotonMainMenuConnection.NicknamePlayerPrefsKey);
        PhotonNetwork.NickName = string.Empty;
        PlayerPrefs.Save();

        ClearAuthFormSensitiveInputs();

        GameManager.Instance?.NetworkSession.Disconnect();

        PlayFabClientAPI.ForgetAllCredentials();
        CurrencyServiceLocator.Service.NotifyLocalLogout();

        EndAsyncAuthUx();

        _photonMainMenu?.SetSuppressPhotonMenusForEmailAuthGate(true);
        RevertToPreAuthExclusiveMainPanels();
        ShowHubOnly();
        FormStatusHint(string.Empty);

        _photonMainMenu?.RefreshPhotonMenuVisibility();
        NotifyProfileReadoutsSignedOut();
    }

    private void ClearAuthFormSensitiveInputs()
    {
        SafeClearField(_signInEmail);
        SafeClearField(_signInPassword);
        SafeClearField(_signUpUsername);
        SafeClearField(_signUpEmail);
        SafeClearField(_signUpPassword);
        SafeClearField(_signUpPasswordConfirm);

        static void SafeClearField(TMP_InputField f)
        {
            if (f != null)
            {
                f.text = string.Empty;
            }
        }
    }

    private void ShowSignInFlowPanelOnly()
    {
        SafeSetActive(_signInAndUpHubPanel, false);
        SafeSetActive(_signInFormPanel, true);
        SafeSetActive(_signUpFormPanel, false);
    }

    private void ShowSignUpFlowPanelOnly()
    {
        SafeSetActive(_signInAndUpHubPanel, false);
        SafeSetActive(_signInFormPanel, false);
        SafeSetActive(_signUpFormPanel, true);
    }

    private static void SafeSetActive(GameObject go, bool active)
    {
        if (go != null)
        {
            go.SetActive(active);
        }
    }

    private void OnSignInSubmitClicked()
    {
        if (_busyDuringAsync)
        {
            return;
        }

        if (!EnsureTitleIdConfigured())
        {
            return;
        }

        string email = NormalizeEmailField(_signInEmail != null ? _signInEmail.text : string.Empty);
        string pass = _signInPassword != null ? _signInPassword.text : string.Empty;

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(pass))
        {
            PresentFieldValidationNotice("Enter email and password.");
            return;
        }

        if (pass.Length < MinPasswordLength || pass.Length > MaxPasswordLength)
        {
            PresentFieldValidationNotice($"Password length must be {MinPasswordLength}–{MaxPasswordLength}.");
            return;
        }

        BeginAsyncAuthPhase("Signing in…");

        LoginWithEmail(
            email,
            pass,
            lr => FinishEmailPasswordLoginSuccessThenEconomy(lr, email, pass, email),
            err => ReportPlayFabFailure(err, AuthUiStep.SignIn));
    }

    private void OnSignUpSubmitClicked()
    {
        if (_busyDuringAsync)
        {
            return;
        }

        if (!EnsureTitleIdConfigured())
        {
            return;
        }

        string username = _signUpUsername != null ? _signUpUsername.text.Trim() : string.Empty;
        string email = NormalizeEmailField(_signUpEmail != null ? _signUpEmail.text : string.Empty);
        string pass = _signUpPassword != null ? _signUpPassword.text : string.Empty;
        string pass2 = _signUpPasswordConfirm != null ? _signUpPasswordConfirm.text : string.Empty;

        if (username.Length < MinUsernameLength || username.Length > MaxUsernameLength)
        {
            PresentFieldValidationNotice($"Username length must be {MinUsernameLength}–{MaxUsernameLength}.");
            return;
        }

        if (!IsAllowedPlayFabUsernameCharacters(username))
        {
            PresentFieldValidationNotice(
                "Username can only use letters, numbers, and underscores (no spaces or symbols).");
            return;
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            PresentFieldValidationNotice("Enter email.");
            return;
        }

        if (!IsPlausibleEmailFormat(email))
        {
            PresentFieldValidationNotice("Enter a valid email address (must include @ and a domain).");
            return;
        }

        if (pass != pass2)
        {
            PresentFieldValidationNotice("Passwords do not match.");
            return;
        }

        if (pass.Length < MinPasswordLength || pass.Length > MaxPasswordLength)
        {
            PresentFieldValidationNotice($"Password length must be {MinPasswordLength}–{MaxPasswordLength}.");
            return;
        }

        BeginAsyncAuthPhase("Creating account…");

        PlayFabClientAPI.RegisterPlayFabUser(
            new RegisterPlayFabUserRequest
            {
                TitleId = PlayFabSettings.staticSettings.TitleId.Trim(),
                Email = email,
                Username = username,
                Password = pass,
                RequireBothUsernameAndEmail = true,
                InfoRequestParameters = new GetPlayerCombinedInfoRequestParams
                {
                    GetUserAccountInfo = true,
                },
            },
            regOk =>
            {
                string nickFromRegistration = ResolveNicknameFromRegister(regOk, username);
                if (PlayFabClientAPI.IsClientLoggedIn())
                {
                    PersistEncryptedCredentialsIfEnabled(email, pass);
                    CompleteEconomyThenPhotonConnect(
                        ResolvePreferredPhotonNickname(nickFromRegistration, fallback: nickFromRegistration));
                }
                else
                {
                    CancelScheduledAuthOverlayDismiss();
                    ShowBusyOverlayAndMessage("Finalizing login…");

                    LoginWithEmail(
                        email,
                        pass,
                        lr => FinishEmailPasswordLoginSuccessThenEconomy(
                            lr,
                            email,
                            pass,
                            nickFromRegistration),
                        err => ReportPlayFabFailure(err, AuthUiStep.PostRegisterLogin));
                }
            },
            err => ReportPlayFabFailure(err, AuthUiStep.SignUp));
    }

    private static bool IsPlausibleEmailFormat(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return false;
        }

        int at = email.IndexOf('@');
        return at > 0 && at < email.Length - 1 && email.LastIndexOf('@') == at && email.IndexOf('.') > at + 1;
    }

    /// <summary>Client-side constraint aligned with typical PlayFab username rules; server has final say.</summary>
    private static bool IsAllowedPlayFabUsernameCharacters(string username)
    {
        if (string.IsNullOrEmpty(username))
        {
            return false;
        }

        for (int i = 0; i < username.Length; i++)
        {
            char c = username[i];
            bool ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_';
            if (!ok)
            {
                return false;
            }
        }

        return true;
    }

    private static string NormalizeEmailField(string raw)
    {
        return string.IsNullOrWhiteSpace(raw) ? string.Empty : raw.Trim().ToLowerInvariant();
    }

    private void LoginWithEmail(
        string email,
        string password,
        System.Action<LoginResult> onOk,
        System.Action<PlayFabError> onErr)
    {
        email = NormalizeEmailField(email);

        PlayFabClientAPI.LoginWithEmailAddress(
            new LoginWithEmailAddressRequest
            {
                TitleId = PlayFabSettings.staticSettings.TitleId.Trim(),
                Email = email,
                Password = password,
                InfoRequestParameters = new GetPlayerCombinedInfoRequestParams
                {
                    GetUserAccountInfo = true,
                },
            },
            onOk,
            onErr);
    }

    private static string ResolveNicknameFromLogin(LoginResult r)
    {
        string u = r?.InfoResultPayload?.AccountInfo?.Username;
        return string.IsNullOrWhiteSpace(u) ? null : u.Trim();
    }

    private static string ResolveNicknameFromRegister(RegisterPlayFabUserResult r, string usernameFromSignup)
    {
        if (r != null && !string.IsNullOrWhiteSpace(r.Username))
        {
            return r.Username.Trim();
        }

        return string.IsNullOrWhiteSpace(usernameFromSignup) ? null : usernameFromSignup.Trim();
    }

    private static string ResolvePreferredPhotonNickname(string playFabDerived, string fallback)
    {
        if (!string.IsNullOrWhiteSpace(playFabDerived))
        {
            return playFabDerived;
        }

        if (!string.IsNullOrWhiteSpace(fallback))
        {
            fallback = fallback.Trim();

            int at = fallback.IndexOf('@');
            if (at > 0)
            {
                return fallback.Substring(0, at);
            }

            return fallback;
        }

        return "Player";
    }

    private void CompleteEconomyThenPhotonConnect(string photonNickname)
    {
        if (CurrencyServiceLocator.Service is not PlayFabCurrencyService pf)
        {
            EventBus.FireCurrencyReady();
            FinishAuthenticationFlowUiPrereqsThenConnect(photonNickname);
            return;
        }

        ShowBusyOverlayAndMessage("Syncing balance…");

        pf.SynchronizeEconomyAfterPlayFabSession(err =>
        {
            if (!string.IsNullOrWhiteSpace(err))
            {
                CancelScheduledAuthOverlayDismiss();
                UnlockAuthInteractionOnly();
                HideBusyOverlay();
                string banner = "Balance sync failed\n\n" + err.Trim()
                    + "\n\nYou can try again or contact the title owner if Virtual Currency / API access is misconfigured.";
                FormStatusHint(banner);
                ShowBusyOverlayAndMessage(banner);
                ScheduleDismissAuthOverlay(AuthOverlayAutoDismissSeconds);
                return;
            }

            EventBus.FireCurrencyReady();
            FinishAuthenticationFlowUiPrereqsThenConnect(photonNickname);
        });
    }

    private void ActivatePostAuthExtras()
    {
        if (_hideAfterSuccessfulAuthRoot != null)
        {
            _hideAfterSuccessfulAuthRoot.SetActive(false);
        }

        if (_activateAfterEconomySynced == null)
        {
            return;
        }

        for (int i = 0; i < _activateAfterEconomySynced.Length; ++i)
        {
            GameObject go = _activateAfterEconomySynced[i];
            if (go != null)
            {
                go.SetActive(true);
            }
        }
    }

    private void SignalAuthSuccessAndConnectPhoton(string nickname)
    {
        _authSucceededAndPhotonConnectStarted = true;
        ConnectPhotonSafe(nickname);
    }

    private void ConnectPhotonSafe(string nickname)
    {
        if (_photonMainMenu == null)
        {
            Debug.LogError(
                "[MainMenuPlayFabAuthController] PhotonMainMenuConnection missing — assign it.",
                this);
            _authSucceededAndPhotonConnectStarted = false;
            CancelScheduledAuthOverlayDismiss();
            UnlockAuthInteractionOnly();
            HideBusyOverlay();
            PresentFieldValidationNotice("Photon main menu is not wired. Assign PhotonMainMenuConnection on this component.");
            return;
        }

        _photonMainMenu.ConnectUsingPlayFabDerivedNickname(nickname);
    }

    private static string FriendlyPlayFabMessage(PlayFabError e)
    {
        if (e == null)
        {
            return "Something went wrong. Try again.";
        }

        switch (e.Error)
        {
            case PlayFabErrorCode.ConnectionError:
            case PlayFabErrorCode.ServiceUnavailable:
                return "Network error. Check your internet connection and try again.";

            case PlayFabErrorCode.InvalidEmailAddress:
                return "Email: PlayFab rejected this address. Check spelling or use another email.";

            case PlayFabErrorCode.EmailAddressNotAvailable:
            case PlayFabErrorCode.ValueAlreadyExists:
            case PlayFabErrorCode.DuplicateEmail:
            case PlayFabErrorCode.AccountAlreadyExists:
                return "Email: This address is already registered. Use Sign in, or try another email.";

            case PlayFabErrorCode.UsernameNotAvailable:
            case PlayFabErrorCode.DuplicateUsername:
            case PlayFabErrorCode.NameNotAvailable:
                return "Username: That name isn't available. Try a different username (letters, numbers, underscore).";

            case PlayFabErrorCode.ProfaneDisplayName:
                return "Display name was rejected (content filter). Pick a different username without blocked words.";

            case PlayFabErrorCode.InvalidPassword:
                return $"Password: Must be {MinPasswordLength}–{MaxPasswordLength} characters and meet PlayFab title password rules.";

            case PlayFabErrorCode.InvalidUsername:
            case PlayFabErrorCode.InvalidParams:
                return "Username: Invalid format. Use 3–20 characters: letters, numbers, and underscores only.";

            case PlayFabErrorCode.AccountNotFound:
            case PlayFabErrorCode.InvalidUsernameOrPassword:
            case PlayFabErrorCode.InvalidEmailOrPassword:
                return "Incorrect email or password.";

            case PlayFabErrorCode.AccountBanned:
                return "This account can't sign in.";

            case PlayFabErrorCode.InvalidTitleId:
                return "Invalid PlayFab Title Id in project settings.";

            case PlayFabErrorCode.APINotEnabledForGameClientAccess:
                return "PlayFab: Register or login API is disabled for clients. In Game Manager, enable the Client API / allow account creation for this title.";

            case PlayFabErrorCode.PlayerCreationDisabled:
                return "This title has player creation disabled (Game Manager). The developer must allow new accounts or use a different authentication method.";

            case PlayFabErrorCode.EvaluationModePlayerCountExceeded:
            case PlayFabErrorCode.EvaluationModeTitleCountExceeded:
                return "PlayFab development/evaluation limits exceeded (max players or titles). The title owner must upgrade the plan or remove test accounts.";

            case PlayFabErrorCode.TitleNotActivated:
                return "PlayFab title is not activated. Activate the title in PlayFab Game Manager.";

            case PlayFabErrorCode.RegistrationIncomplete:
            case PlayFabErrorCode.RegistrationSessionNotFound:
                return "Registration did not complete on the server. Try again or use Sign in if the account was created.";

            case PlayFabErrorCode.InternalServerError:
            case PlayFabErrorCode.UnknownError:
                return "PlayFab had a server-side error. Wait a moment and try again.";
        }

        if (!string.IsNullOrWhiteSpace(e.ErrorMessage))
        {
            return e.ErrorMessage;
        }

        return "PlayFab error (" + e.Error + ").";
    }

    private static string TryBuildPlayFabDetailBullets(PlayFabError e)
    {
        if (e?.ErrorDetails == null || e.ErrorDetails.Count == 0)
        {
            return string.Empty;
        }

        var sb = new StringBuilder();
        foreach (KeyValuePair<string, List<string>> pair in e.ErrorDetails)
        {
            string keyLabel = string.IsNullOrWhiteSpace(pair.Key) ? "Details" : pair.Key.Trim();
            if (pair.Value == null)
            {
                continue;
            }

            for (int i = 0; i < pair.Value.Count; i++)
            {
                string line = pair.Value[i];
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                sb.Append("\n• ").Append(keyLabel).Append(": ").Append(line.Trim());
            }
        }

        return sb.Length > 0 ? sb.ToString() : string.Empty;
    }

    private static string ComposeAuthFailureBanner(AuthUiStep step, PlayFabError e)
    {
        string title = step switch
        {
            AuthUiStep.SignUp => "Sign up could not finish",
            AuthUiStep.PostRegisterLogin => "Account may exist, but login after sign-up failed",
            AuthUiStep.SignIn => "Sign in failed",
            _ => "Something went wrong",
        };

        string body = FriendlyPlayFabMessage(e);
        string extra = TryBuildPlayFabDetailBullets(e);

        if (step == AuthUiStep.SignUp)
        {
            body +=
                "\n\nCheck: unique email, unused username, password length, and internet. If the problem persists, the title owner should verify Game Manager lets clients call RegisterPlayFabUser.";
        }
        else if (step == AuthUiStep.PostRegisterLogin)
        {
            body += "\n\nOpen Sign in and use the same email and password. If login works, registration succeeded.";
        }

        return $"{title}\n\n{body}{extra}";
    }

    private void PresentFieldValidationNotice(string message)
    {
        CancelScheduledAuthOverlayDismiss();
        UnlockAuthInteractionOnly();
        HideBusyOverlay();
        FormStatusHint(message);
        ShowBusyOverlayAndMessage(message);
        ScheduleDismissAuthOverlay(AuthOverlayAutoDismissSeconds);
    }

    private void ReportPlayFabFailure(PlayFabError e, AuthUiStep step)
    {
        CancelScheduledAuthOverlayDismiss();
        UnlockAuthInteractionOnly();
        string banner = ComposeAuthFailureBanner(step, e);
        FormStatusHint(banner);
        ShowBusyOverlayAndMessage(banner);
        ScheduleDismissAuthOverlay(AuthOverlayAutoDismissSeconds);

        Debug.LogWarning("[MainMenuPlayFabAuthController] PlayFab auth failure (" + step + "):\n"
            + (e != null ? e.GenerateErrorReport() : "null error"));
    }

    private bool EnsureTitleIdConfigured()
    {
        if (string.IsNullOrWhiteSpace(PlayFabSettings.staticSettings.TitleId))
        {
            PresentFieldValidationNotice(
                "Configure PlayFab Title Id (Window → PlayFab → Edit Settings, or PlayFab Shared Settings asset).");
            return false;
        }

        return true;
    }

    /// <summary>Assign an optional button on BusyStat to let players close the error overlay immediately.</summary>
    public void DismissAuthFailureOverlayManual()
    {
        CancelScheduledAuthOverlayDismiss();
        HideBusyOverlay();
    }

    private static void SetInteractable(Selectable s, bool on)
    {
        if (s != null)
        {
            s.interactable = on;
        }
    }
}
