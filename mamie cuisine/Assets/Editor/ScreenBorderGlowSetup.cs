using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Editor tool: Creates and wires the ScreenBorderGlow overlay Canvas hierarchy.
///
/// Finds the ScreenBorderGlow component in the scene via reflection (it lives in the
/// MamieCuisine.VFX assembly which is not directly referenceable from the default
/// Editor assembly), then builds the following hierarchy as a child of the
/// ScreenBorderGlow GameObject:
///
///   [ScreenBorderGlow] Overlay  (Canvas, sortOrder 99 / CanvasScaler / GraphicRaycaster)
///   └── GlowImage               (Image, fullscreen stretch, raycastTarget = false,
///                                initial color = ColorDepth2 with alpha 0)
///
/// Wires ScreenBorderGlow._glowImage via SerializedObject so Awake() will skip
/// the runtime BuildOverlay() fallback.
///
/// Menu: Mamie Cuisine > VFX > Setup Screen Border Glow
/// </summary>
public class ScreenBorderGlowSetup : Editor
{
    [MenuItem("Mamie Cuisine/Prefab Setup/2. Screen Border Glow")]
    public static void Setup()
    {
        var glowType = FindTypeByName("ScreenBorderGlow");
        if (glowType == null)
        {
            Debug.LogError("[ScreenBorderGlowSetup] Type 'ScreenBorderGlow' not found. Make sure MamieCuisine.VFX assembly is compiled.");
            return;
        }

        var glow = FindComponentByType(glowType);
        if (glow == null)
        {
            Debug.LogError("[ScreenBorderGlowSetup] ScreenBorderGlow component not found in the scene.");
            return;
        }

        Undo.RegisterFullObjectHierarchyUndo(glow.gameObject, "Setup Screen Border Glow");

        // 1. Create overlay Canvas as child of ScreenBorderGlow GO
        var overlayGO = FindOrCreateUI("[ScreenBorderGlow] Overlay", glow.transform);

        var canvas = EnsureComponent<Canvas>(overlayGO);
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 99;

        var scaler = EnsureComponent<CanvasScaler>(overlayGO);
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);

        EnsureComponent<GraphicRaycaster>(overlayGO);

        // 2. Create GlowImage child
        // Initial color = ColorDepth2 (0.3, 0.5, 1.0) at alpha 0, matching what
        // the runtime BuildOverlay sets so there is no visual difference on first load.
        var imageGO   = FindOrCreateUI("GlowImage", overlayGO.transform);
        var glowImage = EnsureComponent<Image>(imageGO);
        glowImage.raycastTarget = false;
        glowImage.color         = new Color(0.3f, 0.5f, 1.0f, 0f);

        var rect = imageGO.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        // 3. Wire serialized field
        WireField(glow, "_glowImage", glowImage);

        EditorUtility.SetDirty(glow);
        EditorSceneManager.MarkSceneDirty(glow.gameObject.scene);

        Debug.Log("[ScreenBorderGlowSetup] Done! Canvas and GlowImage created and wired on '" + glow.gameObject.name + "'.");
        EditorUtility.DisplayDialog("Setup Complete", "ScreenBorderGlow overlay created and wired.", "OK");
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

    // ─── UI hierarchy helpers ─────────────────────────────────────────────────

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

    private static GameObject FindOrCreateUI(string name, Transform parent)
    {
        var existing = FindChild(parent, name);
        if (existing != null) return existing.gameObject;

        var go = new GameObject(name, typeof(RectTransform));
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
            Debug.LogWarning("[ScreenBorderGlowSetup] Field '" + fieldName + "' not found on " + target.GetType().Name);
        }
    }
}
