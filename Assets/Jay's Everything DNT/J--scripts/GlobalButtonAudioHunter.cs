using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Automatically finds every UI Button in every loaded scene (including inactive panels
/// and TitlePanelSwitcher-managed buttons) and hooks up a shared click AudioClip.
/// Prevents duplicate listener registration.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class GlobalButtonAudioHunter : MonoBehaviour
{
    public static GlobalButtonAudioHunter Instance { get; private set; }

    [Header("Audio Clip & Source")]
    [SerializeField] private AudioClip defaultClickClip;
    [SerializeField] private AudioSource uiAudioSource;
    [SerializeField, Range(0f, 1f)] private float baseClipVolume = 1f;

    [Header("Settings Vault Integration (Optional)")]
    [Tooltip("If enabled, reads mute/UI volume directly from SettingsVaultBridge.")]
    [SerializeField] private bool readVolumeFromSettingsVault = true;
    [SerializeField] private string uiVolumeSettingId = "set_vol_ui";
    [SerializeField] private string masterVolumeSettingId = "set_vol_master";
    [SerializeField] private string syncSettingId = "set_audio_sync";
    [SerializeField] private string muteSettingId = "set_audio_mute";

    [Header("Live Diagnostics (Read-Only)")]
    [SerializeField] private int hookedButtonCount = 0;

    // Tracks buttons already wired so we never double-play on the same button
    private readonly HashSet<int> hookedButtonInstanceIds = new HashSet<int>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (uiAudioSource == null)
            uiAudioSource = GetComponent<AudioSource>();

        if (uiAudioSource != null)
        {
            uiAudioSource.playOnAwake = false;
            uiAudioSource.spatialBlend = 0f; // Pure 2D UI sound
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        HuntAndHookAllButtonsInScene();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Clear stale IDs from unloaded scenes and scan the new scene
        hookedButtonInstanceIds.Clear();
        HuntAndHookAllButtonsInScene();
    }

    /// <summary>
    /// Scans the active scene (including inactive GameObjects inside Canvback, CanvInv, canvset, etc.)
    /// and attaches PlayClickSound() to every Button it hasn't hooked yet.
    /// Safe to call manually after instantiating new prefab rows (e.g., ProfileSelectScrollUI).
    /// </summary>
    public void HuntAndHookAllButtonsInScene()
    {
        Button[] allButtons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int newlyHooked = 0;

        foreach (Button btn in allButtons)
        {
            if (btn == null) continue;
            int id = btn.GetInstanceID();

            if (hookedButtonInstanceIds.Contains(id))
                continue;

            btn.onClick.AddListener(PlayClickSound);
            hookedButtonInstanceIds.Add(id);
            newlyHooked++;
        }

        hookedButtonCount = hookedButtonInstanceIds.Count;
        Debug.Log($"[GlobalButtonAudioHunter] Hooked {newlyHooked} new button(s) (Total tracked: {hookedButtonCount}).");
    }

    public void PlayClickSound()
    {
        if (defaultClickClip == null || uiAudioSource == null) return;

        float finalVolume = baseClipVolume;

        if (readVolumeFromSettingsVault && SettingsVaultBridge.Instance != null)
        {
            if (SettingsVaultBridge.Instance.GetToggle(muteSettingId))
                return;

            float uiVol = SettingsVaultBridge.Instance.GetInt(uiVolumeSettingId, 100) / 100f;
            bool isSynced = SettingsVaultBridge.Instance.GetToggle(syncSettingId);

            if (isSynced)
            {
                float masterVol = SettingsVaultBridge.Instance.GetInt(masterVolumeSettingId, 100) / 100f;
                finalVolume *= uiVol * masterVol;
            }
            else
            {
                finalVolume *= uiVol;
            }
        }

        if (finalVolume > 0.001f)
            uiAudioSource.PlayOneShot(defaultClickClip, finalVolume);
    }

    // --- Standalone Inspector Test Bench ---

    [ContextMenu("Test 1: Re-Hunt All Buttons In Scene")]
    private void TestReHunt() => HuntAndHookAllButtonsInScene();

    [ContextMenu("Test 2: Play Click Sound Now")]
    private void TestPlaySound() => PlayClickSound();
}