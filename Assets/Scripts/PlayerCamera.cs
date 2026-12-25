using UnityEngine;

[RequireComponent(typeof(Camera))]
[DisallowMultipleComponent]
public class PlayerCamera : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("The Transform the camera should follow. Leave empty to auto-find a GameObject tagged \"Player\".")]
    public Transform target;

    [Header("Follow Axes")]
    [Tooltip("Follow the target on the X axis.")]
    public bool followX = true;

    [Tooltip("Follow the target on the Y axis.")]
    public bool followY = true;

    [Header("Smoothing")]
    [Tooltip("How quickly the camera catches up. Higher = snappier, lower = more lag. Set to 0 for instant snap.")]
    [Range(0f, 50f)]
    public float smoothSpeed = 8f;

    [Header("Offset")]
    [Tooltip("Extra world-space offset from the target.")]
    public Vector2 offset;

    [Header("Pixel Snap")]
    [Tooltip("When ON, rounds the camera position to whole pixels each frame. Stops sub-pixel jitter/shaking in 2D pixel-art games.")]
    public bool pixelSnap = true;

    // Runtime state
    private Vector3 smoothVelocity = Vector3.zero;

    private void Start()
    {
        AutoAssignTarget();
        InitializePosition();
    }

    /// <summary>Changes who the camera follows at runtime.</summary>
    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }

    private void AutoAssignTarget()
    {
        if (target != null) return;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            target = player.transform;
        }
        else
        {
            Debug.LogWarning("[PlayerCamera] No target assigned and no GameObject with the tag \"Player\" was found in the scene.");
        }
    }

    private void InitializePosition()
    {
        if (target == null) return;

        Vector3 pos = transform.position;
        if (followX) pos.x = target.position.x + offset.x;
        if (followY) pos.y = target.position.y + offset.y;
        transform.position = pos;
    }

    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 desiredPosition = transform.position;

        if (followX)
            desiredPosition.x = target.position.x + offset.x;

        if (followY)
            desiredPosition.y = target.position.y + offset.y;

        if (smoothSpeed <= 0f)
        {
            transform.position = desiredPosition;
        }
        else
        {
            float smoothTime = 1f / smoothSpeed;
            Vector3 smoothed = Vector3.SmoothDamp(transform.position, desiredPosition, ref smoothVelocity, smoothTime);
            transform.position = smoothed;
        }

        // Pixel snap: round to whole pixels to stop sub-pixel jitter/shake
        if (pixelSnap)
        {
            Vector3 pos = transform.position;
            pos.x = Mathf.Round(pos.x);
            pos.y = Mathf.Round(pos.y);
            transform.position = pos;
        }
    }


}
