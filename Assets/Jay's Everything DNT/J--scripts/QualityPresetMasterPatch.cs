using UnityEngine;

/// <summary>
/// F4.5 Patch: One-way Quality Preset Master Controller.
/// When 'set_quality' is applied, it pushes a matching bundle into the other F4 settings
/// (V-Sync, Target FPS, Pixel Perfect, Screen Shake) and refreshes F4's UI.
/// Changing any individual setting afterwards is NOT locked or overwritten.
/// </summary>
public class QualityPresetMasterPatch : MonoBehaviour
{
    [Header("SettingsVaultBridge Keys")]
    [SerializeField] private string qualitySettingId = "set_quality";
    [SerializeField] private string vsyncSettingId = "set_vsync";
    [SerializeField] private string targetFpsSettingId = "set_target_fps";
    [SerializeField] private string pixelPerfectSettingId = "set_pixel_perfect";
    [SerializeField] private string shakeSettingId = "set_shake";

    [Header("Optional Reference (Auto-Found If Blank)")]
    [SerializeField] private RenderPipelineTelemetryManager f4Orchestrator;

    private bool isApplyingPreset = false;

    private void Awake()
    {
        if (f4Orchestrator == null)
            f4Orchestrator = GetComponent<RenderPipelineTelemetryManager>();
    }

    private void OnEnable()
    {
        if (SettingsVaultBridge.Instance != null)
            SettingsVaultBridge.Instance.OnSettingChanged += HandleSettingChanged;
    }

    private void OnDisable()
    {
        if (SettingsVaultBridge.Instance != null)
            SettingsVaultBridge.Instance.OnSettingChanged -= HandleSettingChanged;
    }

    private void Start()
    {
        if (SettingsVaultBridge.Instance != null)
        {
            SettingsVaultBridge.Instance.OnSettingChanged -= HandleSettingChanged;
            SettingsVaultBridge.Instance.OnSettingChanged += HandleSettingChanged;
        }
    }

    private void HandleSettingChanged(string id, int newValue)
    {
        // Only react when Quality Preset itself is applied—never lock individual settings
        if (isApplyingPreset || id != qualitySettingId || SettingsVaultBridge.Instance == null)
            return;

        isApplyingPreset = true;

        // Preset bundles: 0 = Low, 1 = Mid, 2 = High, 3 = Ultima
        switch (newValue)
        {
            case 0: // Low
                ApplyBundle(vsync: 0, fpsIdx: 0, pixelPerfect: 0, shakeIdx: 0); // 30 FPS, Shake 0%
                break;
            case 1: // Mid
                ApplyBundle(vsync: 0, fpsIdx: 1, pixelPerfect: 1, shakeIdx: 1); // 60 FPS, Shake 50%
                break;
            case 2: // High
                ApplyBundle(vsync: 1, fpsIdx: 1, pixelPerfect: 1, shakeIdx: 2); // V-Sync ON, 60 FPS, Shake 100%
                break;
            case 3: // Ultima
                ApplyBundle(vsync: 1, fpsIdx: 3, pixelPerfect: 1, shakeIdx: 3); // V-Sync ON, Uncapped, Shake 150%
                break;
        }

        // Refresh F4 UI labels & Unity telemetry immediately
        if (f4Orchestrator != null)
            f4Orchestrator.LoadFromVaultAndApplyAll();

        isApplyingPreset = false;
        Debug.Log($"[F4.5 QualityPresetMasterPatch] Applied preset bundle for quality index {newValue}.");
    }

    private void ApplyBundle(int vsync, int fpsIdx, int pixelPerfect, int shakeIdx)
    {
        SettingsVaultBridge.Instance.SetInt(vsyncSettingId, vsync, autoSave: false);
        SettingsVaultBridge.Instance.SetInt(targetFpsSettingId, fpsIdx, autoSave: false);
        SettingsVaultBridge.Instance.SetInt(pixelPerfectSettingId, pixelPerfect, autoSave: false);
        SettingsVaultBridge.Instance.SetInt(shakeSettingId, shakeIdx, autoSave: true);
    }
}