using UnityEngine;

/// <summary>
/// Entering this trigger teleports the player root to the linked exit transform (short / linked teleport).
/// </summary>
[RequireComponent(typeof(Collider))]
public class LinkedTeleportVolume : MonoBehaviour
{
    [SerializeField] private Transform _exitPoint;

    [Tooltip("If true, copies exit's rotation onto the player.")]
    [SerializeField] private bool _applyExitRotation = true;

    private void Reset()
    {
        var c = GetComponent<Collider>();
        c.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_exitPoint == null)
        {
            return;
        }

        PlayerController pc = other.GetComponentInParent<PlayerController>();
        if (pc == null)
        {
            return;
        }

        EventBus.FirePresentationCue(new PresentationCue(
            PresentationCueKind.LinkedTeleportDepartWorld,
            pc.FeetWorldPosition,
            pc.transform));

        Transform root = pc.transform;
        if (_applyExitRotation)
        {
            root.SetPositionAndRotation(_exitPoint.position, _exitPoint.rotation);
        }
        else
        {
            root.position = _exitPoint.position;
        }

        Rigidbody rb = root.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        pc.ResetMovementState();

        PlayerAnimator animator = pc.GetComponentInChildren<PlayerAnimator>();
        if (animator != null)
        {
            animator.OnMovementReset();
        }

        EventBus.FirePresentationCue(new PresentationCue(
            PresentationCueKind.LinkedTeleportArriveWorld,
            pc.FeetWorldPosition,
            pc.transform));

        foreach (PlayerFollowCamera cameraFollow in pc.GetComponentsInChildren<PlayerFollowCamera>(true))
        {
            cameraFollow.SnapOrbitBehindTarget();
        }
    }
}
