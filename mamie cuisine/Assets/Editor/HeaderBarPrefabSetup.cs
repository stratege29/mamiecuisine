using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Reflection;

/// <summary>
/// Editor tool: Creates a HeaderBar prefab and places one instance inside
/// MarketHud_Canvas and one inside KitchenHud_Canvas.
///
/// Menu: Mamie Cuisine/Prefab Setup/10. Header Bars in HUD Canvases
/// </summary>
public class HeaderBarPrefabSetup : EditorWindow
{
    private const string PREFAB_PATH = "Assets/_Project/Prefabs/UI/HeaderBar.prefab";

    [MenuItem("Mamie Cuisine/Prefab Setup/10. Header Bars in HUD Canvases")]
    public static void Setup()
    {
        System.Type recipeTrackerType = FindTypeByName("RecipeTrackerUI");
        if (recipeTrackerType == null)
        {
            EditorUtility.DisplayDialog("Header Bars Setup",
                "RecipeTrackerUI type not found. Ensure MamieCuisine.UI assembly is compiled.", "OK");
            return;
        }

        GameObject marketHudCanvas  = FindGameObjectByName("MarketHud_Canvas");
        GameObject kitchenHudCanvas = FindGameObjectByName("KitchenHud_Canvas");

        if (marketHudCanvas == null || kitchenHudCanvas == null)
        {
            EditorUtility.DisplayDialog("Header Bars Setup",
                $"MarketHud_Canvas: {(marketHudCanvas != null ? "found" : "MISSING")}\n" +
                $"KitchenHud_Canvas: {(kitchenHudCanvas != null ? "found" : "MISSING")}\n\n" +
                "Open the LevelPlay scene and try again.", "OK");
            return;
        }

        // Clean existing HeaderBars
        RemoveHeaderBarsUnderCanvas(marketHudCanvas.transform);
        RemoveHeaderBarsUnderCanvas(kitchenHudCanvas.transform);
        GameObject sharedCanvas = FindGameObjectByName("SharedLevelHud_Canvas");
        if (sharedCanvas != null)
            RemoveHeaderBarsUnderCanvas(sharedCanvas.transform);

        // Build prefab
        GameObject prefabSource = BuildHeaderBarHierarchy(recipeTrackerType);

        if (!AssetDatabase.IsValidFolder("Assets/_Project/Prefabs"))
            AssetDatabase.CreateFolder("Assets/_Project", "Prefabs");
        if (!AssetDatabase.IsValidFolder("Assets/_Project/Prefabs/UI"))
            AssetDatabase.CreateFolder("Assets/_Project/Prefabs", "UI");

        bool prefabSuccess;
        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(prefabSource, PREFAB_PATH, out prefabSuccess);
        Object.DestroyImmediate(prefabSource);

        if (!prefabSuccess || savedPrefab == null)
        {
            EditorUtility.DisplayDialog("Header Bars Setup", "Failed to save HeaderBar.prefab.", "OK");
            return;
        }

        Debug.Log($"[HeaderBarPrefabSetup] Saved prefab at {PREFAB_PATH}");

        // Instantiate in both canvases
        Transform marketParent  = FindSafeAreaOrCanvas(marketHudCanvas.transform);
        Transform kitchenParent = FindSafeAreaOrCanvas(kitchenHudCanvas.transform);

        GameObject marketInstance  = (GameObject)PrefabUtility.InstantiatePrefab(savedPrefab, marketParent);
        GameObject kitchenInstance = (GameObject)PrefabUtility.InstantiatePrefab(savedPrefab, kitchenParent);

        Undo.RegisterCreatedObjectUndo(marketInstance,  "Instantiate HeaderBar in MarketHud");
        Undo.RegisterCreatedObjectUndo(kitchenInstance, "Instantiate HeaderBar in KitchenHud");

        marketInstance.name  = "HeaderBar";
        kitchenInstance.name = "HeaderBar";
        marketInstance.transform.SetAsFirstSibling();
        kitchenInstance.transform.SetAsFirstSibling();

        // Wire MarketHudUI._recipeTracker
        Component marketTracker = marketInstance.GetComponent(recipeTrackerType)
            ?? marketInstance.GetComponentInChildren(recipeTrackerType, true);
        System.Type marketHudType = FindTypeByName("MarketHudUI");
        if (marketHudType != null)
        {
            Component marketHud = marketHudCanvas.GetComponentInChildren(marketHudType, true)
                ?? FindComponentByType(marketHudType);
            if (marketHud != null && marketTracker != null)
            {
                WireField(marketHud, "_recipeTracker", marketTracker);
                EditorUtility.SetDirty(marketHud);
                Debug.Log("[HeaderBarPrefabSetup] Wired MarketHudUI._recipeTracker");
            }
        }

        // Wire KitchenHudUI._recipeTracker
        Component kitchenTracker = kitchenInstance.GetComponent(recipeTrackerType)
            ?? kitchenInstance.GetComponentInChildren(recipeTrackerType, true);
        System.Type kitchenHudType = FindTypeByName("KitchenHudUI");
        if (kitchenHudType != null)
        {
            Component kitchenHud = kitchenHudCanvas.GetComponentInChildren(kitchenHudType, true)
                ?? FindComponentByType(kitchenHudType);
            if (kitchenHud != null && kitchenTracker != null)
            {
                WireField(kitchenHud, "_recipeTracker", kitchenTracker);
                EditorUtility.SetDirty(kitchenHud);
                Debug.Log("[HeaderBarPrefabSetup] Wired KitchenHudUI._recipeTracker");
            }
        }

        // Wire LevelFlowManager._sharedRecipeTrackerObject (Market instance GO)
        if (marketTracker != null)
        {
            WireManagerField("LevelFlowManager", "_sharedRecipeTrackerObject", marketTracker.gameObject);
        }

        // Wire Kitchen managers
        if (kitchenTracker != null)
        {
            WireManagerField("KitchenGameManager",    "_recipeTrackerUIObject", kitchenTracker.gameObject);
            WireManagerField("MamieChallengeManager", "_recipeTrackerUIObject", kitchenTracker.gameObject);
        }

        // Wire TileSpriteConfig
        Object tileSpriteConfig = FindTileSpriteConfigAsset();
        if (tileSpriteConfig != null)
        {
            if (marketTracker != null)  { WireField(marketTracker,  "_tileSpriteConfig", tileSpriteConfig); EditorUtility.SetDirty(marketTracker); }
            if (kitchenTracker != null) { WireField(kitchenTracker, "_tileSpriteConfig", tileSpriteConfig); EditorUtility.SetDirty(kitchenTracker); }
        }

        EditorSceneManager.MarkSceneDirty(marketHudCanvas.scene);

        EditorUtility.DisplayDialog("Header Bars Setup",
            $"Done!\n\nMarket: {marketParent.name}/HeaderBar\nKitchen: {kitchenParent.name}/HeaderBar\n\n" +
            "Next: save the scene.", "OK");
        Debug.Log("[HeaderBarPrefabSetup] Setup complete.");
    }

