using TMPro;
using UnityEngine;

public class DemoLabriiDisplay : MonoBehaviour
{
    [SerializeField] private TMP_Text targetText;
    [SerializeField] private string format = "Labrii: {0}";

    private void OnEnable()
    {
        if (targetText == null)
            targetText = GetComponent<TMP_Text>();

        if (DemoVerSaveLoadManager.Instance != null)
        {
            DemoVerSaveLoadManager.Instance.OnLabriiChanged += UpdateText;
            UpdateText(DemoVerSaveLoadManager.Instance.Labrii);
        }
    }

    private void OnDisable()
    {
        if (DemoVerSaveLoadManager.Instance != null)
            DemoVerSaveLoadManager.Instance.OnLabriiChanged -= UpdateText;
    }

    private void UpdateText(int value)
    {
        if (targetText != null)
            targetText.text = string.Format(format, value);
    }
}