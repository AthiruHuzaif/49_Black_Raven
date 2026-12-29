using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// F6: Audio Tab inside canvset.
/// Uses isolated per-setting Apply buttons. Only Master Apply performs a bulk update
/// on SFX/Ambience/UI—and strictly when Audio Sync is ON.
/// </summary>
public class SettingsAudioTabUI : MonoBehaviour
{
    public static float EffectiveMasterVolume { get; private set; } = 1f;
    public static float EffectiveSfxVolume { get; private set; } = 1f;
    public static float EffectiveAmbienceVolume { get; private set; } = 0.8f;
    public static float EffectiveUiVolume { get; private set; } = 1f;
    public static bool IsMuted { get; private set; } = false;

    [Header("1. SettingsVaultBridge Keys")]
    [SerializeField] private string masterVolId = "set_vol_master";
    [SerializeField] private string sfxVolId = "set_vol_sfx";
    [SerializeField] private string ambienceVolId = "set_vol_ambience";
    [SerializeField] private string uiVolId = "set_vol_ui";
    [SerializeField] private string audioSyncId = "set_audio_sync";
    [SerializeField] private string muteId = "set_audio_mute";
    [SerializeField] private string muteUnfocusedId = "set_mute_unfocused";

    [Header("2. Step Tuning")]
    [SerializeField] private int volumeStepAmount = 10;
    [SerializeField] private string percentFormat = "{0}%";

    [Header("3. Master Volume")]
    [SerializeField] private Button masterPrevButton;
    [SerializeField] private Button masterNextButton;
    [SerializeField] private Button masterApplyButton;
    [SerializeField] private TMP_Text masterLabelText;

    [Header("4. SFX Volume")]
    [SerializeField] private Button sfxPrevButton;
    [SerializeField] private Button sfxNextButton;
    [SerializeField] private Button sfxApplyButton;
    [SerializeField] private TMP_Text sfxLabelText;

    [Header("5. Background Ambience Volume")]
    [SerializeField] private Button ambiencePrevButton;
    [SerializeField] private Button ambienceNextButton;
    [SerializeField] private Button ambienceApplyButton;
    [SerializeField] private TMP_Text ambienceLabelText;

    [Header("6. Menu UI Volume")]
    [SerializeField] private Button uiPrevButton;
    [SerializeField] private Button uiNextButton;
    [SerializeField] private Button uiApplyButton;
    [SerializeField] private TMP_Text uiLabelText;

    [Header("7. Audio Sync Toggle (ON/OFF)")]
    [SerializeField] private Button audioSyncToggleButton;
    [SerializeField] private Button audioSyncApplyButton;
    [SerializeField] private TMP_Text audioSyncStateText;

    [Header("8. Priority Mute Toggle (ON/OFF)")]
    [SerializeField] private Button muteToggleButton;
    [SerializeField] private Button muteApplyButton;
    [SerializeField] private TMP_Text muteStateText;

    [Header("9. Mute-While-Unfocused Toggle (ON/OFF)")]
    [SerializeField] private Button muteUnfocusedToggleButton;
    [SerializeField] private Button muteUnfocusedApplyButton;
    [SerializeField] private TMP_Text muteUnfocusedStateText;

    // Pending UI values (staged until that row's Apply button is pressed)
    private int pendingMaster;
    private int pendingSfx;
    private int pendingAmbience;
    private int pendingUi;
    private int pendingAudioSync;
    private int pendingMute;
    private int pendingMuteUnfocused;

    private bool isAppFocused = true;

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
        WireButton(masterPrevButton, () => { pendingMaster = ClampVol(pendingMaster - volumeStepAmount); RefreshUI(); });
        WireButton(masterNextButton, () => { pendingMaster = ClampVol(pendingMaster + volumeStepAmount); RefreshUI(); });
        WireButton(sfxPrevButton, () => { pendingSfx = ClampVol(pendingSfx - volumeStepAmount); RefreshUI(); });
        WireButton(sfxNextButton, () => { pendingSfx = ClampVol(pendingSfx + volumeStepAmount); RefreshUI(); });
        WireButton(ambiencePrevButton, () => { pendingAmbience = ClampVol(pendingAmbience - volumeStepAmount); RefreshUI(); });
        WireButton(ambienceNextButton, () => { pendingAmbience = ClampVol(pendingAmbience + volumeStepAmount); RefreshUI(); });
        WireButton(uiPrevButton, () => { pendingUi = ClampVol(pendingUi - volumeStepAmount); RefreshUI(); });
        WireButton(uiNextButton, () => { pendingUi = ClampVol(pendingUi + volumeStepAmount); RefreshUI(); });

