using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float _maxSpeed = 12f;
    [SerializeField] private float _maxReverseSpeed = 6f;
    [SerializeField] private float _acceleration = 8f;

    [Header("Steer (smooth — hold A/D while running)")]
    [Tooltip("Yaw degrees per second while holding W and A or D — small continuous turns, not snaps.")]
    [SerializeField] private float _steerWhileRunningDegreesPerSecond = 120f;

    [Tooltip("Yaw degrees per second when turning with A/D but not holding W (in place).")]
    [SerializeField] private float _steerWhileIdleDegreesPerSecond = 90f;

    [Tooltip("If true, A/D steering only applies on the ground (and not during slide).")]
    [SerializeField] private bool _steerOnlyWhenGrounded = true;

    [Header("Jump")]
    [SerializeField] private float _jumpForce = 7f;

    [Tooltip("Minimum |along-facing speed| to jump — standing still cannot jump.")]
    [SerializeField] private float _minForwardSpeedToJump = 1.2f;

    [Tooltip("Limits jump-mashing (extra impulses + animator trigger spam).")]
    [SerializeField] private float _minSecondsBetweenJumps = 0.42f;

    [Header("Ground check")]
    [SerializeField] private float _groundCheckDistance = 0.55f;
    [SerializeField] private float _groundCheckRadius = 0.28f;
    [SerializeField] private LayerMask _groundLayer;

    [Header("Slide")]
    [SerializeField] private float _slideDuration = 0.8f;
    [SerializeField] private float _slideSpeedMultiplier = 1.4f;

    [Header("Input")]
    [SerializeField] [Range(0, 3)] private int _playerSlotIndex;

    public int PlayerSlotIndex => _playerSlotIndex;

    public bool InputEnabled { get; set; } = true;

    /// <summary>Finish / checkpoint authority: only the owning client should drive local race events for this body.</summary>
    public bool ShouldReportRaceEventsLocally => _photonView == null || _photonView.IsMine;

    /// <summary>True when this instance is driven by local input / local physics (offline or online owner).</summary>
    public bool HasLocalMovementAuthority => _photonView == null || _photonView.IsMine;

    private PhotonView _photonView;
    private Rigidbody _rigidbody;
    private CapsuleCollider _capsule;
    private PlayerGameplayModifiers _modifiers;
    private float _currentForwardSpeed;
    private float _defaultCapsuleHeight;
    private float _defaultCapsuleCenterY;
    private Coroutine _slideRoutine;
    private bool _isSliding;
    private bool _jumpAnimationRequest;

    private float _inputForward;
    private float _steerAxis;

    private bool _groundedThisPhysicsStep;
    private bool _wasGroundedLastPhysicsStep = true;
    private bool _jumpConsumedUntilLanding;

    [Header("Fall respawn")]
    [Tooltip("Teleport to last passed checkpoint (or track start) when falling below CheckpointSystem kill height.")]
    [SerializeField]
    private bool _checkpointFallRespawn = true;

    private float _lastJumpTime = -100f;

    private readonly RaycastHit[] _groundHits = new RaycastHit[8];

    public bool IsGrounded => _groundedThisPhysicsStep;
    public bool IsSliding => _isSliding;

    /// <summary>
    /// 0..1 for Animator <c>Speed</c> — uses both actual horizontal velocity and intended along-facing speed
    /// so the value is not stuck at 0 while accelerating or when the Rigidbody velocity lags.
    /// </summary>
    public float AnimSpeed
    {
        get
        {
            if (_rigidbody == null || (_modifiers != null && _modifiers.IsFrozen))
            {
                return 0f;
            }

            bool inputBlocked = !InputEnabled;
            if (_photonView != null && !_photonView.IsMine)
            {
                inputBlocked = false;
            }

            if (inputBlocked)
            {
                return 0f;
            }

            float mul = _modifiers != null ? _modifiers.GetForwardSpeedMultiplier() : 1f;
            float denom = Mathf.Max(0.001f, Mathf.Max(_maxSpeed, _maxReverseSpeed) * Mathf.Max(0.05f, mul));
            Vector3 horizontalVelocity = new Vector3(_rigidbody.velocity.x, 0f, _rigidbody.velocity.z);
            float fromVelocity = horizontalVelocity.magnitude;
            float fromIntent = Mathf.Abs(_currentForwardSpeed);
            float blended = Mathf.Max(fromVelocity, fromIntent);
            return Mathf.Clamp01(blended / denom);
        }
    }

    private void Awake()
    {
        ConfigurePhotonForPlayMode();
        _rigidbody = GetComponent<Rigidbody>();
        _rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
        _rigidbody.collisionDetectionMode = CollisionDetectionMode.Continuous;
        _rigidbody.constraints |= RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        _capsule = GetComponent<CapsuleCollider>();
        if (_capsule == null)
        {
            Debug.LogError($"[PlayerController] Missing CapsuleCollider on {gameObject.name}");
        }
        else
        {
            _defaultCapsuleHeight = _capsule.height;
            _defaultCapsuleCenterY = _capsule.center.y;
        }

        _modifiers = GetComponent<PlayerGameplayModifiers>();
        if (_modifiers == null)
        {
            _modifiers = gameObject.AddComponent<PlayerGameplayModifiers>();
        }

        // Online racers spawn mid bootstrap; RaceManager historically disabled input only after Photon sync waits.
        // Block local driving immediately so nobody moves during room sync / pre-countdown skew.
        if (OfflineLocalMatchConfig.CurrentGameMode == OfflineLocalMatchConfig.GameMode.OnlineMultiplayer
            && _photonView != null
            && _photonView.IsMine)
        {
            InputEnabled = false;
        }
    }

    /// <summary>
    /// One prefab for couch/solo and Photon: strip networking helpers when not in a room so <see cref="HasLocalMovementAuthority"/> stays local-only.
    /// </summary>
    private void ConfigurePhotonForPlayMode()
    {
        PhotonView pv = GetComponent<PhotonView>();
        if (pv == null)
        {
            _photonView = null;
            return;
        }

        if (PhotonNetwork.InRoom)
        {
            _photonView = pv;
            return;
        }

        _photonView = null;
        RemovePhotonNetworkingComponents();
    }

    /// <summary>
    /// Remote players are still instantiated with the same prefab layout (camera + HUD under
    /// SplitViewCamera). Without this, every client would render a full-screen camera tracking
    /// the other racer, which looks like controlling the wrong player and can hide the local HUD countdown.
    /// </summary>
    private void DisableRemotePlayerViewRig()
    {
        if (_photonView == null || _photonView.IsMine)
        {
            return;
        }

        Transform root = transform;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            if (child != null && child.name == "SplitViewCamera")
            {
                child.gameObject.SetActive(false);
            }
        }

        foreach (Camera cam in GetComponentsInChildren<Camera>(true))
        {
            if (cam != null)
            {
                cam.enabled = false;
            }
        }

        foreach (AudioListener listener in GetComponentsInChildren<AudioListener>(true))
        {
            if (listener != null)
            {
                listener.enabled = false;
            }
        }
    }

    private void RemovePhotonNetworkingComponents()
    {
        var all = new List<MonoBehaviour>(16);
        foreach (MonoBehaviour mb in GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (mb != null && mb is not PlayerController)
            {
                all.Add(mb);
            }
        }

        foreach (MonoBehaviour mb in all)
        {
            if (mb != null && (mb is PhotonRigidbodyView || mb is PhotonTransformView || mb is PhotonAnimatorView))
            {
                Destroy(mb);
            }
        }

        foreach (MonoBehaviour mb in all)
        {
            if (mb != null && mb is PhotonView)
            {
                Destroy(mb);
            }
        }
    }

    private void Start()
    {
        if (_photonView != null && PhotonNetwork.InRoom)
        {
            SetPlayerSlotIndex(ComputeRaceSlotForPhotonActor(_photonView.OwnerActorNr));
            DisableRemotePlayerViewRig();
        }

        if (_groundLayer.value == 0)
        {
            Debug.LogWarning(
                $"[PlayerController] '{gameObject.name}': Ground Layer mask is empty. Assign every layer your floor uses (e.g. only 'Ground'). " +
                "Until then, ground checks use the Default layer (0) only — put floors on Default or set the mask.");
        }
    }

    /// <summary>Runtime copy (e.g. test dummies spawned next to the player).</summary>
    public void CopyGroundLayerFrom(PlayerController other)
    {
        if (other == null)
        {
            return;
        }

        _groundLayer = other._groundLayer;
    }

    private void OnDisable()
    {
        if (_slideRoutine != null)
        {
            StopCoroutine(_slideRoutine);
            _slideRoutine = null;
        }

        if (_isSliding)
        {
            EventBus.FirePresentationCue(new PresentationCue(PresentationCueKind.PlayerSlideEnd, transform.position, transform));
            _isSliding = false;
        }

        if (_capsule != null)
        {
            _capsule.height = _defaultCapsuleHeight;
            _capsule.center = new Vector3(_capsule.center.x, _defaultCapsuleCenterY, _capsule.center.z);
        }
    }

    private void Update()
    {
        if (!HasLocalMovementAuthority)
        {
            _inputForward = 0f;
            _steerAxis = 0f;
            return;
        }

        if (!InputEnabled || (_modifiers != null && _modifiers.IsFrozen))
        {
            _inputForward = 0f;
            _steerAxis = 0f;
            return;
        }

        if (_rigidbody == null)
        {
            return;
        }

        int inputSlot = _playerSlotIndex;
        if (_photonView != null && _photonView.IsMine)
        {
            inputSlot = 0;
        }

        _inputForward = 0f;
        if (PlayerInputStore.GetKey(inputSlot, PlayerGameAction.Forward))
        {
            _inputForward = 1f;
        }
        else if (PlayerInputStore.GetKey(inputSlot, PlayerGameAction.Back))
        {
            _inputForward = -1f;
        }

        _steerAxis = 0f;
        if (PlayerInputStore.GetKey(inputSlot, PlayerGameAction.Left))
        {
            _steerAxis = -1f;
        }
        else if (PlayerInputStore.GetKey(inputSlot, PlayerGameAction.Right))
        {
            _steerAxis = 1f;
        }

        if (PlayerInputStore.GetKeyDown(inputSlot, PlayerGameAction.Jump) && CanJump())
        {
            _jumpAnimationRequest = true;
            _jumpConsumedUntilLanding = true;
            _lastJumpTime = Time.time;
            float bonus = _modifiers != null ? _modifiers.ConsumeNextJumpBonusImpulse() : 0f;
            _rigidbody.AddForce(Vector3.up * (_jumpForce + bonus), ForceMode.Impulse);
            EventBus.FirePresentationCue(new PresentationCue(PresentationCueKind.PlayerJump, GetFeetWorld()));
            if (bonus > 0.01f)
            {
                EventBus.FirePresentationCue(new PresentationCue(PresentationCueKind.PowerUpBigJumpUsedWorld, GetFeetWorld(), transform));
            }
        }

        bool wantsSlide =
            PlayerInputStore.GetKey(inputSlot, PlayerGameAction.Slide)
            && _inputForward > 0.1f;
        if (wantsSlide && _slideRoutine == null && _groundedThisPhysicsStep)
        {
            _slideRoutine = StartCoroutine(SlideRoutine());
        }
    }

    private bool CanJump()
    {
        if (_jumpConsumedUntilLanding)
        {
            return false;
        }

        if (Time.time < _lastJumpTime + _minSecondsBetweenJumps)
        {
            return false;
        }

        float speedAbs = Mathf.Abs(_currentForwardSpeed);
        return _groundedThisPhysicsStep && speedAbs >= _minForwardSpeedToJump;
    }

    private void FixedUpdate()
    {
        if (_rigidbody == null)
        {
            return;
        }

        if (!HasLocalMovementAuthority)
        {
            return;
        }

        _groundedThisPhysicsStep = EvaluateGroundedFromFeet();

        bool landed = _groundedThisPhysicsStep && !_wasGroundedLastPhysicsStep;
        _wasGroundedLastPhysicsStep = _groundedThisPhysicsStep;
        if (landed)
        {
            _jumpConsumedUntilLanding = false;
            EventBus.FirePresentationCue(new PresentationCue(PresentationCueKind.PlayerLand, GetFeetWorld()));
        }

        bool canSteer = !_isSliding && (!_steerOnlyWhenGrounded || _groundedThisPhysicsStep);
        if (canSteer && Mathf.Abs(_steerAxis) > 0.001f)
        {
            float steerRate = _inputForward > 0.01f
                ? _steerWhileRunningDegreesPerSecond
                : _steerWhileIdleDegreesPerSecond;
            float yaw = _steerAxis * steerRate * Time.fixedDeltaTime;
            _rigidbody.MoveRotation(_rigidbody.rotation * Quaternion.Euler(0f, yaw, 0f));
        }

        Vector3 flatForward = _rigidbody.transform.forward;
        flatForward.y = 0f;
        if (flatForward.sqrMagnitude < 1e-6f)
        {
            flatForward = Vector3.forward;
        }

        flatForward.Normalize();

        float targetScalar = 0f;
        float moveMul = _modifiers != null ? _modifiers.GetForwardSpeedMultiplier() : 1f;
        if (_inputForward > 0.01f)
        {
            targetScalar = _maxSpeed * moveMul;
        }
        else if (_inputForward < -0.01f)
        {
            targetScalar = -_maxReverseSpeed * moveMul;
        }

        if (_isSliding && targetScalar > 0f)
        {
            targetScalar *= _slideSpeedMultiplier;
        }

        _currentForwardSpeed = Mathf.MoveTowards(_currentForwardSpeed, targetScalar, _acceleration * Time.fixedDeltaTime);

        Vector3 horizontal = flatForward * _currentForwardSpeed;
        if (!_rigidbody.isKinematic)
        {
            Vector3 v = _rigidbody.velocity;
            v.x = horizontal.x;
            v.z = horizontal.z;
            _rigidbody.velocity = v;
        }

        TryCheckpointFallRespawn();
    }

    private void TryCheckpointFallRespawn()
    {
        if (!_checkpointFallRespawn)
        {
            return;
        }

        CheckpointSystem cs = CheckpointSystem.Instance;
        if (cs == null)
        {
            return;
        }

        float feetY = GetFeetWorld().y;
        if (!cs.ShouldFallRespawn(feetY) || !cs.TryGetRespawnPose(this, out Vector3 pos, out Quaternion rot))
        {
            return;
        }

        ResetMovementState();
        transform.SetPositionAndRotation(pos, rot);
    }

    private LayerMask GetEffectiveGroundMask()
    {
        return _groundLayer.value != 0 ? _groundLayer : (LayerMask)(1 << 0);
    }

    private bool EvaluateGroundedFromFeet()
    {
        LayerMask mask = GetEffectiveGroundMask();
        float castDistance = _groundCheckDistance + _groundCheckRadius + 0.06f;

        Vector3 start;
        if (_capsule != null)
        {
            float y = _capsule.bounds.min.y + 0.02f;
            start = new Vector3(_capsule.bounds.center.x, y, _capsule.bounds.center.z);
        }
        else
        {
            start = transform.position + Vector3.up * 0.05f;
        }

        int count = Physics.RaycastNonAlloc(start, Vector3.down, _groundHits, castDistance, mask, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        bool hitGround = false;
        for (int i = 0; i < count; i++)
        {
            RaycastHit h = _groundHits[i];
            if (h.collider == null || h.collider == _capsule || h.collider.transform.IsChildOf(transform))
            {
                continue;
            }

            if (h.distance < best)
            {
                best = h.distance;
                hitGround = true;
            }
        }

        if (hitGround)
        {
            return true;
        }

        Vector3 sphereCenter = start + Vector3.down * (_groundCheckRadius * 0.35f);
        Collider[] overlaps = Physics.OverlapSphere(sphereCenter, _groundCheckRadius, mask, QueryTriggerInteraction.Ignore);
        foreach (Collider col in overlaps)
        {
            if (col != null && col != _capsule && !col.transform.IsChildOf(transform))
            {
                return true;
            }
        }

        return false;
    }

    private Vector3 GetFeetWorld()
    {
        if (_capsule != null)
        {
            return new Vector3(_capsule.bounds.center.x, _capsule.bounds.min.y, _capsule.bounds.center.z);
        }

        return transform.position;
    }

    /// <summary>World-space approximate feet for FX / cues (presentation).</summary>
    public Vector3 FeetWorldPosition => GetFeetWorld();

    /// <summary>
    /// Immediate ground contact probe (works on non-authority rigs for presentation like footsteps).
    /// </summary>
    public bool SampleFootGroundContact()
    {
        return EvaluateGroundedFromFeet();
    }

    public bool ConsumeJumpAnimationRequest()
    {
        if (!_jumpAnimationRequest)
        {
            return false;
        }

        _jumpAnimationRequest = false;
        return true;
    }

    private IEnumerator SlideRoutine()
    {
        _isSliding = true;
        EventBus.FirePresentationCue(new PresentationCue(PresentationCueKind.PlayerSlideStart, GetFeetWorld(), transform));
        if (_capsule != null)
        {
            _capsule.height = _defaultCapsuleHeight * 0.5f;
            _capsule.center = new Vector3(_capsule.center.x, _defaultCapsuleCenterY * 0.5f, _capsule.center.z);
        }

        yield return new WaitForSeconds(_slideDuration);

        if (_capsule != null)
        {
            _capsule.height = _defaultCapsuleHeight;
            _capsule.center = new Vector3(_capsule.center.x, _defaultCapsuleCenterY, _capsule.center.z);
        }

        _isSliding = false;
        _slideRoutine = null;
        EventBus.FirePresentationCue(new PresentationCue(PresentationCueKind.PlayerSlideEnd, GetFeetWorld(), transform));
    }

    public void ResetMovementState()
    {
        _jumpAnimationRequest = false;
        _inputForward = 0f;
        _steerAxis = 0f;
        _groundedThisPhysicsStep = false;
        _wasGroundedLastPhysicsStep = true;
        _jumpConsumedUntilLanding = false;
        _lastJumpTime = -100f;
        GetComponent<PlayerAnimator>()?.OnMovementReset();
        _modifiers?.ClearForRespawn();

        _currentForwardSpeed = 0f;
        if (_rigidbody != null && !_rigidbody.isKinematic)
        {
            _rigidbody.velocity = Vector3.zero;
            _rigidbody.angularVelocity = Vector3.zero;
        }

        if (_slideRoutine != null)
        {
            StopCoroutine(_slideRoutine);
            _slideRoutine = null;
            EventBus.FirePresentationCue(new PresentationCue(PresentationCueKind.PlayerSlideEnd, GetFeetWorld(), transform));
        }

        _isSliding = false;
        if (_capsule != null)
        {
            _capsule.height = _defaultCapsuleHeight;
            _capsule.center = new Vector3(_capsule.center.x, _defaultCapsuleCenterY, _capsule.center.z);
        }

        GetComponent<PlayerFootstepAudio>()?.ResetFootsteps();
    }

    public Vector3 PlanarForward
    {
        get
        {
            Vector3 f = transform.forward;
            f.y = 0f;
            return f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.forward;
        }
    }

    public void SetPlayerSlotIndex(int slot)
    {
        _playerSlotIndex = Mathf.Clamp(slot, 0, 3);
    }

    /// <summary>
    /// Couch-style slot 0..3 from join order (sorted <see cref="Player.ActorNumber"/>). Shared with online spawn.
    /// </summary>
    public static int ComputeRaceSlotForPhotonActor(int ownerActorNr)
    {
        if (!PhotonNetwork.InRoom || ownerActorNr <= 0)
        {
            return 0;
        }

        List<Player> sorted = new List<Player>(PhotonNetwork.PlayerList);
        sorted.Sort((a, b) => a.ActorNumber.CompareTo(b.ActorNumber));
        for (int i = 0; i < sorted.Count; i++)
        {
            if (sorted[i].ActorNumber == ownerActorNr)
            {
                return Mathf.Clamp(i, 0, 3);
            }
        }

        return 0;
    }
}
