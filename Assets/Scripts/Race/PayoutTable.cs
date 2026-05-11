using UnityEngine;

/// <summary>
/// Defines how the race prize pool (wager × player count) is split among placements.
/// </summary>
[CreateAssetMenu(menuName = "Toon Rush/Economy/Payout Table", fileName = "PayoutTable")]
public class PayoutTable : ScriptableObject
{
    [Tooltip("Share of pool for 1st, 2nd, 3rd, ... Placements beyond last entry get 0. Sum should normally be ≤ 1.")]
    [SerializeField]
    private float[] _placeShares = new[] { 0.5f, 0.3f, 0.2f };

    public float GetShareForPlacement(int placement1Based)
    {
        if (placement1Based <= 0 || _placeShares == null || _placeShares.Length == 0)
        {
            return 0f;
        }

        int i = placement1Based - 1;
        if (i < 0 || i >= _placeShares.Length)
        {
            return 0f;
        }

        return Mathf.Max(0f, _placeShares[i]);
    }
}
