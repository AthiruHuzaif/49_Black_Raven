using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyKnockback : MonoBehaviour
{
    [Header("Knockback Settings")]
    [SerializeField] private float knockbackForce = 10f;
    [SerializeField] private float upwardLift = 2.5f;   // Slight hop so ground friction doesn't eat the push
    [SerializeField] private float knockbackDuration = 0.2f;

    private Rigidbody2D rb;
    private Coroutine knockbackCoroutine;

    // Check this in your enemy movement/patrol script!
    public bool IsKnockedBack { get; private set; }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    /// <summary>
    /// Call this from your player attack / hitbox script when the enemy takes damage.
    /// </summary>
    /// <param name="attackerPosition">World position of the player or projectile</param>
    /// <param name="forceMultiplier">Optional multiplier for heavy attacks (default 1f)</param>
    public void ApplyKnockback(Vector2 attackerPosition, float forceMultiplier = 1f)
    {
        if (knockbackCoroutine != null)
        {
            StopCoroutine(knockbackCoroutine);
        }

        knockbackCoroutine = StartCoroutine(KnockbackRoutine(attackerPosition, forceMultiplier));
    }

    private IEnumerator KnockbackRoutine(Vector2 attackerPosition, float forceMultiplier)
    {
        IsKnockedBack = true;

        // 1. Determine horizontal direction away from the attacker (-1 or +1)
        float directionX = Mathf.Sign(transform.position.x - attackerPosition.x);
        if (directionX == 0f) directionX = 1f;

        // 2. Clear existing velocity so the knockback feels crisp and consistent
        rb.linearVelocity = Vector2.zero; // Use rb.velocity if on Unity 2022 or older

        // 3. Apply impulse force with a small upward hop
        Vector2 force = new Vector2(directionX * knockbackForce * forceMultiplier, upwardLift);
        rb.AddForce(force, ForceMode2D.Impulse);

        // 4. Wait for the stun duration before returning control to enemy AI
        yield return new WaitForSeconds(knockbackDuration);

        // 5. Optional: damp residual slide before resuming patrol
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        IsKnockedBack = false;
        knockbackCoroutine = null;
    }
}