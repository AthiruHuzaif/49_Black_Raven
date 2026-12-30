using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// F5: Persistent top-right FPS Counter Overlay.
/// Lives on [Managers] (DontDestroyOnLoad) and automatically toggles visibility
/// from the 'set_fps_overlay' setting in SettingsVaultBridge (F1 / F4).
/// Updates on a fixed interval to avoid per-frame string garbage spikes.
/// </summary>
public class FpsCounterOverlay : MonoBehaviour
{
    public static FpsCounterOverlay Instance { get; private set; }

    // =========================================================================
    // 1. SETTINGS & UPDATE TUNING
    // =========================================================================

    [Header("1. SettingsVaultBridge Integration")]
    [SerializeField] private string fpsOverlaySettingId = "set_fps_overlay";
    [SerializeField] private bool startVisibleIfNoVault = false;

    [Header("2. Sampling Tuning")]
    [Tooltip("How often (in seconds) the FPS text updates. 0.25s = 4 updates/sec.")]
    [SerializeField] private float refreshInterval = 0.25f;
    [SerializeField] private string displayFormat = "{0} FPS";

    // =========================================================================
    // 3. OPTIONAL CUSTOM UI (Leave Blank to Auto-Generate Top-Right Overlay)
    // =========================================================================

    [Header("3. Optional Custom TMP_Text (Auto-Created If Empty)")]
    [SerializeField] private TMP_Text fpsText;
    [SerializeField] private int autoFontSize = 24;
    [SerializeField] private Vector2 autoTopRightPadding = new Vector2(-20f, -20f);
    [SerializeField] private Color autoTextColor = Color.white;

    // =========================================================================
    // 4. INTERNAL STATE
    // =========================================================================

    private Canvas overlayCanvas;
    private float accumulatedTime = 0f;
    private int frameCount = 0;
    private bool isVisible = false;

    // =========================================================================
    // 5. LIFECYCLE
    // =========================================================================

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (fpsText == null)
            BuildAutoOverlayUI();
    }

    private void OnEnable()
    {
        if (SettingsVaultBridge.Instance != null)
        {
            SettingsVaultBridge.Instance.OnSettingChanged += HandleSettingChanged;
            SettingsVaultBridge.Instance.OnAllSettingsReloaded += SyncVisibilityFromVault;
        }
    }

    private void OnDisable()
    {
        if (SettingsVaultBridge.Instance != null)
        {
            SettingsVaultBridge.Instance.OnSettingChanged -= HandleSettingChanged;
            SettingsVaultBridge.Instance.OnAllSettingsReloaded -= SyncVisibilityFromVault;
        }
    }

    private void Start()
    {
        if (SettingsVaultBridge.Instance != null)
        {
            SettingsVaultBridge.Instance.OnSettingChanged -= HandleSettingChanged;
            SettingsVaultBridge.Instance.OnAllSettingsReloaded -= SyncVisibilityFromVault;
            SettingsVaultBridge.Instance.OnSettingChanged += HandleSettingChanged;
            SettingsVaultBridge.Instance.OnAllSettingsReloaded += SyncVisibilityFromVault;
        }

        SyncVisibilityFromVault();
    }

    private void Update()
    {
        if (!isVisible || fpsText == null) return;

        accumulatedTime += Time.unscaledDeltaTime;
        frameCount++;

        if (accumulatedTime >= refreshInterval)
        {
            int currentFps = Mathf.RoundToInt(frameCount / accumulatedTime);
            fpsText.text = string.Format(displayFormat, currentFps);

            accumulatedTime = 0f;
            frameCount = 0;
        }
    }

    // =========================================================================
    // 6. VISIBILITY SYNC
    // =========================================================================

    private void HandleSettingChanged(string id, int newValue)
    {
        if (id == fpsOverlaySettingId)
            SetVisible(newValue == 1);
    }

    public void SyncVisibilityFromVault()
    {
        if (SettingsVaultBridge.Instance != null)
            SetVisible(SettingsVaultBridge.Instance.GetToggle(fpsOverlaySettingId));
        else
            SetVisible(startVisibleIfNoVault);
    }

    public void SetVisible(bool visible)
    {
        isVisible = visible;
        accumulatedTime = 0f;
        frameCount = 0;

        if (overlayCanvas != null)
            overlayCanvas.gameObject.SetActive(visible);
        else if (fpsText != null)
            fpsText.gameObject.SetActive(visible);
    }

    // =========================================================================
    // 7. AUTO-GENERATED TOP-RIGHT OVERLAY
    // =========================================================================

    private void BuildAutoOverlayUI()
    {
        GameObject canvasObj = new GameObject("FpsOverlayCanvas");
        canvasObj.transform.SetParent(transform);

        overlayCanvas = canvasObj.AddComponent<Canvas>();
        overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        overlayCanvas.sortingOrder = 999; // Always sits on top of game & menus

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject textObj = new GameObject("FpsText");
        textObj.transform.SetParent(canvasObj.transform, false);

        RectTransform rt = textObj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = autoTopRightPadding;
        rt.sizeDelta = new Vector2(220f, 50f);

        fpsText = textObj.AddComponent<TextMeshProUGUI>();
        fpsText.fontSize = autoFontSize;
        fpsText.alignment = TextAlignmentOptions.TopRight;
        fpsText.color = autoTextColor;
        fpsText.raycastTarget = false; // Never blocks UI clicks!
        fpsText.text = "-- FPS";
    }

    // =========================================================================
    // 8. STANDALONE INSPECTOR TEST BENCH
    // =========================================================================

    [ContextMenu("Test 1: Force Show FPS Overlay")]
    private void TestShow() => SetVisible(true);

    [ContextMenu("Test 2: Force Hide FPS Overlay")]
    private void TestHide() => SetVisible(false);

    [ContextMenu("Test 3: Sync Visibility From SettingsVaultBridge")]
    private void TestSync() => SyncVisibilityFromVault();
}