using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Reflection;

/// <summary>
/// Editor tool: Wires a pre-built MovesCounter hierarchy under MarketHudUI.
///
/// Creates the following hierarchy under the MarketHudUI component:
///   MovesCounter (RectTransform + VerticalLayoutGroup)
///     MovesNumber (TextMeshProUGUI, large bold number)
///     MovesLabel  (TextMeshProUGUI, small "COUPS" caption)
///
/// Wires _movesText -> MovesNumber and _movesLabel -> MovesLabel via SerializedObject.
/// The runtime SetupMovesCounter() guard (`if (_movesText != null) return;`) means the
/// inspector-wired version is used immediately, skipping procedural construction.
///
/// Menu: Mamie Cuisine > UI > Setup Market Moves Counter
/// </summary>
public class MarketHudMovesSetup : EditorWindow
{
    [MenuItem("Mamie Cuisine/Prefab Setup/5. Market Moves Counter")]
    public static void Setup()
    {
        // MarketHudUI is autoReferenced so we can use reflection to stay resilient
        // to assembly splits while still allowing direct type access.
        System.Type marketHudType = FindTypeByName("MarketHudUI");
        if (marketHudType == null)
        {
            Debug.LogError("[MarketHudMovesSetup] MarketHudUI type not found. " +
                           "Ensure MamieCuisine.UI assembly is compiled.");
            return;
        }

        Component marketHud = FindComponentByType(marketHudType);
        if (marketHud == null)
        {
            EditorUtility.DisplayDialog("Setup Market Moves Counter",
                "MarketHudUI not found in the open scene.\n" +
                "Open the LevelPlay scene and ensure MarketHudUI exists.", "OK");
            return;
        }

        Undo.RegisterFullObjectHierarchyUndo(marketHud.gameObject, "Setup Market Moves Counter");

        // -----------------------------------------------------------------------
        // 1. MovesCounter container
        // -----------------------------------------------------------------------
        GameObject containerGO = FindOrCreateUI("MovesCounter", marketHud.transform);

        RectTransform containerRT = containerGO.GetComponent<RectTransform>();
        containerRT.anchorMin      = new Vector2(0.3f, 1f);
        containerRT.anchorMax      = new Vector2(0.7f, 1f);
        containerRT.pivot          = new Vector2(0.5f, 1f);
        containerRT.anchoredPosition = new Vector2(0f, -12f);
        containerRT.sizeDelta      = new Vector2(0f, 80f);

        VerticalLayoutGroup vlg = EnsureComponent<VerticalLayoutGroup>(containerGO);
        vlg.childAlignment     = TextAnchor.UpperCenter;
        vlg.spacing            = 0f;
        vlg.childControlWidth  = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;

        // -----------------------------------------------------------------------
        // 2. MovesNumber — large bold count
        // -----------------------------------------------------------------------
        GameObject numGO = FindOrCreateUI("MovesNumber", containerGO.transform);

        LayoutElement numLE = EnsureComponent<LayoutElement>(numGO);
        numLE.preferredHeight = 52f;

        TextMeshProUGUI movesText = EnsureComponent<TextMeshProUGUI>(numGO);
        movesText.text          = "\u2014"; // em-dash placeholder
        movesText.alignment     = TextAlignmentOptions.Center;
        movesText.fontSize      = 44f;
        movesText.fontStyle     = FontStyles.Bold;
        movesText.color         = Color.white;
        movesText.raycastTarget = false;

        // -----------------------------------------------------------------------
        // 3. MovesLabel — small caption
        // -----------------------------------------------------------------------
        GameObject lblGO = FindOrCreateUI("MovesLabel", containerGO.transform);

        LayoutElement lblLE = EnsureComponent<LayoutElement>(lblGO);
        lblLE.preferredHeight = 20f;

        TextMeshProUGUI movesLabel = EnsureComponent<TextMeshProUGUI>(lblGO);
        movesLabel.text          = "COUPS";
        movesLabel.alignment     = TextAlignmentOptions.Center;
        movesLabel.fontSize      = 12f;
        movesLabel.fontStyle     = FontStyles.Normal;
        movesLabel.color         = new Color(1f, 1f, 1f, 0.7f);
        movesLabel.raycastTarget = false;

        // -----------------------------------------------------------------------
        // 4. Wire fields via SerializedObject
        // -----------------------------------------------------------------------
        WireField(marketHud, "_movesText",  movesText);
        WireField(marketHud, "_movesLabel", movesLabel);

        EditorUtility.SetDirty(marketHud);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            marketHud.gameObject.scene);

        EditorUtility.DisplayDialog("Setup Market Moves Counter",
            "Done!\n\n" +
            "MovesCounter hierarchy created under MarketHudUI.\n" +
            "_movesText and _movesLabel are wired in the Inspector.\n\n" +
            "The runtime SetupMovesCounter() guard will skip procedural " +
            "construction because the references are now populated.", "OK");

        Debug.Log("[MarketHudMovesSetup] Market moves counter wired successfully.");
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
            Debug.LogWarning($"[MarketHudMovesSetup] Field '{fieldName}' not found on {target.GetType().Name}");
        }
    }
}
