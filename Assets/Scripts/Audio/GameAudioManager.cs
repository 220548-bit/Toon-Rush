using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Persists linear 0–1 music/SFX in PlayerPrefs; menu music uses exposed <c>MusicVolume</c> plus source hard-mute at zero.
/// SFX uses exposed <c>SFXVolume</c> on the mixer. Lives beside <see cref="GameManager"/> on the DDOL Systems object.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(-110)]
public class GameAudioManager : MonoBehaviour
{
    public const string PrefKeyMusic = "ToonRush_Audio_MusicLin";
    public const string PrefKeySfx = "ToonRush_Audio_SfxLin";

    /// <summary>First-launch defaults when prefs are missing (writes keys so sliders and mixer stay aligned).</summary>
    private const float DefaultMusicLinear = 0.7f;

    private const float DefaultSfxLinear = 0.72f;

    /// <summary>Mixer attenuation applied when slider is zero (exclusive).</summary>
    private const float MutedDb = -80f;

    public static GameAudioManager Instance { get; private set; }

    [SerializeField] private AudioMixer _mixer;

    [Tooltip("Mixer group routing for looping BGM (optional). Loudness follows AudioSource.volume (saved slider).")]
    [SerializeField] private AudioMixerGroup _musicMixerGroup;

    [Tooltip("Mixer group routing for UI + world presentation SFX.")]
    [SerializeField] private AudioMixerGroup _sfxMixerGroup;

    [Tooltip("Must match exposed SFX parameter on the mixer (typically SFX bus volume).")]
    [SerializeField] private string _sfxVolumeParameter = "SFXVolume";

    [Tooltip("Must match exposed Music parameter (Music bus volume). Slider drives this plus a hard source mute at zero.")]
    [SerializeField] private string _musicVolumeParameter = "MusicVolume";

    [Header("Music (optional)")]
    [SerializeField] private AudioClip _menuMusicClip;

    [SerializeField] private bool _playMenuMusicWhenAvailable = true;

    private AudioSource _musicSource;

    /// <summary>Linear 0 (off) … 1 (full). Reads <see cref="PrefKeyMusic"/>.</summary>
    public float MusicLinear => LoadLinear(PrefKeyMusic, DefaultMusicLinear);

    /// <inheritdoc cref="MusicLinear"/>
    public float SfxLinear => LoadLinear(PrefKeySfx, DefaultSfxLinear);

    public AudioMixerGroup SfxMixerGroup => _sfxMixerGroup;

