using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public class M1Attack : MonoBehaviour
{
    [Header("Input")]
    [Tooltip("Input action for the M1 attack (Button). Required — assign from your Input Action asset.")]
    public InputActionReference attackAction;

    [Header("Attack Settings")]
    [Tooltip("Damage dealt to enemies per hit.")]
    public int damage = 1;

    [Tooltip("Minimum time between attacks in seconds.")]
    public float attackCooldown = 0.5f;

    [Tooltip("How long the attack hitbox stays active after you press attack (in seconds). During this time, enemies touching the hitbox take damage.")]
    public float attackDuration = 0.3f;

    [Header("Hitbox")]
    [Tooltip("Origin of the attack hitbox. Defaults to this transform.")]
    public Transform hitboxOrigin;

    [Tooltip("Radius of the circular attack hitbox.")]
    public float hitboxRadius = 1.5f;

    [Tooltip("Local-space offset of the hitbox from the origin. Flips X with facing direction.")]
    public Vector2 hitboxOffset = new Vector2(1f, 0f);

    [Tooltip("Layers that can be hit by the attack.")]
    public LayerMask hitLayers = ~0;

    [Header("Enemy Targeting (Edit these to match your enemy)")]
    [Tooltip("Only damage objects with this tag. Leave empty to ignore tags.")]
    public string enemyTag = "";

    [Tooltip("Name of the enemy hitbox GameObject on the enemy (e.g. EnemyHitbox). Leave empty to use the hit collider directly.")]
    public string enemyHitboxName = "";

    [Tooltip("Name of the health component on the enemy (e.g. EnemyHealth). Damage is sent to this component by name, so it does not need to exist yet.")]
    public string healthComponentName = "EnemyHealth";

    [Tooltip("Message/method name invoked on the health component to apply damage (e.g. TakeDamage). Method should accept one int or float parameter.")]
    public string damageMessage = "TakeDamage";

    [Header("Debug")]
    [Tooltip("Draw the attack hitbox in the Scene view while editing.")]
    public bool showHitboxGizmo = true;

    [Tooltip("Show attack hitbox in Scene view during Play mode.")]
    public bool showHitboxInPlay = true;

    [Tooltip("Show the actual attack hitbox outline in Game view when you attack (debug).")]
    public bool showHitboxDebug = false;

    [Tooltip("Color of the debug hitbox visual.")]
    public Color hitboxDebugColor = new Color(1f, 0.5f, 0f, 0.8f);

    [Tooltip("Thickness of the debug hitbox outline lines.")]
    public float debugLineWidth = 0.05f;

    [Serializable]
    public class AttackEvent : UnityEngine.Events.UnityEvent { }

    [Tooltip("Invoked when an M1 attack starts. Hook up animations or sounds here.")]
    public AttackEvent onAttackStarted = new AttackEvent();

    private float attackTimer;
    private float attackActiveTimer; // counts down while attack hitbox is active
    private PlayerMovement2D movement;
    private bool facingRight = true;
    private SpriteRenderer spriteRenderer;
    private readonly Collider2D[] overlapResults = new Collider2D[16];
    private readonly HashSet<Transform> damagedRoots = new HashSet<Transform>(); // enemies damaged in current attack
    private Vector3 hitboxOriginOffset; // stored offset from player to hitboxOrigin (swordhitbox)
    private Collider2D hitboxCollider;  // the actual Collider2D on swordhitbox
    private GameObject debugHitboxVisual; // persistent debug visual in Game view
    private LineRenderer debugLineRenderer;
    private enum DebugColliderType { Circle, Box, Polygon }
    private DebugColliderType debugColliderType; // type of collider to outline

    public bool CanAttack => attackTimer <= 0f;

    private void Awake()
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (hitboxOrigin == null) hitboxOrigin = transform;

        // Store the initial offset from this transform to hitboxOrigin (swordhitbox)
        // so it can flip it correctly when the player changes direction.
        if (hitboxOrigin != null)
        {
            hitboxOriginOffset = hitboxOrigin.position - transform.position;
            hitboxCollider = hitboxOrigin.GetComponent<Collider2D>();
        }

        // Detect collider type for debug outline
        if (hitboxCollider != null)
        {
            debugColliderType = hitboxCollider.GetType() == typeof(CircleCollider2D) 
                ? DebugColliderType.Circle 
                : hitboxCollider.GetType() == typeof(BoxCollider2D) 
                    ? DebugColliderType.Box 
                    : DebugColliderType.Polygon;
        }

        movement = GetComponent<PlayerMovement2D>();
        if (movement == null)
            Debug.LogWarning("[M1Attack] No PlayerMovement2D found on this GameObject. Dash cancel will not work. Make sure both scripts are on the same object.");
    }

    private void OnEnable()
    {
        if (attackAction != null && attackAction.action != null)
            attackAction.action.Enable();
    }

    private void OnDisable()
    {
        if (attackAction != null && attackAction.action != null)
            attackAction.action.Disable();

        DestroyDebugHitboxVisual();
    }

    private void OnDestroy()
    {
        DestroyDebugHitboxVisual();
    }

    private void Update()
    {
        if (attackTimer > 0f)
            attackTimer -= Time.deltaTime;

        // Attack active timer: keeps the hitbox damaging for attackDuration seconds
        if (attackActiveTimer > 0f)
        {
            attackActiveTimer -= Time.deltaTime;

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
            CheckAttackHits(hitCenter);
        }

        UpdateFacing();

        if (ReadAttackPressed() && CanAttack && attackActiveTimer <= 0f)
        {
            PerformAttack();
        }
    }

    private bool ReadAttackPressed()
    {
        if (attackAction != null && attackAction.action != null)
            return attackAction.action.WasPressedThisFrame();
        return false;
    }

    private void UpdateFacing()
    {
        if (spriteRenderer != null)
            facingRight = !spriteRenderer.flipX;
    }

    private void PerformAttack()
    {
        // Attacking cancels the brake animation
        if (TryGetComponent(out PlayerAnimation playerAnimation))
            playerAnimation.CancelBrakeAnimation();

        // Cancel dash into attack (keeps combat snappy)
        if (movement != null && movement.CanCancelDash)
            movement.CancelDash();

        attackTimer = attackCooldown;
        attackActiveTimer = attackDuration;
        damagedRoots.Clear();
        onAttackStarted.Invoke();

        // Read flipX directly from the sprite so facing is always current
        // (not a stale cached value from a previous frame).
        bool isFacingRight = spriteRenderer != null ? !spriteRenderer.flipX : facingRight;
        float dir = isFacingRight ? 1f : -1f;

        // Calculate origin: use hitboxOrigin (your swordhitbox) position flipped by facing direction.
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

        // Spawn temporary debug hitbox outline when attacking.
        // It stays visible exactly as long as the hitbox is damaging (attackDuration).
        if (showHitboxDebug && hitboxCollider != null)
        {
            StartCoroutine(ShowDebugHitboxTemporary(hitCenter, attackDuration));
        }

        // Check for enemies immediately on attack
        CheckAttackHits(hitCenter);
    }
    
    /// Checks for enemies at the given hitbox center and applies damage to any not yet damaged in this attack.
    /// Called once when attack starts, then every frame while attackActiveTimer > 0.
    private void CheckAttackHits(Vector2 hitCenter)
    {
        // Use the actual Collider2D on swordhitbox (hitboxOrigin) as the hitbox
        float hitRadius = hitboxCollider != null
            ? Mathf.Max(hitboxCollider.bounds.size.x, hitboxCollider.bounds.size.y) * 0.5f
            : hitboxRadius;

        var filter = new ContactFilter2D { layerMask = hitLayers, useTriggers = false };
        int count = Physics2D.OverlapCircle(hitCenter, hitRadius, filter, overlapResults);

        for (int i = 0; i < count; i++)
        {
            Collider2D hit = overlapResults[i];
            if (hit == null) continue;

            if (!string.IsNullOrEmpty(enemyTag) && !hit.CompareTag(enemyTag))
                continue;

            Transform target = hit.transform;

            if (!string.IsNullOrEmpty(enemyHitboxName))
            {
                Transform hitbox = FindNamedTransform(hit.transform, enemyHitboxName);
                if (hitbox == null) continue;
                target = hitbox.root != null ? hitbox.root : hitbox;
            }
            else
            {
                target = hit.transform.root != null ? hit.transform.root : hit.transform;
            }

            if (target == null || damagedRoots.Contains(target)) continue;
            damagedRoots.Add(target);

            ApplyDamage(target.gameObject, damage);
        }
    }

    private void CreateDebugHitboxVisual()
    {
        debugHitboxVisual = new GameObject("DebugHitboxVisual");
        debugHitboxVisual.transform.SetParent(transform);
        debugHitboxVisual.hideFlags = HideFlags.None;

        debugLineRenderer = debugHitboxVisual.AddComponent<LineRenderer>();
        debugLineRenderer.startWidth = debugLineWidth;
        debugLineRenderer.endWidth = debugLineWidth;
        debugLineRenderer.useWorldSpace = false;
        debugLineRenderer.loop = true;
        debugLineRenderer.startColor = hitboxDebugColor;
        debugLineRenderer.endColor = hitboxDebugColor;
        debugLineRenderer.material = new Material(Shader.Find("Sprites/Default"));

        // Set point count based on collider type
        if (debugColliderType == DebugColliderType.Box)
        {
            debugLineRenderer.positionCount = 5; // 4 corners + close loop
        }
        else
        {
            debugLineRenderer.positionCount = 33; // circle segments
        }
    }

    private void DestroyDebugHitboxVisual()
    {
        if (debugHitboxVisual != null)
        {
            Destroy(debugHitboxVisual);
            debugHitboxVisual = null;
            debugLineRenderer = null;
        }
    }

    private System.Collections.IEnumerator ShowDebugHitboxTemporary(Vector2 center, float duration)
    {
        GameObject go = new GameObject("DebugHitboxTemporary");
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

        // Set point count based on collider type
        if (debugColliderType == DebugColliderType.Box)
        {
            lr.positionCount = 5; // 4 corners + close loop
        }
        else
        {
            lr.positionCount = 33; // circle segments
        }

        // Draw outline based on actual collider type
        if (debugColliderType == DebugColliderType.Circle)
        {
            CircleCollider2D circle = (CircleCollider2D)hitboxCollider;
            float radius = circle.radius;
            Vector2 offset = circle.offset;
            offset.x *= dir; // flip offset X with facing direction

            for (int i = 0; i < 33; i++)
            {
                float angle = i * Mathf.PI * 2f / 32f;
                lr.SetPosition(i, new Vector3(offset.x + Mathf.Cos(angle) * radius, offset.y + Mathf.Sin(angle) * radius, 0f));
            }
        }
        else if (debugColliderType == DebugColliderType.Box)
        {
            BoxCollider2D box = (BoxCollider2D)hitboxCollider;
            Vector2 size = box.size;
            Vector2 offset = box.offset;
            offset.x *= dir; // flip offset X with facing direction

            float halfW = size.x * 0.5f;
            float halfH = size.y * 0.5f;

            // Draw rectangle outline (4 corners, close loop)
            Vector3[] corners = new Vector3[5]
            {
                new Vector3(offset.x - halfW, offset.y - halfH, 0f),
                new Vector3(offset.x + halfW, offset.y - halfH, 0f),
                new Vector3(offset.x + halfW, offset.y + halfH, 0f),
                new Vector3(offset.x - halfW, offset.y + halfH, 0f),
                new Vector3(offset.x - halfW, offset.y - halfH, 0f)
            };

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

            for (int i = 0; i < 5; i++)
            {
                lr.SetPosition(i, corners[i]);
            }
        }

        Destroy(go, duration);
        yield return null;
    }

    private Transform FindNamedTransform(Transform root, string name)
    {
        if (root.name == name) return root;
        foreach (Transform child in root)
        {
            Transform found = FindNamedTransform(child, name);
            if (found != null) return found;
        }
        return null;
    }

    private void ApplyDamage(GameObject target, int damageAmount)
    {
        if (target == null) return;

        if (!string.IsNullOrEmpty(healthComponentName))
        {
            Component[] components = target.GetComponentsInChildren<Component>(true);
            foreach (Component comp in components)
            {
                if (comp == null) continue;
                if (comp.GetType().Name != healthComponentName) continue;

                // Find a public instance method with the damageMessage name and exactly one parameter
                MethodInfo method = null;
                foreach (MethodInfo m in comp.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase))
                {
                    if (string.Equals(m.Name, damageMessage, StringComparison.OrdinalIgnoreCase))
                    {
                        ParameterInfo[] parameters = m.GetParameters();
                        if (parameters.Length == 1)
                        {
                            method = m;
                            break;
                        }
                    }
                }

                if (method != null)
                {
                    ParameterInfo[] parameters = method.GetParameters();
                    object value = parameters[0].ParameterType == typeof(float)
                        ? (object)(float)damageAmount
                        : (object)damageAmount;
                    method.Invoke(comp, new object[] { value });
                    return; // damaged via named component
                }
            }
        }

        target.SendMessage(damageMessage, damageAmount, SendMessageOptions.DontRequireReceiver);
    }

    private void OnDrawGizmosSelected()
    {
        if (!showHitboxGizmo) return;

        DrawAttackHitbox();
    }

    private void OnDrawGizmos()
    {
        if (!Application.isPlaying || !showHitboxInPlay) return;

        DrawAttackHitbox();
    }

    private void DrawAttackHitbox()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.7f);

        SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
        bool faceRight = sr == null || !sr.flipX;
        float dir = faceRight ? 1f : -1f;

        // Calculate origin the same way as PerformAttack so the gizmo matches the actual hitbox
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