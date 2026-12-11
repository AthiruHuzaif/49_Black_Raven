using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ProfileScreenDirector : MonoBehaviour
{
    [Header("Scene Visual References")]
    [SerializeField] private CanvasGroup fadeOverlay;
    [SerializeField] private CanvasGroup defaultSidePanel; // e.g., canvside
    [SerializeField] private MonoBehaviour mapParallaxScript; // drag InteractiveMapParallax here

    [Header("Timing & Target Scene")]
    [SerializeField] private float fadeDuration = 0.5f;
    [SerializeField] private float panelRevealDelay = 0.5f;
    [SerializeField] private string nextSceneName = "titlescreen";

    [Header("Diagnostics")]
    [SerializeField] private bool logSequenceSteps = true;

    private bool isTransitioning = false;

    private void Start()
    {
        if (defaultSidePanel != null)
        {
            defaultSidePanel.alpha = 0f;
            defaultSidePanel.interactable = false;
            defaultSidePanel.blocksRaycasts = false;
        }

        if (mapParallaxScript != null)
            mapParallaxScript.enabled = false;

        StartCoroutine(IntroSequence());
    }

    private IEnumerator IntroSequence()
    {
        LogStep("1/3 Fading in from black overlay...");
        if (fadeOverlay != null)
        {
            fadeOverlay.blocksRaycasts = true;
            yield return FadeCanvasGroup(fadeOverlay, 1f, 0f, fadeDuration);
            fadeOverlay.blocksRaycasts = false;
        }

        if (mapParallaxScript != null)
        {
            mapParallaxScript.enabled = true;
            LogStep("2/3 InteractiveMapParallax enabled.");
        }

        yield return new WaitForSeconds(panelRevealDelay);

        if (defaultSidePanel != null)
        {
            LogStep("3/3 Revealing side menu panel.");
            yield return FadeCanvasGroup(defaultSidePanel, 0f, 1f, fadeDuration);
            defaultSidePanel.interactable = true;
            defaultSidePanel.blocksRaycasts = true;
        }
    }

    // Wire directly to your Start button
    public void OnClickStartToTitle()
    {
        if (isTransitioning) return;
        StartCoroutine(ExitToSceneSequence(nextSceneName));
    }

    // Wire directly to your Quit / Exit button
    public void OnClickQuit()
    {
        LogStep("Quit requested.");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private IEnumerator ExitToSceneSequence(string targetScene)
    {
        isTransitioning = true;
        LogStep($"Transitioning to '{targetScene}'...");

        if (fadeOverlay != null)
        {
            fadeOverlay.blocksRaycasts = true;
            yield return FadeCanvasGroup(fadeOverlay, fadeOverlay.alpha, 1f, fadeDuration);
        }

        SceneManager.LoadScene(targetScene);
    }

    private IEnumerator FadeCanvasGroup(CanvasGroup cg, float start, float end, float duration)
    {
        float elapsed = 0f;
        cg.alpha = start;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            cg.alpha = Mathf.Lerp(start, end, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }
        cg.alpha = end;
    }

    private void LogStep(string msg)
    {
        if (logSequenceSteps)
            Debug.Log($"[ProfileDirector] {msg}");
    }

    [ContextMenu("Test: Trigger Start -> TitleScreen Transition")]
    private void TestStartTransition() => OnClickStartToTitle();
}