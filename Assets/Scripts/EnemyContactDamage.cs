using UnityEngine;

/// Put this on an enemy: touching it damages the player.
public class EnemyContactDamage : MonoBehaviour
{
    [Tooltip("How many hits the player loses when touching this enemy.")]
    [Min(1)] public int damage = 1;

    private void OnCollisionStay2D(Collision2D collision) => Hit(collision.collider);
    private void OnTriggerStay2D(Collider2D other) => Hit(other);

    private void Hit(Collider2D other)
    {
        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
        if (health != null) health.TakeHit(damage);
    }
}