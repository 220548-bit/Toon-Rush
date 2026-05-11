using UnityEngine;

/// <summary>
/// Sticky goo (slow) or anti-boost pad: multiplier &lt;= 1 while overlapping.
/// </summary>
[RequireComponent(typeof(Collider))]
public class SpeedModifierZone : MonoBehaviour
{
    [SerializeField] [Range(0.05f, 1f)] private float _forwardSpeedMultiplier = 0.45f;

    private void Reset()
    {
        var c = GetComponent<Collider>();
        c.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        TrySet(other, true);
    }

    private void OnTriggerExit(Collider other)
    {
        TrySet(other, false);
    }

    private void TrySet(Collider other, bool enter)
    {
        PlayerController pc = other.GetComponentInParent<PlayerController>();
        if (pc == null)
        {
            return;
        }

        PlayerGameplayModifiers mods = pc.GetComponent<PlayerGameplayModifiers>();
        if (mods == null)
        {
            return;
        }

        if (enter)
        {
            mods.RegisterSlowSource(this, _forwardSpeedMultiplier);
        }
        else
        {
            mods.UnregisterSlowSource(this);
        }
    }
}
