using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Editor tool: Creates and wires the ScreenFlash overlay Canvas hierarchy.
///
/// Finds the ScreenFlash component in the scene via reflection (it lives in the
/// MamieCuisine.VFX assembly which is not directly referenceable from the
/// default Editor assembly), then builds the following hierarchy as a child of
/// the ScreenFlash GameObject:
///
///   [ScreenFlash] Overlay  (Canvas, sortOrder 100 / CanvasScaler / GraphicRaycaster)
///   └── FlashImage         (Image, fullscreen stretch, raycastTarget = false)
///
/// Wires ScreenFlash._canvas and ScreenFlash._flashImage via SerializedObject so
/// Awake() will skip the runtime BuildOverlay() fallback.
///
/// Menu: Mamie Cuisine > VFX > Setup Screen Flash
/// </summary>
public class ScreenFlashSetup : Editor
{
    [MenuItem("Mamie Cuisine/Prefab Setup/1. Screen Flash")]
    public static void Setup()
    {
        var flashType = FindTypeByName("ScreenFlash");
        if (flashType == null)
        {
            Debug.LogError("[ScreenFlashSetup] Type 'ScreenFlash' not found. Make sure MamieCuisine.VFX assembly is compiled.");
            return;
        }

        var flash = FindComponentByType(flashType);
        if (flash == null)
        {
            Debug.LogError("[ScreenFlashSetup] ScreenFlash component not found in the scene.");
            return;
        }

        Undo.RegisterFullObjectHierarchyUndo(flash.gameObject, "Setup Screen Flash");

        // 1. Create overlay Canvas as child of ScreenFlash GO
        var overlayGO = FindOrCreateUI("[ScreenFlash] Overlay", flash.transform);

        var canvas = EnsureComponent<Canvas>(overlayGO);
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = EnsureComponent<CanvasScaler>(overlayGO);
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);

        EnsureComponent<GraphicRaycaster>(overlayGO);

        // 2. Create FlashImage child
        var imageGO    = FindOrCreateUI("FlashImage", overlayGO.transform);
        var flashImage = EnsureComponent<Image>(imageGO);
        flashImage.raycastTarget = false;
        flashImage.color         = new Color(1f, 1f, 1f, 0f);

        var rect = imageGO.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        // 3. Wire serialized fields
        WireField(flash, "_canvas",     canvas);
        WireField(flash, "_flashImage", flashImage);

        EditorUtility.SetDirty(flash);
        EditorSceneManager.MarkSceneDirty(flash.gameObject.scene);

        Debug.Log("[ScreenFlashSetup] Done! Canvas and FlashImage created and wired on '" + flash.gameObject.name + "'.");
        EditorUtility.DisplayDialog("Setup Complete", "ScreenFlash overlay created and wired.", "OK");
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
        // Breadth-first: direct children first
        for (int i = 0; i < parent.childCount; i++)
            if (parent.GetChild(i).name == name) return parent.GetChild(i);
        // Recursive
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
            Debug.LogWarning("[ScreenFlashSetup] Field '" + fieldName + "' not found on " + target.GetType().Name);
        }
    }
}
