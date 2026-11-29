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

        [NonSerialized] public Coroutine slideRoutine;
        [NonSerialized] public Coroutine fadeRoutine;
    }

    [Header("Canv Variants (Canvback + CanvInv + Future Menus)")]
    [SerializeField] private List<CanvVariantEntry> variants = new List<CanvVariantEntry>();

    [Header("Default / Quick Buttons")]
    [SerializeField] private string defaultVariantId = "canvback";
    [SerializeField] private string inventoryVariantId = "canvinv";
    [SerializeField] private Button invButton;
    [SerializeField] private Button invReturnButton; // invR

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
    [Tooltip("If true, hiding active panel finishes sliding out before bringing the target panel in.")]
    [SerializeField] private bool hideBeforeShow = false;

    private Coroutine activeTransitionRoutine;

    private void Awake()
    {
        EnsureCanvasGroups();
        HookDefaultButtons();
        InitializeVariantsState();
    }

    private void OnDestroy()
    {
        if (invButton != null)
            invButton.onClick.RemoveListener(OpenInventory);

        if (invReturnButton != null)
            invReturnButton.onClick.RemoveListener(ReturnToDefault);
    }

    private void HookDefaultButtons()
    {
        if (invButton != null)
            invButton.onClick.AddListener(OpenInventory);

        if (invReturnButton != null)
            invReturnButton.onClick.AddListener(ReturnToDefault);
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

    /// <summary>
    /// Only the designated default variant (e.g. Canvback) starts at visiblePosX & alpha 1.
    /// Every other variant starts at leftHidePosX & alpha 0.
    /// </summary>
    public void InitializeVariantsState()
    {
        foreach (CanvVariantEntry entry in variants)
        {
            if (entry == null || entry.rectTransform == null) continue;

            bool isInitialVisible = entry.startVisible ||
                (!string.IsNullOrEmpty(defaultVariantId) &&
                 string.Equals(entry.variantId, defaultVariantId, StringComparison.OrdinalIgnoreCase) &&
                 !HasAnyExplicitStartVisible());

            if (isInitialVisible)
            {
                SetImmediateState(entry, visiblePosX, visibleAlpha, interactable: true);
            }
            else
            {
                SetImmediateState(entry, leftHidePosX, hiddenAlpha, interactable: false);
            }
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
        bool startVisible = false)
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
            ApplyInitialStateToSingle(existing);
            return existing;
        }

        CanvVariantEntry created = new CanvVariantEntry
        {
            variantId = variantId,
            rectTransform = rectTransform,
            canvasGroup = canvasGroup,
            startVisible = startVisible
        };

        variants.Add(created);
        ApplyInitialStateToSingle(created);
        return created;
    }

    private void ApplyInitialStateToSingle(CanvVariantEntry entry)
    {
        if (entry.startVisible)
            SetImmediateState(entry, visiblePosX, visibleAlpha, interactable: true);
        else
            SetImmediateState(entry, leftHidePosX, hiddenAlpha, interactable: false);
    }

    public void OpenInventory()
    {
        ShowVariant(inventoryVariantId);
    }

    public void ReturnToDefault()
    {
        ShowVariant(defaultVariantId);
    }

    /// <summary>
    /// Brings targetVariantId to visiblePosX (alpha 1) and sends every other variant
    /// to leftHidePosX (alpha 0). Safe to call repeatedly or while mid-transition.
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

        List<CanvVariantEntry> others = new List<CanvVariantEntry>();
        foreach (CanvVariantEntry entry in variants)
        {
            if (entry == null || entry.rectTransform == null) continue;
            if (entry != targetEntry)
                others.Add(entry);
        }

        // Hide every other variant to leftHidePosX & hiddenAlpha
        List<Coroutine> runningJobs = new List<Coroutine>();
        foreach (CanvVariantEntry other in others)
        {
            SetInteractable(other, false);
            Coroutine job = StartCoroutine(AnimateVariantTo(other, leftHidePosX, hiddenAlpha, slideDuration, fadeDuration));
            runningJobs.Add(job);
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
        Coroutine showJob = StartCoroutine(AnimateVariantTo(targetEntry, visiblePosX, visibleAlpha, slideDuration, fadeDuration));
        runningJobs.Add(showJob);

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