    // -----------------------------------------------------------------------
    // BUILD HIERARCHY (uses reflection for RecipeTrackerUI)
    // -----------------------------------------------------------------------
    private static GameObject BuildHeaderBarHierarchy(System.Type recipeTrackerType)
    {
        var root = new GameObject("HeaderBar", typeof(RectTransform));
        var rootRT = root.GetComponent<RectTransform>();
        rootRT.anchorMin = new Vector2(0f, 1f);
        rootRT.anchorMax = new Vector2(1f, 1f);
        rootRT.pivot     = new Vector2(0.5f, 1f);
        rootRT.anchoredPosition = Vector2.zero;
        rootRT.sizeDelta = new Vector2(0f, 90f);

        var headerBg = root.AddComponent<Image>();
        headerBg.color = new Color(0.25f, 0.15f, 0.08f, 0.85f);
        headerBg.raycastTarget = false;

        var hlg = root.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 10f;
        hlg.padding = new RectOffset(16, 16, 8, 8);
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth  = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth  = false;
        hlg.childForceExpandHeight = true;

        // Add RecipeTrackerUI via reflection
        var recipeTracker = root.AddComponent(recipeTrackerType);

        // ----- CaurisContainer -----
        var caurisCont = CreateChild("CaurisContainer", root.transform);
        caurisCont.AddComponent<LayoutElement>().preferredWidth = 120f;
        var caurisHlg = caurisCont.AddComponent<HorizontalLayoutGroup>();
        caurisHlg.spacing = 4f;
        caurisHlg.childAlignment = TextAnchor.MiddleLeft;
        caurisHlg.childControlWidth  = false;
        caurisHlg.childControlHeight = false;

        var caurisIconGO  = CreateChild("CaurisIcon", caurisCont.transform);
        var caurisIconImg = caurisIconGO.AddComponent<Image>();
        caurisIconImg.color = new Color(0.9f, 0.75f, 0.2f);
        caurisIconImg.raycastTarget = false;
        var caurisIconLE = caurisIconGO.AddComponent<LayoutElement>();
        caurisIconLE.preferredWidth = 36f;
        caurisIconLE.preferredHeight = 36f;

        var caurisTextGO = CreateChild("CaurisText", caurisCont.transform);
        var caurisTMP    = caurisTextGO.AddComponent<TextMeshProUGUI>();
        caurisTMP.text = "0"; caurisTMP.fontSize = 28f; caurisTMP.fontStyle = FontStyles.Bold;
        caurisTMP.color = Color.white; caurisTMP.alignment = TextAlignmentOptions.MidlineLeft;
        caurisTMP.raycastTarget = false;
        caurisTextGO.AddComponent<LayoutElement>().preferredWidth = 70f;

        // ----- TitleContainer -----
        var titleCont = CreateChild("TitleContainer", root.transform);
        titleCont.AddComponent<LayoutElement>().flexibleWidth = 1f;

        var labelGO = CreateChild("IngredientsLabel", titleCont.transform);
        var labelTMP = labelGO.AddComponent<TextMeshProUGUI>();
        labelTMP.text = "INGREDIENTS"; labelTMP.fontSize = 18f; labelTMP.color = Color.white;
        labelTMP.alignment = TextAlignmentOptions.Center; labelTMP.raycastTarget = false;
        SetStretch(labelGO.GetComponent<RectTransform>());

        var countGO = CreateChild("IngredientsCount", titleCont.transform);
        var countTMP = countGO.AddComponent<TextMeshProUGUI>();
        countTMP.text = "0/3"; countTMP.fontSize = 24f; countTMP.fontStyle = FontStyles.Bold;
        countTMP.color = Color.white; countTMP.alignment = TextAlignmentOptions.Center;
        countTMP.raycastTarget = false;
        SetStretch(countGO.GetComponent<RectTransform>());

        // ----- ObjectifContainer -----
        var objectifCont = CreateChild("ObjectifContainer", root.transform);
        var objLE = objectifCont.AddComponent<LayoutElement>();
        objLE.preferredWidth = 130f;
        var objectifVlg = objectifCont.AddComponent<VerticalLayoutGroup>();
        objectifVlg.spacing = 2f;
        objectifVlg.childAlignment = TextAnchor.MiddleCenter;
        objectifVlg.childControlWidth = true;
        objectifVlg.childControlHeight = true;

        var objLabelGO = CreateChild("ObjectifLabel", objectifCont.transform);
        var objLabelTMP = objLabelGO.AddComponent<TextMeshProUGUI>();
        objLabelTMP.text = "OBJECTIF"; objLabelTMP.fontSize = 14f; objLabelTMP.color = Color.white;
        objLabelTMP.alignment = TextAlignmentOptions.Center; objLabelTMP.raycastTarget = false;

        var dishIconGO  = CreateChild("DishIcon", objectifCont.transform);
        var dishIconImg = dishIconGO.AddComponent<Image>();
        dishIconImg.color = new Color(0.9f, 0.85f, 0.7f); dishIconImg.raycastTarget = false;
        var dishIconLE = dishIconGO.AddComponent<LayoutElement>();
        dishIconLE.preferredWidth = 50f; dishIconLE.preferredHeight = 50f;

        // ----- PauseButton -----
        var pauseGO = CreateChild("PauseButton", root.transform);
        var pauseLE = pauseGO.AddComponent<LayoutElement>();
        pauseLE.preferredWidth = 56f; pauseLE.preferredHeight = 56f;
        var pauseBg = pauseGO.AddComponent<Image>();
        pauseBg.color = new Color(0.8f, 0.15f, 0.1f, 0.9f);
        var pauseBtn = pauseGO.AddComponent<Button>();
        pauseBtn.targetGraphic = pauseBg;

        var pauseIconGO = CreateChild("PauseIcon", pauseGO.transform);
        var pauseIconTMP = pauseIconGO.AddComponent<TextMeshProUGUI>();
        pauseIconTMP.text = "||"; pauseIconTMP.fontSize = 28f; pauseIconTMP.fontStyle = FontStyles.Bold;
        pauseIconTMP.color = Color.white; pauseIconTMP.alignment = TextAlignmentOptions.Center;
        pauseIconTMP.raycastTarget = false;
        SetStretch(pauseIconGO.GetComponent<RectTransform>());

        // ----- IngredientIconsStrip -----
        var stripGO = CreateChild("IngredientIconsStrip", root.transform);
        var stripRT = stripGO.GetComponent<RectTransform>();
        stripRT.anchorMin = new Vector2(0.15f, 0f);
        stripRT.anchorMax = new Vector2(0.85f, 0f);
        stripRT.pivot     = new Vector2(0.5f, 1f);
        stripRT.anchoredPosition = new Vector2(0f, -5f);
        stripRT.sizeDelta = new Vector2(0f, 60f);

        var stripHlg = stripGO.AddComponent<HorizontalLayoutGroup>();
        stripHlg.spacing = 8f;
        stripHlg.childAlignment = TextAnchor.MiddleCenter;
        stripHlg.childControlWidth = false;
        stripHlg.childControlHeight = false;

        var icon0 = CreateIconChild("IngredientIcon_0", stripGO.transform);
        var icon1 = CreateIconChild("IngredientIcon_1", stripGO.transform);
        var icon2 = CreateIconChild("IngredientIcon_2", stripGO.transform);

        // Wire RecipeTrackerUI fields via SerializedObject
        WireField(recipeTracker, "_caurisContainer",      caurisCont.GetComponent<RectTransform>());
        WireField(recipeTracker, "_caurisIcon",           caurisIconImg);
        WireField(recipeTracker, "_caurisText",           caurisTMP);
        WireField(recipeTracker, "_ingredientsLabel",     labelTMP);
        WireField(recipeTracker, "_ingredientsCountText", countTMP);
        WireField(recipeTracker, "_objectifContainer",    objectifCont.GetComponent<RectTransform>());
        WireField(recipeTracker, "_objectifLabel",        objLabelTMP);
        WireField(recipeTracker, "_dishIcon",             dishIconImg);
        WireField(recipeTracker, "_pauseButton",          pauseBtn);
        WireField(recipeTracker, "_ingredientIconsStrip", stripRT);
        WireField(recipeTracker, "_ingredientIcon0",      icon0.GetComponent<Image>());
        WireField(recipeTracker, "_ingredientIcon1",      icon1.GetComponent<Image>());
        WireField(recipeTracker, "_ingredientIcon2",      icon2.GetComponent<Image>());
        WireField(recipeTracker, "_headerBackground",     headerBg);

        stripGO.SetActive(false);
        return root;
    }

