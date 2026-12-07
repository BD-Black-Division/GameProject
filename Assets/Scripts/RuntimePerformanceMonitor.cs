using UnityEngine;
using Unity.Profiling;

public class RuntimePerformanceMonitor : MonoBehaviour
{
    [Header("Performance Testing")]
    [SerializeField]
    private PerformanceTestController testController;

    [Header("Display")]
    [SerializeField] private bool showMonitor = true;
    [SerializeField] private KeyCode toggleKey = KeyCode.F1;

    [Header("Monitor Settings")]
    [SerializeField] private float refreshRate = 0.25f;

    // Frame Timing
    private FrameTiming[] frameTimings = new FrameTiming[1];

    private float frameTime;
    private float fps;
    private float mainThreadTime;
    private float renderThreadTime;
    private float gpuTime;

    // Rendering Statistics
    private ProfilerRecorder batchesRecorder;
    private ProfilerRecorder setPassRecorder;

    private long batches;
    private long setPassCalls;

    private float refreshTimer;

    // GUI
    private GUIStyle panelStyle;
    private GUIStyle titleStyle;
    private GUIStyle textStyle;
    private GUIStyle valueStyle;

    private bool stylesInitialized;

    private void OnEnable()
    {
        // Start rendering statistics
        batchesRecorder = ProfilerRecorder.StartNew(
            ProfilerCategory.Render,
            "Batches Count",
            1
        );

        setPassRecorder = ProfilerRecorder.StartNew(
            ProfilerCategory.Render,
            "SetPass Calls Count",
            1
        );
    }

    private void OnDisable()
    {
        batchesRecorder.Dispose();
        setPassRecorder.Dispose();
    }

    private void Update()
    {
#if DEVELOPMENT_BUILD || UNITY_EDITOR

        // Toggle monitor
        if (Input.GetKeyDown(toggleKey))
        {
            showMonitor = !showMonitor;
        }

        // FPS and Frame Time
        float deltaTime = Time.unscaledDeltaTime;

        if (deltaTime > 0f)
        {
            frameTime = deltaTime * 1000f;

            float currentFPS = 1f / deltaTime;

            fps = Mathf.Lerp(
                fps,
                currentFPS,
                0.1f
            );
        }

        // Capture frame timing
        FrameTimingManager.CaptureFrameTimings();

        uint count = FrameTimingManager.GetLatestTimings(
            1,
            frameTimings
        );

        if (count > 0)
        {
            FrameTiming timing = frameTimings[0];

            mainThreadTime =
                (float)timing.cpuMainThreadFrameTime;

            renderThreadTime =
                (float)timing.cpuRenderThreadFrameTime;

            gpuTime =
                (float)timing.gpuFrameTime;
        }

        // Refresh rendering statistics
        refreshTimer += Time.unscaledDeltaTime;

        if (refreshTimer >= refreshRate)
        {
            refreshTimer = 0f;

            if (batchesRecorder.Valid)
                batches = batchesRecorder.LastValue;

            if (setPassRecorder.Valid)
                setPassCalls = setPassRecorder.LastValue;
        }

#endif
    }

