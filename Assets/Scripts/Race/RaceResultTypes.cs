/// <summary>Terminal outcome for a racer at the end of a race (local-first).</summary>
public enum FinishStatus
{
    Finished,
    DNF,
    AFK,
    Disconnected
}

/// <summary>One row on the results screen and payload for <see cref="EventBus.OnRaceResultsReady"/>.</summary>
public struct RaceResultEntry
{
    public int slotIndex;
    public string playerName;
    public int placement;
    public float finishTime;
    public float distancePercent;
    public FinishStatus status;
    public int coinsDelta;
}
