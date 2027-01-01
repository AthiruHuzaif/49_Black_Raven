using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[DisallowMultipleComponent]
public class PlayerMovement2D : MonoBehaviour
{
    [Header("Movement")]
    [Tooltip("Horizontal move speed in meters per second.")]
    public float moveSpeed = 6f;

    [Tooltip("Acceleration towards the target speed. 0 means instant.")]
    public float acceleration = 60f;

    [Tooltip("Allow changing horizontal direction while airborne.")]
    public bool airControl = true;

    [Header("Friction / Ice Movement")]
    [Tooltip(
        "When ON, the player keeps sliding/coasting after you release the movement keys " +
        "(low friction, 'icy' feel). When OFF, the player stops quickly when you let go " +
        "for a normal 'grippy' walking feel.")]
    public bool iceMovement = false;

    [Tooltip(
        "How fast the horizontal speed decays to zero when you release the movement keys while grounded. " +
        "Higher = stops faster. Only used when Ice Movement is OFF.")]
    public float groundFriction = 50f;

    [Tooltip(
        "How fast the horizontal speed decays to zero while airborne when you release the movement keys. " +
        "0 = stops instantly when you let go. Higher = smoother slowdown. Only used when Ice Movement is OFF.")]
    public float airFriction = 0f;

    [Header("Run Break")]
    [Tooltip("When ON, releasing movement keys while moving fast applies a stronger, snappier deceleration (anime fighter feel).")]
    public bool useRunBreak = true;

    [Tooltip("How fast the player stops when Run Break kicks in. Higher = snappier halt. Only used when Ice Movement is OFF.")]
    public float runBreakDeceleration = 120f;

    [Tooltip("Minimum horizontal speed required for Run Break to activate. Below this, normal groundFriction is used instead.")]
    public float runBreakSpeedThreshold = 2f;

    [Tooltip("Run Break ends once horizontal speed drops below this value (the player has basically stopped).")]
    public float runBreakStopSpeed = 0.1f;

    [Header("Turnaround")]
    [Tooltip("When ON, pressing the opposite direction while moving reverses quickly (also ignores Ice Movement).")]
    public bool snappyTurnaround = true;

    [Tooltip("Deceleration used when pressing the opposite direction. 0 = instant reversal. Higher = faster, lower = smoother.")]
    public float turnaroundDeceleration = 0f;

    [Header("Jump")]
    [Tooltip("Jump apex height in meters. It is converted with the Rigidbody2D gravity.")]
    public float jumpHeight = 2f;

    [Tooltip("Maximum number of jumps allowed before touching the ground again. Set to 1 for single jump, 2 for double jump, 3 for triple jump, etc.")]
    public int maxJumpCount = 2;

    [Tooltip("Minimum time between jumps in seconds. 0 means no cooldown (can jump as fast as you press).")]
    public float jumpInterval = 0f;

    [Tooltip("Grace time in seconds after leaving the ground where you can still jump (coyote time).")]
    public float coyoteTime = 0.08f;

    [Tooltip("How long in seconds a jump press is remembered before touching the ground (jump buffer).")]
    public float jumpBufferTime = 0.08f;

    [Tooltip("If true, releasing the jump button early cuts upward velocity for a shorter hop.")]
    public bool variableJumpHeight = true;

    [Tooltip("How much of the upward velocity remains when you release the jump button early (0 to 1).")]
    [Range(0f, 1f)]
    public float jumpCutMultiplier = 0.5f;

    [Tooltip("Extra gravity multiplier while holding down in mid-air (fast fall). 1 = normal fall speed.")]
    public float fastFallMultiplier = 2.5f;

    [Header("Dash")]
    [Tooltip("Speed of the dash in meters per second.")]
    public float dashSpeed = 18f;

    [Tooltip("Duration of the dash in seconds.")]
    public float dashDuration = 0.25f;

    [Tooltip("Cooldown time between dashes in seconds.")]
    public float dashCooldown = 1.2f;

    [Tooltip("Allow dashing while airborne.")]
    public bool airDash = true;

    [Tooltip("If true, vertical velocity is preserved during the dash. If false, vertical velocity is zeroed.")]
    public bool preserveVerticalVelocity = true;

    [Header("Downslam")]
    [Tooltip("Downward speed of the downslam in meters per second.")]
    public float downslamSpeed = 30f;

