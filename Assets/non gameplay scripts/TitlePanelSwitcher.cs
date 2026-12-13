using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class TitlePanelSwitcher : MonoBehaviour
{
    [Serializable]
    public class CanvVariantEntry
    {
        public string variantId;
        public RectTransform rectTransform;
        [Tooltip("Optional. If left empty, the script will try GetComponent<CanvasGroup>() on rectTransform.")]
        public CanvasGroup canvasGroup;
        public bool startVisible = false;

        [Tooltip("Optional buttons that bring THIS variant into view.")]
        public List<Button> openButtons = new List<Button>();

        [NonSerialized] public Coroutine slideRoutine;
        [NonSerialized] public Coroutine fadeRoutine;
    }

    [Serializable]
    public class VariantTriggerBinding
    {
        [Tooltip("Any button (plug) that activates the target variant (socket).")]
        public Button triggerButton;
        [Tooltip("Target variantId (socket) to show when clicked.")]
        public string targetVariantId;
    }

    [Header("1. Canv Variants (All Panels & Their Open Buttons)")]
    [SerializeField] private List<CanvVariantEntry> variants = new List<CanvVariantEntry>();

    [Header("2. Multi-Plug -> Single-Socket Trigger Bindings")]
    [Tooltip("Map multiple buttons (e.g., inv, invR, or multiple return buttons) to any target variantId.")]
    [SerializeField] private List<VariantTriggerBinding> triggerBindings = new List<VariantTriggerBinding>();

    [Header("Default Variant")]
    [SerializeField] private string defaultVariantId = "canvback";

    [Header("X Coordinates & Alpha")]
    [Tooltip("Resting X coordinate when visible on screen (e.g. 0)")]
    [SerializeField] private float visiblePosX = 0f;
    [Tooltip("Off-screen left X coordinate when hidden (e.g. -1920)")]
    [SerializeField] private float leftHidePosX = -1920f;
    [SerializeField, Range(0f, 1f)] private float visibleAlpha = 1f;
    [SerializeField, Range(0f, 1f)] private float hiddenAlpha = 0f;

    [Header("Transition Timing")]
    [SerializeField] private float slideDuration = 0.45f;
    [SerializeField] private float fadeDuration = 0.25f;
    [Tooltip("If true, hiding active panels finishes sliding out before bringing the target panel in.")]
    [SerializeField] private bool hideBeforeShow = false;

    private Coroutine activeTransitionRoutine;
    private readonly List<(Button button, UnityEngine.Events.UnityAction action)> registeredListeners =
        new List<(Button, UnityEngine.Events.UnityAction)>();

    private void Awake()
    {
        EnsureCanvasGroups();
        RegisterAllButtonListeners();
        InitializeVariantsState();
    }

    private void OnDestroy()
    {
        ClearAllButtonListeners();
    }

    private void EnsureCanvasGroups()
    {
        foreach (CanvVariantEntry entry in variants)
        {
            if (entry == null || entry.rectTransform == null) continue;
            if (entry.canvasGroup == null)
                entry.canvasGroup = entry.rectTransform.GetComponent<CanvasGroup>();
        }
    }

    private void RegisterAllButtonListeners()
    {
        ClearAllButtonListeners();

        // 1) Buttons merged directly inside each CanvVariantEntry
        foreach (CanvVariantEntry entry in variants)
        {
            if (entry == null || string.IsNullOrWhiteSpace(entry.variantId) || entry.openButtons == null)
                continue;

            string socketId = entry.variantId;
            foreach (Button btn in entry.openButtons)
            {
                if (btn == null) continue;
                UnityEngine.Events.UnityAction handler = () => ShowVariant(socketId);
                btn.onClick.AddListener(handler);
                registeredListeners.Add((btn, handler));
            }
        }

        // 2) Extra multi-plug -> socket bindings (multiple buttons pointing to the same variantId)
        foreach (VariantTriggerBinding binding in triggerBindings)
        {
            if (binding == null || binding.triggerButton == null || string.IsNullOrWhiteSpace(binding.targetVariantId))
                continue;

            string socketId = binding.targetVariantId;
            UnityEngine.Events.UnityAction handler = () => ShowVariant(socketId);
            binding.triggerButton.onClick.AddListener(handler);
            registeredListeners.Add((binding.triggerButton, handler));
        }
    }

    private void ClearAllButtonListeners()
    {
        foreach (var item in registeredListeners)
        {
            if (item.button != null && item.action != null)
                item.button.onClick.RemoveListener(item.action);
        }
        registeredListeners.Clear();
    }

    /// <summary>
    /// Only the default/startVisible variant starts at visiblePosX & visibleAlpha.
    /// Every other variant starts at leftHidePosX & hiddenAlpha.
    /// </summary>
    public void InitializeVariantsState()
    {
        bool anyExplicitVisible = HasAnyExplicitStartVisible();

        foreach (CanvVariantEntry entry in variants)
        {
            if (entry == null || entry.rectTransform == null) continue;

            bool isInitialVisible = entry.startVisible ||
                (!anyExplicitVisible &&
                 !string.IsNullOrEmpty(defaultVariantId) &&
                 string.Equals(entry.variantId, defaultVariantId, StringComparison.OrdinalIgnoreCase));

            if (isInitialVisible)
                SetImmediateState(entry, visiblePosX, visibleAlpha, interactable: true);
            else
                SetImmediateState(entry, leftHidePosX, hiddenAlpha, interactable: false);
        }
    }

    private bool HasAnyExplicitStartVisible()
    {
        foreach (CanvVariantEntry entry in variants)
        {
            if (entry != null && entry.startVisible)
                return true;
        }
        return false;
    }

    /// <summary>
    /// Add or update a Canv variant dynamically (for extra menus or future updates).
    /// </summary>
    public CanvVariantEntry AddCanvVariant(
        string variantId,
        RectTransform rectTransform,
        CanvasGroup canvasGroup = null,
        bool startVisible = false,
        IEnumerable<Button> openButtons = null)
    {
        if (string.IsNullOrWhiteSpace(variantId) || rectTransform == null)
            return null;

        if (canvasGroup == null)
            canvasGroup = rectTransform.GetComponent<CanvasGroup>();

        CanvVariantEntry existing = FindVariant(variantId);
        if (existing != null)
        {
            existing.rectTransform = rectTransform;
            existing.canvasGroup = canvasGroup;
            existing.startVisible = startVisible;
            if (openButtons != null)
                existing.openButtons = new List<Button>(openButtons);

            RegisterAllButtonListeners();
            ApplyInitialStateToSingle(existing);
            return existing;
        }

        CanvVariantEntry created = new CanvVariantEntry
        {
            variantId = variantId,
            rectTransform = rectTransform,
            canvasGroup = canvasGroup,
            startVisible = startVisible,
            openButtons = openButtons != null ? new List<Button>(openButtons) : new List<Button>()
        };

        variants.Add(created);
        RegisterAllButtonListeners();
        ApplyInitialStateToSingle(created);
        return created;
    }

    /// <summary>
    /// Plug any additional button into any target variantId socket at runtime.
    /// </summary>
    public void AddTriggerBinding(Button triggerButton, string targetVariantId)
    {
        if (triggerButton == null || string.IsNullOrWhiteSpace(targetVariantId))
            return;

        triggerBindings.Add(new VariantTriggerBinding
        {
            triggerButton = triggerButton,
            targetVariantId = targetVariantId
        });

        string socketId = targetVariantId;
        UnityEngine.Events.UnityAction handler = () => ShowVariant(socketId);
        triggerButton.onClick.AddListener(handler);
        registeredListeners.Add((triggerButton, handler));
    }

    private void ApplyInitialStateToSingle(CanvVariantEntry entry)
    {
        if (entry.startVisible)
            SetImmediateState(entry, visiblePosX, visibleAlpha, interactable: true);
        else
            SetImmediateState(entry, leftHidePosX, hiddenAlpha, interactable: false);
    }

    /// <summary>
    /// Brings targetVariantId to visiblePosX (visibleAlpha) and sends every other variant
    /// to leftHidePosX (hiddenAlpha). Safe to spam or call mid-transition.
    /// </summary>
    public void ShowVariant(string targetVariantId)
    {
        if (string.IsNullOrWhiteSpace(targetVariantId)) return;

        if (activeTransitionRoutine != null)
            StopCoroutine(activeTransitionRoutine);

        activeTransitionRoutine = StartCoroutine(ShowVariantRoutine(targetVariantId));
    }

    private IEnumerator ShowVariantRoutine(string targetVariantId)
    {
        CanvVariantEntry targetEntry = FindVariant(targetVariantId);
        if (targetEntry == null || targetEntry.rectTransform == null)
            yield break;

        List<Coroutine> runningJobs = new List<Coroutine>();

        // Hide every other variant to leftHidePosX & hiddenAlpha
        foreach (CanvVariantEntry entry in variants)
        {
            if (entry == null || entry.rectTransform == null || entry == targetEntry)
                continue;

            SetInteractable(entry, false);
            runningJobs.Add(StartCoroutine(AnimateVariantTo(entry, leftHidePosX, hiddenAlpha, slideDuration, fadeDuration)));
        }

        if (hideBeforeShow)
        {
            foreach (Coroutine job in runningJobs)
            {
                if (job != null)
                    yield return job;
            }
            runningJobs.Clear();
        }

        // Bring target variant to visiblePosX & visibleAlpha
        SetInteractable(targetEntry, true);
        runningJobs.Add(StartCoroutine(AnimateVariantTo(targetEntry, visiblePosX, visibleAlpha, slideDuration, fadeDuration)));

        foreach (Coroutine job in runningJobs)
        {
            if (job != null)
                yield return job;
        }

        activeTransitionRoutine = null;
    }

    private IEnumerator AnimateVariantTo(
        CanvVariantEntry entry,
        float targetX,
        float targetAlpha,
        float moveTime,
        float alphaTime)
    {
        if (entry.slideRoutine != null)
            StopCoroutine(entry.slideRoutine);
        if (entry.fadeRoutine != null)
            StopCoroutine(entry.fadeRoutine);

        entry.slideRoutine = StartCoroutine(SlideRectX(entry, targetX, moveTime));
        entry.fadeRoutine = entry.canvasGroup != null
            ? StartCoroutine(FadeCanvasGroupAlpha(entry, targetAlpha, alphaTime))
            : null;

        if (entry.slideRoutine != null)
            yield return entry.slideRoutine;
        if (entry.fadeRoutine != null)
            yield return entry.fadeRoutine;
    }

    private IEnumerator SlideRectX(CanvVariantEntry entry, float targetX, float duration)
    {
        RectTransform rect = entry.rectTransform;
        float startX = rect.anchoredPosition.x;
        float fixedY = rect.anchoredPosition.y;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            float x = Mathf.Lerp(startX, targetX, t);
            rect.anchoredPosition = new Vector2(x, fixedY);
            yield return null;
        }

        rect.anchoredPosition = new Vector2(targetX, fixedY);
        entry.slideRoutine = null;
    }

    private IEnumerator FadeCanvasGroupAlpha(CanvVariantEntry entry, float targetAlpha, float duration)
    {
        CanvasGroup cg = entry.canvasGroup;
        float startAlpha = cg.alpha;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.0001f, duration));
            cg.alpha = Mathf.Lerp(startAlpha, targetAlpha, t);
            yield return null;
        }

        cg.alpha = targetAlpha;
        entry.fadeRoutine = null;
    }

    private void SetImmediateState(CanvVariantEntry entry, float x, float alpha, bool interactable)
    {
        Vector2 pos = entry.rectTransform.anchoredPosition;
        pos.x = x;
        entry.rectTransform.anchoredPosition = pos;

        if (entry.canvasGroup != null)
        {
            entry.canvasGroup.alpha = alpha;
            entry.canvasGroup.interactable = interactable;
            entry.canvasGroup.blocksRaycasts = interactable;
        }
    }

    private void SetInteractable(CanvVariantEntry entry, bool interactable)
    {
        if (entry.canvasGroup != null)
        {
            entry.canvasGroup.interactable = interactable;
            entry.canvasGroup.blocksRaycasts = interactable;
        }
    }

    private CanvVariantEntry FindVariant(string variantId)
    {
        foreach (CanvVariantEntry entry in variants)
        {
            if (entry != null && string.Equals(entry.variantId, variantId, StringComparison.OrdinalIgnoreCase))
                return entry;
        }
        return null;
    }
}