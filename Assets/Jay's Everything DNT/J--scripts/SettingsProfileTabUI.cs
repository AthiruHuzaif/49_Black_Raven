using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// F2: Profile Tab inside the Settings ScrollView (canvset).
/// Handles displaying the active profile name, renaming the active profile
/// (both inside SaveVault and on disk), and returning to the 'profile' scene.
/// </summary>
public class SettingsProfileTabUI : MonoBehaviour
{
    private const string LastProfilePrefKey = "SaveVault_LastProfile";

    // =========================================================================
    // 1. UI REFERENCES
    // =========================================================================

    [Header("Profile Display")]
    [SerializeField] private TMP_Text currentProfileNameLabel;
    [SerializeField] private string labelFormat = "OPERATOR: {0}";
    [SerializeField] private string noProfileFallback = "OPERATOR: NONE";

    [Header("Rename Profile Controls")]
    [SerializeField] private TMP_InputField renameInputField;
    [SerializeField] private Button confirmRenameButton;
    [SerializeField] private TMP_Text renameFeedbackText;

    [Header("Navigation")]
    [SerializeField] private Button backToStartMenuButton;
    [SerializeField] private string profileSceneName = "profile";

    [Header("Optional Fade Overlay")]
    [SerializeField] private Image fadeOverlay;
    [SerializeField] private float fadeOutDuration = 0.35f;

    [Header("Standalone Inspector Test Bench")]
    [SerializeField] private string testNewProfileName = "Raven49_Renamed";

    private bool isTransitioning = false;

    // =========================================================================
    // 2. LIFECYCLE
    // =========================================================================

    private void OnEnable()
    {
        if (SaveVault.Instance != null)
            SaveVault.Instance.OnProfileLoaded += HandleProfileLoaded;

        RefreshProfileLabel();
    }

    private void OnDisable()
    {
        if (SaveVault.Instance != null)
            SaveVault.Instance.OnProfileLoaded -= HandleProfileLoaded;
    }

    private void Start()
    {
        if (confirmRenameButton != null)
        {
            confirmRenameButton.onClick.RemoveListener(OnClickRenameProfile);
            confirmRenameButton.onClick.AddListener(OnClickRenameProfile);
        }

        if (backToStartMenuButton != null)
        {
            backToStartMenuButton.onClick.RemoveListener(OnClickBackToStartMenu);
            backToStartMenuButton.onClick.AddListener(OnClickBackToStartMenu);
        }

        if (renameFeedbackText != null)
            renameFeedbackText.text = "";

        RefreshProfileLabel();
    }

    private void HandleProfileLoaded(string loadedName)
    {
        RefreshProfileLabel();
    }

    // =========================================================================
    // 3. PROFILE LABEL & RENAME LOGIC
    // =========================================================================

    public void RefreshProfileLabel()
    {
        if (currentProfileNameLabel == null) return;

        if (SaveVault.Instance != null && SaveVault.Instance.HasActiveProfile)
        {
            currentProfileNameLabel.text = string.Format(labelFormat, SaveVault.Instance.ActiveProfileName);
        }
        else
        {
            currentProfileNameLabel.text = noProfileFallback;
        }
    }

