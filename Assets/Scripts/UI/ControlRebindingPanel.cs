using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Inspector-driven control rebinding (four tabs × six actions). Place on a full-screen overlay; assign all references from the editor (e.g. via <b>Toon Rush → UI → Generate Main Menu UI</b>).
/// </summary>
[DisallowMultipleComponent]
public class ControlRebindingPanel : MonoBehaviour
{
    [SerializeField] private GameObject _panelRoot;

    [SerializeField] private TMP_FontAsset _fontOverride;

    [SerializeField] private Button[] _tabButtons = new Button[4];

    [SerializeField] private Image[] _tabImages = new Image[4];

    [SerializeField] private Button[] _bindButtons = new Button[6];

    [SerializeField] private TMP_Text[] _bindKeyTexts = new TMP_Text[6];

    [SerializeField] private Image[] _bindImages = new Image[6];

    [SerializeField] private TMP_Text _statusLine;

    [SerializeField] private Button _resetSlotDefaultsButton;

    [SerializeField] private Button _closePanelButton;

    private TMP_FontAsset _font;

    private int _selectedSlot;
    private int _listenIgnoreUntilFrame = -1;
    private int? _listenSlot;
    private PlayerGameAction? _listenAction;

    private void Awake()
    {
        _font = _fontOverride != null ? _fontOverride : Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        for (int i = 0; i < 4 && i < _tabButtons.Length; i++)
        {
            int slot = i;
            if (_tabButtons[i] != null)
            {
                _tabButtons[i].onClick.AddListener(() => SelectSlot(slot));
            }
        }

        for (int a = 0; a < 6 && a < _bindButtons.Length; a++)
        {
            int captured = a;
            if (_bindButtons[a] != null && a < _bindImages.Length && _bindImages[a] != null)
            {
                Image img = _bindImages[a];
                _bindButtons[a].onClick.AddListener(() => BeginListenFor(_selectedSlot, (PlayerGameAction)captured, img));
            }
        }

        if (_resetSlotDefaultsButton != null)
        {
            _resetSlotDefaultsButton.onClick.AddListener(OnClickResetCurrentSlot);
        }

        if (_closePanelButton != null)
        {
            _closePanelButton.onClick.AddListener(ClosePanel);
        }
    }

    private void OnEnable()
    {
        SelectSlot(0);
    }

    private void Update()
    {
        if (!_listenAction.HasValue || !_listenSlot.HasValue)
        {
            return;
        }

        if (Time.frameCount < _listenIgnoreUntilFrame)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            StopListening();
            return;
        }

        foreach (KeyCode k in PlayerInputStore.PollOrder)
        {
            if (k == KeyCode.Escape)
            {
                continue;
            }

            if (!Input.GetKeyDown(k))
            {
                continue;
            }

            int slot = _listenSlot.Value;
            PlayerGameAction action = _listenAction.Value;
            if (!PlayerInputStore.TrySetBinding(slot, action, k, out string err))
            {
                SetStatus(err, true);
                return;
            }

            StopListening();
            RefreshBindTexts();
            SetStatus("Saved.", false);
            return;
        }
    }

    public void ClosePanel()
    {
        StopListening();
        SetStatus(string.Empty, false);
        if (_panelRoot != null)
        {
            _panelRoot.SetActive(false);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    private void SelectSlot(int slot)
    {
        _selectedSlot = Mathf.Clamp(slot, 0, 3);
        for (int i = 0; i < 4 && i < _tabImages.Length; i++)
        {
            if (_tabImages[i] == null)
            {
                continue;
            }

            bool on = i == _selectedSlot;
            _tabImages[i].color = on ? new Color(0.45f, 0.55f, 0.85f, 1f) : new Color(0.22f, 0.26f, 0.34f, 1f);
        }

        StopListening();
        RefreshBindTexts();
        SetStatus(string.Empty, false);
    }

    public void OnClickResetCurrentSlot()
    {
        PlayerInputStore.ResetSlotToDefaults(_selectedSlot);
        StopListening();
        RefreshBindTexts();
        SetStatus($"Player {_selectedSlot + 1} reset to defaults.", false);
    }

    private void BeginListenFor(int slot, PlayerGameAction action, Image rowImage)
    {
        StopListening();
        _listenSlot = slot;
        _listenAction = action;
        _listenIgnoreUntilFrame = Time.frameCount + 2;
        if (rowImage != null)
        {
            rowImage.color = new Color(0.55f, 0.5f, 0.25f, 1f);
        }

        SetStatus("Press a key… (Esc to cancel)", false);
    }

    private void StopListening()
    {
        _listenSlot = null;
        _listenAction = null;
        _listenIgnoreUntilFrame = -1;
        for (int i = 0; i < 6 && i < _bindImages.Length; i++)
        {
            if (_bindImages[i] != null)
            {
                _bindImages[i].color = new Color(0.25f, 0.3f, 0.4f, 1f);
            }
        }
    }

    private void RefreshBindTexts()
    {
        for (int a = 0; a < 6 && a < _bindKeyTexts.Length; a++)
        {
            if (_bindKeyTexts[a] == null)
            {
                continue;
            }

            KeyCode k = PlayerInputStore.GetBinding(_selectedSlot, (PlayerGameAction)a);
            _bindKeyTexts[a].text = k.ToString();
        }
    }

    private void SetStatus(string msg, bool error)
    {
        if (_statusLine == null)
        {
            return;
        }

        _statusLine.text = msg;
        _statusLine.color = error ? new Color(1f, 0.45f, 0.45f, 1f) : new Color(0.85f, 0.88f, 0.95f, 1f);
    }
}
