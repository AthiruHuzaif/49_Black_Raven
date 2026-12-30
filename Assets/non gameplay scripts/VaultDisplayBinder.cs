using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class VaultDisplayBinder : MonoBehaviour
{
    public enum BindMode
    {
        VaultVariable,   // Reads any registered integer variable ID (e.g., "labrii", "scrap", "akasa_level")
        ActiveProfileName // Reads the currently loaded operator's profile name
    }

    [Header("1. Data Plug Configuration")]
    [SerializeField] private BindMode bindMode = BindMode.VaultVariable;
    [Tooltip("Exact variable ID registered in SaveVault (e.g., labrii, scrap, pluto-fuel, halgunite, gaftol salt, kalius-9, akasa_level)")]
    [SerializeField] private string variableId = "labrii";

    [Header("2. Display Formatting")]
    [Tooltip("Use {0} where the value should appear. Examples: '{0}' or 'LABRII: {0}' or 'LV.{0}'")]
    [SerializeField] private string displayFormat = "{0}";
    [SerializeField] private string noProfileFallbackText = "---";

    [Header("3. Live Debug Readout (Read-Only)")]
    [SerializeField] private string lastRenderedValue;

    private TMP_Text targetText;

    private void Awake()
    {
        targetText = GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        if (SaveVault.Instance != null)
        {
            SaveVault.Instance.OnVarChanged += HandleVarChanged;
            SaveVault.Instance.OnProfileLoaded += HandleProfileLoaded;
        }
        RefreshDisplay();
    }

    private void OnDisable()
    {
        if (SaveVault.Instance != null)
        {
            SaveVault.Instance.OnVarChanged -= HandleVarChanged;
            SaveVault.Instance.OnProfileLoaded -= HandleProfileLoaded;
        }
    }

    private void Start()
    {
        // Second pass in Start() in case SaveVault initialized in the same scene's Awake()
        if (SaveVault.Instance != null)
        {
            SaveVault.Instance.OnVarChanged -= HandleVarChanged;
            SaveVault.Instance.OnProfileLoaded -= HandleProfileLoaded;
            SaveVault.Instance.OnVarChanged += HandleVarChanged;
            SaveVault.Instance.OnProfileLoaded += HandleProfileLoaded;
        }
        RefreshDisplay();
    }

    private void HandleVarChanged(string changedId, int newValue)
    {
        if (bindMode == BindMode.VaultVariable && changedId == variableId)
        {
            RefreshDisplay();
        }
    }

    private void HandleProfileLoaded(string loadedProfileName)
    {
        RefreshDisplay();
    }

    public void RefreshDisplay()
    {
        if (targetText == null) targetText = GetComponent<TMP_Text>();

        if (SaveVault.Instance == null)
        {
            lastRenderedValue = noProfileFallbackText;
            targetText.text = lastRenderedValue;
            return;
        }

        if (bindMode == BindMode.ActiveProfileName)
        {
            string raw = SaveVault.Instance.HasActiveProfile
                ? SaveVault.Instance.ActiveProfileName
                : noProfileFallbackText;

            lastRenderedValue = string.Format(displayFormat, raw);
            targetText.text = lastRenderedValue;
            return;
        }

        int val = SaveVault.Instance.GetVar(variableId, 0);
        lastRenderedValue = string.Format(displayFormat, val);
        targetText.text = lastRenderedValue;
    }

    // --- Standalone Inspector Test Bench ---

    [ContextMenu("Test 1: Force Refresh Display")]
    private void TestForceRefresh() => RefreshDisplay();

    [ContextMenu("Test 2: Add +10 to Bound Variable in SaveVault")]
    private void TestAddTen()
    {
        if (SaveVault.Instance == null || bindMode != BindMode.VaultVariable) return;
        SaveVault.Instance.AddVar(variableId, 10);
        Debug.Log($"[VaultDisplayBinder TEST] Added +10 to '{variableId}'. Display now shows: {lastRenderedValue}");
    }
}