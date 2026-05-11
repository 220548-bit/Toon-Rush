using UnityEngine;

/// <summary>
/// Plays all presentation SFX from a single <see cref="PresentationCatalog"/>. Subscribe once to <see cref="EventBus.OnPresentationCue"/>.
/// </summary>
[DisallowMultipleComponent]
public class PresentationAudioService : MonoBehaviour
{
    [SerializeField] private PresentationCatalog _catalog;

    [Tooltip("Optional 2D/UI one-shots (spatial blend 0). Falls back to a temporary routed source when unset.")]
    [SerializeField] private AudioSource _uiSource;

    [Tooltip("Optional 3D one-shots for player/world cues. Falls back to a temporary routed source when unset.")]
    [SerializeField] private AudioSource _worldSource;


    private void Start()
    {
        RoutePresentationSourcesToMixer();
    }

    private void OnEnable()
    {
        if (ShouldDeferToPreferredPresentationPartner())
        {
            enabled = false;
            return;
        }

        EventBus.OnPresentationCue -= HandleCue;
        EventBus.OnPresentationCue += HandleCue;
        RoutePresentationSourcesToMixer();
    }

    private void OnDisable()
    {
        EventBus.OnPresentationCue -= HandleCue;
    }

    /// <summary>
    /// Multiple enabled copies register duplicate <see cref="EventBus.OnPresentationCue"/> handlers so one-shots replay (e.g. doubled countdown beeps in solo / couch).
    /// Keep only the preferred listener (same root as <see cref="GameAudioManager.Instance"/> if present, otherwise DontDestroyOnLoad).
    /// </summary>
    private bool ShouldDeferToPreferredPresentationPartner()
    {
        PresentationAudioService[] all =
            FindObjectsByType<PresentationAudioService>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (all == null || all.Length <= 1)
        {
            return false;
        }

        PresentationAudioService preferred = ResolvePreferredPresentationAudio(all);
        return preferred != null && preferred != this && preferred.isActiveAndEnabled;
    }

    private static PresentationAudioService ResolvePreferredPresentationAudio(PresentationAudioService[] candidates)
    {
        GameAudioManager mgr = GameAudioManager.Instance;
        if (mgr != null)
        {
            PresentationAudioService onMgr =
                mgr.GetComponent<PresentationAudioService>()
                ?? mgr.GetComponentInChildren<PresentationAudioService>(true);

            if (onMgr != null && System.Array.IndexOf(candidates, onMgr) >= 0)
            {
                return onMgr;
            }
        }

        for (int i = 0; i < candidates.Length; i++)
        {
            PresentationAudioService c = candidates[i];
            if (c != null && c.gameObject.scene.name == "DontDestroyOnLoad")
            {
                return c;
            }
        }

        return candidates[0];
    }

    private void RoutePresentationSourcesToMixer()
    {
        GameAudioManager mgr = GameAudioManager.Instance;
        if (mgr == null)
        {
            return;
        }

        mgr.ApplySfxRouting(_uiSource);
        mgr.ApplySfxRouting(_worldSource);
    }

