using UnityEngine;

/// <summary>
/// Third-person follow tuned for interpolated rigidbody targets: smoothed planar-yaw orbit, damped position,
/// optional soft vertical look tweak for ramps (orbit no longer pitches on vertical velocity), optional speed/boost FOV punch.
/// </summary>
public class PlayerFollowCamera : MonoBehaviour
{
    /// <summary>Pick a preset to fill tuning numbers, or Custom to keep Inspector values unchanged.</summary>
    public enum FollowFeelPreset
    {
        Balanced,
        Snappy,
        Floaty,
        Custom
    }

    [SerializeField] private Transform _target;

    [Header("Quick preset")]
    [Tooltip("Pick Balanced/Snappy/Floaty once; values below update. Pick Custom after you tweak fine details.")]
    [SerializeField]
    private FollowFeelPreset _feelPreset = FollowFeelPreset.Balanced;

    [Header("Framing")]
    [Tooltip("Offset behind/above racer in smoothed yaw orbit space (typically Y up, Z negative = behind).")]
    [SerializeField] private Vector3 _localOffset = new Vector3(0f, 2.5f, -5f);

    [Tooltip("Height above feet/root of the racer for the aim pivot.")]
    [SerializeField] private float _lookHeight = 1f;

    [Header("Motion damping (preset writes these unless Custom)")]
    [SerializeField]
    private float _positionSmoothTime = 0.085f;

    [SerializeField] private float _yawSmoothTime = 0.14f;

    [SerializeField] private float _rotationSmoothTime = 0.095f;

    [Header("Vertical motion (ramps only — soft)")]
    [Tooltip(
        "Scales gentle aim pivot shift vs vertical velocity. Going up pitches look slightly up; going down pitches slightly down.")]
    [SerializeField] private float _verticalVelocityLookRaise = 0.028f;

    [SerializeField] private float _maxVerticalLookRaise = 0.45f;

    [Tooltip("Smooths vertical velocity sample so brief jump spikes barely move framing.")]
    [SerializeField]
    private float _verticalVelocityFilterTime = 0.32f;

    [Tooltip("Look framing ignores vertical-speed beyond this so big jump takeoffs stay calm (m/s).")]
    [SerializeField]
    private float _verticalVelocityLookCap = 5.5f;

    [Header("Field of view")]
    [SerializeField] private bool _enableDynamicFov = true;

    [SerializeField] private float _fovNeutral = 60f;

    [SerializeField] private float _fovSpeedAddition = 7f;

    [SerializeField] private float _fovBoostAddition = 5.5f;

    [SerializeField] private float _fovBlendSharpness = 6f;

    [SerializeField] private Vector2 _fovClamp = new Vector2(52f, 86f);

    [SerializeField] private float _referenceForwardSpeed = 13f;

    [Tooltip("When forward speed multiplier clears this vs 1, add boost punch FOV.")]
    [SerializeField] private float _boostMultiplierThreshold = 1.08f;

    [Header("Stability")]
    [Tooltip("If > 0, caps follow delta-time after pauses/load. Use 0 for uncapped dt (smoothest feel).")]
    [SerializeField] private float _maxFollowDeltaTime;

    private Camera _camera;
    private Rigidbody _body;
    private PlayerGameplayModifiers _modifiers;

    private float _orbitYawDegrees;
    private float _orbitYawDerivative;
    private Vector3 _positionSmoothVelocity;
    private float _filteredVerticalVelocity;
    private float _verticalVelocityDerivative;

    private bool _orbitHasAnchor;

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (_feelPreset != FollowFeelPreset.Custom)
        {
            ApplyFeelPreset();
        }


    }
