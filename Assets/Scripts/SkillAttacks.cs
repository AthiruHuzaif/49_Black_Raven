using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public class SkillAttacks : MonoBehaviour
{
    [Header("Input")]
    [Tooltip("Input action for the skill (Button). Required — assign from your Input Action asset.")]
    public InputActionReference skillAction;

    [Header("Skill Settings")]
    [Tooltip("Damage dealt to enemies when the skill hits.")]
    public int skillDamage = 2;

    [Tooltip("Minimum time between skill uses in seconds.")]
    public float skillCooldown = 2f;

    [Tooltip("How long the skill hitbox stays active after you press the skill button (in seconds). During this time, enemies touching the hitbox take damage.")]
    public float skillDuration = 0.3f;

    [Header("Hitbox")]
    [Tooltip("Origin of the skill hitbox. Defaults to this transform.")]
    public Transform hitboxOrigin;

    [Tooltip("Radius of the circular skill hitbox.")]
    public float hitboxRadius = 2f;

    [Tooltip("Local-space offset of the hitbox from the origin. Flips X with facing direction.")]
    public Vector2 hitboxOffset = new Vector2(1.5f, 0f);

    [Tooltip("Layers that can be hit by the skill.")]
    public LayerMask hitLayers = ~0;

    [Header("Enemy Targeting")]
    [Tooltip("Only damage objects with this tag. Leave empty to ignore tags.")]
    public string enemyTag = "";

    [Tooltip("Method name used to apply damage (e.g. TakeDamage). Sent via SendMessage.")]
    public string damageMessage = "TakeDamage";

    [Header("Debug")]
    [Tooltip("Draw the skill hitbox in the Scene view while editing.")]
    public bool showHitboxGizmo = true;

    [Tooltip("Show skill hitbox in Scene view during Play mode.")]
    public bool showHitboxInPlay = true;

    [Tooltip("Show the skill hitbox outline in Game view when you attack (debug).")]
    public bool showHitboxDebug = false;

    [Tooltip("Color of the debug hitbox visual.")]
    public Color hitboxDebugColor = new Color(0.2f, 0.6f, 1f, 0.8f);

    [Tooltip("Thickness of the debug hitbox outline lines.")]
    public float debugLineWidth = 0.05f;

    private float skillTimer;
    private float skillActiveTimer; // counts down while skill hitbox is active
    private SpriteRenderer spriteRenderer;
    private bool facingRight = true;
    private readonly Collider2D[] overlapResults = new Collider2D[16];
    private readonly HashSet<Transform> damagedRoots = new HashSet<Transform>(); // enemies damaged in current skill use
    private Vector3 hitboxOriginOffset; // stored offset from player to hitboxOrigin
    private Collider2D hitboxCollider; // the actual Collider2D on hitboxOrigin

    public bool CanSkill => skillTimer <= 0f;

    private void Awake()
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (hitboxOrigin == null) hitboxOrigin = transform;

        // Store the initial offset from this transform to hitboxOrigin
        // so it can flip correctly when the player changes direction.
        if (hitboxOrigin != null)
        {
            hitboxOriginOffset = hitboxOrigin.position - transform.position;
            hitboxCollider = hitboxOrigin.GetComponent<Collider2D>();
        }
    }

    private void OnEnable()
    {
        if (skillAction != null && skillAction.action != null)
            skillAction.action.Enable();
    }

    private void OnDisable()
    {
        if (skillAction != null && skillAction.action != null)
            skillAction.action.Disable();
    }

    private void Update()
    {
        if (skillTimer > 0f)
            skillTimer -= Time.deltaTime;

        // Skill active timer: keeps the hitbox damaging for skillDuration seconds
        if (skillActiveTimer > 0f)
        {
            skillActiveTimer -= Time.deltaTime;

            // Recalculate hitbox position each frame so it follows the player while active
            bool isFacingRight = spriteRenderer != null ? !spriteRenderer.flipX : facingRight;
            float dir = isFacingRight ? 1f : -1f;

            Vector2 origin;
            if (hitboxOrigin != null)
            {
                origin = new Vector2(
                    transform.position.x + (Mathf.Abs(hitboxOriginOffset.x) * dir),
                    transform.position.y + hitboxOriginOffset.y
                );
            }
            else
            {
                origin = transform.position;
            }

            Vector2 offset = hitboxOffset;
            if (offset.x != 0f)
            {
                offset.x = Mathf.Abs(offset.x) * dir;
            }

            Vector2 hitCenter = origin + offset;

            // Keep checking for enemies while the hitbox is active
            CheckSkillHits(hitCenter);
        }

        UpdateFacing();

        if (ReadSkillPressed() && CanSkill && skillActiveTimer <= 0f)
        {
            PerformSkill();
        }
    }

    private bool ReadSkillPressed()
    {
        if (skillAction != null && skillAction.action != null)
            return skillAction.action.WasPressedThisFrame();
        return false;
    }

    private void UpdateFacing()
    {
        if (spriteRenderer != null)
            facingRight = !spriteRenderer.flipX;
    }

    private void PerformSkill()
    {
        skillTimer = skillCooldown;
        skillActiveTimer = skillDuration;
        damagedRoots.Clear();

        // Read flipX directly from the sprite so facing is always current
        // (not a stale cached value from a previous frame).
        bool isFacingRight = spriteRenderer != null ? !spriteRenderer.flipX : facingRight;
        float dir = isFacingRight ? 1f : -1f;

        // Calculate origin: use hitboxOrigin position flipped by facing direction.
        // flipX on the sprite doesn't move child objects, so we manually flip the stored offset.
        Vector2 origin;
        if (hitboxOrigin != null)
        {
            // Apply the stored offset in the facing direction
            origin = new Vector2(
                transform.position.x + (Mathf.Abs(hitboxOriginOffset.x) * dir),
                transform.position.y + hitboxOriginOffset.y
            );
        }
        else
        {
            origin = transform.position;
        }

        // Apply additional hitboxOffset in the facing direction
        Vector2 offset = hitboxOffset;
        if (offset.x != 0f)
        {
            offset.x = Mathf.Abs(offset.x) * dir;
        }

        Vector2 hitCenter = origin + offset;

        if (showHitboxDebug && hitboxCollider != null)
        {
            StartCoroutine(ShowDebugHitboxTemporary(hitCenter, skillDuration));
        }

        // Check for enemies immediately on skill use
        CheckSkillHits(hitCenter);
    }

    /// <summary>
    /// Checks for enemies at the given hitbox center and applies damage to any not yet damaged in this skill use.
    /// Called once when skill starts, then every frame while skillActiveTimer > 0.
    /// </summary>
    private void CheckSkillHits(Vector2 hitCenter)
    {
        // Use the actual Collider2D on hitboxOrigin as the hitbox
        float hitRadius = hitboxCollider != null
            ? Mathf.Max(hitboxCollider.bounds.size.x, hitboxCollider.bounds.size.y) * 0.5f
            : hitboxRadius;

        int count = Physics2D.OverlapCircleNonAlloc(hitCenter, hitRadius, overlapResults, hitLayers);

        for (int i = 0; i < count; i++)
        {
            Collider2D hit = overlapResults[i];
            if (hit == null) continue;

            if (!string.IsNullOrEmpty(enemyTag) && !hit.CompareTag(enemyTag))
                continue;

            Transform target = hit.transform.root != null ? hit.transform.root : hit.transform;

            if (target == null || damagedRoots.Contains(target)) continue;
            damagedRoots.Add(target);

            ApplyDamage(target.gameObject, skillDamage);
        }
    }

    private void ApplyDamage(GameObject target, int damageAmount)
    {
        if (target == null) return;

        target.SendMessage(damageMessage, damageAmount, SendMessageOptions.DontRequireReceiver);
    }

    private System.Collections.IEnumerator ShowDebugHitboxTemporary(Vector2 center, float duration)
    {
        GameObject go = new GameObject("DebugSkillHitbox");
        go.transform.position = center;

        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.startWidth = debugLineWidth;
        lr.endWidth = debugLineWidth;
        lr.useWorldSpace = false;
        lr.loop = true;
        lr.startColor = hitboxDebugColor;
        lr.endColor = hitboxDebugColor;
        lr.material = new Material(Shader.Find("Sprites/Default"));

        bool isFacingRight = spriteRenderer != null ? !spriteRenderer.flipX : facingRight;
        float dir = isFacingRight ? 1f : -1f;

        if (hitboxCollider is CircleCollider2D circle)
        {
            // Use bounds (world space) so debug always matches damage check radius
            Bounds b = hitboxCollider.bounds;
            float debugRadius = Mathf.Max(b.size.x, b.size.y) * 0.5f;
            Vector2 localCenter = (Vector2)b.center - center;
            localCenter.x *= dir; // flip offset X with facing direction

            lr.positionCount = 33;
            for (int i = 0; i < 33; i++)
            {
                float angle = i * Mathf.PI * 2f / 32f;
                lr.SetPosition(i, new Vector3(localCenter.x + Mathf.Cos(angle) * debugRadius, localCenter.y + Mathf.Sin(angle) * debugRadius, 0f));
            }
        }
        else if (hitboxCollider is BoxCollider2D box)
        {
            // Use bounds (world space) so debug always matches damage check size
            Bounds b = hitboxCollider.bounds;
            float halfW = b.size.x * 0.5f;
            float halfH = b.size.y * 0.5f;
            Vector2 localCenter = (Vector2)b.center - center;
            localCenter.x *= dir; // flip offset X with facing direction

            // Draw rectangle outline (4 corners, close loop)
            Vector3[] corners = new Vector3[5]
            {
                new Vector3(localCenter.x - halfW, localCenter.y - halfH, 0f),
                new Vector3(localCenter.x + halfW, localCenter.y - halfH, 0f),
                new Vector3(localCenter.x + halfW, localCenter.y + halfH, 0f),
                new Vector3(localCenter.x - halfW, localCenter.y + halfH, 0f),
                new Vector3(localCenter.x - halfW, localCenter.y - halfH, 0f)
            };

            lr.positionCount = 5;
            for (int i = 0; i < 5; i++)
            {
                lr.SetPosition(i, corners[i]);
            }
        }
        else
        {
            // Fallback: draw bounds rectangle
            Bounds b = hitboxCollider.bounds;
            Vector2 c = b.center;
            c.x = transform.position.x + (Mathf.Abs(c.x - transform.position.x) * dir);
            Vector2 size = b.size;

            float halfW = size.x * 0.5f;
            float halfH = size.y * 0.5f;

            Vector3[] corners = new Vector3[5]
            {
                new Vector3(c.x - halfW, c.y - halfH, 0f),
                new Vector3(c.x + halfW, c.y - halfH, 0f),
                new Vector3(c.x + halfW, c.y + halfH, 0f),
                new Vector3(c.x - halfW, c.y + halfH, 0f),
                new Vector3(c.x - halfW, c.y - halfH, 0f)
            };

            lr.positionCount = 5;
            for (int i = 0; i < 5; i++)
            {
                lr.SetPosition(i, corners[i]);
            }
        }

        Destroy(go, duration);
        yield return null;
    }

    private void OnDrawGizmosSelected()
    {
        if (!showHitboxGizmo) return;

        DrawSkillHitbox();
    }

    private void OnDrawGizmos()
    {
        if (!Application.isPlaying || !showHitboxInPlay) return;

        DrawSkillHitbox();
    }

    private void DrawSkillHitbox()
    {
        Gizmos.color = hitboxDebugColor;

        SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
        bool faceRight = sr == null || !sr.flipX;
        float dir = faceRight ? 1f : -1f;

        // Calculate origin the same way as PerformSkill so the gizmo matches the actual hitbox
        Vector2 origin;
        if (hitboxOrigin != null)
        {
            origin = new Vector2(
                transform.position.x + (Mathf.Abs(hitboxOriginOffset.x) * dir),
                transform.position.y + hitboxOriginOffset.y
            );
        }
        else
        {
            origin = transform.position;
        }

        Vector2 offset = hitboxOffset;
        if (offset.x != 0f)
        {
            offset.x = Mathf.Abs(offset.x) * dir;
        }

        // Draw the single forward hitbox (matches the direction the player faces)
        Gizmos.DrawWireSphere(origin + offset, hitboxRadius);
    }
}
