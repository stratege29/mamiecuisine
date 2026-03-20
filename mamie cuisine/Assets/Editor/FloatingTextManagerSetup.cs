using UnityEditor;
using UnityEngine;
using TMPro;
using System.Reflection;

/// <summary>
/// Editor tool: Sets up the FloatingTextManager with a pre-built world-space canvas
/// and a pooled array of 8 TextMeshPro objects wired via SerializedObject.
///
/// The setup skips runtime canvas/pool construction entirely when the inspector
/// references are already populated (the guard added to OnSingletonInitialized).
///
/// Menu: Mamie Cuisine > VFX > Setup Floating Text Manager
/// </summary>
public class FloatingTextManagerSetup : EditorWindow
{
    private const int PoolSize = 8;

    [MenuItem("Mamie Cuisine/Prefab Setup/4. Floating Text Manager")]
    public static void Setup()
    {
        // FloatingTextManager lives in MamieCuisine.VFX - use reflection so this
        // Editor script does not need an assembly reference that could create a
        // circular dependency with game assemblies.
        System.Type managerType = FindTypeByName("FloatingTextManager");
        if (managerType == null)
        {
            Debug.LogError("[FloatingTextManagerSetup] FloatingTextManager type not found. " +
                           "Ensure MamieCuisine.VFX assembly is compiled.");
            return;
        }

        Component manager = FindComponentByType(managerType);
        if (manager == null)
        {
            EditorUtility.DisplayDialog("Setup Floating Text Manager",
                "FloatingTextManager not found in the open scene.\n" +
                "Add it to the scene first, then run this tool.", "OK");
            return;
        }

        Undo.RegisterFullObjectHierarchyUndo(manager.gameObject, "Setup Floating Text Manager");

        // -----------------------------------------------------------------------
        // 1. Create or reuse FloatingTextCanvas child
        // -----------------------------------------------------------------------
        Transform canvasTransform = FindChild(manager.transform, "FloatingTextCanvas");
        GameObject canvasGO;
        if (canvasTransform != null)
        {
            canvasGO = canvasTransform.gameObject;
        }
        else
        {
            canvasGO = new GameObject("FloatingTextCanvas", typeof(RectTransform));
            canvasGO.transform.SetParent(manager.transform, false);
            Undo.RegisterCreatedObjectUndo(canvasGO, "Create FloatingTextCanvas");
        }

        Canvas worldCanvas = EnsureComponent<Canvas>(canvasGO);
        worldCanvas.renderMode = RenderMode.WorldSpace;
        worldCanvas.sortingOrder = 50;

        RectTransform canvasRT = canvasGO.GetComponent<RectTransform>();
        canvasRT.sizeDelta = new Vector2(20f, 30f);
        canvasRT.localScale = Vector3.one * 0.01f;

        // -----------------------------------------------------------------------
        // 2. Create pool children FloatingText_00 … FloatingText_07
        // -----------------------------------------------------------------------
        TextMeshPro[] pool = new TextMeshPro[PoolSize];

        for (int i = 0; i < PoolSize; i++)
        {
            string childName = $"FloatingText_{i:00}";
            Transform existing = FindChild(canvasGO.transform, childName);
            GameObject childGO;

            if (existing != null)
            {
                childGO = existing.gameObject;
            }
            else
            {
                childGO = new GameObject(childName, typeof(RectTransform));
                childGO.transform.SetParent(canvasGO.transform, false);
                Undo.RegisterCreatedObjectUndo(childGO, $"Create {childName}");
            }

            TextMeshPro tmp = EnsureComponent<TextMeshPro>(childGO);
            tmp.fontSize = 4f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;

            // Pool items start inactive
            childGO.SetActive(false);

            pool[i] = tmp;
        }

        // -----------------------------------------------------------------------
        // 3. Wire _worldCanvas and _pool via SerializedObject
        // -----------------------------------------------------------------------
        SerializedObject so = new SerializedObject(manager);

        SerializedProperty canvasProp = so.FindProperty("_worldCanvas");
        if (canvasProp != null)
        {
            canvasProp.objectReferenceValue = worldCanvas;
        }
        else
        {
            Debug.LogWarning("[FloatingTextManagerSetup] Field '_worldCanvas' not found on FloatingTextManager. " +
                             "Ensure it is declared as [SerializeField] private Canvas _worldCanvas;");
        }

        SerializedProperty poolProp = so.FindProperty("_pool");
        if (poolProp != null)
        {
            poolProp.arraySize = PoolSize;
            for (int i = 0; i < PoolSize; i++)
            {
                SerializedProperty element = poolProp.GetArrayElementAtIndex(i);
                element.objectReferenceValue = pool[i];
            }
        }
        else
        {
            Debug.LogWarning("[FloatingTextManagerSetup] Field '_pool' not found on FloatingTextManager. " +
                             "Ensure it is declared as [SerializeField] private TextMeshPro[] _pool;");
        }

        so.ApplyModifiedProperties();

        EditorUtility.SetDirty(manager);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            manager.gameObject.scene);

        EditorUtility.DisplayDialog("Setup Floating Text Manager",
            $"Done!\n\n" +
            $"FloatingTextCanvas created under '{manager.gameObject.name}'.\n" +
            $"{PoolSize} TextMeshPro pool objects wired.\n\n" +
            $"The manager will skip runtime canvas/pool construction because the " +
            $"inspector references are now populated.", "OK");

        Debug.Log("[FloatingTextManagerSetup] FloatingTextManager setup complete. " +
                  $"Canvas and {PoolSize}-element pool wired.");
    }

    // -----------------------------------------------------------------------
    // UTILITY METHODS
    // -----------------------------------------------------------------------

    private static System.Type FindTypeByName(string typeName)
    {
        foreach (Assembly asm in System.AppDomain.CurrentDomain.GetAssemblies())
        {
            foreach (System.Type type in asm.GetTypes())
            {
                if (type.Name == typeName)
                    return type;
            }
        }
        return null;
    }

    private static Component FindComponentByType(System.Type type)
    {
        return (Component)Object.FindFirstObjectByType(type, FindObjectsInactive.Include);
    }

    private static Transform FindChild(Transform parent, string name)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            if (parent.GetChild(i).name == name)
                return parent.GetChild(i);
        }
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform result = FindChild(parent.GetChild(i), name);
            if (result != null) return result;
        }
        return null;
    }

    private static GameObject FindOrCreateUI(string name, Transform parent)
    {
        Transform existing = FindChild(parent, name);
        if (existing != null) return existing.gameObject;

        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
        return go;
    }

    private static GameObject CreateUI(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
        return go;
    }

    private static T EnsureComponent<T>(GameObject go) where T : Component
    {
        T comp = go.GetComponent<T>();
        if (comp == null)
            comp = go.AddComponent<T>();
        return comp;
    }

    private static void WireField(Object target, string fieldName, Object value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(fieldName);
        if (prop != null)
        {
            prop.objectReferenceValue = value;
            so.ApplyModifiedProperties();
        }
        else
        {
            Debug.LogWarning($"[FloatingTextManagerSetup] Field '{fieldName}' not found on {target.GetType().Name}");
        }
    }
}
