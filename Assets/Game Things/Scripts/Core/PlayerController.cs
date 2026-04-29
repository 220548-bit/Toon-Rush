using UnityEngine;
using System.Collections;
using Dreamteck.Splines;

[RequireComponent(typeof(SplineFollower))]
[RequireComponent(typeof(InputHandler))]
public class PlayerController : MonoBehaviour
{
    [Header("Character Settings")]
    [SerializeField] private CharacterStats stats;
    [SerializeField] private CharacterAbility abilitySystem;
    
    [Header("Spline Movement")]
    [SerializeField] private float baseFollowSpeed = 10f;
    [SerializeField] private float lateralMoveSpeed = 5f;
    [SerializeField] private float maxOffsetDistance = 3f;
    
    [Header("Jump Settings")]
    [SerializeField] private string jumpAnimationName = "Jump"; // Name of jump animation clip
    [SerializeField] private AnimationCurve jumpCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    
    private SplineFollower splineFollower;
    private InputHandler inputHandler;
    private Animator animator;
    
    private float currentOffset = 0f; // Left/right position
    private float powerCooldownTimer;
    private bool isJumping = false;
    
    // Position tracking for race
    public int currentLap { get; private set; }
    public float raceProgress => (float)splineFollower.result.percent;
    public bool hasFinished { get; private set; }
    public int finishPosition { get; private set; }
    
    private void Start()
    {
        splineFollower = GetComponent<SplineFollower>();
        inputHandler = GetComponent<InputHandler>();
        animator = GetComponent<Animator>();
        
        // Validate SplineFollower exists
        if (splineFollower == null)
        {
            Debug.LogError("[PlayerController] SplineFollower component missing!");
            return;
        }
        
        if (stats == null)
            stats = new CharacterStats();
        
        stats.ResetStats();
        
        // Configure SplineFollower
        InitializeSplineFollower();
        
        powerCooldownTimer = 0;
        currentLap = 0;
    }
    
    private void InitializeSplineFollower()
    {
        splineFollower.followSpeed = baseFollowSpeed;
        splineFollower.follow = true;
        
        // Set motion settings
        splineFollower.motion.offset = Vector2.zero;
        splineFollower.motion.rotationOffset = Vector3.zero;
    }
    
    private void Update()
    {
        // Safety check
        if (splineFollower == null || !gameObject.activeInHierarchy)
            return;

        if (hasFinished)
        {
            splineFollower.followSpeed = 0;
            return;
        }
        
        HandleSplineMovement();
        HandleLateralMovement();
        HandleJump();
        HandleAbility();
    }
    
    private void HandleSplineMovement()
    {
        // Adjust forward speed based on character stats
        float speedMultiplier = stats.currentSpeed / stats.baseSpeed;
        
        // Handle frozen state
        if (stats.isFrozen)
        {
            splineFollower.followSpeed = 0;
        }
        else
        {
            splineFollower.followSpeed = baseFollowSpeed * speedMultiplier;
        }
        
        // Control follow state
        splineFollower.follow = !stats.isFrozen;
    }
    
    private void HandleLateralMovement()
    {
        if (stats.isFrozen)
            return;
            
        // Left/right strafing (perpendicular to spline)
        float moveInput = inputHandler.moveInput;
        currentOffset += moveInput * lateralMoveSpeed * Time.deltaTime;
        currentOffset = Mathf.Clamp(currentOffset, -maxOffsetDistance, maxOffsetDistance);
        
        // Apply offset perpendicular to spline direction (only horizontal)
        if (!isJumping)
        {
            splineFollower.motion.offset = new Vector2(currentOffset, 0);
        }
    }
    
    private void HandleJump()
    {
        if (inputHandler.jumpInput && !isJumping && !stats.isFrozen)
        {
            StartCoroutine(JumpCoroutine());
        }
    }
    
    private IEnumerator JumpCoroutine()
    {
        isJumping = true;
        
        // Play Jump animation
        if (animator != null)
        {
            animator.Play(jumpAnimationName);
        }
        
        // Get jump animation length
        float animationDuration = GetAnimationLength(jumpAnimationName);
        float elapsed = 0f;
        
        // Use animation duration or fallback to curve calculation
        float jumpDuration = animationDuration > 0 ? animationDuration : 0.8f;
        float jumpHeight = stats.currentJumpHeight;
        
        // Sync jump movement with animation
        while (elapsed < jumpDuration)
        {
            elapsed += Time.deltaTime;
            float normalizedTime = elapsed / jumpDuration;
            
            // Use curve for smooth jump arc
            float verticalOffset = jumpCurve.Evaluate(normalizedTime) * jumpHeight;
            
            splineFollower.motion.offset = new Vector2(currentOffset, verticalOffset);
            
            yield return null;
        }
        
        // Wait for animation to fully complete
        yield return new WaitForSeconds(0.1f); // Small buffer for smooth transition
        
        // Reset vertical offset
        splineFollower.motion.offset = new Vector2(currentOffset, 0);
        isJumping = false;
        
        // Return to Running animation
        if (animator != null)
        {
            animator.Play("Running");
        }
    }
    
    // Get the length of an animation clip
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
        
        Debug.LogWarning($"[PlayerController] Animation '{animationName}' not found. Using default duration.");
        return 0f;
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
    
    // Applied effects
    public void ApplySpeedBoost(float multiplier, float duration)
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
        StartCoroutine(InvisibilityCoroutine(duration));
    }
    
    private IEnumerator InvisibilityCoroutine(float duration)
    {
        stats.isInvisible = true;
        
        // Hide all renderers
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        foreach (Renderer r in renderers)
            r.enabled = false;
        
        yield return new WaitForSeconds(duration);
        
        stats.isInvisible = false;
        
        // Show all renderers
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
        if (!stats.isInvisible && !isJumping)
        {
            // Launch player upward briefly
            StartCoroutine(HitRecovery(knockback));
        }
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
