using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Management;

// Starts Cardboard VR when the kitchen loads after Emilia's calibration ruler scenes.
// The ruler scenes leave their DisableVR script (on a DontDestroyOnLoad camera) alive, one per ruler scene;
// we remove those and start XR exactly once here. If XR does not come up, a small on-screen
// diagnostic (visible only in flat mode) shows the XR state and recent errors.
[DefaultExecutionOrder(-1000)]
public class LunaXRBoot : MonoBehaviour
{
    static readonly List<string> log = new List<string>();
    Text diag;
    string state = "starting";

    void Awake()
    {
        Application.logMessageReceived += OnLog;
        foreach (var leftover in FindObjectsByType<DisableVR>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var go = leftover.gameObject;
            DestroyImmediate(leftover);                      // stop its sceneLoaded -> StartXR
            foreach (var c in go.GetComponentsInChildren<Camera>(true)) { c.enabled = false; c.tag = "Untagged"; }
            foreach (var l in go.GetComponentsInChildren<AudioListener>(true)) l.enabled = false;
            Destroy(go);
        }
    }

    void OnDestroy() { Application.logMessageReceived -= OnLog; }

    void OnLog(string msg, string stack, LogType type)
    {
        if (type == LogType.Log && !msg.Contains("XR") && !msg.Contains("Cardboard") && !msg.Contains("[Luna]")) return;
        string line = type + ": " + msg;
        if (type == LogType.Exception && !string.IsNullOrEmpty(stack)) line += " @ " + stack.Split('\n')[0];
        if (line.Length > 220) line = line.Substring(0, 220);
        log.Add(line);
        if (log.Count > 10) log.RemoveAt(0);
    }

    IEnumerator Start()
    {
#if UNITY_EDITOR
        yield break;                                          // the editor uses LunaEditorHeadSim instead
#else
        MakeDiagnostic();
        // Her ruler only saves a value after +/- is pressed; if one axis is missing the plugin ignores BOTH.
        // Phone pixels are square, so use the measured axis for the missing one.
        if (DPICalculator.CalculatedXDPI > 0 && DPICalculator.CalculatedYDPI <= 0) DPICalculator.CalculatedYDPI = DPICalculator.CalculatedXDPI;
        if (DPICalculator.CalculatedYDPI > 0 && DPICalculator.CalculatedXDPI <= 0) DPICalculator.CalculatedXDPI = DPICalculator.CalculatedYDPI;
        for (int attempt = 1; attempt <= 2 && !XRRunning(); attempt++)
        {
            state = "attempt " + attempt;
            var settings = XRGeneralSettings.Instance;
            if (settings == null || settings.Manager == null) { state = "NO XRGeneralSettings"; yield break; }
            var mgr = settings.Manager;
            if (attempt > 1 && mgr.isInitializationComplete)
            {
                mgr.StopSubsystems();
                mgr.DeinitializeLoader();
                yield return null;
            }
            if (!mgr.isInitializationComplete)
                yield return mgr.InitializeLoader();
            if (mgr.activeLoader == null) { Debug.LogError("[Luna] Cardboard XR loader failed to initialize (attempt " + attempt + ")"); yield return new WaitForSeconds(0.5f); continue; }
            mgr.StartSubsystems();
            yield return null;
            yield return null;
            try { Google.XR.Cardboard.XRLoader.SetDpiScalingEnabled(true); }
            catch (System.Exception e) { Debug.LogError("[Luna] SetDpiScalingEnabled failed: " + e.Message); }
            yield return new WaitForSeconds(0.5f);
        }
        state = XRRunning() ? "XR RUNNING" : "XR NOT RUNNING";
        Debug.Log("[Luna] " + state + " (calibrated DPI x/y: " + DPICalculator.CalculatedXDPI + " / " + DPICalculator.CalculatedYDPI + ")");
#endif
    }

    static bool XRRunning()
    {
        var displays = new List<XRDisplaySubsystem>();
        SubsystemManager.GetSubsystems(displays);
        foreach (var d in displays) if (d.running) return true;
        return false;
    }

    void MakeDiagnostic()
    {
        var canvasGo = new GameObject("Luna XR Diagnostic");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;
        var tgo = new GameObject("Text");
        tgo.transform.SetParent(canvasGo.transform, false);
        diag = tgo.AddComponent<Text>();
        diag.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        diag.fontSize = Mathf.Max(18, Screen.height / 40);
        diag.color = Color.yellow;
        diag.alignment = TextAnchor.UpperLeft;
        var rt = diag.rectTransform;
        rt.anchorMin = new Vector2(0.02f, 0.02f); rt.anchorMax = new Vector2(0.98f, 0.98f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var bg = canvasGo.AddComponent<CanvasGroup>(); bg.blocksRaycasts = false; bg.interactable = false;
    }

    void Update()
    {
        if (!diag) return;
        bool running = XRRunning();
        diag.enabled = !running;                              // only shown while stuck in flat mode
        if (running || Time.frameCount % 15 != 0) return;
        var mgr = XRGeneralSettings.Instance ? XRGeneralSettings.Instance.Manager : null;
        var sb = new StringBuilder();
        sb.AppendLine("Luna XR diagnostic (screenshot this for Jack's helper)");
        sb.AppendLine("state: " + state + " | initComplete: " + (mgr && mgr.isInitializationComplete) +
                      " | loader: " + (mgr && mgr.activeLoader ? mgr.activeLoader.name : "none"));
        sb.AppendLine("XRSettings.enabled: " + XRSettings.enabled + " | device: '" + XRSettings.loadedDeviceName + "' | active: " + XRSettings.isDeviceActive);
        sb.AppendLine("screen: " + Screen.width + "x" + Screen.height + " " + Screen.orientation + " dpi " + Screen.dpi +
                      " | calibrated x/y: " + DPICalculator.CalculatedXDPI.ToString("F0") + "/" + DPICalculator.CalculatedYDPI.ToString("F0") +
                      " | gfx: " + SystemInfo.graphicsDeviceType);
        foreach (var l in log) sb.AppendLine(l);
        diag.text = sb.ToString();
    }
}
