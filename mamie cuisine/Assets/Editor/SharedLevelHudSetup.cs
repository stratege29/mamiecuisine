using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using System.Reflection;
using System.Collections.Generic;

/// <summary>
/// Editor tool: Sets up the SharedLevelHud_Canvas hierarchy at scene root.
///
/// Strategy:
///   1. Finds the ORIGINAL HeaderBar (from KitchenSection) that contains the visual
///      elements (CaurisContainer, IngredientsLabel, etc.) and MOVES it to SharedLevelHUD.
///   2. Finds the RecipeTrackerUI component and ensures it's under the moved HeaderBar.
///   3. Finds a PowerUpSlotsHUD and moves it to the FooterBar.
///   4. Cleans up any empty duplicate HeaderBar/RecipeTrackerUI created by previous runs.
///
/// Menu: Mamie Cuisine > Prefab Setup > 9. Shared Level HUD
/// </summary>
public class SharedLevelHudSetup : EditorWindow
{
    [MenuItem("Mamie Cuisine/Prefab Setup/9. Shared Level HUD")]
    public static void Setup()
    {
        System.Type sharedHudType = FindTypeByName("SharedLevelHUD");
        System.Type recipeTrackerType = FindTypeByName("RecipeTrackerUI");
        System.Type powerUpSlotsType = FindTypeByName("PowerUpSlotsHUD");

        if (sharedHudType == null)
        {
            EditorUtility.DisplayDialog("Setup Shared Level HUD",
                "SharedLevelHUD type not found.\nEnsure MamieCuisine.UI assembly is compiled.", "OK");
            return;
        }

        // -----------------------------------------------------------------------
        // 1. Find or create SharedLevelHud_Canvas (placeholder — replaced at runtime)
        //    At runtime, SharedLevelHUD.PromoteToRootCanvas() destroys this canvas
        //    and adds Canvas components directly on SharedLevelHUD.
        // -----------------------------------------------------------------------
        GameObject canvasGO = GameObject.Find("SharedLevelHud_Canvas");
        if (canvasGO == null)
        {
            canvasGO = new GameObject("SharedLevelHud_Canvas");
            Undo.RegisterCreatedObjectUndo(canvasGO, "Create SharedLevelHud_Canvas");

            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 22;

            CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGO.AddComponent<GraphicRaycaster>();
        }

        // -----------------------------------------------------------------------
        // 2. Create or find SharedLevelHUD child (stretched to fill canvas)
        // -----------------------------------------------------------------------
        GameObject sharedHudGO = FindOrCreateUI("SharedLevelHUD", canvasGO.transform);
        Component sharedHudComp = sharedHudGO.GetComponent(sharedHudType);
        if (sharedHudComp == null)
            sharedHudComp = Undo.AddComponent(sharedHudGO, sharedHudType);
        EnsureComponent<CanvasGroup>(sharedHudGO);
        SetStretch(sharedHudGO.GetComponent<RectTransform>());

        // -----------------------------------------------------------------------
        // 3. Find the ORIGINAL HeaderBar with visual children
        //    (the one under KitchenSection, NOT the empty one under SharedLevelHUD)
        // -----------------------------------------------------------------------
        Transform originalHeaderBar = FindHeaderBarWithChildren(sharedHudGO.transform);

        if (originalHeaderBar != null)
        {
            Debug.Log($"[SharedLevelHudSetup] Found original HeaderBar with {originalHeaderBar.childCount} children under '{originalHeaderBar.parent.name}'");

            // Clean up any existing empty HeaderBar under SharedLevelHUD
            Transform emptyHeader = FindChild(sharedHudGO.transform, "HeaderBar");
            if (emptyHeader != null && emptyHeader != originalHeaderBar)
            {
                // Move any children from empty to trash, then destroy empty
                Debug.Log("[SharedLevelHudSetup] Removing empty HeaderBar from SharedLevelHUD");
                Undo.DestroyObjectImmediate(emptyHeader.gameObject);
            }

            // Reparent the original HeaderBar into SharedLevelHUD
            Undo.SetTransformParent(originalHeaderBar, sharedHudGO.transform,
                "Move HeaderBar to SharedLevelHUD");
            originalHeaderBar.SetAsFirstSibling();

            // Adjust anchoring for top-aligned full width
            RectTransform headerRT = originalHeaderBar.GetComponent<RectTransform>();
            headerRT.anchorMin = new Vector2(0f, 1f);
            headerRT.anchorMax = new Vector2(1f, 1f);
            headerRT.pivot = new Vector2(0.5f, 1f);
            headerRT.anchoredPosition = Vector2.zero;
            if (headerRT.sizeDelta.y < 10f)
                headerRT.sizeDelta = new Vector2(0f, 160f);

            Debug.Log("[SharedLevelHudSetup] Moved original HeaderBar to SharedLevelHUD");
        }
        else
        {
            Debug.LogWarning("[SharedLevelHudSetup] Could not find original HeaderBar with visual children. " +
                             "Creating empty HeaderBar — you'll need to manually move visual elements.");
            FindOrCreateUI("HeaderBar", sharedHudGO.transform);
        }

        // -----------------------------------------------------------------------
        // 4. Find RecipeTrackerUI and ensure it's under the HeaderBar
        // -----------------------------------------------------------------------
        Component recipeTracker = null;
        if (recipeTrackerType != null)
        {
            recipeTracker = FindComponentByType(recipeTrackerType);

            if (recipeTracker != null)
            {
                // Ensure it's under the HeaderBar in SharedLevelHUD
                Transform targetHeader = FindChild(sharedHudGO.transform, "HeaderBar");
                if (targetHeader != null && !recipeTracker.transform.IsChildOf(targetHeader))
                {
                    Undo.SetTransformParent(recipeTracker.transform, targetHeader,
                        "Move RecipeTrackerUI to SharedHUD HeaderBar");
                    Debug.Log("[SharedLevelHudSetup] Moved RecipeTrackerUI under SharedLevelHUD HeaderBar");
                }
            }
            else
            {
                Debug.LogWarning("[SharedLevelHudSetup] RecipeTrackerUI not found in scene!");
            }
        }

        // -----------------------------------------------------------------------
        // 5. FooterBar (bottom center) for PowerUpSlotsHUD
        // -----------------------------------------------------------------------
        GameObject footerGO = FindOrCreateUI("FooterBar", sharedHudGO.transform);
        RectTransform footerRT = footerGO.GetComponent<RectTransform>();
        footerRT.anchorMin = new Vector2(0.1f, 0f);
        footerRT.anchorMax = new Vector2(0.9f, 0f);
        footerRT.pivot = new Vector2(0.5f, 0f);
        footerRT.anchoredPosition = new Vector2(0f, 12f);
        footerRT.sizeDelta = new Vector2(0f, 90f);

        // -----------------------------------------------------------------------
        // 6. Find or move PowerUpSlotsHUD to FooterBar
        // -----------------------------------------------------------------------
        Component powerUpSlots = null;
        if (powerUpSlotsType != null)
        {
            Component[] allSlots = FindAllComponentsByType(powerUpSlotsType);

            // Prefer one already under SharedLevelHUD
            foreach (var s in allSlots)
            {
                if (s.transform.IsChildOf(sharedHudGO.transform))
                {
                    powerUpSlots = s;
                    break;
                }
            }

            // Otherwise take the first one and move it
            if (powerUpSlots == null && allSlots.Length > 0)
            {
                powerUpSlots = allSlots[0];
                Undo.SetTransformParent(powerUpSlots.transform, footerGO.transform,
                    "Move PowerUpSlotsHUD to SharedHUD");
                Debug.Log("[SharedLevelHudSetup] Moved existing PowerUpSlotsHUD to FooterBar");
            }
            else if (powerUpSlots == null)
            {
                GameObject slotsGO = FindOrCreateUI("PowerUpSlotsHUD", footerGO.transform);
                powerUpSlots = slotsGO.GetComponent(powerUpSlotsType);
                if (powerUpSlots == null)
                    powerUpSlots = Undo.AddComponent(slotsGO, powerUpSlotsType);
                SetStretch(slotsGO.GetComponent<RectTransform>());
                Debug.Log("[SharedLevelHudSetup] Created new PowerUpSlotsHUD under FooterBar");
            }
        }

        // -----------------------------------------------------------------------
        // 7. Wire SharedLevelHUD fields
        // -----------------------------------------------------------------------
        if (recipeTracker != null)
            WireField(sharedHudComp, "_recipeTrackerUI", recipeTracker);
        if (powerUpSlots != null)
            WireField(sharedHudComp, "_powerUpSlotsHUD", powerUpSlots);

        // -----------------------------------------------------------------------
        // 8. Wire manager references
        // -----------------------------------------------------------------------
        if (recipeTracker != null)
        {
            WireManagerField("LevelFlowManager", "_sharedRecipeTrackerObject", recipeTracker.gameObject);
            WireManagerField("KitchenGameManager", "_recipeTrackerUIObject", recipeTracker.gameObject);
            WireManagerField("MamieChallengeManager", "_recipeTrackerUIObject", recipeTracker.gameObject);
        }

        // -----------------------------------------------------------------------
        // 9. Clean up empty RecipeTrackerUI GOs that have no children
        // -----------------------------------------------------------------------
        if (recipeTrackerType != null)
        {
            Component[] allTrackers = FindAllComponentsByType(recipeTrackerType);
            foreach (var t in allTrackers)
            {
                if (t != recipeTracker && t.transform.childCount == 0)
                {
                    Debug.Log($"[SharedLevelHudSetup] Removing empty duplicate RecipeTrackerUI: {t.gameObject.name}");
                    Undo.DestroyObjectImmediate(t.gameObject);
                }
            }
        }

        // -----------------------------------------------------------------------
        // 10. Mark dirty and report
        // -----------------------------------------------------------------------
        EditorUtility.SetDirty(canvasGO);
        EditorUtility.SetDirty(sharedHudComp);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(canvasGO.scene);

        string report = "Done!\n\n";
        report += originalHeaderBar != null
            ? "Original HeaderBar (with visual elements) moved to SharedLevelHUD.\n"
            : "WARNING: Original HeaderBar not found — manual move needed.\n";
        report += recipeTracker != null
            ? "RecipeTrackerUI wired.\n"
            : "WARNING: RecipeTrackerUI not found.\n";
        report += powerUpSlots != null
            ? "PowerUpSlotsHUD wired.\n"
            : "WARNING: PowerUpSlotsHUD not found.\n";
        report += "\nManager references updated (LevelFlowManager, KitchenGameManager, MamieChallengeManager).";

        EditorUtility.DisplayDialog("Setup Shared Level HUD", report, "OK");
        Debug.Log("[SharedLevelHudSetup] Setup complete.");
    }

