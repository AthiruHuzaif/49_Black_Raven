using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public class SkillAttacks : MonoBehaviour
{
    [Header("Input")]
    [Tooltip("Input action for the skill (Button). Required — assign from your Input Action asset.")]
    public InputActionReference skillAction;

    [Tooltip("Input action for movement (Vector2). Used to pick the skill variant (Neutral / Forward / Up / Down).")]
    public InputActionReference moveAction;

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

    [Tooltip("Radius of the skill hitbox.")]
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

    [Header("Skill Variants")]
    [Tooltip("Per-variant settings. Each variant can have its own damage, hitbox offset/radius, debug color, duration, and cooldown. Leave duration/cooldown at 0 to use the global defaults above.")]
    public SkillVariantSettings neutralSettings = new SkillVariantSettings
    {
        variant = SkillVariant.Neutral,
        damage = 2,
        offset = new Vector2(1.5f, 0f),
        radius = 0f,
        debugColor = new Color(0.2f, 0.6f, 1f, 0.8f),
        duration = 0f,
        cooldown = 0f
    };

    public SkillVariantSettings forwardSettings = new SkillVariantSettings
    {
        variant = SkillVariant.Forward,
        damage = 3,
        offset = new Vector2(2.5f, 0f),
        radius = 0f,
        debugColor = new Color(1f, 0.4f, 0.2f, 0.8f),
        duration = 0f,
        cooldown = 0f
    };

    public SkillVariantSettings upSettings = new SkillVariantSettings
    {
        variant = SkillVariant.Up,
        damage = 2,
        offset = new Vector2(0f, 2f),
        radius = 0f,
        debugColor = new Color(0.4f, 1f, 0.4f, 0.8f),
        duration = 0f,
        cooldown = 0f
    };

    public SkillVariantSettings downSettings = new SkillVariantSettings
    {
        variant = SkillVariant.Down,
        damage = 4,
        offset = new Vector2(0f, -2f),
        radius = 0f,
        debugColor = new Color(1f, 0.2f, 1f, 0.8f),
        duration = 0f,
        cooldown = 0f
    };

    public SkillVariantSettings midAirUpSettings = new SkillVariantSettings
    {
        variant = SkillVariant.MidAirUp,
        damage = 3,
        offset = new Vector2(0f, 2.5f),
        radius = 0f,
        debugColor = new Color(0.4f, 0.8f, 1f, 0.8f),
        duration = 0f,
        cooldown = 0f
    };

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

    public enum SkillVariant
    {
        Neutral,
        Forward,
        Up,
        Down,
        MidAirUp
    }

    /// Per-variant skill settings. Each variant can have its own damage, offset, radius,
    /// debug color, duration, and cooldown. Set duration/cooldown to 0 to fall back to
    /// the global values at the top of this component.
    [Serializable]
    public class SkillVariantSettings
    {
        [Tooltip("Which variant this block configures.")]
        public SkillVariant variant;

        [Tooltip("Damage dealt when this variant hits.")]
        public int damage = 2;

        [Tooltip("Hitbox offset from the player. Flips X with facing direction. Only used if no Hitbox Transform is assigned below.")]
        public Vector2 offset = Vector2.zero;

        [Tooltip("Optional hitbox transform for this variant. If assigned, damage and debug use this transform's position and collider instead of the offset calculation.")]
        public Transform hitbox;

        [Tooltip("Hitbox radius. 0 means use the collider bounds or global hitboxRadius above.")]
        public float radius = 0f;

        [Tooltip("Debug outline color for this variant.")]
        public Color debugColor = new Color(0.2f, 0.6f, 1f, 0.8f);

        [Tooltip("How long the hitbox stays active. 0 means use the global skillDuration.")]
        public float duration = 0f;

        [Tooltip("Cooldown after using this variant. 0 means use the global skillCooldown.")]
        public float cooldown = 0f;
    }

    private float skillTimer;
    private float skillActiveTimer; // counts down while skill hitbox is active
    private SpriteRenderer spriteRenderer;
    private bool facingRight = true;
    private readonly Collider2D[] overlapResults = new Collider2D[16];
    private readonly HashSet<Transform> damagedRoots = new HashSet<Transform>(); // enemies damaged in current skill use
    private Vector3 hitboxOriginOffset; // stored offset from player to hitboxOrigin
    private Collider2D hitboxCollider; // the actual Collider2D on hitboxOrigin
    private SkillVariant currentVariant = SkillVariant.Neutral; // variant selected when skill was pressed
    private readonly Dictionary<SkillVariant, Vector2> variantHitboxBaseOffsets = new(); // base world offset from player to each variant's assigned hitbox (facing right)
    private PlayerMovement2D movement; // reference to check if player is grounded

    // Tracks directional input history so the last-pressed direction takes priority
    private Vector2 prevMoveInput;
    private SkillVariant lastPressedVariant = SkillVariant.Neutral;

    public bool CanSkill => skillTimer <= 0f;
    public SkillVariant CurrentVariant => currentVariant;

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

        // Store the base world offset from player to each variant's assigned hitbox.
        // Captured while facing right so we can flip X by facing direction at runtime.
        foreach (var s in new[] { neutralSettings, forwardSettings, upSettings, downSettings, midAirUpSettings })
        {
            if (s.hitbox != null)
            {
                Collider2D col = s.hitbox.GetComponent<Collider2D>();
                Vector2 baseCenter = col != null ? col.bounds.center : s.hitbox.position;
                variantHitboxBaseOffsets[s.variant] = baseCenter - (Vector2)transform.position;
            }
        }

        // Cache PlayerMovement2D to check if player is grounded (for MidAirUp variant)
        movement = GetComponent<PlayerMovement2D>();
        if (movement == null)
        {
            Debug.LogWarning("[SkillAttacks] No PlayerMovement2D found on this GameObject. MidAirUp variant will not work — add PlayerMovement2D to the same object.");
        }
    }

    private void OnEnable()
    {
        if (skillAction != null && skillAction.action != null)
            skillAction.action.Enable();

        if (moveAction != null && moveAction.action != null)
            moveAction.action.Enable();
    }

    private void OnDisable()
    {
        if (skillAction != null && skillAction.action != null)
            skillAction.action.Disable();

        if (moveAction != null && moveAction.action != null)
            moveAction.action.Disable();

        prevMoveInput = Vector2.zero;
        lastPressedVariant = SkillVariant.Neutral;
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

            Vector2 hitCenter = GetVariantHitCenter(currentVariant, dir);

            // Keep checking for enemies while the hitbox is active
            CheckSkillHits(hitCenter, currentVariant);
        }

        UpdateFacing();
        TrackLastDirectionalInput();

        if (ReadSkillPressed() && CanSkill && skillActiveTimer <= 0f)
        {
            currentVariant = DetermineVariant();
            PerformSkill(currentVariant);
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

    /// Monitors movement input every frame so whichever direction (Up, Down, or Forward)
    /// was pressed most recently takes priority, falling back to any still-held direction if released.
    private void TrackLastDirectionalInput()
    {
        Vector2 move = Vector2.zero;
        if (moveAction != null && moveAction.action != null)
            move = moveAction.action.ReadValue<Vector2>();

        const float threshold = 0.1f;

        bool upNow = move.y > threshold;
        bool downNow = move.y < -threshold;
        bool forwardNow = Mathf.Abs(move.x) > threshold;

        bool upPrev = prevMoveInput.y > threshold;
        bool downPrev = prevMoveInput.y < -threshold;
        bool forwardPrev = Mathf.Abs(prevMoveInput.x) > threshold;

        // Detect newly pressed directions this frame to change priority. x.x
        if (upNow && !upPrev)
            lastPressedVariant = SkillVariant.Up;
        else if (downNow && !downPrev)
            lastPressedVariant = SkillVariant.Down;
        else if (forwardNow && !forwardPrev)
            lastPressedVariant = SkillVariant.Forward;

        // If the most recently pressed direction was released while another is still held, fall back to the held oneee. proud of this one cuase it was lwk confusing
        if (lastPressedVariant == SkillVariant.Up && !upNow)
            lastPressedVariant = forwardNow ? SkillVariant.Forward : (downNow ? SkillVariant.Down : SkillVariant.Neutral);
        else if (lastPressedVariant == SkillVariant.Down && !downNow)
            lastPressedVariant = forwardNow ? SkillVariant.Forward : (upNow ? SkillVariant.Up : SkillVariant.Neutral);
        else if (lastPressedVariant == SkillVariant.Forward && !forwardNow)
            lastPressedVariant = upNow ? SkillVariant.Up : (downNow ? SkillVariant.Down : SkillVariant.Neutral);

        prevMoveInput = move;
    }

    /// Returns the most recently pressed active directional variant.
    /// If the player is midair and pressed Up, returns MidAirUp instead.
    private SkillVariant DetermineVariant()
    {
        SkillVariant variant = lastPressedVariant;

        // Midair Up: if not grounded and the pressed variant is Up, use MidAirUp
        if (variant == SkillVariant.Up && movement != null && !movement.IsGrounded)
        {
            return SkillVariant.MidAirUp;
        }

        return variant;
    }

    private Vector2 GetOrigin(float dir)
    {
        if (hitboxOrigin != null)
        {
            // Apply the stored offset in the facing direction
            return new Vector2(
                transform.position.x + (Mathf.Abs(hitboxOriginOffset.x) * dir),
                transform.position.y + hitboxOriginOffset.y
            );
        }
        return transform.position;
    }

    /// Returns the settings block for the given variant.
    private SkillVariantSettings GetVariantSettings(SkillVariant variant)
    {
        return variant switch
        {
            SkillVariant.Forward => forwardSettings,
            SkillVariant.Up => upSettings,
            SkillVariant.Down => downSettings,
            SkillVariant.MidAirUp => midAirUpSettings,
            _ => neutralSettings
        };
    }

    private Vector2 GetVariantOffset(SkillVariant variant, float dir)
    {
        SkillVariantSettings s = GetVariantSettings(variant);
        Vector2 offset = s.offset == Vector2.zero ? hitboxOffset : s.offset;

        if (offset.x != 0f)
            offset.x = Mathf.Abs(offset.x) * dir;

        return offset;
    }

    /// Returns the world-space center of this variant's hitbox.
    /// If a hitbox Transform is assigned, uses its stored base offset flipped by facing
    /// direction (so damage and debug always match exactly). Otherwise computes origin + offset.
    private Vector2 GetVariantHitCenter(SkillVariant variant, float dir)
    {
        SkillVariantSettings s = GetVariantSettings(variant);

        if (s.hitbox != null)
        {
            // Flip the stored base offset X by facing direction, same as M1Attack does
            if (variantHitboxBaseOffsets.TryGetValue(variant, out Vector2 baseOffset))
            {
                baseOffset.x = Mathf.Abs(baseOffset.x) * dir;
                return (Vector2)transform.position + baseOffset;
            }
            return s.hitbox.position;
        }

        Vector2 origin = GetOrigin(dir);
        Vector2 offset = GetVariantOffset(variant, dir);
        return origin + offset;
    }

    private Vector2 GetVariantSize(SkillVariant variant)
    {
        SkillVariantSettings s = GetVariantSettings(variant);

        // If a hitbox transform is assigned, use its collider bounds size
        if (s.hitbox != null)
        {
            Collider2D col = s.hitbox.GetComponent<Collider2D>();
            if (col != null)
                return col.bounds.size;
            return Vector2.one;
        }

        // No hitbox assigned: use the variant's radius as a square size, or fall back to global hitboxRadius
        float size = s.radius > 0f ? s.radius * 2f : hitboxRadius * 2f;
        return new Vector2(size, size);
    }

    private int GetVariantDamage(SkillVariant variant)
    {
        SkillVariantSettings s = GetVariantSettings(variant);
        return s.damage;
    }

    private float GetVariantDuration(SkillVariant variant)
    {
        SkillVariantSettings s = GetVariantSettings(variant);
        return s.duration > 0f ? s.duration : skillDuration;
    }

    private float GetVariantCooldown(SkillVariant variant)
    {
        SkillVariantSettings s = GetVariantSettings(variant);
        return s.cooldown > 0f ? s.cooldown : skillCooldown;
    }

    private Color GetVariantDebugColor(SkillVariant variant)
    {
        SkillVariantSettings s = GetVariantSettings(variant);
        return s.debugColor;
    }

    private void PerformSkill(SkillVariant variant)
    {
        // Using a skill cancels the brake animation
        if (TryGetComponent(out PlayerAnimation playerAnimation))
            playerAnimation.CancelBrakeAnimation();

        skillTimer = GetVariantCooldown(variant);
        skillActiveTimer = GetVariantDuration(variant);
        damagedRoots.Clear();

        // Read flipX directly from the sprite so facing is always current
        // (not a stale cached value from a previous frame).
        bool isFacingRight = spriteRenderer != null ? !spriteRenderer.flipX : facingRight;
        float dir = isFacingRight ? 1f : -1f;

        Vector2 hitCenter = GetVariantHitCenter(variant, dir);

        Color debugColor = GetVariantDebugColor(variant);
        SkillVariantSettings s = GetVariantSettings(variant);
        Transform hitbox = s.hitbox;
        Vector2 hitSize = GetVariantSize(variant);

        if (showHitboxDebug)
        {
            StartCoroutine(ShowDebugHitboxTemporary(hitCenter, skillActiveTimer, debugColor, hitbox, hitSize));
        }

        // Check for enemies immediately on skill use
        CheckSkillHits(hitCenter, variant);
    }

    /// Checks for enemies at the given hitbox center and applies damage to any not yet damaged in this skill use.
    /// Uses the actual assigned hitbox collider bounds (OverlapBox). Called once when skill starts,
    /// then every frame while skillActiveTimer > 0.
    private void CheckSkillHits(Vector2 hitCenter, SkillVariant variant)
    {
        SkillVariantSettings s = GetVariantSettings(variant);

        // Use the modern OverlapBox API (OverlapCircleNonAlloc is obsolete)
        var filter = new ContactFilter2D { layerMask = hitLayers, useTriggers = false };
        int count;

        if (s.hitbox != null)
        {
            Collider2D col = s.hitbox.GetComponent<Collider2D>();
            if (col != null)
            {
                // Damage uses the actual box collider bounds at the flipped center
                count = Physics2D.OverlapBox(hitCenter, col.bounds.size, 0f, filter, overlapResults);
            }
            else
            {
                count = 0;
            }
        }
        else
        {
            // No hitbox assigned: use variant size as a box
            Vector2 size = GetVariantSize(variant);
            count = Physics2D.OverlapBox(hitCenter, size, 0f, filter, overlapResults);
        }

        for (int i = 0; i < count; i++)
        {
            Collider2D hit = overlapResults[i];
            if (hit == null) continue;

            if (!string.IsNullOrEmpty(enemyTag) && !hit.CompareTag(enemyTag))
                continue;

            Transform target = hit.transform.root != null ? hit.transform.root : hit.transform;

            if (target == null || damagedRoots.Contains(target)) continue;
            damagedRoots.Add(target);

            ApplyDamage(target.gameObject, GetVariantDamage(variant));
        }
    }

    private void ApplyDamage(GameObject target, int damageAmount)
    {
        if (target == null) return;

        target.SendMessage(damageMessage, damageAmount, SendMessageOptions.DontRequireReceiver);
    }

    private System.Collections.IEnumerator ShowDebugHitboxTemporary(Vector2 center, float duration, Color debugColor, Transform hitbox, Vector2 size)
    {
        GameObject go = new GameObject("DebugSkillHitbox");
        go.transform.position = center;

        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.startWidth = debugLineWidth;
        lr.endWidth = debugLineWidth;
        lr.useWorldSpace = false;
        lr.loop = true;
        lr.startColor = debugColor;
        lr.endColor = debugColor;
        lr.material = new Material(Shader.Find("Sprites/Default"));

        if (hitbox != null)
        {
            Collider2D col = hitbox.GetComponent<Collider2D>();
            if (col != null)
            {
                // Draw the actual box collider bounds at local origin (center is already the damage center)
                Vector3 boundsSize = col.bounds.size;

                float halfW = boundsSize.x * 0.5f;
                float halfH = boundsSize.y * 0.5f;

                Vector3[] corners = new Vector3[5]
                {
                    new Vector3(-halfW, -halfH, 0f),
                    new Vector3(halfW, -halfH, 0f),
                    new Vector3(halfW, halfH, 0f),
                    new Vector3(-halfW, halfH, 0f),
                    new Vector3(-halfW, -halfH, 0f)
                };

                lr.positionCount = 5;
                for (int i = 0; i < 5; i++)
                {
                    lr.SetPosition(i, corners[i]);
                }
            }
        }
        else
        {
            // No assigned hitbox: draw a box using the variant size
            float halfW = size.x * 0.5f;
            float halfH = size.y * 0.5f;

            Vector3[] corners = new Vector3[5]
            {
                new Vector3(-halfW, -halfH, 0f),
                new Vector3(halfW, -halfH, 0f),
                new Vector3(halfW, halfH, 0f),
                new Vector3(-halfW, halfH, 0f),
                new Vector3(-halfW, -halfH, 0f)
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
        SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
        bool faceRight = sr == null || !sr.flipX;
        float dir = faceRight ? 1f : -1f;

        SkillVariantSettings s = GetVariantSettings(currentVariant);

        // Per-variant center and size — same values used for damage, so gizmo always matches
        Vector2 center = GetVariantHitCenter(currentVariant, dir);
        Vector2 size = GetVariantSize(currentVariant);
        Color debugColor = GetVariantDebugColor(currentVariant);

        Gizmos.color = debugColor;

        // If a hitbox transform is assigned, draw its actual collider bounds
        if (s.hitbox != null)
        {
            Collider2D col = s.hitbox.GetComponent<Collider2D>();
            if (col != null)
            {
                Gizmos.DrawWireCube(center, col.bounds.size);
            }
            return;
        }

        // No hitbox assigned: draw a box using the variant size
        Gizmos.DrawWireCube(center, size);
    }
}