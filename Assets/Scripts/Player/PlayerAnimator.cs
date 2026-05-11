using UnityEngine;

/// <summary>
/// Writes Animator parameters: <b>Speed</b> (float 0–1 from horizontal velocity), bools, jump trigger.
/// Use transitions like <c>Speed &gt; 0.1</c> for run vs idle (no blend tree required).
/// </summary>
[DisallowMultipleComponent]
public class PlayerAnimator : MonoBehaviour
{
    [SerializeField] private PlayerController _controller;
    [SerializeField] private Animator _animator;

    [Header("Animator parameter names")]
    [Tooltip("Float 0..1 from movement — compare e.g. Greater 0.1 for running.")]
    [SerializeField] private string _speedFloat = "Speed";

    [SerializeField] private string _groundedBool = "IsGrounded";

    [SerializeField] private string _slideBool = "Slide";

    [SerializeField] private string _jumpTrigger = "Jump";

    [Header("Race finish")]
    [Tooltip("Animator trigger when the racer crosses the finish line (must exist on your Animator Controller).")]
    [SerializeField] private string _raceFinishTrigger = "RaceFinish";

    private int _speedHash;
    private int _groundedHash;
    private int _slideHash;
    private int _jumpHash;
    private int _raceFinishHash;

    private bool _wasAirborneForJumpReset;

    /// <summary>Cleared by <see cref="OnMovementReset"/> (race restart / teleport resets).</summary>
    private bool _raceFinishLatch;

    private void Awake()
    {
        if (_controller == null)
        {
            _controller = GetComponent<PlayerController>();
        }

        if (_animator == null)
        {
            _animator = GetComponent<Animator>();
        }

        CacheHashes();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        CacheHashes();
    }
#endif

    private void CacheHashes()
    {
        _speedHash = string.IsNullOrEmpty(_speedFloat) ? 0 : Animator.StringToHash(_speedFloat);
        _groundedHash = string.IsNullOrEmpty(_groundedBool) ? 0 : Animator.StringToHash(_groundedBool);
        _slideHash = string.IsNullOrEmpty(_slideBool) ? 0 : Animator.StringToHash(_slideBool);
        _jumpHash = string.IsNullOrEmpty(_jumpTrigger) ? 0 : Animator.StringToHash(_jumpTrigger);
        _raceFinishHash = string.IsNullOrEmpty(_raceFinishTrigger) ? 0 : Animator.StringToHash(_raceFinishTrigger);
    }

    private void LateUpdate()
    {
        if (_animator == null || _controller == null)
        {
            return;
        }

        if (!_controller.InputEnabled)
        {
            if (_raceFinishLatch)
            {
                ApplyRaceFinishAnimatorSupport();
            }
            else
            {
                PushIdleVisuals();
            }

            return;
        }

        if (_speedHash != 0)
        {
            _animator.SetFloat(_speedHash, _controller.AnimSpeed);
        }

        bool grounded = _controller.IsGrounded;
        if (_groundedHash != 0)
        {
            _animator.SetBool(_groundedHash, grounded);
        }

        if (!grounded)
        {
            _wasAirborneForJumpReset = true;
        }
        else if (grounded && _wasAirborneForJumpReset)
        {
            if (_jumpHash != 0)
            {
                for (int q = 0; q < 6; q++)
                {
                    _animator.ResetTrigger(_jumpHash);
                }
            }

            _wasAirborneForJumpReset = false;
        }

        if (_slideHash != 0)
        {
            _animator.SetBool(_slideHash, _controller.IsSliding);
        }

        if (_jumpHash != 0 && _controller.ConsumeJumpAnimationRequest())
        {
            _animator.SetTrigger(_jumpHash);
        }
    }

    /// <summary>Play the configured race-finish Animator trigger once (called from FinishLine). Keeps posing from being overridden by idle while input stays off.</summary>
    public void TriggerRaceFinishAnimation()
    {
        if (_raceFinishLatch || _raceFinishHash == 0 || _animator == null)
        {
            return;
        }

        _raceFinishLatch = true;
        _animator.SetTrigger(_raceFinishHash);
    }

    /// <remarks>Skip forcing run/idle blend trees so the finish state can play.</remarks>
    private void ApplyRaceFinishAnimatorSupport()
    {
        bool grounded = _controller.IsGrounded;

        if (_groundedHash != 0)
        {
            _animator.SetBool(_groundedHash, grounded);
        }

        if (_slideHash != 0)
        {
            _animator.SetBool(_slideHash, false);
        }

        if (_jumpHash != 0)
        {
            _animator.ResetTrigger(_jumpHash);
        }

        _wasAirborneForJumpReset = false;
    }

    private void PushIdleVisuals()
    {
        if (_speedHash != 0)
        {
            _animator.SetFloat(_speedHash, 0f);
        }

        if (_groundedHash != 0)
        {
            _animator.SetBool(_groundedHash, _controller.IsGrounded);
        }

        if (_slideHash != 0)
        {
            _animator.SetBool(_slideHash, false);
        }

        if (_jumpHash != 0)
        {
            _animator.ResetTrigger(_jumpHash);
        }

        _wasAirborneForJumpReset = false;
    }

    /// <summary>Call after teleport/reset so triggers do not get stuck (e.g. race restart).</summary>
    public void OnMovementReset()
    {
        if (_animator == null)
        {
            return;
        }

        _raceFinishLatch = false;

        if (_raceFinishHash != 0)
        {
            _animator.ResetTrigger(_raceFinishHash);
        }

        if (_jumpHash != 0)
        {
            for (int q = 0; q < 6; q++)
            {
                _animator.ResetTrigger(_jumpHash);
            }
        }

        if (_slideHash != 0)
        {
            _animator.SetBool(_slideHash, false);
        }

        if (_speedHash != 0)
        {
            _animator.SetFloat(_speedHash, 0f);
        }

        _wasAirborneForJumpReset = false;
    }
}
