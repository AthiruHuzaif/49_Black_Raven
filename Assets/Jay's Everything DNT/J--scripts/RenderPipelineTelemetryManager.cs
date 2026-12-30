using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// F4: Render Pipeline Telemetry Orchestrator.
/// Every setting has its own isolated Apply button to prevent false saves or wiring breaks.
/// </summary>
public class RenderPipelineTelemetryManager : MonoBehaviour
{
    public static float ScreenShakeMultiplier { get; private set; } = 1.0f;
    public static bool IsPixelPerfectEnabled { get; private set; } = true;
    public static bool IsFpsOverlayRequested { get; private set; } = false;

    [Header("1. SettingsVaultBridge Keys")]
    [SerializeField] private string qualitySettingId = "set_quality";
    [SerializeField] private string vsyncSettingId = "set_vsync";
    [SerializeField] private string targetFpsSettingId = "set_target_fps";
    [SerializeField] private string pixelPerfectSettingId = "set_pixel_perfect";
    [SerializeField] private string fpsOverlaySettingId = "set_fps_overlay";
    [SerializeField] private string shakeSettingId = "set_shake";

    [Header("2. Discrete Telemetry Tables")]
    [SerializeField] private List<int> targetFpsValues = new List<int> { 30, 60, 120, -1 };
    [SerializeField] private List<float> shakeMultipliers = new List<float> { 0f, 0.5f, 1.0f, 1.5f };

    [Header("3. Quality Preset")]
    [SerializeField] private Button qualityPrevButton;
    [SerializeField] private Button qualityNextButton;
    [SerializeField] private Button qualityApplyButton;
    [SerializeField] private TMP_Text qualityLabelText;

    [Header("4. V-Sync Toggle (Single ON/OFF)")]
    [SerializeField] private Button vsyncToggleButton;
    [SerializeField] private Button vsyncApplyButton;
    [SerializeField] private TMP_Text vsyncStateText;

    [Header("5. Target Frame Rate")]
    [SerializeField] private Button targetFpsPrevButton;
    [SerializeField] private Button targetFpsNextButton;
    [SerializeField] private Button targetFpsApplyButton;
    [SerializeField] private TMP_Text targetFpsLabelText;

    [Header("6. Pixel Perfect Camera Toggle (Single ON/OFF)")]
    [SerializeField] private Button pixelPerfectToggleButton;
    [SerializeField] private Button pixelPerfectApplyButton;
    [SerializeField] private TMP_Text pixelPerfectStateText;

    [Header("7. FPS Counter Overlay Toggle (Single ON/OFF)")]
    [SerializeField] private Button fpsOverlayToggleButton;
    [SerializeField] private Button fpsOverlayApplyButton;
    [SerializeField] private TMP_Text fpsOverlayStateText;

    [Header("8. Screen Shake Multiplier")]
    [SerializeField] private Button shakePrevButton;
    [SerializeField] private Button shakeNextButton;
    [SerializeField] private Button shakeApplyButton;
    [SerializeField] private TMP_Text shakeLabelText;

    // Pending (staged) values so nothing saves until that row's own Apply button is clicked
    private int pendingQuality;
    private int pendingVsync;
    private int pendingTargetFps;
    private int pendingPixelPerfect;
    private int pendingFpsOverlay;
    private int pendingShake;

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
        // Step/Toggle buttons (only change pending UI state)
        WireButton(qualityPrevButton, () => { pendingQuality = WrapIndex(pendingQuality - 1, 4); RefreshUI(); });
        WireButton(qualityNextButton, () => { pendingQuality = WrapIndex(pendingQuality + 1, 4); RefreshUI(); });
        WireButton(vsyncToggleButton, () => { pendingVsync = Flip(pendingVsync); RefreshUI(); ApplyVSync(); });
        WireButton(pixelPerfectToggleButton, () => { pendingPixelPerfect = Flip(pendingPixelPerfect); RefreshUI(); ApplyPixelPerfect(); });
        WireButton(fpsOverlayToggleButton, () => { pendingFpsOverlay = Flip(pendingFpsOverlay); RefreshUI(); ApplyFpsOverlay(); });
        WireButton(targetFpsPrevButton, () => { pendingTargetFps = WrapIndex(pendingTargetFps - 1, targetFpsValues.Count); RefreshUI(); });
        WireButton(targetFpsNextButton, () => { pendingTargetFps = WrapIndex(pendingTargetFps + 1, targetFpsValues.Count); RefreshUI(); });
        WireButton(shakePrevButton, () => { pendingShake = WrapIndex(pendingShake - 1, shakeMultipliers.Count); RefreshUI(); });
        WireButton(shakeNextButton, () => { pendingShake = WrapIndex(pendingShake + 1, shakeMultipliers.Count); RefreshUI(); });

        // Isolated per-setting Apply buttons
        WireButton(qualityApplyButton, ApplyQuality);
        WireButton(vsyncApplyButton, ApplyVSync);
        WireButton(targetFpsApplyButton, ApplyTargetFps);
        WireButton(pixelPerfectApplyButton, ApplyPixelPerfect);
        WireButton(fpsOverlayApplyButton, ApplyFpsOverlay);
        WireButton(shakeApplyButton, ApplyShake);

