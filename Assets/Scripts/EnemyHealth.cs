using UnityEngine;

/// <summary>
/// Example enemy health component.
/// 
/// This matches the M1Attack defaults:
///   healthComponentName = "EnemyHealth"
///   damageMessage       = "TakeDamage"
///
/// Drop this on your enemy prefab (or whatever you name the enemy) and tag it
/// "Enemy". Add a child GameObject named "EnemyHitbox" with a Collider2D and
/// set M1Attack's "Enemy Hitbox Name" to "EnemyHitbox".
/// </summary>
public class EnemyHealth : MonoBehaviour
{
    [Header("Health")]
    [Tooltip("Current health of the enemy.")]
    public int currentHp = 3;

    [Tooltip("Maximum health of the enemy.")]
    public int maxHp = 3;

    [Header("Death")]
    [Tooltip("Prefab to instantiate when the enemy dies.")]
    public GameObject deathEffect;

    [Tooltip("Destroy the GameObject after this many seconds on death. 0 or less destroys immediately.")]
    public float destroyDelay = 0f;

    /// <summary>True while the enemy has health remaining.</summary>
    public bool IsAlive => currentHp > 0;

    private void Reset()
    {
        if (currentHp <= 0) currentHp = maxHp;
    }

    /// <summary>Called by M1Attack (default method name "TakeDamage").</summary>
    public void TakeDamage(int amount)
    {
        if (!IsAlive) return;

        currentHp -= amount;
        Debug.Log($"{gameObject.name} took {amount} damage. HP: {currentHp}");

        if (currentHp <= 0)
        {
            Die();
        }
    }

    /// <summary>Optional overload for float damage (M1Attack reflection supports this).</summary>
    public void TakeDamage(float amount)
    {
        TakeDamage(Mathf.RoundToInt(amount));
    }

    private void Die()
    {
        if (deathEffect != null)
            Instantiate(deathEffect, transform.position, Quaternion.identity);

        if (destroyDelay > 0f)
            Destroy(gameObject, destroyDelay);
        else
            Destroy(gameObject);
    }
}