using System;
using System.IO;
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

    [Header("SaveLoader Toggle")]
    [SerializeField] private bool enableSaveLoader = true;

    [Header("Tracked Variable")]
    [SerializeField] private int labrii = 0;

    // Any number of TMP displays across any scene can listen to this
    public event Action<int> OnLabriiChanged;

    public int Labrii => labrii;
    private string SaveFilePath => Path.Combine(Application.persistentDataPath, "demover_labrii.json");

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
    }

    private void Update()
    {
        bool kPressed = Keyboard.current != null
            ? Keyboard.current.kKey.wasPressedThisFrame
            : Input.GetKeyDown(KeyCode.K);

        if (kPressed)
            AddLabrii(27);
    }

    public void AddLabrii(int amount)
    {
        labrii += amount;
        OnLabriiChanged?.Invoke(labrii);

        if (enableSaveLoader)
            SaveLabrii();
    }

    public void SaveLabrii()
    {
        if (!enableSaveLoader) return;
        DemoLabriiSaveData data = new DemoLabriiSaveData { labrii = labrii };
        File.WriteAllText(SaveFilePath, JsonUtility.ToJson(data, true));
    }

    public void LoadLabrii()
    {
        if (!enableSaveLoader || !File.Exists(SaveFilePath)) return;

        DemoLabriiSaveData data = JsonUtility.FromJson<DemoLabriiSaveData>(File.ReadAllText(SaveFilePath));
        if (data != null)
            labrii = data.labrii;

        OnLabriiChanged?.Invoke(labrii);
    }

    private void OnApplicationQuit()
    {
        if (enableSaveLoader)
            SaveLabrii();
    }
}