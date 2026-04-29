using UnityEngine;
using System.Collections;
using Dreamteck.Splines;
using Photon.Pun;

[RequireComponent(typeof(SplineFollower))]
[RequireComponent(typeof(InputHandler))]
[RequireComponent(typeof(PhotonView))]
public class NetworkedPlayerController : MonoBehaviourPun, IPunObservable
{
    [Header("Character Settings")]
    [SerializeField] private CharacterStats stats;
    [SerializeField] private CharacterAbility abilitySystem;
    
    [Header("Spline Movement")]
    [SerializeField] private float baseFollowSpeed = 10f;
    [SerializeField] private float lateralMoveSpeed = 5f;
    [SerializeField] private float maxOffsetDistance = 3f;
    [SerializeField] private string splineTag = "RaceTrack"; // Optional: Tag for spline
    
    [Header("Jump Settings")]
    [SerializeField] private string jumpAnimationName = "Jump";
    [SerializeField] private AnimationCurve jumpCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    
    private SplineComputer splineComputer;
    private SplineFollower splineFollower;
    private InputHandler inputHandler;
    private Animator animator;
    private PhotonView photonView;
    
    private float currentOffset = 0f;
    private float powerCooldownTimer;
    private bool isJumping = false;
    
    // Network sync variables
    private float networkOffset;
    private double networkProgress;
    
    // Position tracking for race
    public int currentLap { get; private set; }
    public float raceProgress => (float)splineFollower.result.percent;
    public bool hasFinished { get; private set; }
    public int finishPosition { get; private set; }

    public bool hasStarted { get; private set; }

    private void Start()
    {
        splineFollower = GetComponent<SplineFollower>();
        inputHandler = GetComponent<InputHandler>();
        animator = GetComponent<Animator>();
        photonView = GetComponent<PhotonView>();
        
        // ✅ ADD DETAILED DEBUG INFO
        Debug.Log($"[PlayerController] Player spawned - ViewID: {photonView.ViewID}, IsMine: {photonView.IsMine}, Owner: {photonView.Owner.NickName}");
        
        if (splineFollower == null)
        {
            Debug.LogError("[PlayerController] SplineFollower component missing!");
            return;
        }
        
        // Find and assign SplineComputer from scene
        FindAndAssignSpline();
        
        if (stats == null)
            stats = new CharacterStats();
        
        stats.ResetStats();
        
        // Only control if this is our player
        if (photonView.IsMine)
        {
            Debug.Log($"[PlayerController] ✅ THIS IS MY PLAYER - Enabling controls");
            InitializeSplineFollower();
            
            // ✅ DISABLE AUDIO LISTENER ON REMOTE PLAYERS
            AudioListener listener = GetComponentInChildren<AudioListener>();
            if (listener != null)
            {
                listener.enabled = true;
            }
        }
        else
        {
            Debug.Log($"[PlayerController] ❌ REMOTE PLAYER - Disabling controls");
            // Disable input for other players
            if (inputHandler != null)
                inputHandler.enabled = false;
            
            // ✅ DISABLE AUDIO LISTENER ON REMOTE PLAYERS
            AudioListener listener = GetComponentInChildren<AudioListener>();
            if (listener != null)
            {
                listener.enabled = false;
            }
        }
        
        powerCooldownTimer = 0;
        currentLap = 0;
        hasStarted= false; 
    }

    public void SetHasStarted(bool value)
    {
        hasStarted = value;
    }

    private void FindAndAssignSpline()
    {
        // Method 1: Try to find by tag
        GameObject splineObject = GameObject.FindGameObjectWithTag(splineTag);
        
        if (splineObject != null)
        {
            splineComputer = splineObject.GetComponent<SplineComputer>();
            if (splineComputer != null)
            {
                splineFollower.spline = splineComputer;
                Debug.Log($"[PlayerController] Spline assigned from tag '{splineTag}'");
                return;
            }
        }
        
        // Method 2: Find first SplineComputer in scene
        splineComputer = FindObjectOfType<SplineComputer>();
        
        if (splineComputer != null)
        {
            splineFollower.spline = splineComputer;
            Debug.Log("[PlayerController] Spline assigned from scene");
            return;
        }
        
        // Method 3: Find by name
        splineObject = GameObject.Find("RaceTrack");
        if (splineObject != null)
        {
            splineComputer = splineObject.GetComponent<SplineComputer>();
            if (splineComputer != null)
            {
                splineFollower.spline = splineComputer;
                Debug.Log("[PlayerController] Spline assigned by name 'RaceTrack'");
                return;
            }
        }
        
        Debug.LogError("[PlayerController] No SplineComputer found in scene! Make sure you have a spline in the race scene.");
    }
    
