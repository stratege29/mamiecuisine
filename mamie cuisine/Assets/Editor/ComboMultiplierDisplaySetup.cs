using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;

/// <summary>
/// Editor tool: Creates and wires the ComboMultiplierDisplay world-space text child.
///
/// Finds the ComboMultiplierDisplay component in the scene via reflection (it lives
/// in the MamieCuisine.VFX assembly which is not directly referenceable from the
/// default Editor assembly), then builds the following hierarchy as a child of the
/// ComboMultiplierDisplay GameObject:
///
///   ComboMultiplierText  (TextMeshPro — world-space, NOT UGUI)
///     fontSize = 6, center aligned, Bold, raycastTarget = false
///     position = _displayPosition value read from the component
///
/// Wires ComboMultiplierDisplay._comboText via SerializedObject so Start() will
/// skip the runtime CreateComboText() fallback.
///
/// Menu: Mamie Cuisine > VFX > Setup Combo Multiplier Display
/// </summary>
public class ComboMultiplierDisplaySetup : Editor
{
    [MenuItem("Mamie Cuisine/Prefab Setup/3. Combo Multiplier Display")]
    public static void Setup()
    {
        var displayType = FindTypeByName("ComboMultiplierDisplay");
        if (displayType == null)
        {
            Debug.LogError("[ComboMultiplierDisplaySetup] Type 'ComboMultiplierDisplay' not found. Make sure MamieCuisine.VFX assembly is compiled.");
            return;
        }

        var display = FindComponentByType(displayType);
        if (display == null)
        {
            Debug.LogError("[ComboMultiplierDisplaySetup] ComboMultiplierDisplay component not found in the scene.");
            return;
        }

        Undo.RegisterFullObjectHierarchyUndo(display.gameObject, "Setup Combo Multiplier Display");

        // 1. Read _displayPosition from the component via SerializedObject
        var so            = new SerializedObject(display);
        var posProp       = so.FindProperty("_displayPosition");
        var displayPosition = posProp != null ? posProp.vector3Value : new Vector3(0f, 5f, 0f);

        // 2. Find or create the world-space TextMeshPro child
        var textGO = FindOrCreateChild("ComboMultiplierText", display.transform);

        // 3. Configure the TextMeshPro (world-space, not UGUI)
        var tmp = EnsureComponent<TextMeshPro>(textGO);
        tmp.fontSize      = 6f;
        tmp.alignment     = TextAlignmentOptions.Center;
        tmp.fontStyle     = FontStyles.Bold;
        tmp.raycastTarget = false;
        tmp.text          = "x2"; // Placeholder; runtime will update this

        // 4. Position at _displayPosition (world-space child, so use local position)
        textGO.transform.localPosition = displayPosition;

        // 5. Wire serialized field
        WireField(display, "_comboText", tmp);

        EditorUtility.SetDirty(display);
        EditorSceneManager.MarkSceneDirty(display.gameObject.scene);

        Debug.Log("[ComboMultiplierDisplaySetup] Done! ComboMultiplierText created at local position " + displayPosition + " on '" + display.gameObject.name + "'.");
        EditorUtility.DisplayDialog("Setup Complete", "ComboMultiplierDisplay text child created and wired.", "OK");
    }

    // ─── Reflection helpers ───────────────────────────────────────────────────

    private static System.Type FindTypeByName(string typeName)
    {
        foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
        {
            try
            {
                foreach (var t in asm.GetTypes())
                    if (t.Name == typeName) return t;
            }
            catch { }
        }
        return null;
    }

    private static Component FindComponentByType(System.Type type)
    {
        if (type == null) return null;
        var results = Object.FindObjectsByType(type, FindObjectsInactive.Include, FindObjectsSortMode.None);
        return results.Length > 0 ? results[0] as Component : null;
    }

    // ─── Hierarchy helpers ────────────────────────────────────────────────────

    private static Transform FindChild(Transform parent, string name)
    {
        for (int i = 0; i < parent.childCount; i++)
            if (parent.GetChild(i).name == name) return parent.GetChild(i);
        for (int i = 0; i < parent.childCount; i++)
        {
            var result = FindChild(parent.GetChild(i), name);
            if (result != null) return result;
        }
        return null;
    }

    /// <summary>
    /// Finds or creates a plain (non-UI) child GameObject — no RectTransform,
    /// because ComboMultiplierText is a world-space TextMeshPro object.
    /// </summary>
    private static GameObject FindOrCreateChild(string name, Transform parent)
    {
        var existing = FindChild(parent, name);
        if (existing != null) return existing.gameObject;

        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        return go;
    }

    private static T EnsureComponent<T>(GameObject go) where T : Component
    {
        var comp = go.GetComponent<T>();
        if (comp == null) comp = go.AddComponent<T>();
        return comp;
    }

    private static void WireField(Object target, string fieldName, Object value)
    {
        var so   = new SerializedObject(target);
        var prop = so.FindProperty(fieldName);
        if (prop != null)
        {
            prop.objectReferenceValue = value;
            so.ApplyModifiedProperties();
        }
        else
        {
            Debug.LogWarning("[ComboMultiplierDisplaySetup] Field '" + fieldName + "' not found on " + target.GetType().Name);
        }
    }
}
