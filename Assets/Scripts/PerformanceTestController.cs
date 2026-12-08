using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class PerformanceTestController : MonoBehaviour
{
    [Header("Test Keys")]
    [SerializeField] private KeyCode renderScaleKey = KeyCode.F2;
    [SerializeField] private KeyCode shadowsKey = KeyCode.F3;
    [SerializeField] private KeyCode postProcessKey = KeyCode.F4;
    [SerializeField] private KeyCode cpuTestKey = KeyCode.F5;
    [SerializeField] private KeyCode animationTestKey = KeyCode.F6;
    [SerializeField] private KeyCode occlusionCullingKey = KeyCode.F7;
    [SerializeField] private KeyCode resetKey = KeyCode.F8;

    [Header("Animation Test")]
    [Tooltip("GameObject หลักที่เก็บ Slime ที่ต้องการทดสอบ")]
    [SerializeField] private GameObject animationTestRoot;

    private Animator[] testAnimators;
    private bool[] originalAnimatorStates;
    private bool animationTestActive;

    public bool IsAnimationOff => animationTestActive;

    [Header("Render Scale")]
    [SerializeField, Range(0.1f, 1f)]
    private float testRenderScale = 0.5f;

    private UniversalRenderPipelineAsset urpAsset;
    private float originalRenderScale;
    private bool renderScaleChanged;

    [Header("CPU Test")]
    [Tooltip("Player ที่ต้องการค้นหา Script")]
    [SerializeField] private GameObject player;

    [Tooltip("ชื่อ Class ของ Script ที่ต้องการปิด เช่น SlimeMorph")]
    [SerializeField]
    private string[] cpuTestScriptNames =
    {
    "SlimeMorph",
    "MaterialController"
};

    private Behaviour[] cpuTestBehaviours;
    private bool[] originalBehaviourStates;
    private bool cpuTestActive;

    [Header("Runtime States")]
    private UnityEngine.ShadowQuality originalShadows;
    private bool shadowsChanged;

    [Header("Frame Rate")]
    [SerializeField] private bool unlockFrameRate = true;


    private int originalTargetFrameRate;
    private int originalVSyncCount;

    private Volume[] volumes;
    private bool[] originalVolumeStates;
    private bool postProcessChanged;

    [Header("Occlusion Culling Test")]
    private Camera[] occlusionCullingCameras;
    private bool[] originalOcclusionCullingStates;
    private bool occlusionCullingDisabled;

    public bool IsOcclusionCullingOff => occlusionCullingDisabled;

    public float CurrentRenderScale =>
        urpAsset != null ? urpAsset.renderScale : -1f;

    public bool IsShadowsOff =>
        QualitySettings.shadows == UnityEngine.ShadowQuality.Disable;

    public bool IsPostProcessOff =>
        postProcessChanged;

    public bool IsCPUTestActive =>
        cpuTestActive;

    private void Awake()
    {
        // Get active URP Asset
        RenderPipelineAsset activeAsset =
            QualitySettings.renderPipeline != null
            ? QualitySettings.renderPipeline
            : GraphicsSettings.currentRenderPipeline;

        urpAsset = activeAsset as UniversalRenderPipelineAsset;

        if (urpAsset != null)
            originalRenderScale = urpAsset.renderScale;

        // Save original shadow setting
        originalShadows = QualitySettings.shadows;

        // Save original frame rate settings
        originalTargetFrameRate = Application.targetFrameRate;
        originalVSyncCount = QualitySettings.vSyncCount;

        // Unlock FPS
        if (unlockFrameRate)
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
        }

        // Find all Volumes
        volumes = FindObjectsByType<Volume>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        originalVolumeStates = new bool[volumes.Length];

        for (int i = 0; i < volumes.Length; i++)
        {
            originalVolumeStates[i] = volumes[i].enabled;
        }

        // Cache cameras and their original Occlusion Culling settings
        occlusionCullingCameras = FindObjectsByType<Camera>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        originalOcclusionCullingStates =
            new bool[occlusionCullingCameras.Length];

        for (int i = 0; i < occlusionCullingCameras.Length; i++)
        {
            originalOcclusionCullingStates[i] =
                occlusionCullingCameras[i].useOcclusionCulling;
        }

        FindCPUTestScripts();
    }

    private void Update()
    {
#if DEVELOPMENT_BUILD || UNITY_EDITOR

        if (Input.GetKeyDown(renderScaleKey))
            ToggleRenderScale();

        if (Input.GetKeyDown(shadowsKey))
            ToggleShadows();

        if (Input.GetKeyDown(postProcessKey))
            TogglePostProcess();

        if (Input.GetKeyDown(cpuTestKey))
            ToggleCPUTest();

        if (Input.GetKeyDown(animationTestKey))
            ToggleAnimationTest();

        if (Input.GetKeyDown(occlusionCullingKey))
            ToggleOcclusionCulling();

        if (Input.GetKeyDown(resetKey))
            ResetAll();

#endif
    }

    // F2: Render Scale
    private void ToggleRenderScale()
    {
        if (urpAsset == null)
        {
            Debug.LogWarning("URP Asset not found.");
            return;
        }

        renderScaleChanged = !renderScaleChanged;

        urpAsset.renderScale = renderScaleChanged
            ? testRenderScale
            : originalRenderScale;

        Debug.Log(
            "Render Scale: " + urpAsset.renderScale
        );
    }

    // F3: Shadows
    private void ToggleShadows()
    {
        shadowsChanged = !shadowsChanged;

        QualitySettings.shadows = shadowsChanged
            ? UnityEngine.ShadowQuality.Disable
            : originalShadows;

        Debug.Log(
            "Shadows: " +
            (shadowsChanged ? "OFF" : "Original")
        );
    }

    // F4: Post-processing
    private void TogglePostProcess()
    {
        postProcessChanged = !postProcessChanged;

        for (int i = 0; i < volumes.Length; i++)
        {
            if (volumes[i] == null)
                continue;

            volumes[i].enabled = postProcessChanged
                ? false
                : originalVolumeStates[i];
        }

        Debug.Log(
            "Post-processing: " +
            (postProcessChanged ? "OFF" : "Original")
        );
    }

    // F5: CPU Test
    private void ToggleCPUTest()
    {
        if (cpuTestBehaviours == null ||
            cpuTestBehaviours.Length == 0)
        {
            Debug.LogWarning("No CPU Test Scripts found.");
            return;
        }

        cpuTestActive = !cpuTestActive;

        for (int i = 0; i < cpuTestBehaviours.Length; i++)
        {
            if (cpuTestBehaviours[i] == null)
                continue;

            cpuTestBehaviours[i].enabled =
                cpuTestActive
                ? false
                : originalBehaviourStates[i];
        }

        Debug.Log(
            "CPU Test: " +
            (cpuTestActive ? "ON" : "OFF")
        );
    }

    // F7: Toggle Occlusion Culling
    private void ToggleOcclusionCulling()
    {
        Camera[] cameras = FindObjectsByType<Camera>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        if (cameras.Length == 0)
        {
            Debug.LogWarning("No Camera found.");
            return;
        }

        occlusionCullingDisabled = !occlusionCullingDisabled;

        for (int i = 0; i < cameras.Length; i++)
        {
            if (cameras[i] == null)
                continue;

            cameras[i].useOcclusionCulling =
                !occlusionCullingDisabled;
        }

        Debug.Log(
            "Occlusion Culling: " +
            (occlusionCullingDisabled ? "OFF" : "ON")
        );
    }

    // F8: Restore everything
    public void ResetAll()
    {
        if (urpAsset != null)
            urpAsset.renderScale = originalRenderScale;

        QualitySettings.shadows = originalShadows;

        Application.targetFrameRate = originalTargetFrameRate;
        QualitySettings.vSyncCount = originalVSyncCount;

        if (testAnimators != null)
        {
            for (int i = 0; i < testAnimators.Length; i++)
            {
                if (testAnimators[i] != null &&
                    originalAnimatorStates != null &&
                    i < originalAnimatorStates.Length)
                {
                    testAnimators[i].enabled =
                        originalAnimatorStates[i];
                }
            }
        }

        animationTestActive = false;

        for (int i = 0; i < volumes.Length; i++)
        {
            if (volumes[i] != null)
                volumes[i].enabled = originalVolumeStates[i];
        }

        if (cpuTestBehaviours != null)
        {
            for (int i = 0; i < cpuTestBehaviours.Length; i++)
            {
                if (cpuTestBehaviours[i] != null &&
                    originalBehaviourStates != null &&
                    i < originalBehaviourStates.Length)
                {
                    cpuTestBehaviours[i].enabled =
                        originalBehaviourStates[i];
                }
            }
        }

        Camera[] cameras = FindObjectsByType<Camera>(
    FindObjectsInactive.Include,
    FindObjectsSortMode.None
);

        foreach (Camera cam in cameras)
        {
            if (cam != null)
                cam.useOcclusionCulling = true;
        }

        occlusionCullingDisabled = false;

        renderScaleChanged = false;
        shadowsChanged = false;
        postProcessChanged = false;
        cpuTestActive = false;

        Debug.Log("All Performance Settings Restored.");
    }

    private void OnDestroy()
    {
        ResetAll();
    }

    private void FindCPUTestScripts()
    {
        if (player == null)
        {
            Debug.LogWarning("Player not assigned.");
            return;
        }

        Behaviour[] allBehaviours =
            player.GetComponents<Behaviour>();

        System.Collections.Generic.List<Behaviour> foundScripts =
            new System.Collections.Generic.List<Behaviour>();

        foreach (Behaviour behaviour in allBehaviours)
        {
            if (behaviour == null)
                continue;

            foreach (string scriptName in cpuTestScriptNames)
            {
                if (behaviour.GetType().Name == scriptName)
                {
                    foundScripts.Add(behaviour);
                    Debug.Log("Found CPU Test Script: " + scriptName);
                    break;
                }
            }
        }

        cpuTestBehaviours = foundScripts.ToArray();

        originalBehaviourStates = new bool[cpuTestBehaviours.Length];

        for (int i = 0; i < cpuTestBehaviours.Length; i++)
        {
            originalBehaviourStates[i] =
                cpuTestBehaviours[i].enabled;
        }

        Debug.Log(
            "CPU Test Scripts Found: " + cpuTestBehaviours.Length
        );
    }

    private void ToggleAnimationTest()
    {
        // ค้นหา Animator ครั้งแรกที่กด F6
        if (testAnimators == null)
        {
            if (animationTestRoot == null)
            {
                Debug.LogWarning("Animation Test Root not assigned.");
                return;
            }

            testAnimators =
                animationTestRoot.GetComponentsInChildren<Animator>(true);

            originalAnimatorStates = new bool[testAnimators.Length];

            for (int i = 0; i < testAnimators.Length; i++)
            {
                originalAnimatorStates[i] =
                    testAnimators[i].enabled;
            }

            Debug.Log("Found Animators: " + testAnimators.Length);
        }

        if (testAnimators.Length == 0)
        {
            Debug.LogWarning("No Animator found.");
            return;
        }

        animationTestActive = !animationTestActive;

        for (int i = 0; i < testAnimators.Length; i++)
        {
            if (testAnimators[i] == null)
                continue;

            testAnimators[i].enabled = animationTestActive
                ? false
                : originalAnimatorStates[i];
        }

        Debug.Log(
            "Animation Test: " +
            (animationTestActive ? "OFF" : "ON")
        );
    }
}