    // -----------------------------------------------------------------------
    // HELPERS
    // -----------------------------------------------------------------------

    private static GameObject CreateChild(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static GameObject CreateIconChild(string name, Transform parent)
    {
        var go = CreateChild(name, parent);
        var img = go.AddComponent<Image>();
        img.color = new Color(0.9f, 0.85f, 0.7f);
        img.raycastTarget = false;
        img.preserveAspect = true;
        var le = go.AddComponent<LayoutElement>();
        le.preferredWidth = 50f;
        le.preferredHeight = 50f;
        return go;
    }

    private static void SetStretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void RemoveHeaderBarsUnderCanvas(Transform root)
    {
        // Collect all HeaderBar GameObjects first (two levels deep)
        var toRemove = new List<GameObject>();
        for (int i = root.childCount - 1; i >= 0; i--)
        {
            var child = root.GetChild(i);
            if (child.name == "HeaderBar")
            {
                toRemove.Add(child.gameObject);
                continue; // skip grandchildren since parent will be destroyed
            }
            for (int j = child.childCount - 1; j >= 0; j--)
            {
                var gc = child.GetChild(j);
                if (gc.name == "HeaderBar")
                    toRemove.Add(gc.gameObject);
            }
        }
        foreach (var go in toRemove)
        {
            if (go == null) continue;
            string parentName = go.transform.parent != null ? go.transform.parent.name : "root";
            Undo.DestroyObjectImmediate(go);
            Debug.Log($"[HeaderBarPrefabSetup] Removed HeaderBar under '{parentName}'");
        }
    }

    private static Transform FindSafeAreaOrCanvas(Transform canvasTransform)
    {
        for (int i = 0; i < canvasTransform.childCount; i++)
            if (canvasTransform.GetChild(i).name == "SafeArea")
                return canvasTransform.GetChild(i);
        return canvasTransform;
    }

    private static void WireManagerField(string typeName, string fieldName, Object value)
    {
        System.Type type = FindTypeByName(typeName);
        if (type == null) return;
        Component comp = FindComponentByType(type);
        if (comp == null) return;
        WireField(comp, fieldName, value);
        EditorUtility.SetDirty(comp);
        Debug.Log($"[HeaderBarPrefabSetup] Wired {typeName}.{fieldName}");
    }

    /// <summary>Finds a GameObject by name, including inactive objects.</summary>
    private static GameObject FindGameObjectByName(string name)
    {
        // Try active first (fast path)
        var go = GameObject.Find(name);
        if (go != null) return go;

        // Search all root objects including inactive
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == name) return root;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.gameObject.name == name) return t.gameObject;
        }
        return null;
    }

    private static System.Type FindTypeByName(string typeName)
    {
        foreach (Assembly asm in System.AppDomain.CurrentDomain.GetAssemblies())
            foreach (System.Type type in asm.GetTypes())
                if (type.Name == typeName) return type;
        return null;
    }

    private static Component FindComponentByType(System.Type type)
    {
        return (Component)Object.FindFirstObjectByType(type, FindObjectsInactive.Include);
    }

    private static void WireField(Object target, string fieldName, Object value)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(fieldName);
        if (prop != null)
        {
            prop.objectReferenceValue = value;
            so.ApplyModifiedProperties();
        }
        else
        {
            Debug.LogWarning($"[HeaderBarPrefabSetup] Field '{fieldName}' not found on {target.GetType().Name}");
        }
    }

    private static Object FindTileSpriteConfigAsset()
    {
        string[] guids = AssetDatabase.FindAssets("t:SO_TileSpriteConfig");
        if (guids.Length > 0)
            return AssetDatabase.LoadAssetAtPath<Object>(AssetDatabase.GUIDToAssetPath(guids[0]));
        return null;
    }
}
