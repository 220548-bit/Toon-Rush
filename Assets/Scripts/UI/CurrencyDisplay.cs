using TMPro;
using UnityEngine;

/// <summary>Listens for <see cref="EventBus.OnCurrencyBalanceChanged"/> and optional ready gate.</summary>
[DisallowMultipleComponent]
public class CurrencyDisplay : MonoBehaviour
{
    [SerializeField] private TMP_Text _balanceText;

    [Tooltip("Uses \"…\" balance until CurrencyReady.")]
    [SerializeField]
    private bool _gateOnCurrencyReady;

    private void Start()
    {
        if (_gateOnCurrencyReady)
        {
            SetLabel("…");
        }
        else
        {
            SetLabel(CurrentBalanceString());
        }
    }

    private void OnEnable()
    {
        EventBus.OnCurrencyBalanceChanged += OnBalance;
        EventBus.OnCurrencyReady += OnReady;
        if (!_gateOnCurrencyReady)
        {
            SetLabel(CurrentBalanceString());
        }
    }

    private void OnDisable()
    {
        EventBus.OnCurrencyBalanceChanged -= OnBalance;
        EventBus.OnCurrencyReady -= OnReady;
    }

    private void OnReady()
    {
        if (_gateOnCurrencyReady)
        {
            SetLabel(CurrentBalanceString());
        }
    }

    private static string CurrentBalanceString()
    {
        return CurrencyServiceLocator.Service.CachedBalance.ToString("N0");
    }

    private void OnBalance(int balance)
    {
        SetLabel(balance.ToString("N0"));
    }

    private void SetLabel(string s)
    {
        if (_balanceText != null)
        {
            _balanceText.text = s;
        }
    }
}
