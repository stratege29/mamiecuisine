using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.UI;
using MamieCuisine.Data;
using MamieCuisine.Gameplay;

/// <summary>
/// Editor tool: Sets up the basket ingredient icons and fly-to-basket animation system.
///
/// Creates:
/// 1. IngredientIcon Image child in the IngredientRow prefab
/// 2. FlyingIngredientIcon prefab (pooled UI element for fly animation)
/// 3. IngredientFlyAnimator Canvas in the active scene
/// 4. Wires all SerializedFields (BasketUI, MarketGameManager, IngredientFlyAnimator)
///
/// Menu: Mamie Cuisine > Basket > Setup Basket Icons & Fly Animation
/// </summary>
public class BasketFlyAnimationSetup : EditorWindow
{
    private const float REFERENCE_WIDTH = 1080f;
    private const float REFERENCE_HEIGHT = 1920f;

    [MenuItem("Mamie Cuisine/Basket/Setup Basket Icons & Fly Animation")]
    public static void ShowWindow()
    {
        GetWindow<BasketFlyAnimationSetup>("Basket Fly Animation Setup");
    }

    private void OnGUI()
    {
        GUILayout.Label("Basket Icons & Fly-to-Basket Animation", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        EditorGUILayout.HelpBox(
            "This tool sets up:\n" +
            "1. IngredientIcon in the IngredientRow prefab\n" +
            "2. FlyingIngredientIcon prefab (pooled fly animation)\n" +
            "3. IngredientFlyAnimator Canvas in the scene\n" +
            "4. Wires BasketUI, MarketGameManager, and IngredientFlyAnimator",
            MessageType.Info);

        EditorGUILayout.Space();

        if (GUILayout.Button("1. Patch IngredientRow Prefab (add icon)"))
        {
            PatchIngredientRowPrefab();
        }

        EditorGUILayout.Space();

        if (GUILayout.Button("2. Create FlyingIngredientIcon Prefab"))
        {
            CreateFlyingIconPrefab();
        }

        EditorGUILayout.Space();

        if (GUILayout.Button("3. Create IngredientFlyAnimator in Scene"))
        {
            CreateFlyAnimatorInScene();
        }

        EditorGUILayout.Space();

        if (GUILayout.Button("4. Wire All References"))
        {
            WireAllReferences();
        }

        EditorGUILayout.Space(20);

        EditorGUILayout.HelpBox(
            "Or click the button below to run all 4 steps at once.",
            MessageType.None);

        if (GUILayout.Button("Run All Steps", GUILayout.Height(40)))
        {
            RunAllSteps();
        }
    }

    private void RunAllSteps()
    {
        PatchIngredientRowPrefab();
        CreateFlyingIconPrefab();
        CreateFlyAnimatorInScene();
        WireAllReferences();

        EditorUtility.DisplayDialog("Basket Setup Complete",
            "All steps completed:\n" +
            "- IngredientRow prefab patched with icon\n" +
            "- FlyingIngredientIcon prefab created\n" +
            "- IngredientFlyAnimator added to scene\n" +
            "- All references wired\n\n" +
            "Assign sprites in TileSpriteConfig asset if not already done.",
            "OK");
    }

    #region Step 1: Patch IngredientRow Prefab

    private void PatchIngredientRowPrefab()
    {
        string prefabPath = "Assets/Prefabs/UI/IngredientRow.prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

        if (prefab == null)
        {
            Debug.LogError($"[BasketSetup] IngredientRow prefab not found at {prefabPath}");
            return;
        }

        // Open prefab for editing
        var prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);

        // Check if IngredientIcon already exists
        var existingIcon = prefabRoot.transform.Find("IngredientIcon");
        if (existingIcon != null)
        {
            Debug.Log("[BasketSetup] IngredientIcon already exists in prefab. Skipping.");
            PrefabUtility.UnloadPrefabContents(prefabRoot);
            return;
        }

        // Create IngredientIcon as the first child (left side)
        var iconGO = new GameObject("IngredientIcon");
        iconGO.transform.SetParent(prefabRoot.transform, false);
        iconGO.transform.SetAsFirstSibling(); // Place at the left

        var iconRect = iconGO.AddComponent<RectTransform>();
        // Position: left-aligned, 40x40, with some padding
        iconRect.anchorMin = new Vector2(0, 0.5f);
        iconRect.anchorMax = new Vector2(0, 0.5f);
        iconRect.pivot = new Vector2(0, 0.5f);
        iconRect.anchoredPosition = new Vector2(5, 0);
        iconRect.sizeDelta = new Vector2(40, 40);

        var iconImage = iconGO.AddComponent<Image>();
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;

        // Shift existing children to the right to make room for the icon
        // Find NameText and adjust its position
        var nameText = prefabRoot.transform.Find("NameText");
        if (nameText != null)
        {
            var nameRect = nameText.GetComponent<RectTransform>();
            if (nameRect != null)
            {
                // Move NameText right to accommodate the icon
                nameRect.anchorMin = new Vector2(0, 0);
                nameRect.anchorMax = new Vector2(0.5f, 1);
                nameRect.offsetMin = new Vector2(50, 0); // 40px icon + 10px padding
                nameRect.offsetMax = Vector2.zero;
            }
        }

        // Save prefab
        PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
        PrefabUtility.UnloadPrefabContents(prefabRoot);

        Debug.Log("[BasketSetup] IngredientRow prefab patched: added IngredientIcon (40x40, left-aligned).");
    }