    private void HandleCue(PresentationCue cue)
    {
        if (_catalog == null)
        {
            return;
        }

        switch (cue.Kind)
        {
            case PresentationCueKind.UiCountdownNumber:
                PlayUi(_catalog.UiCountdownTickClip);
                break;
            case PresentationCueKind.UiCountdownGo:
                PlayUi(_catalog.UiCountdownGoClip);
                break;
            case PresentationCueKind.RaceStartedWorld:
                PlayWorld(_catalog.RaceStartClip, cue.World);
                break;
            case PresentationCueKind.RaceFinishedWorld:
                PlayWorld(_catalog.RaceFinishClip, cue.World);
                break;
            case PresentationCueKind.PlayerJump:
                PlayWorld(_catalog.PlayerJumpClip, cue.World);
                break;
            case PresentationCueKind.PlayerLand:
                PlayWorld(_catalog.PlayerLandClip, cue.World);
                break;
            case PresentationCueKind.PlayerSlideStart:
                PlayWorld(_catalog.PlayerSlideStartClip, cue.World);
                break;
            case PresentationCueKind.PlayerSlideEnd:
                PlayWorld(_catalog.PlayerSlideEndClip, cue.World);
                break;
            case PresentationCueKind.PlayerFootstepWorld:
                PlayWorld(_catalog.PlayerFootstepClip, cue.World);
                break;
            case PresentationCueKind.CheckpointPassedWorld:
                PlayWorld(_catalog.CheckpointPassClip, cue.World);
                break;
            case PresentationCueKind.FinishLinePassedWorld:
                PlayWorld(_catalog.FinishLinePassClip, cue.World);
                break;

            case PresentationCueKind.BoostPadEnterWorld:
                PlayWorld(_catalog.BoostPadEnterClip, cue.World);
                break;
            case PresentationCueKind.JumpPadUseWorld:
                PlayWorld(_catalog.JumpPadUseClip, cue.World);
                break;
            case PresentationCueKind.LinkedTeleportDepartWorld:
                PlayWorld(_catalog.LinkedTeleportDepartClip, cue.World);
                break;
            case PresentationCueKind.LinkedTeleportArriveWorld:
                PlayWorld(_catalog.LinkedTeleportArriveClip, cue.World);
                break;

            case PresentationCueKind.LootBoxOpenedWorld:
                PlayWorld(_catalog.LootBoxOpenClip, cue.World);
                break;

            case PresentationCueKind.PowerUpBuffGrantedSelf:
                if (cue.PowerKind == PowerUpKind.SpeedBoost)
                {
                    PlayWorld(_catalog.SpeedBoostGrantClip, cue.World);
                }
                else if (cue.PowerKind == PowerUpKind.BigJump)
                {
                    PlayWorld(_catalog.BigJumpChargeGrantClip, cue.World);
                }

                break;

            case PresentationCueKind.PowerUpAreaCastWorld:
                if (cue.PowerKind == PowerUpKind.FreezeNearby)
                {
                    PlayWorld(_catalog.FreezeBlastCastClip, cue.World);
                }
                else if (cue.PowerKind == PowerUpKind.SlowNearby)
                {
                    PlayWorld(_catalog.SlowWaveCastClip, cue.World);
                }

                break;

            case PresentationCueKind.PowerUpVictimDebuffWorld:
                if (cue.PowerKind == PowerUpKind.FreezeNearby)
                {
                    PlayWorld(_catalog.FreezeVictimHitClip, cue.World);
                }
                else if (cue.PowerKind == PowerUpKind.SlowNearby)
                {
                    PlayWorld(_catalog.SlowVictimHitClip, cue.World);
                }

                break;

            case PresentationCueKind.PowerUpBigJumpUsedWorld:
                PlayWorld(_catalog.BigJumpBoostUseClip, cue.World);
                break;
        }
    }

    private void PlayUi(AudioClip clip)
    {
        if (clip == null)
        {
            return;
        }

        RoutePresentationSourcesToMixer();

        if (_uiSource != null)
        {
            _uiSource.spatialBlend = 0f;
            _uiSource.PlayOneShot(clip);
            return;
        }

        GameAudioManager mgr = GameAudioManager.Instance;
        if (mgr != null)
        {
            mgr.PlayOneShotSfx(clip, transform.position, spatialBlend01: 0f);
            return;
        }

        AudioSource.PlayClipAtPoint(clip, transform.position);
    }

    private void PlayWorld(AudioClip clip, Vector3 worldPosition)
    {
        if (clip == null)
        {
            return;
        }

        RoutePresentationSourcesToMixer();

        if (_worldSource != null)
        {
            _worldSource.spatialBlend = 1f;
            _worldSource.transform.position = worldPosition;
            _worldSource.PlayOneShot(clip);
            return;
        }

        GameAudioManager mgr = GameAudioManager.Instance;
        if (mgr != null)
        {
            mgr.PlayOneShotSfx(clip, worldPosition, spatialBlend01: 1f);
            return;
        }

        AudioSource.PlayClipAtPoint(clip, worldPosition);
    }
}
