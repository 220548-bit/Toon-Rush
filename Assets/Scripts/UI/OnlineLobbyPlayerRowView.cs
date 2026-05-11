using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One player row in <see cref="OnlineLobbyController"/>. Wire all TMP / buttons on your prefab.
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Toon Rush/UI/Online Lobby Player Row")]
public class OnlineLobbyPlayerRowView : MonoBehaviour
{
    [SerializeField] private TMP_Text _nicknameText;

    [SerializeField] private TMP_Text _characterLabelText;

    [Tooltip("Optional. Portrait from CharacterRegistry entry lobbyIcon for this player.")]
    [SerializeField]
    private Image _characterIcon;

    [SerializeField] private TMP_Text _readyStatusText;

    [SerializeField] private Button _charPrevButton;

    [SerializeField] private Button _charNextButton;

    private OnlineLobbyController _owner;

    private CharacterRegistry _characterRegistry;

    public void Bind(OnlineLobbyController owner, Player player, CharacterRegistry characterRegistry)
    {
        _owner = owner;
        _characterRegistry = characterRegistry;

        if (_charPrevButton != null)
        {
            _charPrevButton.onClick.RemoveAllListeners();
        }

        if (_charNextButton != null)
        {
            _charNextButton.onClick.RemoveAllListeners();
        }

        bool local = player.IsLocal;
        int charPickCount = _characterRegistry != null && _characterRegistry.IsValid ? _characterRegistry.CharacterCount : 1;
        bool showCharNav = local && charPickCount > 1;

        if (_charPrevButton != null)
        {
            _charPrevButton.gameObject.SetActive(showCharNav);
            if (showCharNav)
            {
                _charPrevButton.onClick.AddListener(() => _owner.RequestCharDelta(player, -1));
            }
        }

        if (_charNextButton != null)
        {
            _charNextButton.gameObject.SetActive(showCharNav);
            if (showCharNav)
            {
                _charNextButton.onClick.AddListener(() => _owner.RequestCharDelta(player, 1));
            }
        }

        Refresh(player);
    }

    private static int ReadCharIndexFromPlayer(Player player)
    {
        int idx = 0;
        if (player.CustomProperties.TryGetValue(OnlineLobbyController.PlayerPropCharIndex, out object cv))
        {
            if (cv is int i)
            {
                idx = i;
            }
            else if (cv is byte b)
            {
                idx = b;
            }
        }

        return idx;
    }

    public void Refresh(Player player)
    {
        if (_nicknameText != null)
        {
            _nicknameText.text = string.IsNullOrEmpty(player.NickName)
                ? $"Player {player.ActorNumber}"
                : player.NickName;
        }

        if (_characterLabelText != null)
        {
            int idx = ReadCharIndexFromPlayer(player);
            if (_characterRegistry != null && _characterRegistry.IsValid)
            {
                idx = _characterRegistry.NormalizeIndex(idx);
                _characterLabelText.text = _characterRegistry.GetDisplayName(idx);
            }
            else
            {
                _characterLabelText.text = "Racer";
            }
        }

        if (_characterIcon != null)
        {
            int idxForIcon = ReadCharIndexFromPlayer(player);
            Sprite icon = null;
            if (_characterRegistry != null && _characterRegistry.IsValid)
            {
                idxForIcon = _characterRegistry.NormalizeIndex(idxForIcon);
                icon = _characterRegistry.GetLobbyIcon(idxForIcon);
            }

            _characterIcon.sprite = icon;
            _characterIcon.enabled = icon != null;
            _characterIcon.gameObject.SetActive(icon != null);
        }

        if (_readyStatusText != null)
        {
            bool ready = false;
            if (player.CustomProperties.TryGetValue(OnlineLobbyController.PlayerPropIsReady, out object rv) && rv is bool rb)
            {
                ready = rb;
            }

            _readyStatusText.text = ready ? "Ready" : "Not ready";
        }
    }
}