    #endregion

    #region Step 2: Create FlyingIngredientIcon Prefab

    private void CreateFlyingIconPrefab()
    {
        string prefabDir = "Assets/_Project/Prefabs/UI";
        string prefabPath = prefabDir + "/FlyingIngredientIcon.prefab";

        // Ensure directory exists
        if (!AssetDatabase.IsValidFolder("Assets/_Project/Prefabs"))
            AssetDatabase.CreateFolder("Assets/_Project", "Prefabs");
        if (!AssetDatabase.IsValidFolder(prefabDir))
            AssetDatabase.CreateFolder("Assets/_Project/Prefabs", "UI");

        // Check if prefab already exists
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (existing != null)
        {
            Debug.Log("[BasketSetup] FlyingIngredientIcon prefab already exists. Skipping.");
            return;
        }

        // Create the prefab GameObject
        var go = new GameObject("FlyingIngredientIcon");

        var rect = go.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(48, 48);

        var image = go.AddComponent<Image>();
        image.preserveAspect = true;
        image.raycastTarget = false;

        go.AddComponent<CanvasGroup>();
        go.AddComponent<FlyingIngredientIcon>();

        go.SetActive(false);

        // Save as prefab
        var savedPrefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
        DestroyImmediate(go);

        if (savedPrefab != null)
        {
            Debug.Log($"[BasketSetup] FlyingIngredientIcon prefab created at {prefabPath}");
        }
        else
        {
            Debug.LogError("[BasketSetup] Failed to create FlyingIngredientIcon prefab.");
        }
    }

    #endregion

    #region Step 3: Create IngredientFlyAnimator in Scene

    private void CreateFlyAnimatorInScene()
    {
        // Check if already exists in scene
        var existing = Object.FindFirstObjectByType<IngredientFlyAnimator>(FindObjectsInactive.Include);
        if (existing != null)
        {
            Debug.Log("[BasketSetup] IngredientFlyAnimator already exists in scene. Skipping.");
            return;
        }

        // Create Canvas
        var canvasGO = new GameObject("FlyAnimation_Canvas");
        Undo.RegisterCreatedObjectUndo(canvasGO, "Create FlyAnimation Canvas");

        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 15; // Above game grid, below popups

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(REFERENCE_WIDTH, REFERENCE_HEIGHT);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // No GraphicRaycaster needed - flying icons don't receive input

        // Create container for pooled icons
        var containerGO = new GameObject("FlyingIconContainer");
        containerGO.transform.SetParent(canvasGO.transform, false);
        var containerRect = containerGO.AddComponent<RectTransform>();
        containerRect.anchorMin = Vector2.zero;
        containerRect.anchorMax = Vector2.one;
        containerRect.offsetMin = Vector2.zero;
        containerRect.offsetMax = Vector2.zero;

        // Add IngredientFlyAnimator component
        var animator = canvasGO.AddComponent<IngredientFlyAnimator>();

        // Wire the container
        var so = new SerializedObject(animator);
        so.FindProperty("_poolContainer").objectReferenceValue = containerRect;

        // Wire the prefab
        string flyPrefabPath = "Assets/_Project/Prefabs/UI/FlyingIngredientIcon.prefab";
        var flyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(flyPrefabPath);
        if (flyPrefab != null)
        {
            so.FindProperty("_flyingIconPrefab").objectReferenceValue = flyPrefab;
        }
        else
        {
            Debug.LogWarning("[BasketSetup] FlyingIngredientIcon prefab not found. Run Step 2 first.");
        }

        // Wire the TileSpriteConfig
        string[] spriteConfigGuids = AssetDatabase.FindAssets("t:SO_TileSpriteConfig");
        if (spriteConfigGuids.Length > 0)
        {
            string configPath = AssetDatabase.GUIDToAssetPath(spriteConfigGuids[0]);
            var spriteConfig = AssetDatabase.LoadAssetAtPath<SO_TileSpriteConfig>(configPath);
            so.FindProperty("_tileSpriteConfig").objectReferenceValue = spriteConfig;
        }

        so.ApplyModifiedPropertiesWithoutUndo();

        Selection.activeGameObject = canvasGO;
        Debug.Log("[BasketSetup] IngredientFlyAnimator Canvas created in scene with container and prefab wired.");
    }

