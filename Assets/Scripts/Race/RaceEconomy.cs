using UnityEngine;

/// <summary>Wager-backed coin deltas shown on results and used for payout math (online).</summary>
public static class RaceEconomy
{
    /// <summary>
    /// Winner-takes-all online: fastest finisher receives the entire pot (<see cref="wagerPerPlayer"/> × <see cref="playerCount"/>).
    /// <see cref="WagerManager"/> credits <c>coinsDelta + lockedWager</c> ⇒ full pool for the winner, 0 payout for losers
    /// (their entry was already subtracted on join). Everyone else sees <c>−wager</c> net on the results row.
    /// </summary>
    public static int ComputeOnlineCoinsDelta(
        FinishStatus status,
        int placement1BasedSorted,
        int playerCount,
        int wagerPerPlayer)
    {
        if (playerCount <= 0)
        {
            return 0;
        }

        if (wagerPerPlayer <= 0)
        {
            return LegacyCoinsDeltaOfflineStyle(status, placement1BasedSorted);
        }

        int pool = wagerPerPlayer * playerCount;

        if (status != FinishStatus.Finished)
        {
            return -wagerPerPlayer;
        }

        // 1 = first across the line among Finished racers (broadcast order from master).
        if (placement1BasedSorted == 1)
        {
            return pool - wagerPerPlayer;
        }

        return -wagerPerPlayer;
    }

    /// <summary>Original arcade formula when wager is zero (dev / custom rooms).</summary>
    private static int LegacyCoinsDeltaOfflineStyle(FinishStatus status, int placement1Based)
    {
        return status switch
        {
            FinishStatus.Finished => Mathf.Max(0, 130 - placement1Based * 25),
            FinishStatus.DNF => -25,
            FinishStatus.AFK => -40,
            FinishStatus.Disconnected => -15,
            _ => 0
        };
    }
}
