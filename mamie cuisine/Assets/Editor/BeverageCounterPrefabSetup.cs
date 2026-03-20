using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Reflection;

/// <summary>
/// Editor tool: Creates the BeverageCounterRow prefab asset and wires it
/// into BeverageHudUI._counterPrefab.
///
/// Prefab hierarchy:
///   BeverageCounterRow (RectTransform + HorizontalLayoutGroup + LayoutElement)
///     Name  (TextMeshProUGUI, flexible width, golden color)
///     Count (TextMeshProUGUI, fixed 32px width, bold white, right-aligned)
///
/// Saved to: Assets/_Project/Prefabs/UI/BeverageCounterRow.prefab
///
/// Menu: Mamie Cuisine > UI > Create Beverage Counter Row Prefab
/// </summary>
public class BeverageCounterPrefabSetup : EditorWindow
{
    private const string PrefabPath = "Assets/_Project/Prefabs/UI/BeverageCounterRow.prefab";

    [MenuItem("Mamie Cuisine/Prefab Setup/6. Beverage Counter Row Prefab")]
    public static void Setup()
    {
        // -----------------------------------------------------------------------
        // 1. Build the temporary prefab hierarchy in memory
        // -----------------------------------------------------------------------
        GameObject rootGO = new GameObject("BeverageCounterRow", typeof(RectTransform));

        RectTransform rootRT = rootGO.GetComponent<RectTransform>();
        rootRT.sizeDelta = new Vector2(0f, 20f);

        HorizontalLayoutGroup hlg = rootGO.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing              = 2f;
        hlg.childAlignment       = TextAnchor.MiddleLeft;
        hlg.childControlWidth    = true;
        hlg.childControlHeight   = true;
        hlg.childForceExpandWidth = false;

        LayoutElement rootLE = rootGO.AddComponent<LayoutElement>();
        rootLE.preferredHeight = 20f;

        // --- Name child ---
        GameObject nameGO = new GameObject("Name", typeof(RectTransform));
        nameGO.transform.SetParent(rootGO.transform, false);

        TextMeshProUGUI nameTMP = nameGO.AddComponent<TextMeshProUGUI>();
        nameTMP.fontSize      = 12f;
        nameTMP.color         = new Color(0.85f, 0.75f, 0.5f, 1f);
        nameTMP.alignment     = TextAlignmentOptions.Left;
        nameTMP.raycastTarget = false;

        LayoutElement nameLE = nameGO.AddComponent<LayoutElement>();
        nameLE.flexibleWidth = 1f;

        // --- Count child ---
        GameObject countGO = new GameObject("Count", typeof(RectTransform));
        countGO.transform.SetParent(rootGO.transform, false);

        TextMeshProUGUI countTMP = countGO.AddComponent<TextMeshProUGUI>();
        countTMP.fontSize      = 12f;
        countTMP.fontStyle     = FontStyles.Bold;
        countTMP.color         = Color.white;
        countTMP.alignment     = TextAlignmentOptions.Right;
        countTMP.raycastTarget = false;

        LayoutElement countLE = countGO.AddComponent<LayoutElement>();
        countLE.preferredWidth = 32f;

        // -----------------------------------------------------------------------
        // 2. Ensure target directories exist
        // -----------------------------------------------------------------------
        if (!AssetDatabase.IsValidFolder("Assets/_Project/Prefabs"))
            AssetDatabase.CreateFolder("Assets/_Project", "Prefabs");
        if (!AssetDatabase.IsValidFolder("Assets/_Project/Prefabs/UI"))
            AssetDatabase.CreateFolder("Assets/_Project/Prefabs", "UI");

        // -----------------------------------------------------------------------
        // 3. Save as prefab asset and destroy the temporary hierarchy
        // -----------------------------------------------------------------------
        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(rootGO, PrefabPath);
        Object.DestroyImmediate(rootGO);

        if (savedPrefab == null)
        {
            EditorUtility.DisplayDialog("Create Beverage Counter Row Prefab",
                $"Failed to save prefab at:\n{PrefabPath}\n\n" +
                "Check console for errors.", "OK");
            return;
        }

        AssetDatabase.Refresh();
        Debug.Log($"[BeverageCounterPrefabSetup] Prefab saved at: {PrefabPath}");

        // -----------------------------------------------------------------------
        // 4. Find BeverageHudUI in scene and wire _counterPrefab
        // -----------------------------------------------------------------------
        System.Type beverageHudType = FindTypeByName("BeverageHudUI");
        if (beverageHudType == null)
        {
            Debug.LogWarning("[BeverageCounterPrefabSetup] BeverageHudUI type not found. " +
                             "Prefab was saved but could not wire _counterPrefab.");
            ShowSuccessDialog(wired: false);
            return;
        }

        Component beverageHud = FindComponentByType(beverageHudType);
        if (beverageHud == null)
        {
            Debug.LogWarning("[BeverageCounterPrefabSetup] BeverageHudUI not found in the open scene. " +
                             "Prefab was saved but could not wire _counterPrefab automatically. " +
                             "Drag the prefab manually from:\n" + PrefabPath);
            ShowSuccessDialog(wired: false);
            return;
        }

        WireField(beverageHud, "_counterPrefab", savedPrefab);
        EditorUtility.SetDirty(beverageHud);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            beverageHud.gameObject.scene);

        ShowSuccessDialog(wired: true);
        Debug.Log("[BeverageCounterPrefabSetup] BeverageHudUI._counterPrefab wired successfully.");
    }

    // -----------------------------------------------------------------------
    // PRIVATE HELPERS
    // -----------------------------------------------------------------------

    private static void ShowSuccessDialog(bool wired)
    {
        string wireStatus = wired
            ? "BeverageHudUI._counterPrefab wired in the scene."
            : "BeverageHudUI not found in the open scene.\n" +
              "Drag the prefab manually onto the _counterPrefab field.";

        EditorUtility.DisplayDialog("Create Beverage Counter Row Prefab",
            $"Prefab saved at:\n{PrefabPath}\n\n" +
            $"{wireStatus}\n\n" +
            "The runtime CreateIngredientCounter() prefab branch will now be used " +
            "instead of the procedural fallback.", "OK");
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
            Debug.LogWarning($"[BeverageCounterPrefabSetup] Field '{fieldName}' not found on {target.GetType().Name}");
        }
    }
}
