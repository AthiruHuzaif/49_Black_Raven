using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// F4: Render Pipeline Telemetry Orchestrator.
/// Manages Quality Preset, V-Sync, Target Frame Rate, Pixel Perfect Camera priority read,
/// FPS Overlay visibility flag, and Screen Shake Multiplier via SettingsVaultBridge.
/// </summary>
public class RenderPipelineTelemetryOrchestrator : MonoBehaviour
{
    // =========================================================================
    // 1. STATIC TELEMETRY (Readable by Any Teammate Gameplay Script)
    // =========================================================================

    public static float ScreenShakeMultiplier { get; private set; } = 1.0f;
    public static bool IsPixelPerfectEnabled { get; private set; } = true;
    public static bool IsFpsOverlayRequested { get; private set; } = false;

    // =========================================================================
    // 2. SETTINGS VAULT KEYS (Matches SettingsVaultBridge Schema)
    // =========================================================================

    [Header("1. SettingsVaultBridge Keys")]
    [SerializeField] private string qualitySettingId = "set_quality";
    [SerializeField] private string vsyncSettingId = "set_vsync";
    [SerializeField] private string targetFpsSettingId = "set_target_fps";
    [SerializeField] private string pixelPerfectSettingId = "set_pixel_perfect";
    [SerializeField] private string fpsOverlaySettingId = "set_fps_overlay";
    [SerializeField] private string shakeSettingId = "set_shake";

    // =========================================================================
    // 3. DISCRETE VALUE TABLES (Order Matches SettingsVaultBridge optionLabels)
    // =========================================================================

    [Header("2. Discrete Telemetry Tables")]
    [SerializeField] private List<int> targetFpsValues = new List<int> { 30, 60, 120, -1 }; // -1 = Uncapped
    [SerializeField] private List<float> shakeMultipliers = new List<float> { 0f, 0.5f, 1.0f, 1.5f };

    // =========================================================================
    // 4. UI REFERENCES (All Rotators & Single ON/OFF Toggles)
    // =========================================================================

    [Header("3. Quality Preset (< [Low/Mid/High/Ultima] >)")]
    [SerializeField] private Button qualityPrevButton;
    [SerializeField] private Button qualityNextButton;
    [SerializeField] private TMP_Text qualityLabelText;

    [Header("4. V-Sync Toggle (Single ON/OFF Button)")]
    [SerializeField] private Button vsyncToggleButton;
    [SerializeField] private TMP_Text vsyncStateText;

    [Header("5. Target Frame Rate (< [30/60/120/Uncapped] >)")]
    [SerializeField] private Button targetFpsPrevButton;
    [SerializeField] private Button targetFpsNextButton;
    [SerializeField] private TMP_Text targetFpsLabelText;

    [Header("6. Pixel Perfect Camera Toggle (Single ON/OFF Button)")]
    [SerializeField] private Button pixelPerfectToggleButton;
    [SerializeField] private TMP_Text pixelPerfectStateText;

    [Header("7. FPS Counter Overlay Toggle (Single ON/OFF Button)")]
    [SerializeField] private Button fpsOverlayToggleButton;
    [SerializeField] private TMP_Text fpsOverlayStateText;

    [Header("8. Screen Shake Multiplier (< [0%/50%/100%/150%] >)")]
    [SerializeField] private Button shakePrevButton;
    [SerializeField] private Button shakeNextButton;
    [SerializeField] private TMP_Text shakeLabelText;

    [Header("9. Apply Behavior")]
    [SerializeField] private bool applyImmediatelyOnClick = true;
    [SerializeField] private Button proceedApplyButton;

    // =========================================================================
    // 5. LIFECYCLE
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
        WireButton(qualityPrevButton, () => StepAndApply(qualitySettingId, -1));
        WireButton(qualityNextButton, () => StepAndApply(qualitySettingId, 1));
        WireButton(vsyncToggleButton, () => FlipAndApply(vsyncSettingId));
        WireButton(targetFpsPrevButton, () => StepAndApply(targetFpsSettingId, -1));
        WireButton(targetFpsNextButton, () => StepAndApply(targetFpsSettingId, 1));
        WireButton(pixelPerfectToggleButton, () => FlipAndApply(pixelPerfectSettingId));
        WireButton(fpsOverlayToggleButton, () => FlipAndApply(fpsOverlaySettingId));
        WireButton(shakePrevButton, () => StepAndApply(shakeSettingId, -1));
        WireButton(shakeNextButton, () => StepAndApply(shakeSettingId, 1));
        WireButton(proceedApplyButton, ApplyAllTelemetry);

