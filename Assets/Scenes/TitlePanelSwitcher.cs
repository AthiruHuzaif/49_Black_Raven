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

    /// <summary>
    /// 2) When inv is clicked: Canvback slides from current X to leftHidePosX,
    /// and CanvInv slides from leftHidePosX to visiblePosX.
    /// </summary>
    public void OpenInventory()
    {
        if (sequenceRoutine != null)
            StopCoroutine(sequenceRoutine);

        sequenceRoutine = StartCoroutine(OpenInventorySequence());
    }

    private IEnumerator OpenInventorySequence()
    {
        StartSlide(canvbackRect, ref canvbackSlideRoutine, leftHidePosX, slideDuration);

        if (canvInvRect != null)
        {
            Vector2 startPos = canvInvRect.anchoredPosition;
            startPos.x = leftHidePosX;
            canvInvRect.anchoredPosition = startPos;
        }

        StartSlide(canvInvRect, ref canvInvSlideRoutine, visiblePosX, slideDuration);
        yield return null;
    }

    /// <summary>
    /// 3) When invR is clicked: CanvInv slides from current X to leftHidePosX,
    /// then Canvback slides from leftHidePosX to visiblePosX.
    /// </summary>
    public void ReturnToCanvback()
    {
        if (sequenceRoutine != null)
            StopCoroutine(sequenceRoutine);

        sequenceRoutine = StartCoroutine(ReturnToCanvbackSequence());
    }

    private IEnumerator ReturnToCanvbackSequence()
    {
        // Step A: Slide CanvInv out to leftHidePosX
        yield return StartSlideAndWait(canvInvRect, ref canvInvSlideRoutine, leftHidePosX, slideDuration);

        // Step B: Bring Canvback from leftHidePosX to visiblePosX
        if (canvbackRect != null)
        {
            Vector2 startPos = canvbackRect.anchoredPosition;
            startPos.x = leftHidePosX;
            canvbackRect.anchoredPosition = startPos;
        }

        yield return StartSlideAndWait(canvbackRect, ref canvbackSlideRoutine, visiblePosX, slideDuration);
    }

    private void StartSlide(RectTransform target, ref Coroutine activeRoutine, float targetX, float duration)
    {
        if (target == null) return;

        if (activeRoutine != null)
            StopCoroutine(activeRoutine);

        activeRoutine = StartCoroutine(SlideToX(target, targetX, duration));
    }

    private IEnumerator StartSlideAndWait(RectTransform target, ref Coroutine activeRoutine, float targetX, float duration)
    {
        if (target == null) yield break;

        if (activeRoutine != null)
            StopCoroutine(activeRoutine);

        activeRoutine = StartCoroutine(SlideToX(target, targetX, duration));
        yield return activeRoutine;
    }

    private IEnumerator SlideToX(RectTransform target, float targetX, float duration)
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
    }
}