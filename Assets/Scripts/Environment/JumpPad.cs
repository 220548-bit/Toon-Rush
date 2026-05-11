using UnityEngine;

/// <summary>
/// Impulse when the player enters the trigger (jump pad / springboard).
/// </summary>
[RequireComponent(typeof(Collider))]
public class JumpPad : MonoBehaviour
{
    [SerializeField] private float _upwardImpulse = 9f;

    [Tooltip("Extra push along pad forward (world +Y is up only if forward is horizontal).")]
    [SerializeField] private float _forwardImpulse;

    private void Reset()
    {
        var c = GetComponent<Collider>();
        c.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        Rigidbody rb = other.attachedRigidbody;
        if (rb == null)
        {
            rb = other.GetComponentInParent<Rigidbody>();
        }

        if (rb == null)
        {
            return;
        }

        PlayerController pc = rb.GetComponent<PlayerController>();
        if (pc == null)
        {
            return;
        }

        Vector3 push = Vector3.up * _upwardImpulse;
        if (_forwardImpulse != 0f)
        {
            Vector3 f = transform.forward;
            f.y = 0f;
            if (f.sqrMagnitude > 1e-6f)
            {
                push += f.normalized * _forwardImpulse;
            }
        }

        rb.AddForce(push, ForceMode.Impulse);
        EventBus.FirePresentationCue(new PresentationCue(PresentationCueKind.JumpPadUseWorld, pc.FeetWorldPosition, pc.transform));
    }
}
