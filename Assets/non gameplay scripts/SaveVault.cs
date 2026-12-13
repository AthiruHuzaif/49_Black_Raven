using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class VarSchemaEntry
{
    public string id;
    public string category = "stored"; // e.g., stored, progression, unlock
    public int defaultValue = 0;
}

[Serializable]
public class SavedVarRecord
{
    public string id;
    public string category;
    public int value;
}

[Serializable]
public class ProfileSavePayload
{
    public string profileName;
    public string lastSavedUtc;
    public List<SavedVarRecord> variables = new List<SavedVarRecord>();
}

public class SaveVault : MonoBehaviour
{
    public static SaveVault Instance { get; private set; }

    private const string LastProfilePrefKey = "SaveVault_LastProfile";

    [Header("1. Developer Variable Registry (Add Any Variables Here)")]
    [SerializeField]
    private List<VarSchemaEntry> variableSchema = new List<VarSchemaEntry>
    {
        new VarSchemaEntry { id = "labrii", category = "stored", defaultValue = 0 },
        new VarSchemaEntry { id = "scrap", category = "stored", defaultValue = 0 },
        new VarSchemaEntry { id = "pluto-fuel", category = "stored", defaultValue = 0 },
        new VarSchemaEntry { id = "halgunite", category = "stored", defaultValue = 0 },
        new VarSchemaEntry { id = "gaftol salt", category = "stored", defaultValue = 0 },
        new VarSchemaEntry { id = "kalius-9", category = "stored", defaultValue = 0 },
        new VarSchemaEntry { id = "akasa_level", category = "progression", defaultValue = 1 },
        new VarSchemaEntry { id = "akasa_exp", category = "progression", defaultValue = 0 }
    };

    [Header("2. Session Persistence")]
    [Tooltip("Automatically reloads the last used profile when entering Play Mode / booting the game.")]
    [SerializeField] private bool autoLoadLastProfileOnBoot = true;

    [Header("3. Active Session State (Read-Only Live View)")]
    [SerializeField] private string activeProfileName = "";
    [SerializeField] private List<SavedVarRecord> liveInspectorView = new List<SavedVarRecord>();

    [Header("4. Standalone Inspector Test Bench")]
    [SerializeField] private string testProfileName = "Raven49";
    [SerializeField] private string testVarId = "labrii";
    [SerializeField] private int testDeltaAmount = 50;

    private readonly Dictionary<string, int> runtimeVars = new Dictionary<string, int>();
    private readonly Dictionary<string, string> varCategories = new Dictionary<string, string>();

    public event Action<string, int> OnVarChanged;
    public event Action<string> OnProfileLoaded;

    public string ActiveProfileName => activeProfileName;
    public bool HasActiveProfile => !string.IsNullOrEmpty(activeProfileName);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        InitializeFromSchema();

