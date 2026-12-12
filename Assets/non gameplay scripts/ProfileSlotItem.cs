using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ProfileSlotItem : MonoBehaviour
{
    [SerializeField] private Button selectButton;
    [SerializeField] private TMP_Text profileNameText;
    [SerializeField] private TMP_Text timestampText; // Optional

    public void Bind(ProfileSavePayload payload, Action<string> onSelectCallback)
    {
        if (profileNameText != null)
            profileNameText.text = payload.profileName;

        if (timestampText != null)
            timestampText.text = string.IsNullOrEmpty(payload.lastSavedUtc) ? "NEW RECORD" : payload.lastSavedUtc;

        if (selectButton == null)
            selectButton = GetComponent<Button>();

        if (selectButton != null)
        {
            selectButton.onClick.RemoveAllListeners();
            string targetName = payload.profileName;
            selectButton.onClick.AddListener(() => onSelectCallback?.Invoke(targetName));
        }
    }
}