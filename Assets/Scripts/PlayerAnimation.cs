using UnityEngine;

/// Drives the player's Animator based on movement state.
/// When the player is not moving
/// the "is Moving" animator parameter is set to false so the Idle animation plays
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(Rigidbody2D))]
[DisallowMultipleComponent]
public class PlayerAnimation : MonoBehaviour
{
    [Header("Animation")]
    [Tooltip(
        "Name of the Animator bool parameter that toggles between Idle and Move " +
        "Make sure this parameter exists in your Animator Controller (default: \"isMoving\").")]
    public string isMovingParameter = "isMoving";

    [Tooltip(
        "Minimum horizontal speed (meters per second) required to count as \"moving\". " +
        "Below this value the Idle animation plays.")]
    [Min(0f)]
    public float moveThreshold = 0.05f;

    [Tooltip("Name of the bool parameter for run break animation.")]
    public string isBrakingParameter = "isBraking";

    [Header("Brake Cancel (must match the state names in Animator)")]
    public string brakeStateName = "Brake";
    public string moveStateName = "Move";
    public string idleStateName = "Idle";

    private Animator animator;
    private Rigidbody2D rb;
    private PlayerMovement2D movement;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        movement = GetComponent<PlayerMovement2D>();

        if (animator == null)
            Debug.LogWarning("[PlayerAnimation] No Animator component found on this GameObject. " +
                             "Add an Animator with an Animator Controller.");
        if (rb == null)
            Debug.LogWarning("[PlayerAnimation] No Rigidbody2D component found on this GameObject.");
        if (movement == null)
            Debug.LogWarning("[PlayerAnimation] No PlayerMovement2D component found on this GameObject. " +
                             "Run Break animation will not work.");
    }

    private void Start()
    {
        if (animator == null) return;

        foreach (string stateName in new[] { brakeStateName, moveStateName, idleStateName })
        {
            if (!animator.HasState(0, Animator.StringToHash(stateName)))
                Debug.LogWarning($"[PlayerAnimation] No state named \"{stateName}\" on the base layer. " +
                                 "Fix the name in the Inspector or brake cancel will not work.");
        }
    }

    /// <summary>Leaves the brake animation immediately, if it is playing.</summary>
    public void CancelBrakeAnimation()
    {
        if (animator == null || movement == null) return;

        bool inBrake = animator.GetCurrentAnimatorStateInfo(0).IsName(brakeStateName)
            || (animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).IsName(brakeStateName));

        if (!inBrake && !movement.IsBraking) return;

        movement.CancelBrake();
        animator.SetBool(isBrakingParameter, false);

        bool holdingSide = movement.moveAction != null
            && Mathf.Abs(movement.moveAction.action.ReadValue<Vector2>().x) > 0.01f;
        animator.Play(holdingSide ? moveStateName : idleStateName, 0, 0f);
    }

    // Update is called once per frame
    private void Update()
    {
        UpdateAnimation();

        if (movement != null && movement.HasActionInput)
            CancelBrakeAnimation();
    }

    private void UpdateAnimation()
    {
        if (animator == null || rb == null) return;

        // Read horizontal velocity only. We ignore vertical velocity so that
        // jumping or falling does not trigger the "moving" animation.
#if UNITY_6000_0_OR_NEWER
        float horizontalSpeed = Mathf.Abs(rb.linearVelocity.x);
#else
        float horizontalSpeed = Mathf.Abs(rb.velocity.x);
#endif

        bool isMoving = horizontalSpeed > moveThreshold;

        // Only write when the value changes to avoid unnecessary Animator overhead.
        if (animator.GetBool(isMovingParameter) != isMoving)
            animator.SetBool(isMovingParameter, isMoving);

        // Run Break animation parameter
        if (movement != null && animator != null)
        {
            bool isBraking = movement.IsBraking;
            if (animator.GetBool(isBrakingParameter) != isBraking)
                animator.SetBool(isBrakingParameter, isBraking);
        }
    }
}