        if (autoLoadLastProfileOnBoot)
        {
            string lastProfile = PlayerPrefs.GetString(LastProfilePrefKey, "");
            if (!string.IsNullOrEmpty(lastProfile) && File.Exists(GetProfileFilePath(lastProfile)))
            {
                Debug.Log($"[SaveVault] Boot auto-load triggered for last profile: '{lastProfile}'");
                LoadProfile(lastProfile);
            }
        }
    }

    public void InitializeFromSchema()
    {
        runtimeVars.Clear();
        varCategories.Clear();

        foreach (var entry in variableSchema)
        {
            if (string.IsNullOrWhiteSpace(entry.id)) continue;
            string key = entry.id.Trim();
            runtimeVars[key] = entry.defaultValue;
            varCategories[key] = string.IsNullOrWhiteSpace(entry.category) ? "stored" : entry.category.Trim();
        }
        RefreshLiveInspectorView();
    }

    // --- Core Read / Write Plugs ---

    public int GetVar(string id, int fallback = 0)
    {
        return runtimeVars.TryGetValue(id, out int val) ? val : fallback;
    }

    public void SetVar(string id, int value, string category = "stored")
    {
        if (string.IsNullOrWhiteSpace(id)) return;
        runtimeVars[id] = value;
        if (!varCategories.ContainsKey(id)) varCategories[id] = category;

        RefreshLiveInspectorView();
        OnVarChanged?.Invoke(id, value);
    }

    public void AddVar(string id, int delta, string category = "stored")
    {
        int current = GetVar(id, 0);
        SetVar(id, current + delta, category);
    }

    public bool TrySpendVar(string id, int cost)
    {
        int current = GetVar(id, 0);
        if (current < cost) return false;
        SetVar(id, current - cost);
        return true;
    }

    // --- Profile Create / Save / Load ---

    public void CreateNewProfile(string profileName)
    {
        if (string.IsNullOrWhiteSpace(profileName))
        {
            Debug.LogWarning("[SaveVault] CreateNewProfile aborted: profileName is empty!");
            return;
        }

        activeProfileName = SanitizeFileName(profileName);
        InitializeFromSchema();
        SaveCurrentProfile();

        PlayerPrefs.SetString(LastProfilePrefKey, activeProfileName);
        PlayerPrefs.Save();

        Debug.Log($"[SaveVault] CREATED new profile '{activeProfileName}' at: {GetProfileFilePath(activeProfileName)}");
        OnProfileLoaded?.Invoke(activeProfileName);
    }

    public void SaveCurrentProfile()
    {
        if (!HasActiveProfile)
        {
            Debug.LogWarning("[SaveVault] SaveCurrentProfile aborted: No active profile set. Run Test 1 (Create) or Load a profile first.");
            return;
        }

        ProfileSavePayload payload = new ProfileSavePayload
        {
            profileName = activeProfileName,
            lastSavedUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss 'UTC'")
        };

        foreach (var kvp in runtimeVars)
        {
            payload.variables.Add(new SavedVarRecord
            {
                id = kvp.Key,
                category = varCategories.TryGetValue(kvp.Key, out string cat) ? cat : "stored",
                value = kvp.Value
            });
        }

        string path = GetProfileFilePath(activeProfileName);
        string json = JsonUtility.ToJson(payload, true);
        File.WriteAllText(path, json);

        Debug.Log($"[SaveVault] SAVED '{activeProfileName}' ({payload.variables.Count} vars, {json.Length} bytes) -> {path}");
    }

    public bool LoadProfile(string profileName)
    {
        if (string.IsNullOrWhiteSpace(profileName))
        {
            Debug.LogWarning("[SaveVault] LoadProfile aborted: profileName is empty!");
            return false;
        }

        string cleanName = SanitizeFileName(profileName);
        string path = GetProfileFilePath(cleanName);
        if (!File.Exists(path))
        {
            Debug.LogWarning($"[SaveVault] Save file not found: {path}");
            return false;
        }

        InitializeFromSchema();

        string json = File.ReadAllText(path);
        ProfileSavePayload payload = JsonUtility.FromJson<ProfileSavePayload>(json);

        activeProfileName = payload.profileName;
        foreach (var record in payload.variables)
        {
            runtimeVars[record.id] = record.value;
            varCategories[record.id] = record.category;
        }

        PlayerPrefs.SetString(LastProfilePrefKey, activeProfileName);
        PlayerPrefs.Save();

        RefreshLiveInspectorView();
        OnProfileLoaded?.Invoke(activeProfileName);
        Debug.Log($"[SaveVault] LOADED '{activeProfileName}' (Saved at {payload.lastSavedUtc}, {payload.variables.Count} variables).");
        return true;
    }

    public List<ProfileSavePayload> GetAllSavedProfiles()
    {
        List<ProfileSavePayload> results = new List<ProfileSavePayload>();
        string[] files = Directory.GetFiles(Application.persistentDataPath, "profile_*.json");

        foreach (string file in files)
        {
            try
            {
                string json = File.ReadAllText(file);
                ProfileSavePayload data = JsonUtility.FromJson<ProfileSavePayload>(json);
                if (data != null && !string.IsNullOrEmpty(data.profileName))
                    results.Add(data);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveVault] Skipped corrupt save {file}: {e.Message}");
            }
        }
        return results;
    }

    public string GetProfileFilePath(string profileName)
    {
        return Path.Combine(Application.persistentDataPath, $"profile_{SanitizeFileName(profileName)}.json");
    }

    private string SanitizeFileName(string raw)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            raw = raw.Replace(c, '_');
        return raw.Trim();
    }

    private void RefreshLiveInspectorView()
    {
        liveInspectorView.Clear();
        foreach (var kvp in runtimeVars)
        {
            liveInspectorView.Add(new SavedVarRecord
            {
                id = kvp.Key,
                category = varCategories.TryGetValue(kvp.Key, out string cat) ? cat : "stored",
                value = kvp.Value
            });
        }
    }

    private string ResolveTestProfileName()
    {
        if (string.IsNullOrWhiteSpace(testProfileName))
        {
            testProfileName = "Raven49";
            Debug.Log("[SaveVault TEST] Test Profile Name was blank in Inspector; defaulted to 'Raven49'.");
        }
        return testProfileName;
    }

    // --- Standalone ContextMenu Tests ---

    [ContextMenu("Test 1: Create New Test Profile")]
    private void TestCreateProfile() => CreateNewProfile(ResolveTestProfileName());

    [ContextMenu("Test 2: Add Delta to Test Var")]
    private void TestAddDelta()
    {
        AddVar(testVarId, testDeltaAmount);
        Debug.Log($"[SaveVault TEST] '{testVarId}' is now {GetVar(testVarId)} (Active Profile: '{activeProfileName}')");
    }

    [ContextMenu("Test 3: Save Current Profile to Disk")]
    private void TestSave() => SaveCurrentProfile();

    [ContextMenu("Test 4: Load Test Profile from Disk")]
    private void TestLoad() => LoadProfile(ResolveTestProfileName());

    [ContextMenu("Test 5: Print All Stored Variables to Console")]
    private void TestPrintDump()
    {
        string dump = $"=== VAULT DUMP [{(HasActiveProfile ? activeProfileName : "UNSAVED SESSION")}] ===\n";
        foreach (var kvp in runtimeVars)
            dump += $"  [{varCategories[kvp.Key]}] {kvp.Key} = {kvp.Value}\n";
        dump += $"Save Directory: {Application.persistentDataPath}";
        Debug.Log(dump);
    }
}