        RefreshAndApplyAll();
    }

    private void WireButton(Button btn, UnityEngine.Events.UnityAction action)
    {
        if (btn == null) return;
        btn.onClick.RemoveListener(action);
        btn.onClick.AddListener(action);
    }

    // =========================================================================
    // 6. GENERIC STEP / FLIP DISPATCHERS
    // =========================================================================

    private void StepAndApply(string settingId, int direction)
    {
        if (SettingsVaultBridge.Instance == null) return;

        SettingsVaultBridge.Instance.StepRotation(settingId, direction, autoSave: applyImmediatelyOnClick);
        RefreshUI();

        if (applyImmediatelyOnClick)
            ApplyAllTelemetry();
    }

    private void FlipAndApply(string settingId)
    {
        if (SettingsVaultBridge.Instance == null) return;

        SettingsVaultBridge.Instance.FlipToggle(settingId, autoSave: applyImmediatelyOnClick);
        RefreshUI();

        if (applyImmediatelyOnClick)
            ApplyAllTelemetry();
    }

    // =========================================================================
    // 7. APPLY & REFRESH PIPELINE
    // =========================================================================

    public void RefreshAndApplyAll()
    {
        RefreshUI();
        ApplyAllTelemetry();
    }

    public void RefreshUI()
    {
        if (SettingsVaultBridge.Instance == null) return;

        SetLabel(qualityLabelText, qualitySettingId);
        SetLabel(vsyncStateText, vsyncSettingId);
        SetLabel(targetFpsLabelText, targetFpsSettingId);
        SetLabel(pixelPerfectStateText, pixelPerfectSettingId);
        SetLabel(fpsOverlayStateText, fpsOverlaySettingId);
        SetLabel(shakeLabelText, shakeSettingId);
    }

    private void SetLabel(TMP_Text target, string settingId)
    {
        if (target != null && SettingsVaultBridge.Instance != null)
            target.text = SettingsVaultBridge.Instance.GetDisplayLabel(settingId);
    }

    public void ApplyAllTelemetry()
    {
        if (SettingsVaultBridge.Instance == null) return;

        // 1. Quality Preset (clamped safely to project's defined Quality Levels)
        int qualityIdx = SettingsVaultBridge.Instance.GetInt(qualitySettingId, 2);
        int maxQuality = Mathf.Max(0, QualitySettings.names.Length - 1);
        QualitySettings.SetQualityLevel(Mathf.Clamp(qualityIdx, 0, maxQuality), true);

        // 2. V-Sync (0 = Off, 1 = Every V-Blank)
        bool vsyncOn = SettingsVaultBridge.Instance.GetToggle(vsyncSettingId);
        QualitySettings.vSyncCount = vsyncOn ? 1 : 0;

        // 3. Target Frame Rate (only actively caps when V-Sync is OFF)
        int fpsIdx = Mathf.Clamp(
            SettingsVaultBridge.Instance.GetInt(targetFpsSettingId, 1),
            0, Mathf.Max(0, targetFpsValues.Count - 1)
        );
        int desiredFps = targetFpsValues.Count > 0 ? targetFpsValues[fpsIdx] : 60;
        Application.targetFrameRate = desiredFps;

        // 4. Pixel Perfect Camera priority read flag
        IsPixelPerfectEnabled = SettingsVaultBridge.Instance.GetToggle(pixelPerfectSettingId);

        // 5. FPS Overlay visibility flag (consumed by F5 FpsCounterOverlay)
        IsFpsOverlayRequested = SettingsVaultBridge.Instance.GetToggle(fpsOverlaySettingId);

        // 6. Screen Shake Multiplier (consumed by teammate camera scripts)
        int shakeIdx = Mathf.Clamp(
            SettingsVaultBridge.Instance.GetInt(shakeSettingId, 2),
            0, Mathf.Max(0, shakeMultipliers.Count - 1)
        );
        ScreenShakeMultiplier = shakeMultipliers.Count > 0 ? shakeMultipliers[shakeIdx] : 1.0f;

        Debug.Log(
            $"[RenderPipelineTelemetryOrchestrator] Applied -> " +
            $"Quality={QualitySettings.GetQualityLevel()} | VSync={vsyncOn} | " +
            $"TargetFPS={desiredFps} | PixelPerfect={IsPixelPerfectEnabled} | " +
            $"FpsOverlay={IsFpsOverlayRequested} | Shake={ScreenShakeMultiplier:0.00}x"
        );
    }

    // =========================================================================
    // 8. STANDALONE INSPECTOR TEST BENCH
    // =========================================================================

    [ContextMenu("Test 1: Toggle V-Sync")]
    private void TestToggleVSync() => FlipAndApply(vsyncSettingId);

    [ContextMenu("Test 2: Cycle Target FPS (+)")]
    private void TestCycleFps() => StepAndApply(targetFpsSettingId, 1);

    [ContextMenu("Test 3: Apply & Print Telemetry State")]
    private void TestApplyAll() => ApplyAllTelemetry();
}