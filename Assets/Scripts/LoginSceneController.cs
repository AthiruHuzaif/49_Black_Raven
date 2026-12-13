using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LoginSceneController : MonoBehaviour
{
    [Header("Director & Scene Target")]
    [SerializeField] private LoginScreenDirector loginDirector;
    [SerializeField] private string titleSceneName = "titlescreen";

    [Header("Panel Switcher (Reuse TitlePanelSwitcher)")]
    [SerializeField] private TitlePanelSwitcher panelSwitcher;
    [SerializeField] private string defaultSideVariantId = "canvside";

    [Header("canvside Buttons (4 Buttons: Quit, Login, Create, Enter Title)")]
    [SerializeField] private Button quitButton;
    [SerializeField] private Button enterTitleScreenButton; // 4th button in canvside

    [Header("canvlog Inputs & Setup Button")]
    [SerializeField] private TMP_InputField usernameInput;
    [SerializeField] private TMP_InputField emailInput;
    [SerializeField] private TMP_InputField passwordInput;
    [SerializeField] private Button setupButton;

    [Header("Top-Drop PNG Notification")]
    [SerializeField] private RectTransform notificationBanner;
    [SerializeField] private float hiddenTopY = 180f;
    [SerializeField] private float shownTopY = -60f;
    [SerializeField] private float notifySlideDuration = 0.35f;
    [SerializeField] private float notifyHoldDuration = 2.0f;

    private Coroutine notifyRoutine;

    private void Start()
    {
        if (notificationBanner != null)
        {
            Vector2 p = notificationBanner.anchoredPosition;
            notificationBanner.anchoredPosition = new Vector2(p.x, hiddenTopY);
        }

        if (quitButton != null)
            quitButton.onClick.AddListener(QuitGame);

        if (enterTitleScreenButton != null)
            enterTitleScreenButton.onClick.AddListener(FadeToTitleScreen);

        if (setupButton != null)
            setupButton.onClick.AddListener(OnSetupClicked);
    }

    private void OnSetupClicked()
    {
        string user = usernameInput != null ? usernameInput.text : "";
        string mail = emailInput != null ? emailInput.text : "";
        string pass = passwordInput != null ? passwordInput.text : "";

        if (string.IsNullOrWhiteSpace(user))
            user = "Raven-49";

        // 1. Save account instance + starter currencies into the datastore
        if (SaveLoadManager.Instance != null)
        {
            SaveLoadManager.Instance.CreateOrUpdateAccount(user, mail, pass);
        }

        // 2. Return to default variant (canvside)
        if (panelSwitcher != null)
        {
            panelSwitcher.ShowVariant(defaultSideVariantId);
        }

        // 3. Run the top-drop PNG notification at the end of the SaveLoader loop
        TriggerNotificationBanner();
    }

    public void TriggerNotificationBanner()
    {
        if (notificationBanner == null) return;

        if (notifyRoutine != null)
            StopCoroutine(notifyRoutine);

        notifyRoutine = StartCoroutine(NotificationDropRoutine());
    }

    private IEnumerator NotificationDropRoutine()
    {
        yield return StartCoroutine(SlideBannerY(hiddenTopY, shownTopY, notifySlideDuration));
        yield return new WaitForSeconds(notifyHoldDuration);
        yield return StartCoroutine(SlideBannerY(shownTopY, hiddenTopY, notifySlideDuration));
        notifyRoutine = null;
    }

    private IEnumerator SlideBannerY(float fromY, float toY, float duration)
    {
        float x = notificationBanner.anchoredPosition.x;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            notificationBanner.anchoredPosition = new Vector2(x, Mathf.Lerp(fromY, toY, t));
            yield return null;
        }

        notificationBanner.anchoredPosition = new Vector2(x, toY);
    }

    public void FadeToTitleScreen()
    {
        if (loginDirector != null)
            loginDirector.FadeToScene(titleSceneName);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}