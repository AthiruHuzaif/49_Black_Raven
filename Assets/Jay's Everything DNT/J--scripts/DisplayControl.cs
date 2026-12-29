using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// F3: Display Control for the Graphics tab inside canvset.
/// Uses isolated Apply/Toggle behavior and includes an #if UNITY_EDITOR visual preview
/// via Camera.rect so resolution & fullscreen changes are visible in the undocked Game tab.
/// </summary>
public class DisplayControl : MonoBehaviour
{
    [Serializable]
    public struct ResolutionPreset
    {
        public string label;
        public int width;
        public int height;
        [Range(0.5f, 1f)] public float editorPreviewScale; // Visual scale inside Editor Game window
    }

    [Header("1. SettingsVaultBridge Keys")]
    [SerializeField] private string fullscreenSettingId = "set_fullscreen";
    [SerializeField] private string resolutionSettingId = "set_resolution";

    [Header("2. Resolution Presets (Matches SettingsVaultBridge optionLabels)")]
    [SerializeField]
    private List<ResolutionPreset> resolutionPresets = new List<ResolutionPreset>
    {
        new ResolutionPreset { label = "1280x720",  width = 1280, height = 720,  editorPreviewScale = 0.67f },
        new ResolutionPreset { label = "1600x900",  width = 1600, height = 900,  editorPreviewScale = 0.83f },
        new ResolutionPreset { label = "1920x1080", width = 1920, height = 1080, editorPreviewScale = 1.00f },
        new ResolutionPreset { label = "2560x1440", width = 2560, height = 1440, editorPreviewScale = 1.00f }
    };

    [Header("3. Fullscreen Toggle UI (Single ON/OFF Button = Auto-Apply)")]
    [SerializeField] private Button fullscreenToggleButton;
    [SerializeField] private TMP_Text fullscreenStateText;

    [Header("4. Resolution Rotation UI (< [Label] > + Apply)")]
    [SerializeField] private Button resolutionPrevButton;
    [SerializeField] private Button resolutionNextButton;
    [SerializeField] private Button resolutionApplyButton;
    [SerializeField] private TMP_Text resolutionLabelText;

    [Header("5. Editor Preview Options")]
    [SerializeField] private bool enableEditorVisualPreview = true;

    private int pendingFullscreen = 1;
    private int pendingResolutionIndex = 2;

    private void OnEnable()
    {
        if (SettingsVaultBridge.Instance != null)
            SettingsVaultBridge.Instance.OnAllSettingsReloaded += LoadFromVaultAndApplyAll;
    }

    private void OnDisable()
    {
        if (SettingsVaultBridge.Instance != null)
            SettingsVaultBridge.Instance.OnAllSettingsReloaded -= LoadFromVaultAndApplyAll;
    }

    private void Start()
    {
        WireButton(fullscreenToggleButton, OnClickToggleFullscreen);
        WireButton(resolutionPrevButton, () => StepPendingResolution(-1));
        WireButton(resolutionNextButton, () => StepPendingResolution(1));
        WireButton(resolutionApplyButton, ApplyResolution);

        LoadFromVaultAndApplyAll();
    }

    private void WireButton(Button btn, UnityEngine.Events.UnityAction action)
    {
        if (btn == null) return;
        btn.onClick.RemoveListener(action);
        btn.onClick.AddListener(action);
    }

    public void LoadFromVaultAndApplyAll()
    {
        if (SettingsVaultBridge.Instance == null) return;

        pendingFullscreen = SettingsVaultBridge.Instance.GetInt(fullscreenSettingId, 1);
        pendingResolutionIndex = Mathf.Clamp(
            SettingsVaultBridge.Instance.GetInt(resolutionSettingId, 2),
            0, Mathf.Max(0, resolutionPresets.Count - 1)
        );

        RefreshUI();
        ApplyDisplayInternal();
    }

    private void OnClickToggleFullscreen()
    {
        pendingFullscreen = pendingFullscreen == 1 ? 0 : 1;
        SettingsVaultBridge.Instance?.SetInt(fullscreenSettingId, pendingFullscreen, autoSave: true);
        RefreshUI();
        ApplyDisplayInternal();
    }

    private void StepPendingResolution(int direction)
    {
        if (resolutionPresets.Count == 0) return;
        pendingResolutionIndex = (pendingResolutionIndex + direction) % resolutionPresets.Count;
        if (pendingResolutionIndex < 0) pendingResolutionIndex += resolutionPresets.Count;
        RefreshUI();
    }

    public void ApplyResolution()
    {
        SettingsVaultBridge.Instance?.SetInt(resolutionSettingId, pendingResolutionIndex, autoSave: true);
        ApplyDisplayInternal();
    }

    public void RefreshUI()
    {
        if (fullscreenStateText != null)
            fullscreenStateText.text = pendingFullscreen == 1 ? "ON" : "OFF";

        if (resolutionLabelText != null && resolutionPresets.Count > 0)
            resolutionLabelText.text = resolutionPresets[Mathf.Clamp(pendingResolutionIndex, 0, resolutionPresets.Count - 1)].label;
    }

    private void ApplyDisplayInternal()
    {
        if (resolutionPresets.Count == 0) return;

        bool isFullscreen = pendingFullscreen == 1;
        ResolutionPreset preset = resolutionPresets[Mathf.Clamp(pendingResolutionIndex, 0, resolutionPresets.Count - 1)];

        // Real standalone build behavior
        Screen.SetResolution(preset.width, preset.height, isFullscreen);

#if UNITY_EDITOR
        // Visual preview inside the undocked Unity Editor Game window
        if (enableEditorVisualPreview && Camera.main != null)
        {
            float scale = isFullscreen ? 1.0f : Mathf.Clamp(preset.editorPreviewScale, 0.5f, 1.0f);
            float offset = (1.0f - scale) * 0.5f;
            Camera.main.rect = new Rect(offset, offset, scale, scale);
        }
#endif

        Debug.Log($"[F3 DisplayControl] Applied {preset.width}x{preset.height} | Fullscreen={isFullscreen}");
    }
}