    [Tooltip("Duration of the downslam in seconds.")]
    public float downslamDuration = 0.4f;

    [Tooltip("Cooldown time between downslam uses in seconds.")]
    public float downslamCooldown = 0.6f;

    [Tooltip("Minimum downward input value to trigger a downslam (0 to 1).")]
    public float downslamInputThreshold = 0.5f;

    [Tooltip("Fallback gravity used when Rigidbody2D Gravity Scale is 0.")]
    public float fallbackGravity = 9.81f;

    [Header("Ground Check")]
    [Tooltip("Optional check point at the feet. Leave empty to use the collider bottom center.")]
    public Transform groundCheck;

    [Tooltip("Radius of the ground check circle.")]
    public float groundCheckRadius = 0.15f;

    [Tooltip("Layers treated as ground.")]
    public LayerMask groundLayer = ~0;

    [Header("Visual")]
    [Tooltip("Flip the sprite horizontally to face the move direction.")]
    public bool flipSprite = true;

    [Header("Input")]
    [Tooltip("Input action for movement (Vector2). Assign from your Input Action asset.")]
    public InputActionReference moveAction;

    [Tooltip("Input action for jump (Button). Assign from your Input Action asset.")]
    public InputActionReference jumpAction;

    [Tooltip("Input action for dash (Button). Assign from your Input Action asset.")]
    public InputActionReference dashAction;

    private Rigidbody2D rb;
    private Collider2D bodyCollider;
    private SpriteRenderer spriteRenderer;
    private Vector2 moveInput;
    private bool jumpRequested;
    private float jumpBufferTimer;
    private int jumpCount;
    private float jumpCooldownTimer;
    private bool dashRequested;
    private float dashCooldownTimer;
    private float dashTimer;
    private bool isDashing;
    private bool downslamRequested;
    private float downslamCooldownTimer;
    private float downslamTimer;
    private bool isSlamming;
    private bool wasDownPressed;
    private float coyoteTimer;
    private bool jumpButtonHeld;
    private bool jumpCutRequested;
    private ContactFilter2D groundFilter;

    [Header("Attack")]
    [Tooltip("Optional reference to the M1 attack GameObject. Leave empty to auto-assign from the M1Attack component on this object.")]
    public GameObject m1attack;
    private readonly Collider2D[] groundHits = new Collider2D[8];

    public bool IsGrounded { get { return CheckGrounded(); } }

    /// <summary>True while a dash is currently active.</summary>
    public bool IsDashing { get { return isDashing; } }

    /// <summary>True while a downslam is currently active.</summary>
    public bool IsSlamming { get { return isSlamming; } }

    /// <summary>True when Ice Movement is ON and the player is coasting with no horizontal input.</summary>
    public bool IsSliding { get; private set; }

    /// <summary>True while Run Break is actively decelerating the player.</summary>
    public bool IsBraking { get; private set; }

    /// <summary>0 when braking starts, approaches 1 as the player comes to a stop. 0 when not braking.</summary>
    public float BrakeProgress { get; private set; }

    private float brakeStartSpeed;
    private bool brakeLocked; // stops Run Break restarting right after it was cancelled

    /// <summary>True while a movement key is held, or jump/dash was pressed this frame.</summary>
    public bool HasActionInput =>
        ReadMoveInput().sqrMagnitude > 0.0001f || ReadJumpPressed() || ReadDashPressed();

    /// <summary>Cancels Run Break and keeps it off until you move again or slow down.</summary>
    public void CancelBrake()
    {
        brakeLocked = true;
        StopBraking();
    }

    /// <summary>True while a dash is active and can be cancelled into an attack.</summary>
    public bool CanCancelDash { get { return isDashing; } }

    /// <summary>Ends the dash early so it can be cancelled into an attack or other action.</summary>
    public void CancelDash()
    {
        if (!isDashing) return;

        // Apply a small forward burst so the cancel is actually feelable
        float dir = spriteRenderer != null && spriteRenderer.flipX ? -1f : 1f;
        Velocity = new Vector2(dir * moveSpeed * 0.6f, Velocity.y);

        isDashing = false;
        dashTimer = 0f;
        dashCooldownTimer = dashCooldown;

        Debug.Log($"[PlayerMovement] Dash cancelled into attack. Facing: {(dir > 0 ? "Right" : "Left")}");
    }
    
