using System;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

[Serializable]
public class DemoLabriiSaveData
{
    public int labrii;
}

public class DemoVerSaveLoadManager : MonoBehaviour
{
    public static DemoVerSaveLoadManager Instance { get; private set; }

    [Header("SaveLoader Toggle (Turn OFF during normal dev, ON to test persistence)")]
    [SerializeField] private bool enableSaveLoader = true;

    [Header("Single Tracked Variable")]
    [SerializeField] private int labrii = 0;

    [Header("Lacklustre Display (Optional)")]
    [SerializeField] private TMP_Text labriiDisplayText;

    private string SaveFilePath => Path.Combine(Application.persistentDataPath, "demover_labrii.json");

    public int Labrii => labrii;
    public bool IsSaveLoaderEnabled => enableSaveLoader;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (enableSaveLoader)
            LoadLabrii();
        else
            labrii = 0;

        RefreshDisplay();
    }

    private void Update()
    {
        // Supports Unity 6 New Input System and legacy Input Manager
        bool kPressed = Keyboard.current != null
            ? Keyboard.current.kKey.wasPressedThisFrame
            : Input.GetKeyDown(KeyCode.K);

        if (kPressed)
        {
            AddLabrii(27);
        }
    }

    public void AddLabrii(int amount)
    {
        labrii += amount;
        RefreshDisplay();

        if (enableSaveLoader)
            SaveLabrii();
    }

    public void SetSaveLoaderEnabled(bool isEnabled)
    {
        enableSaveLoader = isEnabled;
        if (enableSaveLoader)
        {
            LoadLabrii();
            RefreshDisplay();
        }
    }

    public void SaveLabrii()
    {
        if (!enableSaveLoader) return;

        DemoLabriiSaveData data = new DemoLabriiSaveData { labrii = labrii };
        File.WriteAllText(SaveFilePath, JsonUtility.ToJson(data, true));
    }

    public void LoadLabrii()
    {
        if (!enableSaveLoader) return;

        if (File.Exists(SaveFilePath))
        {
            string json = File.ReadAllText(SaveFilePath);
            DemoLabriiSaveData data = JsonUtility.FromJson<DemoLabriiSaveData>(json);
            if (data != null)
                labrii = data.labrii;
        }
    }

    public void RefreshDisplay()
    {
        if (labriiDisplayText != null)
            labriiDisplayText.text = $"Labrii: {labrii}";
    }

    private void OnApplicationQuit()
    {
        if (enableSaveLoader)
            SaveLabrii();
    }
}