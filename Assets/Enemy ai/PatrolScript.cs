using UnityEngine;

public class PatrolScript : MonoBehaviour
{
    public float speed = 4f; // Movement speed in units per second
    public Transform[] points; // Waypoints the enemy patrols between (needs at least 2 points)
    public bool invertFlip = false; // Check in Inspector if sprite faces left by default

    private int i = 0; // Current target waypoint index
    private SpriteRenderer spriteRenderer;

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        // Stop safely if no waypoints were assigned in the Inspector
        if (points == null || points.Length == 0 || points[i] == null)
        {
            return;
        }

        // Switch to the next waypoint once within 0.25 units of the current one
        if (Vector2.Distance(transform.position, points[i].position) < 0.25f)
        {
            i++;
            if (i >= points.Length)
            {
                i = 0; // Loop back to the first point
            }
        }

        // Move toward the current waypoint at a steady frame-rate-independent speed
        transform.position = Vector2.MoveTowards(transform.position, points[i].position, speed * Time.deltaTime);

        // Flip sprite horizontally toward the target waypoint
        if (spriteRenderer != null)
        {
            bool movingRight = (points[i].position.x - transform.position.x) > 0f;
            spriteRenderer.flipX = invertFlip ? !movingRight : movingRight;
        }
    }
}