    private void InitializeSplineFollower()
    {
        if (splineFollower.spline == null)
        {
            Debug.LogError("[PlayerController] Cannot initialize - SplineFollower has no spline assigned!");
            return;
        }
        
        splineFollower.followSpeed = baseFollowSpeed;
        splineFollower.follow = true;
        splineFollower.motion.offset = Vector2.zero;
        splineFollower.motion.rotationOffset = Vector3.zero;
    }
    
    private void Update()
    {
        if (splineFollower == null || !gameObject.activeInHierarchy)
            return;

        if (hasFinished)
        {
            splineFollower.followSpeed = 0;
            return;
        }

        if (!hasStarted)
        {
            splineFollower.followSpeed = 0;
            animator.speed = 0;
            
        }

        

        // ✅ EXTRA SAFETY CHECK
        if (!photonView.IsMine)
        {
            animator.speed = 1;
            // Only interpolate remote players
            InterpolateRemotePlayer();
            return;
        }

        if (hasStarted)
        {
            animator.speed = 1;

            // ✅ ONLY LOCAL PLAYER GETS HERE
            HandleSplineMovement();
            HandleLateralMovement();
            HandleJump();
            HandleAbility();
        }
    }

    
    private void HandleSplineMovement()
    {
        float speedMultiplier = stats.currentSpeed / stats.baseSpeed;
        
        if (stats.isFrozen)
        {
            splineFollower.followSpeed = 0;
        }
        else
        {
            splineFollower.followSpeed = baseFollowSpeed * speedMultiplier;
        }

       

        splineFollower.follow = !stats.isFrozen;
    }
    
    private void HandleLateralMovement()
    {
        if (stats.isFrozen)
            return;
            
        float moveInput = inputHandler.moveInput;
        currentOffset += moveInput * lateralMoveSpeed * Time.deltaTime;
        currentOffset = Mathf.Clamp(currentOffset, -maxOffsetDistance, maxOffsetDistance);
        
        if (!isJumping)
        {
            splineFollower.motion.offset = new Vector2(currentOffset, 0);
        }
    }
    
    private void HandleJump()
    {
        if (inputHandler.jumpInput && !isJumping && !stats.isFrozen)
        {
            // RPC to sync jump across network
            photonView.RPC("RPC_Jump", RpcTarget.All);
        }
    }
    
    [PunRPC]
    private void RPC_Jump()
    {
        if (!isJumping)
        {
            StartCoroutine(JumpCoroutine());
        }
    }
    
    private IEnumerator JumpCoroutine()
    {
        isJumping = true;
        
        if (animator != null)
        {
            animator.Play(jumpAnimationName);
        }
        
        float animationDuration = GetAnimationLength(jumpAnimationName);
        float jumpDuration = animationDuration > 0 ? animationDuration : 0.8f;
        float jumpHeight = stats.currentJumpHeight;
        float elapsed = 0f;
        
        while (elapsed < jumpDuration)
        {
            elapsed += Time.deltaTime;
            float normalizedTime = elapsed / jumpDuration;
            float verticalOffset = jumpCurve.Evaluate(normalizedTime) * jumpHeight;
            
            splineFollower.motion.offset = new Vector2(currentOffset, verticalOffset);
            yield return null;
        }
        
        yield return new WaitForSeconds(0.1f);
        
        splineFollower.motion.offset = new Vector2(currentOffset, 0);
        isJumping = false;
        
        if (animator != null)
        {
            animator.Play("Running");
        }
    }
    
    private float GetAnimationLength(string animationName)
    {
        if (animator == null || animator.runtimeAnimatorController == null)
            return 0f;
        
        AnimationClip[] clips = animator.runtimeAnimatorController.animationClips;
        foreach (AnimationClip clip in clips)
        {
            if (clip.name == animationName)
            {
                return clip.length;
            }
        }
        
        return 0f;
    }
    
    private void InterpolateRemotePlayer()
    {
        // Smooth interpolation for remote players
        currentOffset = Mathf.Lerp(currentOffset, networkOffset, Time.deltaTime * 10f);
        
        if (!isJumping)
        {
            splineFollower.motion.offset = new Vector2(currentOffset, 0);
        }
        
        // Sync spline progress
        if (splineFollower.spline != null)
        {
            splineFollower.SetPercent(networkProgress);
        }
    }
    
