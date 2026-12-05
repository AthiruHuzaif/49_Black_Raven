using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class CurrencyDisplayBinder : MonoBehaviour
{
    [Serializable]
    public class CurrencyTextSlot
    {
        [Tooltip("Must match currencyId in SaveLoadManager (e.g. halgur, crude_scrap)")]
        public string currencyId;
        public TMP_Text valueText;
        [Tooltip("Optional prefix/format, e.g. '{0:N0}' or 'HALGUR: {0}'")]
        public string displayFormat = "{0:N0}";
    }

    [SerializeField] private List<CurrencyTextSlot> displaySlots = new List<CurrencyTextSlot>();

    private void OnEnable()
    {
        if (SaveLoadManager.Instance != null)
        {
            SaveLoadManager.Instance.OnCurrencyChanged += HandleCurrencyChanged;
            SaveLoadManager.Instance.OnAccountLoaded += RefreshAll;
        }
        RefreshAll();
    }

    private void Start()
    {
        RefreshAll();
    }

    private void OnDisable()
    {
        if (SaveLoadManager.Instance != null)
        {
            SaveLoadManager.Instance.OnCurrencyChanged -= HandleCurrencyChanged;
            SaveLoadManager.Instance.OnAccountLoaded -= RefreshAll;
        }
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
