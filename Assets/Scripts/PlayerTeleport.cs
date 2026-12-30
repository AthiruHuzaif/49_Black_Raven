using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerTeleport : MonoBehaviour
{
    // Delay between teleports (editable in the Inspector)
    [SerializeField] private float teleportCooldown = 0.5f;

    private GameObject currentTeleporter;
    private float nextTeleportTime; // Earliest Time.time when teleporting is allowed again

    void Update()
    {
        // Only teleport when X is pressed this frame, inside a teleporter, and cooldown has finished
        if (Keyboard.current.xKey.wasPressedThisFrame && currentTeleporter != null && Time.time >= nextTeleportTime)
        {
            transform.position = currentTeleporter.GetComponent<Teleporter>().GetDestination().position;
            nextTeleportTime = Time.time + teleportCooldown; // Start cooldown timer
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Teleporter"))
        {
            currentTeleporter = collision.gameObject; // Track the teleporter the player stepped into
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        // Clear reference only if leaving the active teleporter
        if (collision.CompareTag("Teleporter") && collision.gameObject == currentTeleporter)
        {
            currentTeleporter = null;
        }
    }
}