    // PUN 2 Serialization
    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (stream.IsWriting)
        {
            // Send data to network
            stream.SendNext(currentOffset);
            stream.SendNext(splineFollower.result.percent);
            stream.SendNext(stats.isFrozen);
            stream.SendNext(stats.isSpeedBoosted);
            stream.SendNext(stats.isInvisible);
        }
        else
        {
            // Receive data from network
            networkOffset = (float)stream.ReceiveNext();
            networkProgress = (double)stream.ReceiveNext();
            stats.isFrozen = (bool)stream.ReceiveNext();
            stats.isSpeedBoosted = (bool)stream.ReceiveNext();
            stats.isInvisible = (bool)stream.ReceiveNext();
        }
    }
    
    private void HandleAbility()
    {
        powerCooldownTimer -= Time.deltaTime;
        
        if (inputHandler.powerInput && powerCooldownTimer <= 0 && abilitySystem != null)
        {
            abilitySystem.UseAbility(this, stats);
            powerCooldownTimer = stats.powerCooldown;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (photonView.IsMine)
        {
            
        }
    }

    // Applied effects
    public void ApplySpeedBoost(float multiplier, float duration)
    {
        if (photonView.IsMine)
        {
            photonView.RPC("RPC_ApplySpeedBoost", RpcTarget.All, multiplier, duration);
        }
    }
    
    [PunRPC]
    private void RPC_ApplySpeedBoost(float multiplier, float duration)
    {
        StartCoroutine(SpeedBoostCoroutine(multiplier, duration));
    }
    
    private IEnumerator SpeedBoostCoroutine(float multiplier, float duration)
    {
        stats.isSpeedBoosted = true;
        float originalSpeed = stats.currentSpeed;
        stats.currentSpeed *= multiplier;
        
        yield return new WaitForSeconds(duration);
        
        stats.currentSpeed = originalSpeed;
        stats.isSpeedBoosted = false;
    }
    
    public void ApplyFreeze(float duration)
    {
        if (photonView.IsMine)
        {
            photonView.RPC("RPC_ApplyFreeze", RpcTarget.All, duration);
        }
    }
    
    [PunRPC]
    private void RPC_ApplyFreeze(float duration)
    {
        StartCoroutine(FreezeCoroutine(duration));
    }
    
    private IEnumerator FreezeCoroutine(float duration)
    {
        stats.isFrozen = true;
        yield return new WaitForSeconds(duration);
        stats.isFrozen = false;
    }
    
    public void ApplySlowness(float slowFactor, float duration)
    {
        if (photonView.IsMine)
        {
            photonView.RPC("RPC_ApplySlowness", RpcTarget.All, slowFactor, duration);
        }
    }
    
    [PunRPC]
    private void RPC_ApplySlowness(float slowFactor, float duration)
    {
        StartCoroutine(SlownessCoroutine(slowFactor, duration));
    }
    
    private IEnumerator SlownessCoroutine(float slowFactor, float duration)
    {
        stats.isSlowed = true;
        float originalSpeed = stats.currentSpeed;
        stats.currentSpeed *= slowFactor;
        
        yield return new WaitForSeconds(duration);
        
        stats.currentSpeed = originalSpeed;
        stats.isSlowed = false;
    }
    
    public void ApplyInvisibility(float duration)
    {
        if (photonView.IsMine)
        {
            photonView.RPC("RPC_ApplyInvisibility", RpcTarget.All, duration);
        }
    }
    
    [PunRPC]
    private void RPC_ApplyInvisibility(float duration)
    {
        StartCoroutine(InvisibilityCoroutine(duration));
    }
    
    private IEnumerator InvisibilityCoroutine(float duration)
    {
        stats.isInvisible = true;
        
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        foreach (Renderer r in renderers)
            r.enabled = false;
        
        yield return new WaitForSeconds(duration);
        
        stats.isInvisible = false;
        
        foreach (Renderer r in renderers)
            r.enabled = true;
    }
    
    public void FinishRace(int position)
    {
        hasFinished = true;
        finishPosition = position;
        splineFollower.follow = false;
    }
    
    public void OnHitObstacle(float knockback = 5f)
    {
        if (!stats.isInvisible && !isJumping && photonView.IsMine)
        {
            photonView.RPC("RPC_HitObstacle", RpcTarget.All, knockback);
        }
    }
    
    [PunRPC]
    private void RPC_HitObstacle(float knockbackHeight)
    {
        StartCoroutine(HitRecovery(knockbackHeight));
    }
    
    private IEnumerator HitRecovery(float knockbackHeight)
    {
        float hitDuration = stats.hitRecoveryTime;
        float elapsed = 0f;
        
        while (elapsed < hitDuration)
        {
            elapsed += Time.deltaTime;
            float verticalOffset = Mathf.Lerp(knockbackHeight, 0, elapsed / hitDuration);
            splineFollower.motion.offset = new Vector2(currentOffset, verticalOffset);
            yield return null;
        }
        
        splineFollower.motion.offset = new Vector2(currentOffset, 0);
    }
    
    // Getters
    public CharacterStats GetStats() => stats;
    public float GetPowerCooldownRemaining() => Mathf.Max(0, powerCooldownTimer);
    public bool IsGrounded() => !isJumping;
    public SplineFollower GetSplineFollower() => splineFollower;
}
