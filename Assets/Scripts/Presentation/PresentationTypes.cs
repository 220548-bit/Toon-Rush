using UnityEngine;

/// <summary>
/// Client-side presentation events (audio/VFX). Gameplay stays dumb; PUN2 can later replay the same cues from RPCs for remotes.
/// </summary>
public enum PresentationCueKind : byte
{
    UiCountdownNumber = 0,
    UiCountdownGo,
    RaceStartedWorld,
    RaceFinishedWorld,
    PlayerJump,
    PlayerLand,
    PlayerSlideStart,
    PlayerSlideEnd,
    PlayerFootstepWorld,
    CheckpointPassedWorld,
    FinishLinePassedWorld,

    BoostPadEnterWorld,
    JumpPadUseWorld,
    LinkedTeleportDepartWorld,
    LinkedTeleportArriveWorld,

    /// <summary>Loot crate opened — <see cref="PresentationCue.PowerKind"/> carries the rolled outcome.</summary>
    LootBoxOpenedWorld,

    /// <summary>Speed boost / big-jump charge just applied — <see cref="PresentationCue.PowerKind"/> is <see cref="PowerUpKind.SpeedBoost"/> or <see cref="PowerUpKind.BigJump"/>.</summary>
    PowerUpBuffGrantedSelf,

    /// <summary>Freeze blast or slow wave — <see cref="PresentationCue.World"/> cast center.</summary>
    PowerUpAreaCastWorld,

    /// <summary>Victim frozen or slowed — <see cref="PresentationCue.Follow"/>, feet at <see cref="PresentationCue.World"/>, duration via <see cref="PresentationCue.Number"/> (milliseconds).</summary>
    PowerUpVictimDebuffWorld,

    /// <summary>Bonus jump impulse consumed together with jump.</summary>
    PowerUpBigJumpUsedWorld,
}

/// <summary>
/// <see cref="PresentationCueKind.UiCountdownNumber"/> uses <see cref="Number"/> (3,2,1). Slide cues use <see cref="Follow"/> (player root) + <see cref="World"/> (feet).
/// Loot / power cues set <see cref="PowerKind"/> when relevant; debuff-hit cues use <see cref="Number"/> as duration milliseconds.
/// </summary>
public readonly struct PresentationCue
{
    public readonly PresentationCueKind Kind;
    public readonly Vector3 World;
    public readonly Transform Follow;
    public readonly int Number;

    /// <summary>Set for loot-roll and power cues; unrelated cues leave this null.</summary>
    public readonly PowerUpKind? PowerKind;

    public PresentationCue(
        PresentationCueKind kind,
        Vector3 world = default,
        Transform follow = null,
        int number = 0,
        PowerUpKind? powerKind = null)
    {
        Kind = kind;
        World = world;
        Follow = follow;
        Number = number;
        PowerKind = powerKind;
    }
}
