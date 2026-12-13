using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LoginScreenDirector : MonoBehaviour
{
    [Header("Screen Fade Overlay")]
    [SerializeField] private Image fadeOverlay;
    [SerializeField] private float fadeInDuration = 0.5f;
    [SerializeField] private float fadeOutDuration = 0.5f;

    [Header("Delayed Default Canv Variant Fade-In")]
    [SerializeField] private CanvasGroup defaultVariantGroup;
    [SerializeField] private float defaultVariantDelay = 0.5f;
    [SerializeField] private float defaultVariantFadeDuration = 0.4f;

    [Header("Interactive Background Map Parallax")]
    [SerializeField] private RectTransform mapRect;
    [SerializeField] private InteractiveMapParallax mapParallax;

    private bool isTransitioningOut;

    private void Start()
    {
        SetupInitialStates();
        StartCoroutine(RunLoginIntroSequence());
    }

    private void SetupInitialStates()
    {
        // Start screen covered in black
        if (fadeOverlay != null)
        {
            fadeOverlay.gameObject.SetActive(true);
            Color c = fadeOverlay.color;
            c.a = 1f;
            fadeOverlay.color = c;
        }

        // Keep canvside (default variant) hidden at alpha 0 until the delay finishes
        if (defaultVariantGroup != null)
        {
            defaultVariantGroup.alpha = 0f;
            defaultVariantGroup.interactable = false;
            defaultVariantGroup.blocksRaycasts = false;
        }

        if (mapParallax != null)
            mapParallax.SetInteractive(false);
    }

    private IEnumerator RunLoginIntroSequence()
    {
        // 1. Fade in the login screen and enable map hover parallax
        StartCoroutine(FadeOverlayRoutine(1f, 0f, fadeInDuration, disableWhenDone: true));

        if (mapParallax != null)
        {
            if (mapRect != null)
                mapParallax.UpdateBasePosition(mapRect.anchoredPosition);
            mapParallax.SetInteractive(true);
        }

        // 2. Wait 0.5s late, then fade in canvside (or whichever default variant is assigned)
        yield return new WaitForSeconds(defaultVariantDelay);
        yield return StartCoroutine(FadeDefaultVariantRoutine());
    }

    private IEnumerator FadeDefaultVariantRoutine()
    {
        if (defaultVariantGroup == null) yield break;

        float elapsed = 0f;
        while (elapsed < defaultVariantFadeDuration)
        {
            elapsed += Time.deltaTime;
            defaultVariantGroup.alpha = Mathf.Lerp(0f, 1f, Mathf.Clamp01(elapsed / defaultVariantFadeDuration));
            yield return null;
        }

        defaultVariantGroup.alpha = 1f;
        defaultVariantGroup.interactable = true;
        defaultVariantGroup.blocksRaycasts = true;
    }

    /// <summary>
    /// Fades the screen to black and loads the target scene (e.g. "titlescreen").
    /// </summary>
    public void FadeToScene(string sceneName)
    {
        if (isTransitioningOut || string.IsNullOrWhiteSpace(sceneName))
            return;

        isTransitioningOut = true;
        StartCoroutine(FadeOutAndLoadRoutine(sceneName));
    }

    private IEnumerator FadeOutAndLoadRoutine(string sceneName)
    {
        if (defaultVariantGroup != null)
        {
            defaultVariantGroup.interactable = false;
            defaultVariantGroup.blocksRaycasts = false;
        }

        yield return StartCoroutine(FadeOverlayRoutine(0f, 1f, fadeOutDuration, disableWhenDone: false));
        SceneManager.LoadScene(sceneName);
    }

    private IEnumerator FadeOverlayRoutine(float fromAlpha, float toAlpha, float duration, bool disableWhenDone)
    {
        if (fadeOverlay == null) yield break;

        fadeOverlay.gameObject.SetActive(true);
        Color c = fadeOverlay.color;
        c.a = fromAlpha;
        fadeOverlay.color = c;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            c.a = Mathf.Lerp(fromAlpha, toAlpha, Mathf.Clamp01(elapsed / duration));
            fadeOverlay.color = c;
            yield return null;
        }

        c.a = toAlpha;
        fadeOverlay.color = c;

        if (disableWhenDone)
            fadeOverlay.gameObject.SetActive(false);
    }
}