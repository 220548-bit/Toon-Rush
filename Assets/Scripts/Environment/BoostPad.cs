using UnityEngine;

/// <summary>
/// While the player overlaps this trigger, forward speed cap is multiplied (>= 1).
/// </summary>
[RequireComponent(typeof(Collider))]
public class BoostPad : MonoBehaviour
{
    [SerializeField] private float _speedMultiplier = 1.35f;

    private void Reset()
    {
        var c = GetComponent<Collider>();
        c.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        TryRegister(other, true);
    }

    private void OnTriggerExit(Collider other)
    {
        TryRegister(other, false);
    }

    private void TryRegister(Collider other, bool enter)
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
            mods.RegisterBoostSource(this, _speedMultiplier);
            EventBus.FirePresentationCue(new PresentationCue(
                PresentationCueKind.BoostPadEnterWorld,
                pc.FeetWorldPosition,
                pc.transform));
        }
        else
        {
            mods.UnregisterBoostSource(this);
        }
    }
}
