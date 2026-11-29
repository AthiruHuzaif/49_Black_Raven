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
    [Tooltip("Draw the attack hitbox in the Scene view.")]
    public bool showHitboxGizmo = true;

    [Serializable]
    public class AttackEvent : UnityEngine.Events.UnityEvent { }

    [Tooltip("Invoked when an M1 attack starts. Hook up animations or sounds here.")]
    public AttackEvent onAttackStarted = new AttackEvent();

    private float attackTimer;
    private bool facingRight = true;
    private SpriteRenderer spriteRenderer;
    private readonly Collider2D[] overlapResults = new Collider2D[16];

    public bool CanAttack => attackTimer <= 0f;

    private void Awake()
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (hitboxOrigin == null) hitboxOrigin = transform;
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
    }

    private void Update()
    {
        if (attackTimer > 0f)
            attackTimer -= Time.deltaTime;

        if (ReadAttackPressed() && CanAttack)
        {
            PerformAttack();
        }

        UpdateFacing();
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
        attackTimer = attackCooldown;
        onAttackStarted.Invoke();

        Vector2 origin = hitboxOrigin.position;
        Vector2 offset = hitboxOffset;
        if (!facingRight)
            offset.x = -Mathf.Abs(offset.x);
        else
            offset.x = Mathf.Abs(offset.x);

        Vector2 hitCenter = origin + offset;

        int count = Physics2D.OverlapCircleNonAlloc(hitCenter, hitboxRadius, overlapResults, hitLayers);
        HashSet<Transform> damagedRoots = new HashSet<Transform>();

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

        Transform origin = hitboxOrigin != null ? hitboxOrigin : transform;
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.7f);

        Vector2 offset = hitboxOffset;
        SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
        bool faceRight = sr == null || !sr.flipX;
        if (!faceRight) offset.x = -Mathf.Abs(offset.x);
        else offset.x = Mathf.Abs(offset.x);

        Gizmos.DrawWireSphere((Vector2)origin.position + offset, hitboxRadius);
    }
}


