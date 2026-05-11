using Photon.Pun;
using TMPro;
using UnityEngine;

/// <summary>
/// Displays local display name (<see cref="PhotonNetwork.NickName"/> / saved prefs) and GO balance on the main menu panel.
/// </summary>
[DisallowMultipleComponent]
public sealed class MainMenuProfileReadout : MonoBehaviour
{
    [SerializeField]
    private TMP_Text _usernameText;

    [Tooltip("Shows virtual-currency GO from EventBus/cached balance.")]
    [SerializeField]
    private TMP_Text _currencyText;

    [Tooltip("Shows \"…\" for currency until <see cref=\"EventBus.FireCurrencyReady\"/>.")]
    [SerializeField]
    private bool _gateCurrencyUntilReady = true;

    [Tooltip("Optional prefix before the username.")]
    [SerializeField]
    private string _usernamePrefix = "";

    private void OnEnable()
    {
        EventBus.OnCurrencyBalanceChanged += OnCurrencyBalanceChanged;
        EventBus.OnCurrencyReady += OnCurrencyReady;

        RefreshUsername();
        RefreshCurrency(forcePlaceholder: _gateCurrencyUntilReady && !WasCurrencyLikelyFresh());
    }

    private void OnDisable()
    {
        EventBus.OnCurrencyBalanceChanged -= OnCurrencyBalanceChanged;
        EventBus.OnCurrencyReady -= OnCurrencyReady;
    }

    private static bool WasCurrencyLikelyFresh()
    {
        return CurrencyServiceLocator.Service.CachedBalance != 0
               || (CurrencyServiceLocator.Service.UsesPlayFabBackend && CurrencyServiceLocator.Service.IsLoggedIn);
    }

    /// <summary>After PlayFab/sign-out clears the session — gated currency labels return to placeholder until economy sync fires again.</summary>
    public void ApplyPostLogoutCurrencyDisplay()
    {
        RefreshCurrency(forcePlaceholder: _gateCurrencyUntilReady && !WasCurrencyLikelyFresh());
    }

    public void RefreshUsername()
    {
        if (_usernameText == null)
        {
            return;
        }

        string nick = PhotonNetwork.NickName;
        if (string.IsNullOrWhiteSpace(nick))
        {
            nick = PlayerPrefs.GetString(PhotonMainMenuConnection.NicknamePlayerPrefsKey, string.Empty);
        }

        nick = string.IsNullOrWhiteSpace(nick) ? "Player" : nick.Trim();

        string body = $"{_usernamePrefix}{nick}";
        _usernameText.text = body.Trim();
    }

    private void OnCurrencyReady()
    {
        if (_gateCurrencyUntilReady && _currencyText != null)
        {
            RefreshCurrency(forcePlaceholder: false);
        }
    }

    private void OnCurrencyBalanceChanged(int balance)
    {
        if (_currencyText != null)
        {
            _currencyText.text = balance.ToString("N0");
        }
    }

    private void RefreshCurrency(bool forcePlaceholder)
    {
        if (_currencyText == null)
        {
            return;
        }

        _currencyText.text = forcePlaceholder
            ? "…"
            : CurrencyServiceLocator.Service.CachedBalance.ToString("N0");
    }
}
