using System.Collections;
using UnityEngine;

/// Hit-based health: each attacker decides how many points its hit removes.
[DisallowMultipleComponent]
public class PlayerHealth : MonoBehaviour
{
    [Header("Hits")]
    [Min(1)] public int maxHits = 3;

    [Tooltip("Seconds of invincibility after being hit.")]
    public float invincibleTime = 1f;

    [Tooltip("Ignore hits while dashing.")]
    public bool invincibleWhileDashing = true;

    public int CurrentHits { get; private set; }
    public bool IsDead => CurrentHits <= 0;

    private PlayerMovement2D movement;
    private SpriteRenderer spriteRenderer;
    private Rigidbody2D rb;
    private bool isInvincible;

    private void Awake()
    {
        movement = GetComponent<PlayerMovement2D>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();

        // Keeps contact damage working while the player stands still
        if (rb != null) rb.sleepMode = RigidbodySleepMode2D.NeverSleep;

        CurrentHits = maxHits;
    }

    // Not named TakeDamage on purpose: your own attacks send "TakeDamage"
    public void TakeHit(int damage = 1)
    {
        if (damage <= 0 || IsDead || isInvincible) return;
        if (invincibleWhileDashing && movement != null && movement.IsDashing) return;

        CurrentHits = Mathf.Max(CurrentHits - damage, 0);
        Debug.Log($"You take {damage} damage");

        if (IsDead) Die();
        else StartCoroutine(Invincibility());
    }

    public void Heal(int amount = 1)
    {
        if (IsDead) return;

        CurrentHits = Mathf.Min(CurrentHits + amount, maxHits);
    }

    private IEnumerator Invincibility()
    {
        isInvincible = true;

        for (float t = 0f; t < invincibleTime; t += 0.1f)
        {
            if (spriteRenderer != null) spriteRenderer.enabled = !spriteRenderer.enabled;
            yield return new WaitForSeconds(0.1f);
        }

        if (spriteRenderer != null) spriteRenderer.enabled = true;
        isInvincible = false;
    }

    private void Die()
    {
        // Stop the player from moving or attacking
        if (movement != null) movement.enabled = false;
        if (TryGetComponent(out M1Attack m1)) m1.enabled = false;
        if (TryGetComponent(out SkillAttacks skills)) skills.enabled = false;
#if UNITY_6000_0_OR_NEWER
        if (rb != null) rb.linearVelocity = Vector2.zero;
#else
        if (rb != null) rb.velocity = Vector2.zero;
#endif
        Debug.Log("You died");
    }
}