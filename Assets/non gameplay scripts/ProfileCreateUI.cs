using System.Collections;
using System.IO;
using TMPro;
using UnityEngine;

public class ProfileCreateUI : MonoBehaviour
{
    [Header("Panels (CanvasGroups)")]
    [SerializeField] private CanvasGroup canvsideGroup;
    [SerializeField] private CanvasGroup canvcreateGroup;

    [Header("Create Profile UI Elements")]
    [SerializeField] private TMP_InputField profileNameInput;
    [SerializeField] private TMP_Text feedbackText;
    [SerializeField] private TMP_Text activeProfileBadge; // Optional text on canvside showing active profile

    [Header("Optional Top-Drop Notification Banner")]
    [SerializeField] private RectTransform notificationBanner;
    [SerializeField] private TMP_Text bannerText;
    [SerializeField] private float bannerHiddenY = 120f;
    [SerializeField] private float bannerShownY = -40f;
    [SerializeField] private float bannerHoldDuration = 2.0f;

    [Header("Standalone Test Bench")]
    [SerializeField] private string testSimulatedInputName = "Valkyrie07";

    private Coroutine bannerCoroutine;

    private void Start()
    {
        SetPanelVisible(canvcreateGroup, false);
        if (feedbackText != null) feedbackText.text = "";
        RefreshActiveBadge();

        if (SaveVault.Instance != null)
            SaveVault.Instance.OnProfileLoaded += HandleProfileLoaded;
    }

    private void OnDestroy()
    {
        if (SaveVault.Instance != null)
            SaveVault.Instance.OnProfileLoaded -= HandleProfileLoaded;
    }

    private void HandleProfileLoaded(string loadedName)
    {
        RefreshActiveBadge();
    }

    // Wire to canvside -> "Create Profile" button OnClick()
    public void OpenCreatePanel()
    {
        if (profileNameInput != null) profileNameInput.text = "";
        if (feedbackText != null) feedbackText.text = "";

        SetPanelVisible(canvsideGroup, false);
        SetPanelVisible(canvcreateGroup, true);

        if (profileNameInput != null) profileNameInput.ActivateInputField();
    }

    // Wire to canvcreate -> "Cancel / Back" button OnClick()
    public void CloseCreatePanel()
    {
        SetPanelVisible(canvcreateGroup, false);
        SetPanelVisible(canvsideGroup, true);
    }

    // Wire to canvcreate -> "Confirm / Create" button OnClick()
    public void SubmitCreateProfile()
    {
        if (SaveVault.Instance == null)
        {
            SetFeedback("Error: SaveVault not found in scene.");
            return;
        }

        string rawName = profileNameInput != null ? profileNameInput.text.Trim() : "";

        if (string.IsNullOrEmpty(rawName))
        {
            SetFeedback("Callsign cannot be empty.");
            return;
        }

        // Prevent overwriting an existing save file accidentally
        string targetPath = SaveVault.Instance.GetProfileFilePath(rawName);
        if (File.Exists(targetPath))
        {
            SetFeedback($"Profile '{rawName}' already exists. Choose another callsign.");
            return;
        }

        // Create and save the new profile in SaveVault
        SaveVault.Instance.CreateNewProfile(rawName);
        RefreshActiveBadge();

        Debug.Log($"[ProfileCreateUI] Profile '{rawName}' created and activated.");
        ShowBanner($"OPERATOR PROFILE CREATED: {rawName.ToUpper()}");

        // Return to canvside ready to hit Start
        CloseCreatePanel();
    }

    private void RefreshActiveBadge()
    {
        if (activeProfileBadge == null) return;

        if (SaveVault.Instance != null && SaveVault.Instance.HasActiveProfile)
            activeProfileBadge.text = $"ACTIVE PROFILE: {SaveVault.Instance.ActiveProfileName}";
        else
            activeProfileBadge.text = "ACTIVE PROFILE: NONE";
    }

    private void SetFeedback(string message)
    {
        if (feedbackText != null) feedbackText.text = message;
        Debug.Log($"[ProfileCreateUI] {message}");
    }

    private void SetPanelVisible(CanvasGroup cg, bool visible)
    {
        if (cg == null) return;
        cg.alpha = visible ? 1f : 0f;
        cg.interactable = visible;
        cg.blocksRaycasts = visible;
    }

    private void ShowBanner(string message)
    {
        if (notificationBanner == null) return;
        if (bannerText != null) bannerText.text = message;

        if (bannerCoroutine != null) StopCoroutine(bannerCoroutine);
        bannerCoroutine = StartCoroutine(BannerSlideRoutine());
    }

    private IEnumerator BannerSlideRoutine()
    {
        yield return SlideBannerY(bannerHiddenY, bannerShownY, 0.25f);
        yield return new WaitForSeconds(bannerHoldDuration);
        yield return SlideBannerY(bannerShownY, bannerHiddenY, 0.25f);
    }

    private IEnumerator SlideBannerY(float fromY, float toY, float duration)
    {
        float elapsed = 0f;
        Vector2 pos = notificationBanner.anchoredPosition;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            pos.y = Mathf.Lerp(fromY, toY, Mathf.Clamp01(elapsed / duration));
            notificationBanner.anchoredPosition = pos;
            yield return null;
        }
        pos.y = toY;
        notificationBanner.anchoredPosition = pos;
    }

    // --- Standalone Inspector Test Bench ---

    [ContextMenu("Test 1: Open Create Panel")]
    private void TestOpenPanel() => OpenCreatePanel();

    [ContextMenu("Test 2: Simulate Typing & Creating Profile")]
    private void TestCreateSimulatedProfile()
    {
        if (profileNameInput != null) profileNameInput.text = testSimulatedInputName;
        SubmitCreateProfile();
    }

    [ContextMenu("Test 3: Trigger Notification Banner Only")]
    private void TestBanner() => ShowBanner("SYSTEM CHECK: BANNER OPERATIONAL");
}