    #endregion

    #region Step 4: Wire All References

    private void WireAllReferences()
    {
        int wiredCount = 0;

        // Find TileSpriteConfig asset
        SO_TileSpriteConfig spriteConfig = null;
        string[] spriteConfigGuids = AssetDatabase.FindAssets("t:SO_TileSpriteConfig");
        if (spriteConfigGuids.Length > 0)
        {
            string configPath = AssetDatabase.GUIDToAssetPath(spriteConfigGuids[0]);
            spriteConfig = AssetDatabase.LoadAssetAtPath<SO_TileSpriteConfig>(configPath);
        }

        // --- Wire BasketUI ---
        var basketUIs = Object.FindObjectsByType<BasketUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var basketUI in basketUIs)
        {
            var so = new SerializedObject(basketUI);

            // Wire TileSpriteConfig
            var spriteConfigProp = so.FindProperty("_tileSpriteConfig");
            if (spriteConfigProp != null && spriteConfig != null)
            {
                spriteConfigProp.objectReferenceValue = spriteConfig;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            wiredCount++;
            Debug.Log("[BasketSetup] BasketUI wired: _tileSpriteConfig assigned.");
        }

        // --- Wire IngredientFlyAnimator ---
        var flyAnimator = Object.FindFirstObjectByType<IngredientFlyAnimator>(FindObjectsInactive.Include);
        if (flyAnimator != null)
        {
            var so = new SerializedObject(flyAnimator);

            // Wire BasketUI reference
            if (basketUIs.Length > 0)
            {
                so.FindProperty("_basketUI").objectReferenceValue = basketUIs[0];
            }

            // Wire TileSpriteConfig
            if (spriteConfig != null)
            {
                so.FindProperty("_tileSpriteConfig").objectReferenceValue = spriteConfig;
            }

            // Wire prefab if not already done
            var prefabProp = so.FindProperty("_flyingIconPrefab");
            if (prefabProp != null && prefabProp.objectReferenceValue == null)
            {
                string flyPrefabPath = "Assets/_Project/Prefabs/UI/FlyingIngredientIcon.prefab";
                var flyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(flyPrefabPath);
                if (flyPrefab != null)
                    prefabProp.objectReferenceValue = flyPrefab;
            }

            // Wire pool container if not already done
            var containerProp = so.FindProperty("_poolContainer");
            if (containerProp != null && containerProp.objectReferenceValue == null)
            {
                var containerTransform = flyAnimator.transform.Find("FlyingIconContainer");
                if (containerTransform != null)
                    containerProp.objectReferenceValue = containerTransform.GetComponent<RectTransform>();
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            wiredCount++;
            Debug.Log("[BasketSetup] IngredientFlyAnimator wired: basketUI, tileSpriteConfig, prefab, container.");
        }

        // --- Wire MarketGameManager ---
        var marketManagers = Object.FindObjectsByType<MarketGameManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var mgr in marketManagers)
        {
            var so = new SerializedObject(mgr);

            // Wire _flyAnimatorObject
            var flyAnimProp = so.FindProperty("_flyAnimatorObject");
            if (flyAnimProp != null && flyAnimator != null)
            {
                flyAnimProp.objectReferenceValue = flyAnimator.gameObject;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            wiredCount++;
            Debug.Log("[BasketSetup] MarketGameManager wired: _flyAnimatorObject assigned.");
        }

        if (wiredCount > 0)
        {
            EditorUtility.DisplayDialog("Wiring Complete",
                $"Successfully wired {wiredCount} component(s):\n" +
                $"- BasketUI: TileSpriteConfig\n" +
                $"- IngredientFlyAnimator: BasketUI, prefab, config\n" +
                $"- MarketGameManager: fly animator reference",
                "OK");
        }
        else
        {
            EditorUtility.DisplayDialog("Wiring",
                "No components found to wire. Make sure the scene has:\n" +
                "- BasketUI component\n" +
                "- MarketGameManager component\n" +
                "- IngredientFlyAnimator (created in Step 3)",
                "OK");
        }
    }

    #endregion
}
