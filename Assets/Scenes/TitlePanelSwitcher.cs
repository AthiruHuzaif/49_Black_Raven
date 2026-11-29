using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class TitlePanelSwitcher : MonoBehaviour
{
    [Header("Panels to Slide")]
    [SerializeField] private RectTransform canvbackRect;
    [SerializeField] private RectTransform canvInvRect;

    [Header("Buttons")]
    [SerializeField] private Button invButton;
    [SerializeField] private Button invReturnButton; // invR

    [Header("X Coordinates (Anchored X)")]
    [Tooltip("Resting X position when visible on screen (e.g. 0)")]
    [SerializeField] private float visiblePosX = 0f;
    [Tooltip("Off-screen left X position when hidden (e.g. -1920 for 1080p canvas)")]
    [SerializeField] private float leftHidePosX = -1920f;

    [Header("Slide Timing")]
    [SerializeField] private float slideDuration = 0.45f;

    private Coroutine canvbackSlideRoutine;
    private Coroutine canvInvSlideRoutine;
    private Coroutine sequenceRoutine;

    private void Awake()
    {
        if (invButton != null)
            invButton.onClick.AddListener(OpenInventory);

        if (invReturnButton != null)
            invReturnButton.onClick.AddListener(ReturnToCanvback);
    }

    private void OnDestroy()
    {
        if (invButton != null)
            invButton.onClick.RemoveListener(OpenInventory);

        if (invReturnButton != null)
            invReturnButton.onClick.RemoveListener(ReturnToCanvback);
    }

    public void OpenInventory()
    {
        if (sequenceRoutine != null)
            StopCoroutine(sequenceRoutine);

        sequenceRoutine = StartCoroutine(OpenInventorySequence());
    }

    private IEnumerator OpenInventorySequence()
    {
        StartPanelSlide(
            canvbackRect,
            canvbackSlideRoutine,
            r => canvbackSlideRoutine = r,
            leftHidePosX,
            slideDuration
        );

        if (canvInvRect != null)
        {
            Vector2 startPos = canvInvRect.anchoredPosition;
            startPos.x = leftHidePosX;
            canvInvRect.anchoredPosition = startPos;
        }

        StartPanelSlide(
            canvInvRect,
            canvInvSlideRoutine,
            r => canvInvSlideRoutine = r,
            visiblePosX,
            slideDuration
        );

        yield return null;
    }

    public void ReturnToCanvback()
    {
        if (sequenceRoutine != null)
            StopCoroutine(sequenceRoutine);

        sequenceRoutine = StartCoroutine(ReturnToCanvbackSequence());
    }

    private IEnumerator ReturnToCanvbackSequence()
    {
        // Step A: Slide CanvInv out to leftHidePosX
        Coroutine slideOut = StartPanelSlide(
            canvInvRect,
            canvInvSlideRoutine,
            r => canvInvSlideRoutine = r,
            leftHidePosX,
            slideDuration
        );
        if (slideOut != null)
            yield return slideOut;

        // Step B: Bring Canvback from leftHidePosX to visiblePosX
        if (canvbackRect != null)
        {
            Vector2 startPos = canvbackRect.anchoredPosition;
            startPos.x = leftHidePosX;
            canvbackRect.anchoredPosition = startPos;
        }

        Coroutine slideBack = StartPanelSlide(
            canvbackRect,
            canvbackSlideRoutine,
            r => canvbackSlideRoutine = r,
            visiblePosX,
            slideDuration
        );
        if (slideBack != null)
            yield return slideBack;
    }

    private Coroutine StartPanelSlide(
        RectTransform target,
        Coroutine currentRoutine,
        Action<Coroutine> assignRoutine,
        float targetX,
        float duration)
    {
        if (target == null) return null;

        if (currentRoutine != null)
            StopCoroutine(currentRoutine);

        Coroutine created = StartCoroutine(SlideToX(target, targetX, duration, assignRoutine));
        assignRoutine(created);
        return created;
    }

    private IEnumerator SlideToX(RectTransform target, float targetX, float duration, Action<Coroutine> onCompleteClear)
    {
        Vector2 startPos = target.anchoredPosition;
        float startX = startPos.x;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            float newX = Mathf.Lerp(startX, targetX, t);
            target.anchoredPosition = new Vector2(newX, startPos.y);
            yield return null;
        }

        target.anchoredPosition = new Vector2(targetX, startPos.y);
        onCompleteClear(null);
    }
}