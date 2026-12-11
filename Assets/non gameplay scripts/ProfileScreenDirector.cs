using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ProfileScreenDirector : MonoBehaviour
{
    [Header("Fade Overlay")]
    [SerializeField] private Image fadeOverlay;
    [SerializeField] private float fadeInDuration = 0.5f;
    [SerializeField] private float fadeOutDuration = 0.5f;

    [Header("Map Parallax")]
    [SerializeField] private RectTransform mapRect;
    [SerializeField] private InteractiveMapParallax mapParallax;

    [Header("Side Panel (canvside)")]
    [SerializeField] private CanvasGroup canvsideGroup;
    [SerializeField] private float panelRevealDelay = 0.5f;
    [SerializeField] private float panelFadeDuration = 0.5f;

    [Header("Target Scene")]
    [SerializeField] private string titlescreenSceneName = "titlescreen";

    private bool isTransitioning = false;

    private void Start()
    {
        SetupInitialStates();
        StartCoroutine(RunProfileIntroSequence());
    }

    private void SetupInitialStates()
    {
        if (fadeOverlay != null)
        {
            fadeOverlay.gameObject.SetActive(true);
            Color c = fadeOverlay.color;
            c.a = 1f;
            fadeOverlay.color = c;
        }

        if (mapParallax != null)
        {
            mapParallax.SetInteractive(false);
        }

        if (canvsideGroup != null)
        {
            canvsideGroup.alpha = 0f;
            canvsideGroup.interactable = false;
            canvsideGroup.blocksRaycasts = false;
        }
    }

    private IEnumerator RunProfileIntroSequence()
    {
        yield return StartCoroutine(FadeInRoutine());

        if (mapParallax != null)
        {
            if (mapRect != null) mapParallax.UpdateBasePosition(mapRect.anchoredPosition);
            mapParallax.SetInteractive(true);
        }

        yield return new WaitForSeconds(panelRevealDelay);

        if (canvsideGroup != null)
        {
            float elapsed = 0f;
            while (elapsed < panelFadeDuration)
            {
                elapsed += Time.deltaTime;
                canvsideGroup.alpha = Mathf.Lerp(0f, 1f, Mathf.Clamp01(elapsed / panelFadeDuration));
                yield return null;
            }

            canvsideGroup.alpha = 1f;
            canvsideGroup.interactable = true;
            canvsideGroup.blocksRaycasts = true;
        }
    }

    private IEnumerator FadeInRoutine()
    {
        if (fadeOverlay == null) yield break;

        float elapsed = 0f;
        Color c = fadeOverlay.color;

        while (elapsed < fadeInDuration)
        {
            elapsed += Time.deltaTime;
            c.a = Mathf.Lerp(1f, 0f, Mathf.Clamp01(elapsed / fadeInDuration));
            fadeOverlay.color = c;
            yield return null;
        }

        c.a = 0f;
        fadeOverlay.color = c;
        fadeOverlay.gameObject.SetActive(false);
    }

    // Assign to canvside -> start button OnClick()
    public void StartToTitleScreen()
    {
        if (isTransitioning) return;
        StartCoroutine(FadeOutAndLoadRoutine(titlescreenSceneName));
    }

    // Assign to canvside -> exit button OnClick()
    public void QuitGame()
    {
        Debug.Log("[ProfileScreenDirector] Exiting application...");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private IEnumerator FadeOutAndLoadRoutine(string sceneName)
    {
        isTransitioning = true;

        if (canvsideGroup != null)
        {
            canvsideGroup.interactable = false;
            canvsideGroup.blocksRaycasts = false;
        }

        if (fadeOverlay != null)
        {
            fadeOverlay.gameObject.SetActive(true);
            float elapsed = 0f;
            Color c = fadeOverlay.color;

            while (elapsed < fadeOutDuration)
            {
                elapsed += Time.deltaTime;
                c.a = Mathf.Lerp(0f, 1f, Mathf.Clamp01(elapsed / fadeOutDuration));
                fadeOverlay.color = c;
                yield return null;
            }

            c.a = 1f;
            fadeOverlay.color = c;
        }

        SceneManager.LoadScene(sceneName);
    }

    // Standalone Inspector Test Hooks
    [ContextMenu("Test: Start To TitleScreen")]
    private void TestStart() => StartToTitleScreen();

    [ContextMenu("Test: Quit Game")]
    private void TestQuit() => QuitGame();
}