        LoadFromVaultAndApplyAll();
    }

    private void WireButton(Button btn, UnityEngine.Events.UnityAction action)
    {
        if (btn == null) return;
        btn.onClick.RemoveListener(action);
        btn.onClick.AddListener(action);
    }

    private int WrapIndex(int idx, int count)
    {
        if (count <= 0) return 0;
        idx %= count;
        return idx < 0 ? idx + count : idx;
    }

    private int Flip(int val) => val == 1 ? 0 : 1;

    public void LoadFromVaultAndApplyAll()
    {
        if (SettingsVaultBridge.Instance == null) return;

        pendingQuality = SettingsVaultBridge.Instance.GetInt(qualitySettingId, 2);
        pendingVsync = SettingsVaultBridge.Instance.GetInt(vsyncSettingId, 0);
        pendingTargetFps = SettingsVaultBridge.Instance.GetInt(targetFpsSettingId, 1);
        pendingPixelPerfect = SettingsVaultBridge.Instance.GetInt(pixelPerfectSettingId, 1);
        pendingFpsOverlay = SettingsVaultBridge.Instance.GetInt(fpsOverlaySettingId, 0);
        pendingShake = SettingsVaultBridge.Instance.GetInt(shakeSettingId, 2);

        RefreshUI();
        ApplyQuality();
        ApplyVSync();
        ApplyTargetFps();
        ApplyPixelPerfect();
        ApplyFpsOverlay();
        ApplyShake();
    }

    public void RefreshUI()
    {
        string[] qualityNames = { "Low", "Mid", "High", "Ultima" };
        string[] fpsNames = { "30", "60", "120", "Uncapped" };
        string[] shakeNames = { "0%", "50%", "100%", "150%" };

        if (qualityLabelText != null) qualityLabelText.text = qualityNames[Mathf.Clamp(pendingQuality, 0, qualityNames.Length - 1)];
        if (vsyncStateText != null) vsyncStateText.text = pendingVsync == 1 ? "ON" : "OFF";
        if (targetFpsLabelText != null) targetFpsLabelText.text = fpsNames[Mathf.Clamp(pendingTargetFps, 0, fpsNames.Length - 1)];
        if (pixelPerfectStateText != null) pixelPerfectStateText.text = pendingPixelPerfect == 1 ? "ON" : "OFF";
        if (fpsOverlayStateText != null) fpsOverlayStateText.text = pendingFpsOverlay == 1 ? "ON" : "OFF";
        if (shakeLabelText != null) shakeLabelText.text = shakeNames[Mathf.Clamp(pendingShake, 0, shakeNames.Length - 1)];
    }

    // --- Isolated Apply Methods ---

    public void ApplyQuality()
    {
        int maxQuality = Mathf.Max(0, QualitySettings.names.Length - 1);
        QualitySettings.SetQualityLevel(Mathf.Clamp(pendingQuality, 0, maxQuality), true);
        SettingsVaultBridge.Instance?.SetInt(qualitySettingId, pendingQuality, autoSave: true);
        Debug.Log($"[F4] Applied Quality = {pendingQuality}");
    }

    public void ApplyVSync()
    {
        QualitySettings.vSyncCount = pendingVsync == 1 ? 1 : 0;
        SettingsVaultBridge.Instance?.SetInt(vsyncSettingId, pendingVsync, autoSave: true);
        Debug.Log($"[F4] Applied V-Sync = {(pendingVsync == 1 ? "ON" : "OFF")}");
    }

    public void ApplyTargetFps()
    {
        int idx = Mathf.Clamp(pendingTargetFps, 0, Mathf.Max(0, targetFpsValues.Count - 1));
        int fps = targetFpsValues.Count > 0 ? targetFpsValues[idx] : 60;
        Application.targetFrameRate = fps;
        SettingsVaultBridge.Instance?.SetInt(targetFpsSettingId, pendingTargetFps, autoSave: true);
        Debug.Log($"[F4] Applied Target FPS = {fps}");
    }

    public void ApplyPixelPerfect()
    {
        IsPixelPerfectEnabled = pendingPixelPerfect == 1;
        SettingsVaultBridge.Instance?.SetInt(pixelPerfectSettingId, pendingPixelPerfect, autoSave: true);
        Debug.Log($"[F4] Applied Pixel Perfect = {IsPixelPerfectEnabled}");
    }

    public void ApplyFpsOverlay()
    {
        IsFpsOverlayRequested = pendingFpsOverlay == 1;
        SettingsVaultBridge.Instance?.SetInt(fpsOverlaySettingId, pendingFpsOverlay, autoSave: true);
        Debug.Log($"[F4] Applied FPS Overlay = {IsFpsOverlayRequested}");
    }

    public void ApplyShake()
    {
        int idx = Mathf.Clamp(pendingShake, 0, Mathf.Max(0, shakeMultipliers.Count - 1));
        ScreenShakeMultiplier = shakeMultipliers.Count > 0 ? shakeMultipliers[idx] : 1.0f;
        SettingsVaultBridge.Instance?.SetInt(shakeSettingId, pendingShake, autoSave: true);
        Debug.Log($"[F4] Applied Screen Shake = {ScreenShakeMultiplier:0.00}x");
    }
}