        WireButton(audioSyncToggleButton, () => { pendingAudioSync = Flip(pendingAudioSync); RefreshUI(); ApplyAudioSync(); });
        WireButton(muteToggleButton, () => { pendingMute = Flip(pendingMute); RefreshUI(); ApplyMute(); });
        WireButton(muteUnfocusedToggleButton, () => { pendingMuteUnfocused = Flip(pendingMuteUnfocused); RefreshUI(); ApplyMuteUnfocused(); });

        // Isolated per-setting Apply buttons
        WireButton(masterApplyButton, ApplyMaster);
        WireButton(sfxApplyButton, ApplySfx);
        WireButton(ambienceApplyButton, ApplyAmbience);
        WireButton(uiApplyButton, ApplyUi);
        WireButton(audioSyncApplyButton, ApplyAudioSync);
        WireButton(muteApplyButton, ApplyMute);
        WireButton(muteUnfocusedApplyButton, ApplyMuteUnfocused);

        LoadFromVaultAndApplyAll();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        isAppFocused = hasFocus;
        RecomputeEffectiveVolumes();
    }

    private void WireButton(Button btn, UnityEngine.Events.UnityAction action)
    {
        if (btn == null) return;
        btn.onClick.RemoveListener(action);
        btn.onClick.AddListener(action);
    }

    private int ClampVol(int v) => Mathf.Clamp(v, 0, 100);
    private int Flip(int v) => v == 1 ? 0 : 1;

    public void LoadFromVaultAndApplyAll()
    {
        if (SettingsVaultBridge.Instance == null) return;

        pendingMaster = SettingsVaultBridge.Instance.GetInt(masterVolId, 100);
        pendingSfx = SettingsVaultBridge.Instance.GetInt(sfxVolId, 100);
        pendingAmbience = SettingsVaultBridge.Instance.GetInt(ambienceVolId, 80);
        pendingUi = SettingsVaultBridge.Instance.GetInt(uiVolId, 100);
        pendingAudioSync = SettingsVaultBridge.Instance.GetInt(audioSyncId, 1);
        pendingMute = SettingsVaultBridge.Instance.GetInt(muteId, 0);
        pendingMuteUnfocused = SettingsVaultBridge.Instance.GetInt(muteUnfocusedId, 1);

        RefreshUI();
        RecomputeEffectiveVolumes();
    }

    public void RefreshUI()
    {
        if (masterLabelText != null) masterLabelText.text = string.Format(percentFormat, pendingMaster);
        if (sfxLabelText != null) sfxLabelText.text = string.Format(percentFormat, pendingSfx);
        if (ambienceLabelText != null) ambienceLabelText.text = string.Format(percentFormat, pendingAmbience);
        if (uiLabelText != null) uiLabelText.text = string.Format(percentFormat, pendingUi);

        if (audioSyncStateText != null) audioSyncStateText.text = pendingAudioSync == 1 ? "ON" : "OFF";
        if (muteStateText != null) muteStateText.text = pendingMute == 1 ? "ON" : "OFF";
        if (muteUnfocusedStateText != null) muteUnfocusedStateText.text = pendingMuteUnfocused == 1 ? "ON" : "OFF";
    }

    // --- Isolated Apply Methods ---

    public void ApplyMaster()
    {
        SettingsVaultBridge.Instance?.SetInt(masterVolId, pendingMaster, autoSave: true);

        // THE ONE EXCEPTION: If Audio Sync is ON, Master scales & saves the other 3 channels too.
        bool syncIsOn = SettingsVaultBridge.Instance != null
            ? SettingsVaultBridge.Instance.GetToggle(audioSyncId)
            : (pendingAudioSync == 1);

        if (syncIsOn)
        {
            pendingSfx = pendingMaster;
            pendingAmbience = pendingMaster;
            pendingUi = pendingMaster;

            SettingsVaultBridge.Instance?.SetInt(sfxVolId, pendingSfx, autoSave: false);
            SettingsVaultBridge.Instance?.SetInt(ambienceVolId, pendingAmbience, autoSave: false);
            SettingsVaultBridge.Instance?.SetInt(uiVolId, pendingUi, autoSave: true);

            RefreshUI();
            Debug.Log($"[F6] Master Applied WITH Audio Sync ON -> All channels synced to {pendingMaster}%");
        }
        else
        {
            Debug.Log($"[F6] Master Applied INDEPENDENTLY -> {pendingMaster}% (Audio Sync OFF)");
        }

        RecomputeEffectiveVolumes();
    }

    public void ApplySfx()
    {
        SettingsVaultBridge.Instance?.SetInt(sfxVolId, pendingSfx, autoSave: true);
        RecomputeEffectiveVolumes();
        Debug.Log($"[F6] Applied SFX = {pendingSfx}%");
    }

    public void ApplyAmbience()
    {
        SettingsVaultBridge.Instance?.SetInt(ambienceVolId, pendingAmbience, autoSave: true);
        RecomputeEffectiveVolumes();
        Debug.Log($"[F6] Applied Ambience = {pendingAmbience}%");
    }

    public void ApplyUi()
    {
        SettingsVaultBridge.Instance?.SetInt(uiVolId, pendingUi, autoSave: true);
        RecomputeEffectiveVolumes();
        Debug.Log($"[F6] Applied UI = {pendingUi}%");
    }

    public void ApplyAudioSync()
    {
        SettingsVaultBridge.Instance?.SetInt(audioSyncId, pendingAudioSync, autoSave: true);
        RecomputeEffectiveVolumes();
        Debug.Log($"[F6] Applied Audio Sync = {(pendingAudioSync == 1 ? "ON" : "OFF")}");
    }

    public void ApplyMute()
    {
        SettingsVaultBridge.Instance?.SetInt(muteId, pendingMute, autoSave: true);
        RecomputeEffectiveVolumes();
        Debug.Log($"[F6] Applied Priority Mute = {(pendingMute == 1 ? "ON" : "OFF")}");
    }

    public void ApplyMuteUnfocused()
    {
        SettingsVaultBridge.Instance?.SetInt(muteUnfocusedId, pendingMuteUnfocused, autoSave: true);
        RecomputeEffectiveVolumes();
        Debug.Log($"[F6] Applied Mute-While-Unfocused = {(pendingMuteUnfocused == 1 ? "ON" : "OFF")}");
    }

    private void RecomputeEffectiveVolumes()
    {
        if (SettingsVaultBridge.Instance == null) return;

        float masterRaw = SettingsVaultBridge.Instance.GetInt(masterVolId, 100) / 100f;
        float sfxRaw = SettingsVaultBridge.Instance.GetInt(sfxVolId, 100) / 100f;
        float ambienceRaw = SettingsVaultBridge.Instance.GetInt(ambienceVolId, 80) / 100f;
        float uiRaw = SettingsVaultBridge.Instance.GetInt(uiVolId, 100) / 100f;

        bool syncEnabled = SettingsVaultBridge.Instance.GetToggle(audioSyncId);
        bool manualMuted = SettingsVaultBridge.Instance.GetToggle(muteId);
        bool muteUnfocused = SettingsVaultBridge.Instance.GetToggle(muteUnfocusedId);

        bool unfocusedMuteActive = muteUnfocused && !isAppFocused;
        IsMuted = manualMuted || unfocusedMuteActive;

        AudioListener.volume = IsMuted ? 0f : (syncEnabled ? masterRaw : 1f);

        EffectiveMasterVolume = IsMuted ? 0f : masterRaw;
        EffectiveSfxVolume = IsMuted ? 0f : (syncEnabled ? sfxRaw * masterRaw : sfxRaw);
        EffectiveAmbienceVolume = IsMuted ? 0f : (syncEnabled ? ambienceRaw * masterRaw : ambienceRaw);
        EffectiveUiVolume = IsMuted ? 0f : (syncEnabled ? uiRaw * masterRaw : uiRaw);
    }
}