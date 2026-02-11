using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor menu item to set up Addressables groups for the Mamie Cuisine project.
/// Creates zone-based groups: Zone1 (local), Zone2-4 (remote), SharedAssets (local).
///
/// Usage: MamieCuisine menu > Setup Addressables Groups
/// Prerequisite: Open Window > Asset Management > Addressables > Groups first.
///
/// TEMPORARILY DISABLED - Addressables API compatibility issue
/// </summary>
#if ADDRESSABLES_INSTALLED
public static class AddressablesGroupSetup
{
    private static readonly string[] GROUP_NAMES =
    {
        "Zone1_Local",
        "Zone2_Remote",
        "Zone3_Remote",
        "Zone4_Remote",
        "SharedAssets_Local"
    };

    [MenuItem("MamieCuisine/Setup Addressables Groups")]
    public static void SetupGroups()
    {
        // Use reflection to avoid compile errors if Addressables API changes
        var settingsType = System.Type.GetType(
            "UnityEditor.AddressableAssets.AddressableAssetSettingsDefaultObject, Unity.Addressables.Editor");

        if (settingsType == null)
        {
            Debug.LogError(
                "[AddressablesGroupSetup] Addressables editor assembly not found. " +
                "Make sure com.unity.addressables is installed.");
            return;
        }

        var settingsProp = settingsType.GetProperty("Settings");
        if (settingsProp == null)
        {
            Debug.LogError("[AddressablesGroupSetup] Cannot find Settings property.");
            return;
        }

        var settings = settingsProp.GetValue(null);
        if (settings == null)
        {
            Debug.LogError(
                "[AddressablesGroupSetup] Addressables not initialized. " +
                "Open Window > Asset Management > Addressables > Groups and create settings first.");
            return;
        }

        var settingsObjType = settings.GetType();
        var findGroupMethod = settingsObjType.GetMethod("FindGroup", new[] { typeof(string) });
        var createGroupMethod = settingsObjType.GetMethod("CreateGroup",
            new[] { typeof(string), typeof(bool), typeof(bool), typeof(bool), typeof(System.Collections.IList) });

        // Fallback: try simpler overload
        if (createGroupMethod == null)
        {
            createGroupMethod = settingsObjType.GetMethod("CreateGroup",
                new[] { typeof(string), typeof(bool), typeof(bool), typeof(bool) });
        }

        if (findGroupMethod == null || createGroupMethod == null)
        {
            Debug.LogError(
                "[AddressablesGroupSetup] Addressables API not compatible. " +
                "Please create groups manually in Window > Asset Management > Addressables > Groups.");
            return;
        }

        foreach (string groupName in GROUP_NAMES)
        {
            var existing = findGroupMethod.Invoke(settings, new object[] { groupName });
            if (existing != null)
            {
                Debug.Log($"[AddressablesGroupSetup] Group '{groupName}' already exists.");
                continue;
            }

            try
            {
                if (createGroupMethod.GetParameters().Length == 5)
                    createGroupMethod.Invoke(settings, new object[] { groupName, false, false, true, null });
                else
                    createGroupMethod.Invoke(settings, new object[] { groupName, false, false, true });

                Debug.Log($"[AddressablesGroupSetup] Created group: {groupName}");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[AddressablesGroupSetup] Failed to create '{groupName}': {e.Message}");
            }
        }

        EditorUtility.SetDirty(settings as Object);
        AssetDatabase.SaveAssets();
        Debug.Log("[AddressablesGroupSetup] Setup complete.");
    }
}
#endif
