using System;
using System.Collections.Generic;
using UnityEngine;

public enum SettingControlType
{
    Toggle,     // Strictly 0 = OFF, 1 = ON
    Rotation,   // Cycles 0 .. optionLabels.Count - 1 (e.g., Low / Mid / High / Ultima)
    Integer     // Generic int for future keybinds (KeyCode cast to int), sliders, or misc
}

[Serializable]
public class SettingSchemaEntry
{
    public string id;
    public string category = "graphics"; // e.g., display, graphics, audio, keybind
    public SettingControlType controlType = SettingControlType.Toggle;
    public int defaultValue = 0;

    [Tooltip("Used for Rotation settings (e.g. Low, Mid, High, Ultima). Ignored for Toggle.")]
    public List<string> optionLabels = new List<string>();
}

[Serializable]
public class LiveSettingRecord
{
    public string id;
    public string category;
    public int value;
    public string displayLabel;
}

/// <summary>
/// F1: Scalable, integer-only settings datastore bridge over SaveVault.
/// Supports Toggle (0/1), Rotation (table index), and Integer (keybinds/misc)
/// without hardcoding any setting keys in code.
/// </summary>
public class SettingsVaultBridge : MonoBehaviour
{
    public static SettingsVaultBridge Instance { get; private set; }

    // =========================================================================
    // 1. DEVELOPER SETTINGS REGISTRY (Add Any Future Settings Here)
    // =========================================================================

    [Header("1. Developer Settings Registry (Add Settings Here)")]
    [SerializeField]
    private List<SettingSchemaEntry> settingSchema = new List<SettingSchemaEntry>
    {
        // --- Display (F3) ---
        new SettingSchemaEntry {
            id = "set_fullscreen", category = "display",
            controlType = SettingControlType.Toggle, defaultValue = 1
        },
        new SettingSchemaEntry {
            id = "set_resolution", category = "display",
            controlType = SettingControlType.Rotation, defaultValue = 2,
            optionLabels = new List<string> { "1280x720", "1600x900", "1920x1080", "2560x1440" }
        },

        // --- Graphics / Render Telemetry (F4) ---
        new SettingSchemaEntry {
            id = "set_quality", category = "graphics",
            controlType = SettingControlType.Rotation, defaultValue = 2,
            optionLabels = new List<string> { "Low", "Mid", "High", "Ultima" }
        },
        new SettingSchemaEntry {
            id = "set_vsync", category = "graphics",
            controlType = SettingControlType.Toggle, defaultValue = 0
        },
        new SettingSchemaEntry {
            id = "set_target_fps", category = "graphics",
            controlType = SettingControlType.Rotation, defaultValue = 1,
            optionLabels = new List<string> { "30", "60", "120", "Uncapped" }
        },
        new SettingSchemaEntry {
            id = "set_pixel_perfect", category = "graphics",
            controlType = SettingControlType.Toggle, defaultValue = 1
        },
        new SettingSchemaEntry {
            id = "set_fps_overlay", category = "graphics",
            controlType = SettingControlType.Toggle, defaultValue = 0
        },
        new SettingSchemaEntry {
            id = "set_shake", category = "graphics",
            controlType = SettingControlType.Rotation, defaultValue = 2,
            optionLabels = new List<string> { "0%", "50%", "100%", "150%" }
        },

        // --- Audio (F6) ---
        new SettingSchemaEntry {
            id = "set_vol_master", category = "audio",
            controlType = SettingControlType.Integer, defaultValue = 100
        },
        new SettingSchemaEntry {
            id = "set_vol_sfx", category = "audio",
            controlType = SettingControlType.Integer, defaultValue = 100
        },
        new SettingSchemaEntry {
            id = "set_vol_ambience", category = "audio",
            controlType = SettingControlType.Integer, defaultValue = 80
        },
        new SettingSchemaEntry {
            id = "set_vol_ui", category = "audio",
            controlType = SettingControlType.Integer, defaultValue = 100
        },
        new SettingSchemaEntry {
            id = "set_audio_sync", category = "audio",
            controlType = SettingControlType.Toggle, defaultValue = 1
        },
        new SettingSchemaEntry {
            id = "set_audio_mute", category = "audio",
            controlType = SettingControlType.Toggle, defaultValue = 0
        },
        new SettingSchemaEntry {
            id = "set_mute_unfocused", category = "audio",
            controlType = SettingControlType.Toggle, defaultValue = 1
        }
    };

    // =========================================================================
    // 2. RUNTIME LOOKUPS & LIVE DEBUG VIEW
    // =========================================================================

    [Header("2. Live Settings View (Read-Only)")]
    [SerializeField] private List<LiveSettingRecord> liveInspectorView = new List<LiveSettingRecord>();

    [Header("3. Standalone Inspector Test Bench")]
    [SerializeField] private string testSettingId = "set_quality";

    private readonly Dictionary<string, SettingSchemaEntry> schemaLookup = new Dictionary<string, SettingSchemaEntry>();

    // Fired whenever any single setting changes: (id, newValue)
    public event Action<string, int> OnSettingChanged;
    // Fired when an entire profile loads and all settings should be re-applied
    public event Action OnAllSettingsReloaded;

