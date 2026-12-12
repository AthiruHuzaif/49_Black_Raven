using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ProfileSelectScrollUI : MonoBehaviour
{
    [Header("Panel Switcher Integration")]
    [SerializeField] private TitlePanelSwitcher panelSwitcher;
    [SerializeField] private string sideMenuVariantId = "canvside";
    [SerializeField] private string loadMenuVariantId = "canvload";

    [Header("Scroll View & Prefab")]
    [SerializeField] private Transform scrollContentContainer; // ScrollView -> Viewport -> Content
    [SerializeField] private ProfileSlotItem slotItemPrefab;
    [SerializeField] private TMP_Text emptyStateText; // Optional: "NO SAVED PROFILES FOUND"

    [Header("Standalone Test Bench")]
    [SerializeField] private int lastLoadedCount = 0;

    private readonly List<GameObject> spawnedRows = new List<GameObject>();

    // Wire to canvside -> "Load / Profiles" button OnClick()
    public void OpenProfileSelectMenu()
    {
        RefreshProfileList();

        if (panelSwitcher != null)
            panelSwitcher.ShowVariant(loadMenuVariantId);
    }

    // Wire to canvload -> "Back" button OnClick()
    public void CloseProfileSelectMenu()
    {
        if (panelSwitcher != null)
            panelSwitcher.ShowVariant(sideMenuVariantId);
    }

    public void RefreshProfileList()
    {
        // Clear old rows
        for (int i = 0; i < spawnedRows.Count; i++)
        {
            if (spawnedRows[i] != null)
                Destroy(spawnedRows[i]);
        }
        spawnedRows.Clear();

        if (SaveVault.Instance == null || scrollContentContainer == null || slotItemPrefab == null)
        {
            Debug.LogWarning("[ProfileSelectScrollUI] Missing SaveVault, Scroll Content, or Slot Prefab reference.");
            return;
        }

        List<ProfileSavePayload> profiles = SaveVault.Instance.GetAllSavedProfiles();
        lastLoadedCount = profiles.Count;

        if (emptyStateText != null)
        {
            emptyStateText.gameObject.SetActive(profiles.Count == 0);
            if (profiles.Count == 0)
                emptyStateText.text = "NO OPERATOR RECORDS FOUND";
        }

        foreach (ProfileSavePayload profile in profiles)
        {
            ProfileSlotItem row = Instantiate(slotItemPrefab, scrollContentContainer);
            row.Bind(profile, OnProfileRowClicked);
            spawnedRows.Add(row.gameObject);
        }

        Debug.Log($"[ProfileSelectScrollUI] Populated {profiles.Count} saved profile(s).");
    }

    private void OnProfileRowClicked(string chosenProfileName)
    {
        if (SaveVault.Instance == null) return;

        bool success = SaveVault.Instance.LoadProfile(chosenProfileName);
        if (success)
        {
            Debug.Log($"[ProfileSelectScrollUI] Selected and activated profile '{chosenProfileName}'.");
            CloseProfileSelectMenu();
        }
    }

    // --- Standalone Inspector Test Bench ---

    [ContextMenu("Test 1: Open & Populate Profile Scroll List")]
    private void TestOpenAndPopulate() => OpenProfileSelectMenu();

    [ContextMenu("Test 2: Refresh List Only (Print Count)")]
    private void TestRefreshOnly() => RefreshProfileList();
}