    // -----------------------------------------------------------------------
    // Find the original HeaderBar that has visual children
    // (not the empty one under SharedLevelHUD)
    // -----------------------------------------------------------------------
    private static Transform FindHeaderBarWithChildren(Transform excludeParent)
    {
        // Search all root GameObjects in the scene
        var rootObjects = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
        Transform best = null;
        int bestChildCount = 0;

        foreach (var root in rootObjects)
        {
            var allTransforms = root.GetComponentsInChildren<Transform>(true);
            foreach (var t in allTransforms)
            {
                if (t.name == "HeaderBar" && t.childCount > bestChildCount)
                {
                    // Skip HeaderBars that are already under SharedLevelHUD
                    if (excludeParent != null && t.IsChildOf(excludeParent))
                        continue;

                    best = t;
                    bestChildCount = t.childCount;
                }
            }
        }

        return best;
    }

    // -----------------------------------------------------------------------
    // UTILITY METHODS
    // -----------------------------------------------------------------------

    private static void WireManagerField(string typeName, string fieldName, Object value)
    {
        System.Type type = FindTypeByName(typeName);
        if (type == null) return;

        Component comp = FindComponentByType(type);
        if (comp == null) return;

        WireField(comp, fieldName, value);
        Debug.Log($"[SharedLevelHudSetup] Wired {typeName}.{fieldName}");
    }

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

    private static Component[] FindAllComponentsByType(System.Type type)
    {
        return (Component[])Object.FindObjectsByType(type, FindObjectsInactive.Include, FindObjectsSortMode.None);
    }

    private static Transform FindChild(Transform parent, string name)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            if (parent.GetChild(i).name == name)
                return parent.GetChild(i);
        }
        return null;
    }

    private static GameObject FindOrCreateRootObject(string name)
    {
        GameObject existing = GameObject.Find(name);
        if (existing != null) return existing;

        GameObject go = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
        return go;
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

    private static T EnsureComponent<T>(GameObject go) where T : Component
    {
        T comp = go.GetComponent<T>();
        if (comp == null)
            comp = go.AddComponent<T>();
        return comp;
    }

    private static void SetStretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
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
            Debug.LogWarning($"[SharedLevelHudSetup] Field '{fieldName}' not found on {target.GetType().Name}");
        }
    }
}