    // =========================================================================
    // LIFECYCLE
    // =========================================================================

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        RebuildSchemaLookup();
    }

    private void OnEnable()
    {
        if (SaveVault.Instance != null)
            SaveVault.Instance.OnProfileLoaded += HandleProfileLoaded;
    }

    private void OnDisable()
    {
        if (SaveVault.Instance != null)
            SaveVault.Instance.OnProfileLoaded -= HandleProfileLoaded;
    }

    private void Start()
    {
        if (SaveVault.Instance != null)
        {
            SaveVault.Instance.OnProfileLoaded -= HandleProfileLoaded;
            SaveVault.Instance.OnProfileLoaded += HandleProfileLoaded;
        }

        RefreshLiveInspectorView();
        OnAllSettingsReloaded?.Invoke();
    }

    private void HandleProfileLoaded(string profileName)
    {
        Debug.Log($"[SettingsVaultBridge] Profile '{profileName}' loaded. Refreshing all settings...");
        RefreshLiveInspectorView();
        OnAllSettingsReloaded?.Invoke();
    }

    private void RebuildSchemaLookup()
    {
        schemaLookup.Clear();
        foreach (var entry in settingSchema)
        {
            if (string.IsNullOrWhiteSpace(entry.id)) continue;
            schemaLookup[entry.id.Trim()] = entry;
        }
    }

    // =========================================================================
    // GENERIC READ / WRITE API (Toggle, Rotation, Integer)
    // =========================================================================

    public int GetInt(string id, int fallback = 0)
    {
        int defaultVal = schemaLookup.TryGetValue(id, out var entry) ? entry.defaultValue : fallback;
        return SaveVault.Instance != null ? SaveVault.Instance.GetVar(id, defaultVal) : defaultVal;
    }

    public bool GetToggle(string id) => GetInt(id, 0) == 1;

    public string GetDisplayLabel(string id)
    {
        int val = GetInt(id, 0);
        if (!schemaLookup.TryGetValue(id, out var entry)) return val.ToString();

        if (entry.controlType == SettingControlType.Toggle)
            return val == 1 ? "ON" : "OFF";

        if (entry.controlType == SettingControlType.Rotation && entry.optionLabels != null && entry.optionLabels.Count > 0)
        {
            int idx = Mathf.Clamp(val, 0, entry.optionLabels.Count - 1);
            return entry.optionLabels[idx];
        }

        return val.ToString();
    }

    public void SetInt(string id, int value, bool autoSave = false)
    {
        string category = schemaLookup.TryGetValue(id, out var entry) ? entry.category : "settings";

        if (SaveVault.Instance != null)
        {
            SaveVault.Instance.SetVar(id, value, category);
            if (autoSave && SaveVault.Instance.HasActiveProfile)
                SaveVault.Instance.SaveCurrentProfile();
        }

        RefreshLiveInspectorView();
        OnSettingChanged?.Invoke(id, value);
    }

    /// <summary>Flips a Toggle setting between 0 (OFF) and 1 (ON).</summary>
    public int FlipToggle(string id, bool autoSave = false)
    {
        int next = GetInt(id, 0) == 1 ? 0 : 1;
        SetInt(id, next, autoSave);
        return next;
    }

    /// <summary>Steps a Rotation setting by +1 or -1, wrapping cleanly around its table.</summary>
    public int StepRotation(string id, int direction, bool autoSave = false)
    {
        if (!schemaLookup.TryGetValue(id, out var entry) || entry.optionLabels == null || entry.optionLabels.Count == 0)
            return GetInt(id, 0);

        int count = entry.optionLabels.Count;
        int current = GetInt(id, entry.defaultValue);
        int next = (current + direction) % count;
        if (next < 0) next += count;

        SetInt(id, next, autoSave);
        return next;
    }

    public void SaveAllToActiveProfile()
    {
        if (SaveVault.Instance != null && SaveVault.Instance.HasActiveProfile)
            SaveVault.Instance.SaveCurrentProfile();
    }

    private void RefreshLiveInspectorView()
    {
        liveInspectorView.Clear();
        foreach (var entry in settingSchema)
        {
            if (string.IsNullOrWhiteSpace(entry.id)) continue;
            liveInspectorView.Add(new LiveSettingRecord
            {
                id = entry.id,
                category = entry.category,
                value = GetInt(entry.id, entry.defaultValue),
                displayLabel = GetDisplayLabel(entry.id)
            });
        }
    }

    // =========================================================================
    // STANDALONE INSPECTOR TEST BENCH
    // =========================================================================

    [ContextMenu("Test 1: Step Rotation / Flip Test Setting (+)")]
    private void TestStepForward()
    {
        if (!schemaLookup.TryGetValue(testSettingId, out var entry))
        {
            Debug.LogWarning($"[SettingsVaultBridge TEST] Unknown id '{testSettingId}'");
            return;
        }

        if (entry.controlType == SettingControlType.Toggle)
            FlipToggle(testSettingId);
        else if (entry.controlType == SettingControlType.Rotation)
            StepRotation(testSettingId, 1);

        Debug.Log($"[SettingsVaultBridge TEST] '{testSettingId}' is now '{GetDisplayLabel(testSettingId)}' (raw={GetInt(testSettingId)})");
    }

    [ContextMenu("Test 2: Print Full Settings Table")]
    private void TestPrintTable()
    {
        string dump = "=== SETTINGS VAULT DUMP ===\n";
        foreach (var entry in settingSchema)
            dump += $"  [{entry.category}] {entry.id} ({entry.controlType}) = {GetInt(entry.id)} -> \"{GetDisplayLabel(entry.id)}\"\n";
        Debug.Log(dump);
    }

    [ContextMenu("Test 3: Save Settings To Active Profile")]
    private void TestSave() => SaveAllToActiveProfile();
}