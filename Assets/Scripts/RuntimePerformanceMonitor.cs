using UnityEngine;
using Unity.Profiling;
using UnityEngine.SceneManagement;
using System;

#if !UNITY_WEBGL
using System.Diagnostics;
#endif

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

    [Header("Scene Settings")]
    [SerializeField] private string scene1Name = "Level1";
    [SerializeField] private string scene2Name = "Level2";

    // Frame Timing
    private FrameTiming[] frameTimings = new FrameTiming[1];

    private float frameTime;
    private float fps;
    private float cpuUsage;
    private float mainThreadTime;
    private float renderThreadTime;
    private float gpuTime;

    // CPU Measurement
#if !UNITY_WEBGL
    private Process currentProcess;
    private TimeSpan previousCPUTime;
    private float previousCPUCheckTime;
#endif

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
    private GUIStyle buttonStyle;

    private bool stylesInitialized;

    private void OnEnable()
    {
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

#if !UNITY_WEBGL
        currentProcess = Process.GetCurrentProcess();

        previousCPUTime = currentProcess.TotalProcessorTime;
        previousCPUCheckTime = Time.realtimeSinceStartup;
#endif
    }

    private void OnDisable()
    {
        batchesRecorder.Dispose();
        setPassRecorder.Dispose();

#if !UNITY_WEBGL
        if (currentProcess != null)
        {
            currentProcess.Dispose();
            currentProcess = null;
        }
#endif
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

        // Refresh statistics
        refreshTimer += Time.unscaledDeltaTime;

        if (refreshTimer >= refreshRate)
        {
            refreshTimer = 0f;

            // CPU Usage
            UpdateCPUUsage();

            if (batchesRecorder.Valid)
                batches = batchesRecorder.LastValue;

            if (setPassRecorder.Valid)
                setPassCalls = setPassRecorder.LastValue;
        }

#endif
    }

    // CPU Usage Measurement
    private void UpdateCPUUsage()
    {
#if !UNITY_WEBGL

        if (currentProcess == null)
            return;

        float currentTime = Time.realtimeSinceStartup;

        float elapsedTime =
            currentTime - previousCPUCheckTime;

        if (elapsedTime <= 0f)
            return;

        TimeSpan currentCPUTime =
            currentProcess.TotalProcessorTime;

        double cpuTimeUsed =
            (currentCPUTime - previousCPUTime).TotalSeconds;

        // Normalize CPU usage by logical processor count
        cpuUsage = (float)(
            cpuTimeUsed /
            elapsedTime /
            Environment.ProcessorCount *
            100.0
        );

        cpuUsage = Mathf.Clamp(cpuUsage, 0f, 100f);

        previousCPUTime = currentCPUTime;
        previousCPUCheckTime = currentTime;

#endif
    }

    // Scene Switching
    private void LoadScene(string sceneName)
    {
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            UnityEngine.Debug.LogWarning(
                "Scene not found in Build Settings: " + sceneName
            );

            return;
        }

        SceneManager.LoadScene(sceneName);
    }

    private void OnGUI()
    {
#if DEVELOPMENT_BUILD || UNITY_EDITOR

        if (!showMonitor)
            return;

        InitializeStyles();

        float panelWidth = 310f;
        float panelHeight = 750f;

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

        GUILayout.Space(10f);

        // Scene Switcher
        GUILayout.Label("SCENE SWITCHER", titleStyle);

        GUILayout.BeginHorizontal();

        if (GUILayout.Button("Level 1", buttonStyle))
        {
            LoadScene(scene1Name);
        }

        if (GUILayout.Button("Level2", buttonStyle))
        {
            LoadScene(scene2Name);
        }

        GUILayout.EndHorizontal();

        GUILayout.Space(12f);

        // Performance Metrics
        GUILayout.Label("PERFORMANCE", titleStyle);

        DrawMetric("Frame", frameTime, "ms");
        DrawMetric("FPS", fps, "");

#if !UNITY_WEBGL
        DrawMetric("CPU Usage", cpuUsage, "%");
#else
        DrawStatus("CPU Usage", "N/A");
#endif

        DrawMetric("Main Thread", mainThreadTime, "ms");
        DrawMetric("Render Thread", renderThreadTime, "ms");
        DrawMetric("GPU", gpuTime, "ms");

        GUILayout.Space(12f);

        // Rendering Statistics
        GUILayout.Label(
            "RENDERING STATISTICS",
            titleStyle
        );

        DrawInteger("Batches", batches);
        DrawInteger("SetPass Calls", setPassCalls);

        // Active Tests
        DrawTestStatus();

        GUILayout.FlexibleSpace();

        GUILayout.Label(
            "F1 - Toggle Monitor",
            textStyle
        );

        GUILayout.Label(
            "F2 - Render Scale | F3 - Shadows",
            textStyle
        );

        GUILayout.Label(
            "F4 - Post-processing | F5 - CPU Test",
            textStyle
        );

        GUILayout.Label(
            "F6 - Animation | F7 - Occlusion Culling",
            textStyle
        );

        GUILayout.Label(
            "F8 - Reset All Tests",
            textStyle
        );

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

        buttonStyle = new GUIStyle(GUI.skin.button);

        buttonStyle.fontSize = 13;
        buttonStyle.fontStyle = FontStyle.Bold;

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
            testController.IsAnimationOff ? "OFF" : "ON"
        );

        DrawStatus(
            "Occlusion Culling",
            testController.IsOcclusionCullingOff ? "OFF" : "ON"
        );
    }

    private void DrawStatus(
        string label,
        string status
    )
    {
        GUILayout.BeginHorizontal();

        GUILayout.Label(label, textStyle);

        GUILayout.FlexibleSpace();

        GUILayout.Label(status, valueStyle);

        GUILayout.EndHorizontal();
    }
}
