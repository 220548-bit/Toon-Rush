using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Wires Settings panel Music/SFX sliders to <see cref="GameAudioManager"/> and PlayerPrefs.
/// </summary>
[DisallowMultipleComponent]
public class SettingsVolumeSliderBinder : MonoBehaviour
{
    [SerializeField] private Slider _musicSlider;

    [SerializeField] private Slider _sfxSlider;

    private bool _wired;

    private void OnEnable()
    {
        RefreshSlidersFromManager();
        if (GameAudioManager.Instance == null)
        {
            StartCoroutine(DeferRefreshUntilAudioManagerReady());
        }

        WireIfNeeded();
    }

    private IEnumerator DeferRefreshUntilAudioManagerReady()
    {
        for (int i = 0; i < 12; i++)
        {
            yield return null;
            if (GameAudioManager.Instance != null)
            {
                RefreshSlidersFromManager();
                yield break;
            }
        }
    }

    private void OnDisable()
    {
        Unwire();
    }

    private void RefreshSlidersFromManager()
    {
        if (GameAudioManager.Instance == null)
        {
            return;
        }

        if (_musicSlider != null)
        {
            float v = GameAudioManager.Instance.MusicLinear;
            _musicSlider.SetValueWithoutNotify(v);
        }

        if (_sfxSlider != null)
        {
            float v = GameAudioManager.Instance.SfxLinear;
            _sfxSlider.SetValueWithoutNotify(v);
        }
    }

    private void WireIfNeeded()
    {
        if (_wired)
        {
            return;
        }

        if (_musicSlider != null)
        {
            _musicSlider.onValueChanged.AddListener(OnMusicChanged);
        }

        if (_sfxSlider != null)
        {
            _sfxSlider.onValueChanged.AddListener(OnSfxChanged);
        }

        _wired = true;
    }

    private void Unwire()
    {
        if (!_wired)
        {
            return;
        }

        if (_musicSlider != null)
        {
            _musicSlider.onValueChanged.RemoveListener(OnMusicChanged);
        }

        if (_sfxSlider != null)
        {
            _sfxSlider.onValueChanged.RemoveListener(OnSfxChanged);
        }

        _wired = false;
    }

    private static void OnMusicChanged(float value)
    {
        if (GameAudioManager.Instance != null)
        {
            GameAudioManager.Instance.SetMusicVolume01(value);
        }
    }

    private static void OnSfxChanged(float value)
    {
        if (GameAudioManager.Instance != null)
        {
            GameAudioManager.Instance.SetSfxVolume01(value);
        }
    }
}
