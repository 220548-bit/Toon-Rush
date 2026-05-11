using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spawns all presentation VFX from a single <see cref="PresentationCatalog"/>. Slide loops are tracked per <see cref="PresentationCue.Follow"/> transform.
/// </summary>
[DisallowMultipleComponent]
public class PresentationVfxService : MonoBehaviour
{
    [SerializeField] private PresentationCatalog _catalog;

    private readonly Dictionary<Transform, GameObject> _slideLoopByPlayer = new Dictionary<Transform, GameObject>(4);

    private void OnEnable()
    {
        EventBus.OnPresentationCue -= HandleCue;
        EventBus.OnPresentationCue += HandleCue;
    }

    private void OnDisable()
    {
        EventBus.OnPresentationCue -= HandleCue;
        ClearAllSlideLoops();
    }

    private void HandleCue(PresentationCue cue)
    {
        if (_catalog == null)
        {
            return;
        }

        switch (cue.Kind)
        {
            case PresentationCueKind.RaceStartedWorld:
                SpawnBurst(_catalog.RaceStartVfxPrefab, cue.World);
                break;
            case PresentationCueKind.RaceFinishedWorld:
                SpawnBurst(_catalog.RaceFinishVfxPrefab, cue.World);
                break;
            case PresentationCueKind.PlayerJump:
                SpawnBurst(_catalog.PlayerJumpVfxPrefab, cue.World);
                break;
            case PresentationCueKind.PlayerLand:
                SpawnBurst(_catalog.PlayerLandVfxPrefab, cue.World);
                break;
            case PresentationCueKind.PlayerSlideStart:
                StartSlideLoop(cue);
                break;
            case PresentationCueKind.PlayerSlideEnd:
                EndSlideLoop(cue.Follow);
                break;
            case PresentationCueKind.CheckpointPassedWorld:
                SpawnBurst(_catalog.CheckpointPassVfxPrefab, cue.World);
                break;
            case PresentationCueKind.FinishLinePassedWorld:
                SpawnBurst(_catalog.FinishLinePassVfxPrefab, cue.World);
                break;

            case PresentationCueKind.BoostPadEnterWorld:
                SpawnFollowBurst(_catalog.BoostPadEnterVfxPrefab, cue.Follow, cue.World);
                break;
            case PresentationCueKind.JumpPadUseWorld:
                SpawnFollowBurst(_catalog.JumpPadUseVfxPrefab, cue.Follow, cue.World);
                break;
            case PresentationCueKind.LinkedTeleportDepartWorld:
                SpawnBurst(_catalog.LinkedTeleportDepartVfxPrefab, cue.World);
                break;
            case PresentationCueKind.LinkedTeleportArriveWorld:
                SpawnFollowBurst(_catalog.LinkedTeleportArriveVfxPrefab, cue.Follow, cue.World);
                break;

            case PresentationCueKind.LootBoxOpenedWorld:
                SpawnBurst(_catalog.LootBoxOpenVfxPrefab, cue.World);
                break;

            case PresentationCueKind.PowerUpBuffGrantedSelf:
                if (cue.PowerKind == PowerUpKind.SpeedBoost)
                {
                    SpawnFollowBurst(_catalog.SpeedBoostGrantVfxPrefab, cue.Follow, cue.World);
                }
                else if (cue.PowerKind == PowerUpKind.BigJump)
                {
                    SpawnFollowBurst(_catalog.BigJumpChargeGrantVfxPrefab, cue.Follow, cue.World);
                }

                break;

            case PresentationCueKind.PowerUpAreaCastWorld:
                if (cue.PowerKind == PowerUpKind.FreezeNearby)
                {
                    SpawnBurst(_catalog.FreezeBlastCastVfxPrefab, cue.World);
                }
                else if (cue.PowerKind == PowerUpKind.SlowNearby)
                {
                    SpawnBurst(_catalog.SlowWaveCastVfxPrefab, cue.World);
                }

                break;

            case PresentationCueKind.PowerUpVictimDebuffWorld:
                SpawnFollowVictimDebuff(_catalog, cue);
                break;

            case PresentationCueKind.PowerUpBigJumpUsedWorld:
                SpawnFollowBurst(_catalog.BigJumpBoostUseVfxPrefab, cue.Follow, cue.World);
                break;
        }
    }

