using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// F3: Standard Display Control for the Graphics tab inside canvset.
/// Handles Fullscreen toggle (0/1) and Resolution rotation via table stepping
/// backed by SettingsVaultBridge.
/// </summary>
public class DisplayControl : MonoBehaviour
{
    [Serializable]
    public struct ResolutionPreset
    {
        public string label;
        public int width;
        public int height;
    }

    // =========================================================================
    // 1. SETTINGS KEYS (Matches SettingsVaultBridge Schema)
    // =========================================================================

    [Header("1. SettingsVaultBridge Keys")]
    [SerializeField] private string fullscreenSettingId = "set_fullscreen";
    [SerializeField] private string resolutionSettingId = "set_resolution";

    // =========================================================================
    // 2. RESOLUTION PRESET TABLE
    //    Order must match the optionLabels list in SettingsVaultBridge!
    // =========================================================================

    [Header("2. Resolution Presets")]
    [SerializeField]
    private List<ResolutionPreset> resolutionPresets = new List<ResolutionPreset>
    {
        new ResolutionPreset { label = "1280x720",  width = 1280, height = 720  },
        new ResolutionPreset { label = "1600x900",  width = 1600, height = 900  },
        new ResolutionPreset { label = "1920x1080", width = 1920, height = 1080 },
        new ResolutionPreset { label = "2560x1440", width = 2560, height = 1440 }
    };

    // =========================================================================
    // 3. UI REFERENCES
    // =========================================================================

    [Header("3. Fullscreen Toggle UI (Single ON/OFF Button)")]
    [SerializeField] private Button fullscreenToggleButton;
    [SerializeField] private TMP_Text fullscreenStateText;

    [Header("4. Resolution Rotation UI (< [Label] >)")]
    [SerializeField] private Button resolutionPrevButton;
    [SerializeField] private Button resolutionNextButton;
    [SerializeField] private TMP_Text resolutionLabelText;

    [Header("5. Apply & Save")]
    [Tooltip("If true, applies and saves to the active profile immediately on click.")]
    [SerializeField] private bool applyImmediatelyOnClick = true;
    [Tooltip("Optional: wire a 'Proceed / Apply' button if applyImmediatelyOnClick is unchecked.")]
    [SerializeField] private Button proceedApplyButton;

    // =========================================================================
    // 4. LIFECYCLE
    // =========================================================================

    private void OnEnable()
    {
        if (SettingsVaultBridge.Instance != null)
            SettingsVaultBridge.Instance.OnAllSettingsReloaded += RefreshAndApplyAll;
    }

    private void OnDisable()
    {
        if (SettingsVaultBridge.Instance != null)
            SettingsVaultBridge.Instance.OnAllSettingsReloaded -= RefreshAndApplyAll;
    }

    private void Start()
    {
        WireButton(fullscreenToggleButton, OnClickToggleFullscreen);
        WireButton(resolutionPrevButton, OnClickResolutionPrev);
        WireButton(resolutionNextButton, OnClickResolutionNext);
        WireButton(proceedApplyButton, ApplyCurrentDisplaySettings);

        RefreshAndApplyAll();
    }

    private void WireButton(Button btn, UnityEngine.Events.UnityAction action)
    {
        if (btn == null) return;
        btn.onClick.RemoveListener(action);
        btn.onClick.AddListener(action);
    }

    // =========================================================================
    // 5. BUTTON HANDLERS
    // =========================================================================

    public void OnClickToggleFullscreen()
    {
        if (SettingsVaultBridge.Instance == null) return;

        SettingsVaultBridge.Instance.FlipToggle(fullscreenSettingId, autoSave: applyImmediatelyOnClick);
        RefreshUI();

        if (applyImmediatelyOnClick)
            ApplyCurrentDisplaySettings();
    }

    public void OnClickResolutionPrev()
    {
        StepResolution(-1);
    }

    public void OnClickResolutionNext()
    {
        StepResolution(1);
    }

    private void StepResolution(int direction)
    {
        if (SettingsVaultBridge.Instance == null || resolutionPresets.Count == 0) return;

        SettingsVaultBridge.Instance.StepRotation(resolutionSettingId, direction, autoSave: applyImmediatelyOnClick);
        RefreshUI();

        if (applyImmediatelyOnClick)
            ApplyCurrentDisplaySettings();
    }

    // =========================================================================
    // 6. APPLY & REFRESH
    // =========================================================================

    public void RefreshAndApplyAll()
    {
        RefreshUI();
        ApplyCurrentDisplaySettings();
    }

    public void RefreshUI()
    {
        if (SettingsVaultBridge.Instance == null) return;

        if (fullscreenStateText != null)
            fullscreenStateText.text = SettingsVaultBridge.Instance.GetDisplayLabel(fullscreenSettingId);

        if (resolutionLabelText != null)
        {
            int idx = GetClampedResolutionIndex();
            resolutionLabelText.text = resolutionPresets.Count > 0
                ? resolutionPresets[idx].label
                : SettingsVaultBridge.Instance.GetDisplayLabel(resolutionSettingId);
        }
    }

    public void ApplyCurrentDisplaySettings()
    {
        if (SettingsVaultBridge.Instance == null || resolutionPresets.Count == 0) return;

        bool isFullscreen = SettingsVaultBridge.Instance.GetToggle(fullscreenSettingId);
        int idx = GetClampedResolutionIndex();
        ResolutionPreset preset = resolutionPresets[idx];

        Screen.SetResolution(preset.width, preset.height, isFullscreen);
        Debug.Log($"[DisplayControl] Applied {preset.width}x{preset.height} | Fullscreen={isFullscreen}");
    }

    private int GetClampedResolutionIndex()
    {
        int raw = SettingsVaultBridge.Instance != null
            ? SettingsVaultBridge.Instance.GetInt(resolutionSettingId, 2)
            : 2;

        return Mathf.Clamp(raw, 0, Mathf.Max(0, resolutionPresets.Count - 1));
    }

    // =========================================================================
    // 7. STANDALONE INSPECTOR TEST BENCH
    // =========================================================================

    [ContextMenu("Test 1: Toggle Fullscreen")]
    private void TestToggleFullscreen() => OnClickToggleFullscreen();

    [ContextMenu("Test 2: Next Resolution (+)")]
    private void TestNextRes() => OnClickResolutionNext();

    [ContextMenu("Test 3: Apply & Log Current Display")]
    private void TestApply() => ApplyCurrentDisplaySettings();
}