using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Binds one row in the Photon room list. Wire all references on your prefab instance.
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Toon Rush/UI/Online Room List Row")]
public class OnlineRoomListRowView : MonoBehaviour
{
    [SerializeField] private TMP_Text _roomNameText;

    [SerializeField] private TMP_Text _playerCountText;

    [SerializeField]
    private TMP_Text _entryWagerText;

    [Tooltip("Second line under the room row, e.g. \"Stake & pool\" hint for browsers.")]
    [SerializeField]
    private TMP_Text _wagerExplanationText;

    [SerializeField] private Button _joinButton;

    /// <summary>When <paramref name="roomWager"/> is &gt;= 0, shows optional entry wager readout.</summary>
    public void Bind(
        string roomName,
        int playerCount,
        int maxPlayers,
        int roomWager,
        UnityAction joinClicked)
    {
        if (_roomNameText != null)
        {
            _roomNameText.text = roomName;
        }

        if (_playerCountText != null)
        {
            _playerCountText.text = maxPlayers > 0 ? $"{playerCount}/{maxPlayers}" : $"{playerCount}/—";
        }

        if (_entryWagerText != null)
        {
            if (roomWager >= 0)
            {
                _entryWagerText.gameObject.SetActive(true);
                int approxPool = Mathf.Max(0, roomWager) * Mathf.Max(1, playerCount);
                _entryWagerText.text = $"Wager: {roomWager:N0} GO";
                if (_wagerExplanationText == null)
                {
                    _entryWagerText.text = $"Stake {roomWager:N0} GO · Pool now ~{approxPool:N0} GO";
                }
            }
            else
            {
                _entryWagerText.gameObject.SetActive(false);
            }
        }

        if (_wagerExplanationText != null)
        {
            if (roomWager >= 0)
            {
                int approxPool = Mathf.Max(0, roomWager) * Mathf.Max(1, playerCount);
                _wagerExplanationText.gameObject.SetActive(true);
                _wagerExplanationText.text = $"Per player • Pool ~{approxPool:N0} GO ({playerCount}/{maxPlayers} joined)";
            }
            else
            {
                _wagerExplanationText.gameObject.SetActive(false);
            }
        }

        if (_joinButton != null)
        {
            _joinButton.onClick.RemoveAllListeners();
            if (joinClicked != null)
            {
                _joinButton.onClick.AddListener(joinClicked);
            }
        }
    }
}
