using System.IO;
using UnityEditor;
using UnityEditor.Android;
using UnityEngine;

// The DPI Calibration fork of the Cardboard plugin does not get its UnitySubsystemsManifest.json copied into
// the Android build, so at runtime the "CardboardDisplay" subsystem is never registered and VR cannot start
// (XR loader initializes but XRSettings.enabled stays false). This copies the manifest into the Gradle project.
class LunaCardboardManifestFix : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 999;

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string src = Path.GetFullPath("Packages/com.vrsystems.cardboard-calibration/Runtime/UnitySubsystemsManifest.json");
        if (!File.Exists(src)) { Debug.LogWarning("[Luna] Cardboard subsystem manifest not found at " + src); return; }
        string dataDir = Path.Combine(path, "src/main/assets/bin/Data");
        if (!Directory.Exists(dataDir)) { Debug.LogWarning("[Luna] Gradle assets folder not found: " + dataDir); return; }
        string dstDir = Path.Combine(dataDir, "UnitySubsystems/Cardboard");
        string dst = Path.Combine(dstDir, "UnitySubsystemsManifest.json");
        if (File.Exists(dst)) { Debug.Log("[Luna] Cardboard subsystem manifest already in build."); return; }
        Directory.CreateDirectory(dstDir);
        File.Copy(src, dst, true);
        Debug.Log("[Luna] Added Cardboard subsystem manifest to the Android build: " + dst);
    }
}
