using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class CurrencyEntry
{
    public string currencyId; // e.g. "halgur", "crude_scrap", "refined_alloy", "dfe_blueprint", "core_shard", "akasa_token"
    public int amount;
}

[Serializable]
public class StoryProgressEntry
{
    public string campaignId;
    public int highestStageCleared;
}

[Serializable]
public class AccountSaveData
{
    [Header("Account Identity")]
    public string username;
    public string email;
    public string password;

    [Header("Currencies (Scalable to 20+)")]
    public List<CurrencyEntry> currencies = new List<CurrencyEntry>();

    [Header("Future Expansion Fields (DFE, Clearance, Story)")]
    public int akasaClearanceLevel = 1;
    public string[] equippedDFEs = new string[12]; // Daya Vijnana 12-slot loadout
    public List<string> ownedDFEIds = new List<string>();
    public List<StoryProgressEntry> campaignProgress = new List<StoryProgressEntry>();
    public string lastSavedUtc;
}

[Serializable]
public class SaveDatabase
{
    public string activeUsername;
    public List<AccountSaveData> accounts = new List<AccountSaveData>();
}

public class SaveLoadManager : MonoBehaviour
{
    public static SaveLoadManager Instance { get; private set; }

    [Header("Default Starter Currencies (Add 6 now, 20+ later)")]
    [SerializeField]
    private List<CurrencyEntry> defaultStarterCurrencies = new List<CurrencyEntry>
    {
        new CurrencyEntry { currencyId = "halgur", amount = 500 },
        new CurrencyEntry { currencyId = "crude_scrap", amount = 0 },
        new CurrencyEntry { currencyId = "refined_alloy", amount = 0 },
        new CurrencyEntry { currencyId = "dfe_blueprint", amount = 0 },
        new CurrencyEntry { currencyId = "core_shard", amount = 0 },
        new CurrencyEntry { currencyId = "akasa_token", amount = 0 }
    };

    public SaveDatabase Database { get; private set; } = new SaveDatabase();
    public AccountSaveData CurrentAccount { get; private set; }

    // Fired whenever any currency changes so all UI displays update automatically
    public event Action<string, int> OnCurrencyChanged;
    public event Action OnAccountLoaded;

    private readonly Dictionary<string, int> currencyCache = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    private string SaveFilePath => Path.Combine(Application.persistentDataPath, "black_raven_datastore.json");

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadFromDisk();
    }

    public void LoadFromDisk()
    {
        if (File.Exists(SaveFilePath))
        {
            string json = File.ReadAllText(SaveFilePath);
            Database = JsonUtility.FromJson<SaveDatabase>(json) ?? new SaveDatabase();
        }
        else
        {
            Database = new SaveDatabase();
        }

        if (!string.IsNullOrEmpty(Database.activeUsername))
        {
            AccountSaveData found = Database.accounts.Find(a =>
                string.Equals(a.username, Database.activeUsername, StringComparison.OrdinalIgnoreCase));
            if (found != null)
                SetActiveAccount(found);
        }
    }

    public void SaveToDisk()
    {
        if (CurrentAccount != null)
        {
            SyncCacheToAccount(CurrentAccount);
            CurrentAccount.lastSavedUtc = DateTime.UtcNow.ToString("o");
        }

        string json = JsonUtility.ToJson(Database, prettyPrint: true);
        File.WriteAllText(SaveFilePath, json);
    }

    /// <summary>
    /// Creates or updates an account instance in the local datastore and saves immediately.
    /// </summary>
    public AccountSaveData CreateOrUpdateAccount(string username, string email, string password)
    {
        if (string.IsNullOrWhiteSpace(username)) return null;

        AccountSaveData account = Database.accounts.Find(a =>
            string.Equals(a.username, username, StringComparison.OrdinalIgnoreCase));

        if (account == null)
        {
            account = new AccountSaveData
            {
                username = username.Trim(),
                email = email?.Trim() ?? "",
                password = password ?? "",
                akasaClearanceLevel = 1,
                equippedDFEs = new string[12]
            };

            foreach (CurrencyEntry starter in defaultStarterCurrencies)
            {
                account.currencies.Add(new CurrencyEntry
                {
                    currencyId = starter.currencyId,
                    amount = starter.amount
                });
            }

            Database.accounts.Add(account);
        }
        else
        {
            account.email = email?.Trim() ?? account.email;
            account.password = password ?? account.password;
        }

        SetActiveAccount(account);
        SaveToDisk();
        return account;
    }

    public bool TryLogin(string username, string password)
    {
        AccountSaveData account = Database.accounts.Find(a =>
            string.Equals(a.username, username.Trim(), StringComparison.OrdinalIgnoreCase) &&
            a.password == password);

        if (account == null) return false;

        SetActiveAccount(account);
        SaveToDisk();
        return true;
    }

    public void Logout()
    {
        SaveToDisk();
        CurrentAccount = null;
        Database.activeUsername = "";
        currencyCache.Clear();
        SaveToDisk();
    }

    private void SetActiveAccount(AccountSaveData account)
    {
        CurrentAccount = account;
        Database.activeUsername = account.username;
        currencyCache.Clear();

        // Ensure every configured currency exists on older save files when you add more later
        foreach (CurrencyEntry def in defaultStarterCurrencies)
        {
            if (!account.currencies.Exists(c => string.Equals(c.currencyId, def.currencyId, StringComparison.OrdinalIgnoreCase)))
            {
                account.currencies.Add(new CurrencyEntry { currencyId = def.currencyId, amount = def.amount });
            }
        }

        foreach (CurrencyEntry entry in account.currencies)
        {
            currencyCache[entry.currencyId] = entry.amount;
        }

        OnAccountLoaded?.Invoke();
    }

    public int GetCurrency(string currencyId)
    {
        if (string.IsNullOrWhiteSpace(currencyId)) return 0;
        return currencyCache.TryGetValue(currencyId, out int value) ? value : 0;
    }

    public void SetCurrency(string currencyId, int newAmount, bool autoSave = true)
    {
        if (string.IsNullOrWhiteSpace(currencyId)) return;
        newAmount = Mathf.Max(0, newAmount);
        currencyCache[currencyId] = newAmount;

        if (CurrentAccount != null)
        {
            CurrencyEntry entry = CurrentAccount.currencies.Find(c =>
                string.Equals(c.currencyId, currencyId, StringComparison.OrdinalIgnoreCase));
            if (entry != null) entry.amount = newAmount;
            else CurrentAccount.currencies.Add(new CurrencyEntry { currencyId = currencyId, amount = newAmount });
        }

        OnCurrencyChanged?.Invoke(currencyId, newAmount);
        if (autoSave) SaveToDisk();
    }

    public void AddCurrency(string currencyId, int delta, bool autoSave = true)
    {
        SetCurrency(currencyId, GetCurrency(currencyId) + delta, autoSave);
    }

    private void SyncCacheToAccount(AccountSaveData account)
    {
        account.currencies.Clear();
        foreach (var kvp in currencyCache)
        {
            account.currencies.Add(new CurrencyEntry { currencyId = kvp.Key, amount = kvp.Value });
        }
    }
}