    public AudioMixerGroup MusicMixerGroup => _musicMixerGroup;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        EnsureDefaultVolumeKeysExist();
        ApplySavedVolumesFromDisk();
        EnsureMusicSource();
        if (_playMenuMusicWhenAvailable && _menuMusicClip != null && _musicSource != null &&
            !_musicSource.isPlaying)
        {
            PlayMusicClip(_menuMusicClip, loop: true);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void SetMusicVolume01(float linear01, bool persist = true)
    {
        linear01 = Mathf.Clamp01(linear01);
        if (persist)
        {
            PlayerPrefs.SetFloat(PrefKeyMusic, linear01);
            PlayerPrefs.Save();
        }

        ApplyMusicPlaybackLevel(linear01);
    }

    public void SetSfxVolume01(float linear01, bool persist = true)
    {
        PushSfxMixerAndPrefs(linear01, persist ? PrefKeySfx : null);
    }

    /// <summary>Re-read PlayerPrefs and push to mixer.</summary>
    public void ApplySavedVolumesFromDisk()
    {
        ApplyMusicPlaybackLevel(LoadLinear(PrefKeyMusic, DefaultMusicLinear));
        PushSfxMixerAndPrefs(LoadLinear(PrefKeySfx, DefaultSfxLinear), prefKeyNullable: null);
    }

    /// <summary>Routes an <see cref="AudioSource"/> to the SFX bus when a group reference is configured.</summary>
    public void ApplySfxRouting(AudioSource source)
    {
        if (source == null || _sfxMixerGroup == null)
        {
            return;
        }

        source.outputAudioMixerGroup = _sfxMixerGroup;
    }

    /// <summary>Spatial 0–1: UI uses 0, world cues use ~1.</summary>
    public void PlayOneShotSfx(AudioClip clip, Vector3 worldPosition, float spatialBlend01)
    {
        if (clip == null)
        {
            return;
        }

        var holder = new GameObject("_presentationOneShot")
        {
            hideFlags = HideFlags.HideAndDontSave,
        };

        Transform parentTransform = Instance != null ? Instance.transform : null;
        if (parentTransform != null)
        {
            holder.transform.SetParent(parentTransform, false);
            holder.transform.position = worldPosition;
        }
        else
        {
            holder.transform.position = worldPosition;
        }

        AudioSource src = holder.AddComponent<AudioSource>();
        src.clip = null;
        src.spatialBlend = Mathf.Clamp01(spatialBlend01);
        ApplySfxRouting(src);
        src.PlayOneShot(clip);

        Destroy(holder, Mathf.Max(0.06f, clip.length + 0.05f));
    }

    public void PlayMusicClip(AudioClip clip, bool loop)
    {
        EnsureMusicSource();
        if (_musicSource == null || clip == null)
        {
            return;
        }

        _musicSource.clip = clip;
        _musicSource.loop = loop;
        ApplyMusicRouting(_musicSource);
        ApplyMusicPlaybackLevel(LoadLinear(PrefKeyMusic, DefaultMusicLinear));
        _musicSource.Play();
    }

    public static float Linear01ToMixerDb(float linear01)
    {
        if (linear01 <= 1e-4f)
        {
            return MutedDb;
        }

        linear01 = Mathf.Clamp01(linear01);
        return Mathf.Log10(linear01) * 20f;
    }

    private void EnsureMusicSource()
    {
        if (_musicSource != null)
        {
            ApplyMusicRouting(_musicSource);
            return;
        }

        Transform holder = transform.Find("MusicAudio");
        GameObject holderGo;
        if (holder != null)
        {
            holderGo = holder.gameObject;
        }
        else
        {
            holderGo = new GameObject("MusicAudio");
            holderGo.transform.SetParent(transform, false);
        }

        _musicSource = holderGo.GetComponent<AudioSource>();
        if (_musicSource == null)
        {
            _musicSource = holderGo.AddComponent<AudioSource>();
        }

        _musicSource.playOnAwake = false;
        _musicSource.loop = true;
        _musicSource.spatialBlend = 0f;
        ApplyMusicRouting(_musicSource);
    }

    private void ApplyMusicRouting(AudioSource src)
    {
        if (src != null && _musicMixerGroup != null)
        {
            src.outputAudioMixerGroup = _musicMixerGroup;
        }
    }

    private static float LoadLinear(string key, float defaultValue)
    {
        return Mathf.Clamp01(PlayerPrefs.GetFloat(key, defaultValue));
    }

    /// <summary>
    /// Seeds missing prefs with moderate defaults so first boot is not pinned to full mixer gain; keeps keys stable for sliders.
    /// </summary>
    private void EnsureDefaultVolumeKeysExist()
    {
        bool touched = false;
        if (!PlayerPrefs.HasKey(PrefKeyMusic))
        {
            PlayerPrefs.SetFloat(PrefKeyMusic, DefaultMusicLinear);
            touched = true;
        }

        if (!PlayerPrefs.HasKey(PrefKeySfx))
        {
            PlayerPrefs.SetFloat(PrefKeySfx, DefaultSfxLinear);
            touched = true;
        }

        if (touched)
        {
            PlayerPrefs.Save();
        }
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            PlayerPrefs.Save();
        }
    }

    private void OnApplicationQuit()
    {
        PlayerPrefs.Save();
    }

    private void PushSfxMixerAndPrefs(float linear01, string prefKeyNullable)
    {
        linear01 = Mathf.Clamp01(linear01);
        if (prefKeyNullable != null)
        {
            PlayerPrefs.SetFloat(prefKeyNullable, linear01);
            PlayerPrefs.Save();
        }

        if (_mixer == null || string.IsNullOrEmpty(_sfxVolumeParameter))
        {
            return;
        }

        float db = Linear01ToMixerDb(linear01);
        _mixer.SetFloat(_sfxVolumeParameter, db);
    }

    /// <summary>Mixer controls perceived level; AudioSource.volume is only 0 (forced mute) or 1 so routing quirks cannot defeat slider=0.</summary>
    private void ApplyMusicPlaybackLevel(float linear01)
    {
        EnsureMusicSource();
        if (_musicSource == null)
        {
            return;
        }

        linear01 = Mathf.Clamp01(linear01);
        bool hardMute = linear01 <= 1e-4f;
        _musicSource.volume = hardMute ? 0f : 1f;

        if (_mixer == null || string.IsNullOrEmpty(_musicVolumeParameter))
        {
            if (!hardMute)
            {
                _musicSource.volume = linear01;
            }

            return;
        }

        float db = hardMute ? MutedDb : Linear01ToMixerDb(linear01);
        _mixer.SetFloat(_musicVolumeParameter, db);
    }
}