#endif

    private void ApplyFeelPreset()
    {
        switch (_feelPreset)
        {
            case FollowFeelPreset.Balanced:
                _positionSmoothTime = 0.085f;
                _yawSmoothTime = 0.14f;
                _rotationSmoothTime = 0.095f;
                break;
            case FollowFeelPreset.Snappy:
                _positionSmoothTime = 0.052f;
                _yawSmoothTime = 0.09f;
                _rotationSmoothTime = 0.058f;
                break;
            case FollowFeelPreset.Floaty:
                _positionSmoothTime = 0.125f;
                _yawSmoothTime = 0.22f;
                _rotationSmoothTime = 0.14f;
                break;
            case FollowFeelPreset.Custom:
            default:
                break;
        }
    }

    private void Awake()
    {
        _camera = GetComponent<Camera>() ?? GetComponentInChildren<Camera>(true);
        if (_camera != null && _enableDynamicFov)
        {
            _fovNeutral = _camera.fieldOfView;
        }

        AnchorOrbitYawFromTarget();
    }

    private void LateUpdate()
    {
        if (_target == null)
        {
            return;
        }

        ResolveDrivers();
        float dt = Time.deltaTime;
        if (_maxFollowDeltaTime > 1e-5f)
        {
            dt = Mathf.Min(dt, _maxFollowDeltaTime);
        }

        float targetYawDeg = ReadTargetYawDegrees();
        if (!_orbitHasAnchor)
        {
            _orbitYawDegrees = targetYawDeg;
            _orbitHasAnchor = true;
        }

        float yawTau = Mathf.Max(1e-4f, _yawSmoothTime);
        _orbitYawDegrees = Mathf.SmoothDampAngle(_orbitYawDegrees, targetYawDeg, ref _orbitYawDerivative, yawTau, Mathf.Infinity, dt);

        FilterVerticalMotion(dt);

        Quaternion orbitBasis = ComputeOrbitBasis(_orbitYawDegrees, 0f);
        Vector3 pivot = ReadPivotWorld();
        Vector3 desiredCamPos = pivot + orbitBasis * _localOffset;

        float posTau = Mathf.Max(1e-4f, _positionSmoothTime);
        transform.position = Vector3.SmoothDamp(transform.position, desiredCamPos, ref _positionSmoothVelocity, posTau, Mathf.Infinity, dt);

        float cap = Mathf.Max(0.1f, _verticalVelocityLookCap);
        float vyForLook = Mathf.Clamp(_filteredVerticalVelocity, -cap, cap);
        float lookRaise = Mathf.Clamp(
            vyForLook * _verticalVelocityLookRaise,
            -_maxVerticalLookRaise * 0.2f,
            _maxVerticalLookRaise);
        Vector3 lookPoint = pivot + Vector3.up * (_lookHeight + lookRaise);
        Vector3 toLook = lookPoint - transform.position;
        if (toLook.sqrMagnitude > 1e-8f)
        {
            Quaternion desiredRot = Quaternion.LookRotation(toLook.normalized, Vector3.up);
            float rotK = Mathf.Max(1e-4f, 1f / Mathf.Max(_rotationSmoothTime, 1e-3f));
            float blend = 1f - Mathf.Exp(-rotK * dt);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, blend);
        }

        ApplyDynamicFov(dt);
    }

    /// <summary>World basis: planar yaw + pitch around camera-right from vertical motion.</summary>
    private static Quaternion ComputeOrbitBasis(float yawDegrees, float orbitPitchDegrees)
    {
        Vector3 planarFwd = Quaternion.Euler(0f, yawDegrees, 0f) * Vector3.forward;
        planarFwd.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, planarFwd);
        if (right.sqrMagnitude < 1e-10f)
        {
            right = Vector3.right;
        }

        right.Normalize();
        Vector3 orbitalForward = Quaternion.AngleAxis(orbitPitchDegrees, right) * planarFwd;
        orbitalForward.Normalize();
        return Quaternion.LookRotation(orbitalForward, Vector3.up);
    }

    private void FilterVerticalMotion(float dt)
    {
        float vy = ReadVerticalVelocity();
        float filterTau = Mathf.Max(1e-4f, _verticalVelocityFilterTime);
        _filteredVerticalVelocity = Mathf.SmoothDamp(_filteredVerticalVelocity, vy, ref _verticalVelocityDerivative, filterTau, Mathf.Infinity, dt);
    }

    private float ReadVerticalVelocity()
    {
        return _body != null ? _body.velocity.y : 0f;
    }

    private Vector3 ReadPivotWorld()
    {
        if (_body != null && _body.interpolation != RigidbodyInterpolation.None)
        {
            return _body.position;
        }

        return _target.position;
    }

    private float ReadTargetYawDegrees()
    {
        if (_body != null)
        {
            return NormalizeYawDegrees(_body.rotation.eulerAngles.y);
        }

        return NormalizeYawDegrees(_target.eulerAngles.y);
    }

    private void ResolveDrivers()
    {
        if (_target == null)
        {
            return;
        }

        _body ??= _target.GetComponent<Rigidbody>();
        _modifiers ??= _target.GetComponent<PlayerGameplayModifiers>();
    }

    private void InvalidateDrivers()
    {
        _body = null;
        _modifiers = null;
    }

    private void ApplyDynamicFov(float dt)
    {
        if (!_enableDynamicFov || _camera == null)
        {
            return;
        }

        float planar = 0f;
        if (_body != null)
        {
            Vector3 v = _body.velocity;
            planar = Mathf.Sqrt(v.x * v.x + v.z * v.z);
        }

        float refSpeed = Mathf.Max(0.5f, _referenceForwardSpeed);
        float speed01 = Mathf.Clamp01(planar / refSpeed);

        float forwardMul = _modifiers != null ? _modifiers.GetForwardSpeedMultiplier() : 1f;
        float boostFrac = Mathf.InverseLerp(_boostMultiplierThreshold, _boostMultiplierThreshold + 1.2f, forwardMul);

        float target =
            _fovNeutral +
            _fovSpeedAddition * Mathf.SmoothStep(0f, 1f, speed01) +
            _fovBoostAddition * Mathf.Clamp01(boostFrac);
        target = Mathf.Clamp(target, _fovClamp.x, _fovClamp.y);

        float k = Mathf.Max(0f, _fovBlendSharpness);
        float blend = 1f - Mathf.Exp(-k * Mathf.Max(dt, 1e-5f));

        float current = _camera.fieldOfView;
        _camera.fieldOfView = Mathf.Lerp(current, target, blend);
    }

    private static float NormalizeYawDegrees(float angle)
    {
        angle %= 360f;
        return angle < 0f ? angle + 360f : angle;
    }

    private void AnchorOrbitYawFromTarget()
    {
        if (_target == null)
        {
            _orbitYawDegrees = 0f;
            _orbitHasAnchor = false;
            _orbitYawDerivative = 0f;
            return;
        }

        ResolveDrivers();
        _orbitYawDegrees = ReadTargetYawDegrees();
        _orbitHasAnchor = true;
        _orbitYawDerivative = 0f;
    }

    public void SetTarget(Transform target) => SetTarget(target, snapPoseImmediately: false);

    /// <param name="snapPoseImmediately">
    /// When true (e.g. after teleport), hard-snaps orbit behind the racer.
    /// When false (normal spawn/reassign), only snaps if the rig is wildly off (wrong world pose).
    /// </param>
    public void SetTarget(Transform target, bool snapPoseImmediately)
    {
        _target = target;
        InvalidateDrivers();
        ResolveDrivers();
        _orbitYawDerivative = 0f;
        _verticalVelocityDerivative = 0f;
        _filteredVerticalVelocity = ReadVerticalVelocity();
        AnchorOrbitYawFromTarget();

        _positionSmoothVelocity = Vector3.zero;

        if (snapPoseImmediately)
        {
            SnapOrbitBehindTarget();
            return;
        }

        if (ShouldHardSnapPoseForMisalignedSpawn())
        {
            SnapOrbitBehindTarget();
        }
    }

    /// <summary>
    /// True when camera is nowhere near its intended orbit (e.g. child at pivot). Skip snap when already framed so follow stays buttery.
    /// </summary>
    private bool ShouldHardSnapPoseForMisalignedSpawn()
    {
        Quaternion orbitBasis = ComputeOrbitBasis(_orbitYawDegrees, 0f);
        Vector3 pivot = ReadPivotWorld();
        Vector3 desired = pivot + orbitBasis * _localOffset;
        float err = Vector3.Distance(transform.position, desired);
        float offsetMag = Mathf.Max(0.5f, _localOffset.magnitude);
        float threshold = Mathf.Clamp(offsetMag * 1.06f, 1.25f, 24f);
        return err > threshold;
    }

    /// <summary>Hard snap behind racer (e.g. after teleport).</summary>
    public void SnapOrbitBehindTarget()
    {
        if (_target == null)
        {
            return;
        }

        ResolveDrivers();
        AnchorOrbitYawFromTarget();

        Quaternion orbitBasis = ComputeOrbitBasis(_orbitYawDegrees, 0f);
        Vector3 pivot = ReadPivotWorld();
        Vector3 desired = pivot + orbitBasis * _localOffset;
        transform.position = desired;

        Vector3 look = pivot + Vector3.up * _lookHeight - transform.position;
        if (look.sqrMagnitude > 1e-8f)
        {
            transform.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);
        }

        _positionSmoothVelocity = Vector3.zero;
    }
}