    private void StartSlideLoop(PresentationCue cue)
    {
        EndSlideLoop(cue.Follow);

        if (_catalog.PlayerSlideVfxPrefab == null || cue.Follow == null)
        {
            return;
        }

        GameObject instance = Instantiate(_catalog.PlayerSlideVfxPrefab, cue.World, Quaternion.identity, cue.Follow);
        PlayVfxRoot(instance);
        _slideLoopByPlayer[cue.Follow] = instance;
    }

    private void EndSlideLoop(Transform playerRoot)
    {
        if (playerRoot == null)
        {
            return;
        }

        if (!_slideLoopByPlayer.TryGetValue(playerRoot, out GameObject go) || go == null)
        {
            return;
        }

        foreach (ParticleSystem ps in go.GetComponentsInChildren<ParticleSystem>(true))
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        Destroy(go, 0.35f);
        _slideLoopByPlayer.Remove(playerRoot);
    }

    private void ClearAllSlideLoops()
    {
        foreach (KeyValuePair<Transform, GameObject> kv in _slideLoopByPlayer)
        {
            if (kv.Value != null)
            {
                foreach (ParticleSystem ps in kv.Value.GetComponentsInChildren<ParticleSystem>(true))
                {
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }

                Destroy(kv.Value, 0.05f);
            }
        }

        _slideLoopByPlayer.Clear();
    }

    private static void SpawnBurst(GameObject prefab, Vector3 worldPosition)
    {
        if (prefab == null)
        {
            return;
        }

        GameObject instance = Object.Instantiate(prefab, worldPosition, Quaternion.identity);
        PlayVfxRoot(instance);
        Object.Destroy(instance, EstimateDestroyDelayFromRoot(instance));
    }

    private static void PlayVfxRoot(GameObject root)
    {
        if (root == null)
        {
            return;
        }

        foreach (ParticleSystem ps in root.GetComponentsInChildren<ParticleSystem>(true))
        {
            ps.Clear(true);
            ps.Play(true);
        }
    }

    private static float EstimateDestroyDelayFromRoot(GameObject root)
    {
        if (root == null)
        {
            return 0.5f;
        }

        ParticleSystem[] systems = root.GetComponentsInChildren<ParticleSystem>(true);
        if (systems == null || systems.Length == 0)
        {
            return 2f;
        }

        float maxEnd = 0f;
        for (int i = 0; i < systems.Length; i++)
        {
            ParticleSystem ps = systems[i];
            if (ps == null)
            {
                continue;
            }

            ParticleSystem.MainModule main = ps.main;
            ParticleSystem.MinMaxCurve sl = main.startLifetime;
            float life = Mathf.Max(sl.constant, sl.constantMax);
            maxEnd = Mathf.Max(maxEnd, main.duration + life);
        }

        return maxEnd + 0.35f;
    }

    private static void SpawnFollowBurst(GameObject prefab, Transform follow, Vector3 worldPosition)
    {
        if (prefab == null)
        {
            return;
        }

        if (follow == null)
        {
            SpawnBurst(prefab, worldPosition);
            return;
        }

        GameObject instance = Object.Instantiate(prefab, worldPosition, Quaternion.identity, follow);
        PlayVfxRoot(instance);
        Object.Destroy(instance, EstimateDestroyDelayFromRoot(instance));
    }

    private static void SpawnFollowVictimDebuff(PresentationCatalog catalog, PresentationCue cue)
    {
        if (catalog == null)
        {
            return;
        }

        GameObject prefab = cue.PowerKind == PowerUpKind.FreezeNearby ? catalog.FreezeVictimHitVfxPrefab : cue.PowerKind == PowerUpKind.SlowNearby ? catalog.SlowVictimHitVfxPrefab : null;
        if (prefab == null || cue.Follow == null)
        {
            return;
        }

        GameObject instance = Object.Instantiate(prefab, cue.World, Quaternion.identity, cue.Follow);
        PlayVfxRoot(instance);
        float burstLife = EstimateDestroyDelayFromRoot(instance);
        float debuffLife = Mathf.Max(0f, cue.Number / 1000f) + 0.2f;
        Object.Destroy(instance, Mathf.Max(burstLife, debuffLife));
    }
}
