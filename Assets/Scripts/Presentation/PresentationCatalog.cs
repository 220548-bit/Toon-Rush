using UnityEngine;

/// <summary>
/// Single data asset for client presentation (SFX + one-shot / loop VFX prefabs). Swap per theme or quality tier.
/// </summary>
[CreateAssetMenu(fileName = "PresentationCatalog", menuName = "Toon Rush/Presentation Catalog", order = 0)]
public class PresentationCatalog : ScriptableObject
{
    [Header("UI / race flow (often 2D — use PresentationAudioService UI AudioSource)")]
    public AudioClip UiCountdownTickClip;
    public AudioClip UiCountdownGoClip;
    public AudioClip RaceStartClip;
    public AudioClip RaceFinishClip;
    public GameObject RaceStartVfxPrefab;
    public GameObject RaceFinishVfxPrefab;

    [Header("Player (3D at feet / follow transform for slide loop)")]
    public AudioClip PlayerJumpClip;
    public AudioClip PlayerLandClip;
    public AudioClip PlayerSlideStartClip;
    public AudioClip PlayerSlideEndClip;
    public AudioClip PlayerFootstepClip;
    public GameObject PlayerJumpVfxPrefab;
    public GameObject PlayerLandVfxPrefab;
    public GameObject PlayerSlideVfxPrefab;

    [Header("World triggers")]
    public AudioClip CheckpointPassClip;
    public AudioClip FinishLinePassClip;
    public GameObject CheckpointPassVfxPrefab;
    public GameObject FinishLinePassVfxPrefab;

    [Header("Environment — boost / jump / teleport pads")]
    public AudioClip BoostPadEnterClip;
    public GameObject BoostPadEnterVfxPrefab;
    public AudioClip JumpPadUseClip;
    public GameObject JumpPadUseVfxPrefab;
    public AudioClip LinkedTeleportDepartClip;
    public GameObject LinkedTeleportDepartVfxPrefab;
    public AudioClip LinkedTeleportArriveClip;
    public GameObject LinkedTeleportArriveVfxPrefab;

    [Header("Loot box (pickup at crate position)")]
    public AudioClip LootBoxOpenClip;
    public GameObject LootBoxOpenVfxPrefab;

    [Header("Power-up grants — collector (buffs / charges)")]
    public AudioClip SpeedBoostGrantClip;
    public GameObject SpeedBoostGrantVfxPrefab;
    public AudioClip BigJumpChargeGrantClip;
    public GameObject BigJumpChargeGrantVfxPrefab;

    [Header("Power-up area attacks — cast origin")]
    public AudioClip FreezeBlastCastClip;
    public GameObject FreezeBlastCastVfxPrefab;
    public AudioClip SlowWaveCastClip;
    public GameObject SlowWaveCastVfxPrefab;

    [Header("Power-up victims — hit by freeze / slow")]
    public AudioClip FreezeVictimHitClip;
    public GameObject FreezeVictimHitVfxPrefab;
    public AudioClip SlowVictimHitClip;
    public GameObject SlowVictimHitVfxPrefab;

    [Header("Power-up usage")]
    public AudioClip BigJumpBoostUseClip;
    public GameObject BigJumpBoostUseVfxPrefab;
}
