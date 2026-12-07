using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class CurrencyDisplayBinder : MonoBehaviour
{
    [Serializable]
    public class CurrencyTextSlot
    {
        [Tooltip("Multiple slots or binders across any scene can share the exact same currencyId.")]
        public string currencyId;
        public TMP_Text valueText;
        public string displayFormat = "{0:N0}";
    }

    [SerializeField] private List<CurrencyTextSlot> displaySlots = new List<CurrencyTextSlot>();

    private bool isSubscribed;

    private void OnEnable()
    {
        Subscribe();
        RefreshAll();
    }

    private void Start()
    {
        Subscribe();
        RefreshAll();
    }

    private void OnDisable()
    {
        if (SaveLoadManager.Instance != null && isSubscribed)
        {
            SaveLoadManager.Instance.OnCurrencyChanged -= HandleCurrencyChanged;
            SaveLoadManager.Instance.OnAccountLoaded -= RefreshAll;
        }
        isSubscribed = false;
    }

    private void Subscribe()
    {
        if (isSubscribed || SaveLoadManager.Instance == null) return;

        SaveLoadManager.Instance.OnCurrencyChanged += HandleCurrencyChanged;
        SaveLoadManager.Instance.OnAccountLoaded += RefreshAll;
        isSubscribed = true;
    }

    public void RefreshAll()
    {
        if (SaveLoadManager.Instance == null) return;

        foreach (CurrencyTextSlot slot in displaySlots)
        {
            if (slot == null || slot.valueText == null) continue;
            int amount = SaveLoadManager.Instance.GetCurrency(slot.currencyId);
            slot.valueText.text = string.Format(slot.displayFormat, amount);
        }
    }

    private void HandleCurrencyChanged(string changedId, int newAmount)
    {
        foreach (CurrencyTextSlot slot in displaySlots)
        {
            if (slot == null || slot.valueText == null) continue;
            if (string.Equals(slot.currencyId, changedId, StringComparison.OrdinalIgnoreCase))
            {
                slot.valueText.text = string.Format(slot.displayFormat, newAmount);
            }
        }
    }
}