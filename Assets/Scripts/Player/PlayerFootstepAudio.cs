using UnityEngine;

/// <summary>
/// Footsteps driven by planar distance moved each physics step — stays aligned with actual motion (local + interpolated remotes).
/// Runs a fresh ground probe so networked bodies still tick while <see cref="PlayerController"/> skips FixedUpdate off-authority.
/// Uses <see cref="PresentationCueKind.PlayerFootstepWorld"/> → <see cref="PresentationCatalog.PlayerFootstepClip"/>.
/// </summary>
[DisallowMultipleComponent]
public class PlayerFootstepAudio : MonoBehaviour
{
    [SerializeField] private PlayerController _controller;
    [SerializeField] private Rigidbody _body;
    [SerializeField] private Animator _animator;

    [Tooltip("Animator bool for slide (usually 'Slide'). Fallback: controller IsSliding.")]
    [SerializeField] private string _slideBoolParameter = "Slide";

    [Tooltip("AnimSpeed (0–1) minimum to count as a run for footsteps.")]
    [SerializeField] private float _runAnimSpeedThreshold = 0.12f;

    [Tooltip("Stride length in metres at low AnimSpeed (more steps per metre).")]
    [SerializeField] private float _strideMetresAtSlow = 0.38f;

    [Tooltip("Stride length in metres at full AnimSpeed.")]
    [SerializeField] private float _strideMetresAtFast = 0.55f;

    [Tooltip("Soft cap to avoid multiple hits in one physics frame after long hitches.")]
    [SerializeField] private int _maxFootstepsPerFixedFrame = 2;

    [SerializeField] private float _minimumSecondsBetweenFootsteps = 0.08f;

    [Tooltip("Fraction of a stride to pre-fill when a run starts (early first hit).")]
    [SerializeField] [Range(0f, 1f)] private float _runStartLeadFraction = 0.52f;

    [Tooltip("When on, skips distance-based footsteps so only Animation Events call AnimEvent_PlayFootstep.")]
    [SerializeField] private bool _disableProceduralFootsteps;

    private PlayerGameplayModifiers _modifiers;
    private int _slideHash;
    private Vector3 _previousPlanarPosition;
    private float _distanceCarry;
    private bool _hadFirstPositionSample;
    private bool _wasRunning;
    private float _lastFootstepTime = -100f;

    private void Awake()
    {
        if (_controller == null)
        {
            _controller = GetComponent<PlayerController>();
        }

        if (_body == null)
        {
            _body = GetComponent<Rigidbody>();
        }

        if (_animator == null)
        {
            _animator = GetComponent<Animator>();
        }

        _modifiers = GetComponent<PlayerGameplayModifiers>();
        _slideHash = string.IsNullOrEmpty(_slideBoolParameter) ? 0 : Animator.StringToHash(_slideBoolParameter);
    }

    private void OnDisable()
    {
        ResetCarry();
    }

    public void ResetFootsteps()
    {
        ResetCarry();
    }

    /// <summary>
    /// Animation Event hook: in the Animation window set Function to <see cref="AnimEvent_PlayFootstep"/> (Animator on this GameObject).
    /// </summary>
    public void AnimEvent_PlayFootstep()
    {
        if (_controller == null)
        {
            return;
        }

        if (_modifiers != null && _modifiers.IsFrozen)
        {
            return;
        }

        if (IsSlidingVisual())
        {
            return;
        }

        if (Time.time < _lastFootstepTime + _minimumSecondsBetweenFootsteps)
        {
            return;
        }

        _lastFootstepTime = Time.time;
        EventBus.FirePresentationCue(
            new PresentationCue(PresentationCueKind.PlayerFootstepWorld, _controller.FeetWorldPosition, transform));
    }

    private void ResetCarry()
    {
        _hadFirstPositionSample = false;
        _distanceCarry = 0f;
        _wasRunning = false;
        _lastFootstepTime = -100f;
    }

    private void FixedUpdate()
    {
        if (_disableProceduralFootsteps)
        {
            return;
        }

        if (_controller == null || _body == null || !_body.gameObject.activeInHierarchy)
        {
            return;
        }

        if (_modifiers != null && _modifiers.IsFrozen)
        {
            ResetCarry();
            return;
        }

        bool grounded = _controller.SampleFootGroundContact();
        bool sliding = IsSlidingVisual();
        float speed01 = Mathf.Clamp01(_controller.AnimSpeed);
        bool wantsRun = grounded && !sliding && speed01 >= _runAnimSpeedThreshold;

        if (!wantsRun)
        {
            _wasRunning = false;
            _distanceCarry *= 0.35f;
            return;
        }

        Vector3 planarCurrent = new Vector3(_body.position.x, 0f, _body.position.z);
        if (!_hadFirstPositionSample)
        {
            _previousPlanarPosition = planarCurrent;
            _hadFirstPositionSample = true;
        }

        float deltaDist = Vector3.Distance(planarCurrent, _previousPlanarPosition);
        _previousPlanarPosition = planarCurrent;

        float stride = Mathf.Lerp(_strideMetresAtSlow, _strideMetresAtFast, speed01);
        stride = Mathf.Max(0.15f, stride);

        if (!_wasRunning)
        {
            _distanceCarry = Mathf.Max(_distanceCarry, stride * _runStartLeadFraction);
        }

        _wasRunning = true;

        _distanceCarry += deltaDist;

        int played = 0;
        while (played < _maxFootstepsPerFixedFrame
               && _distanceCarry >= stride
               && Time.time >= _lastFootstepTime + _minimumSecondsBetweenFootsteps)
        {
            _distanceCarry -= stride;
            _lastFootstepTime = Time.time;
            EventBus.FirePresentationCue(
                new PresentationCue(PresentationCueKind.PlayerFootstepWorld, _controller.FeetWorldPosition, transform));
            played++;
        }

        if (_distanceCarry > stride * 3f)
        {
            _distanceCarry = stride * 2f;
        }
    }

    private bool IsSlidingVisual()
    {
        if (_controller != null && _controller.IsSliding)
        {
            return true;
        }

        if (_animator != null && _slideHash != 0)
        {
            return _animator.GetBool(_slideHash);
        }

        return false;
    }
}