    public void OnClickRenameProfile()
    {
        if (SaveVault.Instance == null || !SaveVault.Instance.HasActiveProfile)
        {
            SetFeedback("No active profile loaded to rename.");
            return;
        }

        string oldName = SaveVault.Instance.ActiveProfileName;
        string rawNewName = renameInputField != null ? renameInputField.text.Trim() : "";

        if (string.IsNullOrEmpty(rawNewName))
        {
            SetFeedback("New callsign cannot be empty.");
            return;
        }

        // Sanitize illegal filename characters
        string cleanNewName = SanitizeFileName(rawNewName);

        if (string.Equals(oldName, cleanNewName, System.StringComparison.OrdinalIgnoreCase))
        {
            SetFeedback($"Profile is already named '{cleanNewName}'.");
            return;
        }

        string oldPath = SaveVault.Instance.GetProfileFilePath(oldName);
        string newPath = SaveVault.Instance.GetProfileFilePath(cleanNewName);

        if (File.Exists(newPath))
        {
            SetFeedback($"Profile '{cleanNewName}' already exists. Choose another name.");
            return;
        }

        // Save latest variables first so nothing is lost during rename
        SaveVault.Instance.SaveCurrentProfile();

        // Update JSON file content with the new profileName and move the file
        if (File.Exists(oldPath))
        {
            string json = File.ReadAllText(oldPath);
            ProfileSavePayload payload = JsonUtility.FromJson<ProfileSavePayload>(json);
            if (payload != null)
            {
                payload.profileName = cleanNewName;
                string updatedJson = JsonUtility.ToJson(payload, true);
                File.WriteAllText(newPath, updatedJson);
                File.Delete(oldPath);
            }
        }

        // Update PlayerPrefs and reload the newly renamed profile into SaveVault
        PlayerPrefs.SetString(LastProfilePrefKey, cleanNewName);
        PlayerPrefs.Save();

        SaveVault.Instance.LoadProfile(cleanNewName);

        if (renameInputField != null)
            renameInputField.text = "";

        RefreshProfileLabel();
        SetFeedback($"Renamed '{oldName}' -> '{cleanNewName}'.");
        Debug.Log($"[SettingsProfileTabUI] Successfully renamed profile '{oldName}' to '{cleanNewName}'.");
    }

    // =========================================================================
    // 4. BACK TO START MENU (SCENE: profile)
    // =========================================================================

    public void OnClickBackToStartMenu()
    {
        if (isTransitioning) return;

        // Save active profile before leaving titlescreen
        if (SaveVault.Instance != null && SaveVault.Instance.HasActiveProfile)
            SaveVault.Instance.SaveCurrentProfile();

        if (fadeOverlay != null)
            StartCoroutine(FadeOutAndLoadProfileScene());
        else
            SceneManager.LoadScene(profileSceneName);
    }

    private System.Collections.IEnumerator FadeOutAndLoadProfileScene()
    {
        isTransitioning = true;
        fadeOverlay.gameObject.SetActive(true);
        fadeOverlay.raycastTarget = true;

        float elapsed = 0f;
        Color c = fadeOverlay.color;
        c.a = 0f;
        fadeOverlay.color = c;

        while (elapsed < fadeOutDuration)
        {
            elapsed += Time.deltaTime;
            c.a = Mathf.Lerp(0f, 1f, Mathf.Clamp01(elapsed / fadeOutDuration));
            fadeOverlay.color = c;
            yield return null;
        }

        c.a = 1f;
        fadeOverlay.color = c;
        SceneManager.LoadScene(profileSceneName);
    }

    // =========================================================================
    // 5. HELPERS
    // =========================================================================

    private void SetFeedback(string msg)
    {
        if (renameFeedbackText != null)
            renameFeedbackText.text = msg;
        Debug.Log($"[SettingsProfileTabUI] {msg}");
    }

    private string SanitizeFileName(string raw)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            raw = raw.Replace(c, '_');
        return raw.Trim();
    }

    // =========================================================================
    // 6. STANDALONE INSPECTOR TEST BENCH
    // =========================================================================

    [ContextMenu("Test 1: Refresh Active Profile Label")]
    private void TestRefreshLabel()
    {
        RefreshProfileLabel();
        Debug.Log($"[SettingsProfileTabUI TEST] Label refreshed: '{(currentProfileNameLabel != null ? currentProfileNameLabel.text : "NULL")}'");
    }

    [ContextMenu("Test 2: Simulate Rename Profile")]
    private void TestSimulateRename()
    {
        if (renameInputField != null)
            renameInputField.text = testNewProfileName;
        OnClickRenameProfile();
    }

    [ContextMenu("Test 3: Back To Profile Scene")]
    private void TestBackToProfile() => OnClickBackToStartMenu();
}