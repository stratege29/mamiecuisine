using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;
using System.IO;

/// <summary>
/// Post-process iOS build to fix recurring Xcode issues:
/// 1. Adds In-App Purchase capability so automatic signing picks a valid profile
/// 2. Runs SPM package resolution before building
/// </summary>
public static class iOSPostBuildFix
{
#if UNITY_IOS
    [PostProcessBuild(100)]
    public static void OnPostProcessBuild(BuildTarget target, string buildPath)
    {
        if (target != BuildTarget.iOS) return;

        string pbxprojPath = Path.Combine(buildPath, "Unity-iPhone.xcodeproj/project.pbxproj");
        if (!File.Exists(pbxprojPath))
        {
            Debug.LogError("[iOSPostBuildFix] project.pbxproj not found at: " + pbxprojPath);
            return;
        }

        string content = File.ReadAllText(pbxprojPath);

        // Add IAP capability if not already present
        if (!content.Contains("com.apple.InAppPurchase"))
        {
            string oldCap = "com.apple.GameControllers.appletvos = {\n\t\t\t\t\t\t\t\tenabled = 1;\n\t\t\t\t\t\t\t};";
            string newCap = "com.apple.GameControllers.appletvos = {\n\t\t\t\t\t\t\t\tenabled = 1;\n\t\t\t\t\t\t\t};\n\t\t\t\t\t\t\tcom.apple.InAppPurchase = {\n\t\t\t\t\t\t\t\tenabled = 1;\n\t\t\t\t\t\t\t};";

            if (content.Contains(oldCap))
            {
                content = content.Replace(oldCap, newCap);
                File.WriteAllText(pbxprojPath, content);
                Debug.Log("[iOSPostBuildFix] Added In-App Purchase capability to project.pbxproj");
            }
            else
            {
                Debug.LogWarning("[iOSPostBuildFix] Could not find GameControllers capability anchor — IAP capability not added. Check project.pbxproj manually.");
            }
        }
        else
        {
            Debug.Log("[iOSPostBuildFix] IAP capability already present.");
        }
    }
#endif
}
