using UnityEditor;
using UnityEngine;

/// <summary>
/// Previously forced URP Render Graph Compatibility Mode ON.
/// Compatibility Mode was removed in Unity 6000.3+, so this script is now a no-op.
/// Kept to avoid missing-script errors on the menu item.
/// </summary>
[InitializeOnLoad]
public static class ForceCompatibilityMode
{
    static ForceCompatibilityMode() { }

    [MenuItem("Build/URP - Force Compatibility Mode")]
    public static void Enforce()
    {
        Debug.Log("[ForceCompatibilityMode] Compatibility Mode was removed in Unity 6000.3+. No action needed.");
    }
}
