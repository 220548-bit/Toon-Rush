using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Optional default row binder for a results row prefab: assign TMP fields in the inspector, or replace this script with your own <see cref="IResultsRowView"/>.
/// </summary>
[DisallowMultipleComponent]
public class RaceResultRowDisplay : MonoBehaviour, IResultsRowView
{
    [SerializeField] private TMP_Text _medalOrPlacement;

    [Header("Medals (1st / 2nd / 3rd)")]
    [Tooltip("Shows 1st/2nd/3rd medal sprite when finished in top three and sprites are assigned.")]
    [SerializeField]
    private Image _medalIcon;

    [SerializeField] private Sprite _medalFirstPlace;

    [SerializeField] private Sprite _medalSecondPlace;

    [SerializeField] private Sprite _medalThirdPlace;

    [Header("Row text")]
    [SerializeField] private TMP_Text _playerName;

    [SerializeField] private TMP_Text _timeOrDistance;

    [SerializeField] private TMP_Text _statusBadge;

    [SerializeField] private TMP_Text _coinsDelta;

    public void Bind(RaceResultEntry entry)
    {
        if (_medalOrPlacement != null)
        {
            _medalOrPlacement.text = FormatMedalOrPlacement(entry.placement, entry.status);
        }

        ApplyMedalIcon(entry);

        if (_playerName != null)
        {
            _playerName.text = entry.playerName;
        }

        if (_timeOrDistance != null)
        {
            _timeOrDistance.text = FormatTimeOrDistance(entry);
        }

        if (_statusBadge != null)
        {
            _statusBadge.text = FormatStatusBadge(entry.status);
        }

        if (_coinsDelta != null)
        {
            _coinsDelta.text = FormatCoins(entry.coinsDelta);
            _coinsDelta.color = ColorForCoins(entry.coinsDelta);
        }
    }

    private void ApplyMedalIcon(RaceResultEntry entry)
    {
        if (_medalIcon == null)
        {
            return;
        }

        Sprite medal = null;
        if (entry.status == FinishStatus.Finished && entry.placement >= 1 && entry.placement <= 3)
        {
            switch (entry.placement)
            {
                case 1:
                    medal = _medalFirstPlace;
                    break;
                case 2:
                    medal = _medalSecondPlace;
                    break;
                case 3:
                    medal = _medalThirdPlace;
                    break;
            }
        }

        _medalIcon.sprite = medal;
        bool show = medal != null;
        _medalIcon.enabled = show;
        _medalIcon.gameObject.SetActive(show);
    }

    public static string FormatMedalOrPlacement(int placement, FinishStatus status)
    {
        if (status != FinishStatus.Finished)
        {
            return "—";
        }

        switch (placement)
        {
            case 1:
                return "\U0001F947";
            case 2:
                return "\U0001F948";
            case 3:
                return "\U0001F949";
            default:
                return placement.ToString();
        }
    }

    public static string FormatTimeOrDistance(RaceResultEntry e)
    {
        if (e.status == FinishStatus.Finished)
        {
            return $"{e.finishTime:F2}s";
        }

        return $"{e.distancePercent:F0}%";
    }

    public static string FormatStatusBadge(FinishStatus s)
    {
        switch (s)
        {
            case FinishStatus.Finished:
                return "FINISHED";
            case FinishStatus.DNF:
                return "DNF";
            case FinishStatus.AFK:
                return "AFK";
            case FinishStatus.Disconnected:
                return "DC";
            default:
                return s.ToString().ToUpperInvariant();
        }
    }

    public static string FormatCoins(int delta)
    {
        if (delta > 0)
        {
            return $"+{delta}";
        }

        if (delta < 0)
        {
            return delta.ToString();
        }

        return "0";
    }

    public static Color ColorForCoins(int delta)
    {
        if (delta > 0)
        {
            return new Color(0.35f, 0.95f, 0.45f, 1f);
        }

        if (delta < 0)
        {
            return new Color(1f, 0.4f, 0.4f, 1f);
        }

        return new Color(0.85f, 0.88f, 0.95f, 1f);
    }
}
