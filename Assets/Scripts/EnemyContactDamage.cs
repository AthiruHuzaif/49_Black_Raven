using UnityEngine;

/// Put this on the enemy's root object. The player is damaged when touching
/// the Collider2D on this enemy's own child object named "hitboxName".
public class EnemyContactDamage : MonoBehaviour
{
    [Tooltip("How many hits the player loses when touching this enemy.")]
    [Min(1)] public int damage = 1;

    [Tooltip("Name of the empty child object that holds the damage Collider2D.")]
    public string hitboxName = "ContactHitbox";

    private Collider2D hitbox;
    private readonly Collider2D[] results = new Collider2D[8];

    private void Awake()
    {
        // Searches only this enemy's children, so every copy gets its own hitbox
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            if (child != transform && child.name == hitboxName)
            {
                hitbox = child.GetComponent<Collider2D>();
                break;
            }
        }

        if (hitbox == null)
            Debug.LogWarning($"[EnemyContactDamage] {name} needs a child named \"{hitboxName}\" with a Collider2D.", this);
    }

    private void FixedUpdate()
    {
        if (hitbox == null || !hitbox.isActiveAndEnabled) return;

        // Ignore triggers so the player's sword hitbox doesn't count as the player
        ContactFilter2D filter = new ContactFilter2D { useTriggers = false };
#if UNITY_2023_1_OR_NEWER
        int count = hitbox.Overlap(filter, results);
#else
        int count = hitbox.OverlapCollider(filter, results);
#endif

        for (int i = 0; i < count; i++)
        {
            PlayerHealth health = results[i].GetComponentInParent<PlayerHealth>();
            if (health != null)
            {
                health.TakeHit(damage);
                return;
            }
        }
    }

    // Shows the damage area in red in the Scene view while playing
    private void OnDrawGizmos()
    {
        if (hitbox == null) return;

        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(hitbox.bounds.center, hitbox.bounds.size);
    }
}