    private void StopBraking()
    {
        if (!IsBraking && BrakeProgress == 0f) return;

        IsBraking = false;
        BrakeProgress = 0f;
        brakeStartSpeed = 0f;
    }

    private Vector2 Velocity
    {
        get
        {
#if UNITY_6000_0_OR_NEWER //wrote this to test on older version of ubnity and return to current one to test optimization
            return rb.linearVelocity;
#else
            return rb.velocity;
#endif
        }
        set
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = value;
#else
            rb.velocity = value;
#endif
        }
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        rb.freezeRotation = true;

        groundFilter = new ContactFilter2D { useTriggers = false };

        // Auto-assign m1attack if not set in Inspector
        if (m1attack == null)
        {
            M1Attack attack = GetComponent<M1Attack>();
            if (attack != null)
                m1attack = attack.gameObject;
        }
    }

    //these are to enable playermovement to work with the new input sysstem and to disable it when not needed
    private void OnEnable()
    {
        if (moveAction != null && moveAction.action != null) moveAction.action.Enable();
        if (jumpAction != null && jumpAction.action != null) jumpAction.action.Enable();
        if (dashAction != null && dashAction.action != null) dashAction.action.Enable();
    }

    private void OnDisable()
    {
        if (moveAction != null && moveAction.action != null) moveAction.action.Disable();
        if (jumpAction != null && jumpAction.action != null) jumpAction.action.Disable();
        if (dashAction != null && dashAction.action != null) dashAction.action.Disable();
    }

    //these are the main update and fixedupdate functions that handle player input and movementt
    private void Update()
    {
        moveInput = ReadMoveInput();

        bool jumpPressed = ReadJumpPressed();
        bool jumpHeld = ReadJumpHeld();

        if (jumpAction == null || jumpAction.action == null)
            Debug.LogWarning("[PlayerMovement] Jump Action is not assigned! Assign your jump Input Action in the Inspector (Player Movement 2D component → Input section).");

        if (jumpPressed)
        {
            jumpRequested = true;
            if (jumpBufferTime > 0f)
                jumpBufferTimer = jumpBufferTime;
        }

        // Variable jump height: flag that the player let go of jump while rising
        if (jumpButtonHeld && !jumpHeld)
            jumpCutRequested = true;

        jumpButtonHeld = jumpHeld;

        if (ReadDashPressed()) dashRequested = true;

        // Downslam input: S / Down key pressed while airborne (edge detection)
        bool downPressed = moveInput.y < -downslamInputThreshold;
        if (!wasDownPressed && downPressed && !IsGrounded)
        {
            downslamRequested = true;
        }
        wasDownPressed = downPressed;

        if (flipSprite && spriteRenderer != null && Mathf.Abs(moveInput.x) > 0.01f)
        {
            spriteRenderer.flipX = moveInput.x < 0f;
        }

        bool anyMoveInput = Mathf.Abs(moveInput.x) > 0.01f
                            || jumpPressed
                            || dashRequested
                            || downPressed;

        if (anyMoveInput)
        {
            StopBraking();
        }
    }

    private void FixedUpdate()
    {
        bool grounded = CheckGrounded();
        IsSliding = false;

        // Coyote time: still counts as "grounded" for a short while after walking off a ledge
        if (grounded)
        {
            coyoteTimer = coyoteTime;
            jumpCount = 0;
        }
        else if (coyoteTimer > 0f)
        {
            coyoteTimer -= Time.fixedDeltaTime;
        }

        // Jump buffer: remember a jump press for a few frames
        if (jumpBufferTimer > 0f)
            jumpBufferTimer -= Time.fixedDeltaTime;

        // Jump cooldown timer
        if (jumpCooldownTimer > 0f)
        {
            jumpCooldownTimer -= Time.fixedDeltaTime;
        }

        // Dash cooldown timer
        if (dashCooldownTimer > 0f)
        {
            dashCooldownTimer -= Time.fixedDeltaTime;
        }

        // Dash duration timer
        if (isDashing)
        {
            dashTimer -= Time.fixedDeltaTime;
            if (dashTimer <= 0f)
            {
                isDashing = false;
                dashCooldownTimer = dashCooldown;
            }
        }

        // Attempt to start a dash
        if (dashRequested && !isDashing && dashCooldownTimer <= 0f && (grounded || airDash))
        {
            StartDash();
        }
        dashRequested = false;

        // Downslam cooldown timer
        if (downslamCooldownTimer > 0f)
        {
            downslamCooldownTimer -= Time.fixedDeltaTime;
        }

        // Downslam duration timer
        if (isSlamming)
        {
            downslamTimer -= Time.fixedDeltaTime;
            if (downslamTimer <= 0f)
            {
                isSlamming = false;
                downslamCooldownTimer = downslamCooldown;
            }
        }

        // Attempt to start a downslam (mid-air only, not while dashing)
        if (downslamRequested && !isSlamming && !isDashing && downslamCooldownTimer <= 0f && !grounded)
        {
            isSlamming = true;
            downslamTimer = downslamDuration;
        }
        downslamRequested = false;

        // Apply downslam velocity (overrides normal movement)
        if (isSlamming)
        {
            // Keep horizontal momentum if holding left/right; otherwise go straight down
            float slamX = Mathf.Abs(moveInput.x) > 0.01f ? moveInput.x * moveSpeed : 0f;
            Velocity = new Vector2(slamX, -downslamSpeed);
        }

        // Run Break can never stay active while dashing, slamming, airborne, or on ice
        if (isDashing || isSlamming || !grounded || iceMovement)
            StopBraking();

        // Fast fall: hold down in mid-air to drop faster
        if (!grounded && !isDashing && !isSlamming && moveInput.y < -0.5f && Velocity.y < 0f)
        {
            float extraGravity = Physics2D.gravity.y * rb.gravityScale * (fastFallMultiplier - 1f) * Time.fixedDeltaTime;
            Velocity = new Vector2(Velocity.x, Velocity.y + extraGravity);
        }

        // Normal movement (disabled while dashing or slamming)
        if (!isDashing && !isSlamming && (grounded || airControl))
        {
            bool hasInput = Mathf.Abs(moveInput.x) > 0.01f;

            // Any movement key cancels Run Break immediately
            if (hasInput)
                StopBraking();

            if (!hasInput && iceMovement)
            {
                // Icy movement: preserve the current horizontal speed so the player keeps sliding/coasting.
                IsSliding = true;
            }
            else
            {
                IsSliding = false;

                float targetSpeed = hasInput ? moveInput.x * moveSpeed : 0f;
                float currentSpeed = Velocity.x;

                // Turnaround: input is opposite to the current movement direction
                bool reversing = hasInput
                                 && Mathf.Abs(currentSpeed) > 0.01f
                                 && Mathf.Sign(moveInput.x) != Mathf.Sign(currentSpeed);

                // Allow Run Break again once the player moves or has slowed down
                if (hasInput || Mathf.Abs(currentSpeed) <= runBreakSpeedThreshold)
                    brakeLocked = false;

                // Run Break starts only when letting go at high speed on the ground (small steps won't trigger it)
                if (!hasInput && useRunBreak && grounded && !IsBraking && !brakeLocked
                    && Mathf.Abs(currentSpeed) > runBreakSpeedThreshold)
                {
                    IsBraking = true;
                    brakeStartSpeed = Mathf.Abs(currentSpeed);
                    BrakeProgress = 0f;
                }

                float decelRate;
                if (hasInput)
                    decelRate = (reversing && snappyTurnaround) ? turnaroundDeceleration : acceleration;
                else if (IsBraking)
                    decelRate = runBreakDeceleration;
                else
                    decelRate = grounded ? groundFriction : airFriction;

                float newSpeed = decelRate <= 0f
                    ? targetSpeed
                    : Mathf.MoveTowards(currentSpeed, targetSpeed, decelRate * Time.fixedDeltaTime);
                Velocity = new Vector2(newSpeed, Velocity.y);

                // Braking lasts until the player has actually stopped
                if (IsBraking)
                {
                    if (Mathf.Abs(newSpeed) <= runBreakStopSpeed)
                        StopBraking();
                    else
                        BrakeProgress = Mathf.Clamp01(1f - Mathf.Abs(newSpeed) / Mathf.Max(0.01f, brakeStartSpeed));
                }
            }
        }

        // Jump (supports double/multi-jump via maxJumpCount, with jumpInterval cooldown)
        // canJump enforces the real limits: jumps remaining, cooldown expired, and not currently rising.
        bool canJump = jumpCount < maxJumpCount && jumpCooldownTimer <= 0f && Velocity.y <= 0.01f;

        // Allow jumping mid-air after walking off a ledge even if the player never pressed jump on the ground.
        // The first jump is available whenever jumps remain; further jumps (double/triple) work in mid-air too.
        // jumpCount resets to 0 when the player touches the ground (see above), so this cannot be abused
        // for infinite jumps. Coyote time remains as a grace buffer but is no longer a hard gate.
        bool jumpAllowed = true;

        if ((jumpRequested || jumpBufferTimer > 0f) && jumpAllowed && canJump)
        {
            Velocity = new Vector2(Velocity.x, GetJumpSpeed());
            jumpCount++;
            jumpCooldownTimer = jumpInterval;
            jumpBufferTimer = 0f;
        }

        jumpRequested = false;

        // Variable jump height: release jump early to cut the hop short
        if (jumpCutRequested && variableJumpHeight && Velocity.y > 0f)
        {
            Velocity = new Vector2(Velocity.x, Velocity.y * jumpCutMultiplier);
        }
        jumpCutRequested = false;
    }

    /// Dash in the current move direction (or facing direction if idle).
    private void StartDash()
    {
        isDashing = true;
        dashTimer = dashDuration;

        Vector2 dashDirection = moveInput;
        if (dashDirection.magnitude < 0.01f)
        {
            // No move input: dash in the direction the sprite is facing
            dashDirection = new Vector2(spriteRenderer != null && spriteRenderer.flipX ? -1f : 1f, 0f);
        }
        dashDirection.Normalize();

        float dashX = dashDirection.x * dashSpeed;
        float dashY = preserveVerticalVelocity ? Velocity.y : 0f;
        Velocity = new Vector2(dashX, dashY);
    }

    private float GetJumpSpeed()
    {
        float gravity = Mathf.Abs(Physics2D.gravity.y * rb.gravityScale);
        if (gravity < 0.01f) gravity = Mathf.Max(0.01f, fallbackGravity);
        return Mathf.Sqrt(2f * gravity * Mathf.Max(0.01f, jumpHeight));
    }

    private bool CheckGrounded()
    {
        groundFilter.SetLayerMask(groundLayer);

        int count = Physics2D.OverlapCircle(GetCheckPosition(), groundCheckRadius, groundFilter, groundHits);
        for (int i = 0; i < count; i++)
        {
            Collider2D hit = groundHits[i];
            if (hit == null || hit == bodyCollider) continue;
            return true;
        }

        return false;
    }

    private Vector2 GetCheckPosition()
    {
        if (groundCheck != null) return groundCheck.position;

        if (bodyCollider != null)
        {
            Bounds bounds = bodyCollider.bounds;
            return new Vector2(bounds.center.x, bounds.min.y + 0.02f);
        }

        return transform.position;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;

        Vector3 center;
        if (groundCheck != null)
        {
            center = groundCheck.position;
        }
        else
        {
            Collider2D col = GetComponent<Collider2D>();
            center = col != null
                ? new Vector3(col.bounds.center.x, col.bounds.min.y + 0.02f, 0f)
                : transform.position;
        }

        Gizmos.DrawWireSphere(center, groundCheckRadius);
    }

    private Vector2 ReadMoveInput()
    {
        if (moveAction == null || moveAction.action == null) return Vector2.zero;
        return moveAction.action.ReadValue<Vector2>();
    }

    private bool ReadJumpPressed()
    {
        if (jumpAction == null || jumpAction.action == null) return false;
        return jumpAction.action.WasPressedThisFrame();
    }

    private bool ReadDashPressed()
    {
        if (dashAction == null || dashAction.action == null) return false;
        return dashAction.action.WasPressedThisFrame();
    }

    private bool ReadJumpHeld()
    {
        return jumpAction != null && jumpAction.action != null && jumpAction.action.IsPressed();
    }

    void Start()
    {
        if (m1attack != null) m1attack.SetActive(true);
    }

    void update()
    {
        if (m1attack != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            m1attack.SetActive(true);
        }
    }
}