    private void OnGUI()
    {
#if DEVELOPMENT_BUILD || UNITY_EDITOR

        if (!showMonitor)
            return;

        InitializeStyles();

        float panelWidth = 310f;
        float panelHeight = 440f;

        Rect panelRect = new Rect(
            10f,
            10f,
            panelWidth,
            panelHeight
        );

        GUI.Box(panelRect, GUIContent.none, panelStyle);

        GUILayout.BeginArea(
            new Rect(22f, 18f, panelWidth - 24f, panelHeight - 16f)
        );

        GUILayout.Label(
            "THE FORGOTTEN SLIME",
            titleStyle
        );

        GUILayout.Label(
            "RUNTIME PERFORMANCE MONITOR",
            textStyle
        );

        GUILayout.Space(12f);

        DrawMetric("Frame", frameTime, "ms");
        DrawMetric("FPS", fps, "");
        DrawMetric("Main Thread", mainThreadTime, "ms");
        DrawMetric("Render Thread", renderThreadTime, "ms");
        DrawMetric("GPU", gpuTime, "ms");

        GUILayout.Space(12f);

        GUILayout.Label(
            "RENDERING STATISTICS",
            titleStyle
        );

        DrawInteger("Batches", batches);
        DrawInteger("SetPass Calls", setPassCalls);
        DrawTestStatus();

        GUILayout.FlexibleSpace();

        GUILayout.Label(
            "F1 - Toggle Monitor",
            textStyle
        );

        GUILayout.Label(
    "F1 - Toggle Monitor",
    textStyle
);

        GUILayout.Label(
            "F6 - Toggle Animation | F7 - Reset",
            textStyle
        );
        
        GUILayout.Space(12f);

        GUILayout.EndArea();

#endif
    }

    private void DrawMetric(
        string label,
        float value,
        string unit
    )
    {
        string displayValue =
            value > 0f
            ? value.ToString("F2") + " " + unit
            : "N/A";

        GUILayout.BeginHorizontal();

        GUILayout.Label(label, textStyle);

        GUILayout.FlexibleSpace();

        GUILayout.Label(displayValue, valueStyle);

        GUILayout.EndHorizontal();
    }

    private void DrawInteger(
        string label,
        long value
    )
    {
        GUILayout.BeginHorizontal();

        GUILayout.Label(label, textStyle);

        GUILayout.FlexibleSpace();

        GUILayout.Label(value.ToString(), valueStyle);

        GUILayout.EndHorizontal();
    }

    private void InitializeStyles()
    {
        if (stylesInitialized)
            return;

        panelStyle = new GUIStyle(GUI.skin.box);

        panelStyle.normal.background =
            MakeTexture(
                new Color(0.07f, 0.10f, 0.15f, 0.94f)
            );

        titleStyle = new GUIStyle(GUI.skin.label);

        titleStyle.fontSize = 15;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.normal.textColor = Color.white;

        textStyle = new GUIStyle(GUI.skin.label);

        textStyle.fontSize = 13;
        textStyle.normal.textColor =
            new Color(0.85f, 0.88f, 0.92f);

        valueStyle = new GUIStyle(textStyle);

        valueStyle.fontStyle = FontStyle.Bold;
        valueStyle.alignment = TextAnchor.MiddleRight;

        stylesInitialized = true;
    }

    private Texture2D MakeTexture(Color color)
    {
        Texture2D texture = new Texture2D(1, 1);

        texture.SetPixel(0, 0, color);
        texture.Apply();

        return texture;
    }


    private void DrawTestStatus()
    {
        GUILayout.Space(12f);

        GUILayout.Label("ACTIVE TESTS", titleStyle);

        if (testController == null)
        {
            GUILayout.Label("Controller: N/A", textStyle);
            return;
        }

        DrawStatus(
            "Render Scale",
            testController.CurrentRenderScale >= 0f
                ? testController.CurrentRenderScale.ToString("F2")
                : "N/A"
        );

        DrawStatus(
            "Shadows",
            testController.IsShadowsOff ? "OFF" : "ON"
        );

        DrawStatus(
            "Post-processing",
            testController.IsPostProcessOff ? "OFF" : "ON"
        );

        DrawStatus(
            "CPU Test",
            testController.IsCPUTestActive ? "ON" : "OFF"
        );

        DrawStatus(
    "Animation",
    testController.IsAnimationOff ? "OFF" : "ON");

    }

    private void DrawStatus(string label, string status)
    {
        GUILayout.BeginHorizontal();

        GUILayout.Label(label, textStyle);

        GUILayout.FlexibleSpace();

        GUILayout.Label(status, valueStyle);

        GUILayout.EndHorizontal();
    }

}
