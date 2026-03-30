using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Editor tool that builds and wires the CahierRecettes (Recipe Book) UI canvas.
    ///
    /// Menu:
    ///   Mamie Cuisine / UI / Build Cahier de Recettes  — Creates the full canvas hierarchy
    ///   Mamie Cuisine / UI / Wire Cahier Level Configs  — Wires SO_LevelConfig assets to CahierRecettesUI
    /// </summary>
    public static class CahierRecettesSetupEditor
    {
        // ── Reference resolution ─────────────────────────────────────────
        private const float REF_W = 1080f;
        private const float REF_H = 1920f;

        // ── Canvas name ──────────────────────────────────────────────────
        private const string CANVAS_NAME = "CahierRecettes_Canvas";

        // ── RecipePage prefab path ───────────────────────────────────────
        private const string RECIPE_PAGE_PREFAB_PATH = "Assets/_Project/Prefabs/UI/RecipePage.prefab";

        // ── Placeholder palette (matches project palette) ────────────────
        private static readonly Color COL_HEADER_BG    = new(0.20f, 0.12f, 0.07f, 0.95f); // dark brown bar
        private static readonly Color COL_PANEL_BG     = new(0.28f, 0.18f, 0.10f, 0.88f); // marron fonce
        private static readonly Color COL_BACK_BTN     = new(0.55f, 0.30f, 0.10f, 1.00f); // earth brown button
        private static readonly Color COL_SCROLL_BG    = new(0.15f, 0.10f, 0.06f, 0.90f); // very dark brown scroll bg
        private static readonly Color COL_GOLD         = new(1.00f, 0.85f, 0.00f, 1.00f); // gold title
        private static readonly Color COL_WHITE        = Color.white;
        private static readonly Color COL_CREAM        = new(1.00f, 0.97f, 0.86f, 1.00f); // cream white counter

        // ── TMP type (reflection to avoid assembly dep) ──────────────────
        private static Type _tmpType;
        private static Type TmpType => _tmpType ??= FindType("TextMeshProUGUI");

        // ================================================================
        //  MENU ENTRIES
        // ================================================================

        private static bool PlayModeGuard()
        {
            if (!Application.isPlaying) return false;
            EditorUtility.DisplayDialog("Erreur",
                "Quittez le Play Mode avant de lancer cette commande.", "OK");
            return true;
        }

        [MenuItem("Mamie Cuisine/UI/Build Cahier de Recettes")]
        public static void BuildCahierRecettes()
        {
            if (PlayModeGuard()) return;

            var canvasGO = FindOrCreateCahierCanvas();
            ClearChildren(canvasGO.transform);

            // Attach CahierRecettesUI script
            var cahierType = FindType("CahierRecettesUI");
            Component cahierComp = null;
            if (cahierType != null)
            {
                var existing = canvasGO.GetComponent(cahierType);
                if (existing != null) UnityEngine.Object.DestroyImmediate(existing);
                cahierComp = canvasGO.AddComponent(cahierType);
                Undo.RegisterCreatedObjectUndo(canvasGO, "Add CahierRecettesUI");
            }
            else
            {
                Debug.LogWarning("[CahierRecettesSetup] CahierRecettesUI type not found. " +
                    "Make sure the script is compiled before running this tool.");
            }

            // Ensure CanvasGroup (starts hidden, alpha = 0)
            var cg = canvasGO.GetComponent<CanvasGroup>();
            if (cg == null) cg = canvasGO.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.interactable = false;
            cg.blocksRaycasts = false;

            // ── SafeArea ──────────────────────────────────────────────────
            var safeArea = BuildSafeArea(canvasGO.transform);

            // ── Header Bar ────────────────────────────────────────────────
            var headerGO = BuildHeaderBar(safeArea);

            // ── Collection Counter ────────────────────────────────────────
            var counterGO = BuildCollectionCounter(safeArea);

            // ── Page ScrollView ───────────────────────────────────────────
            ScrollRect scrollRect;
            RectTransform pageContainer;
            var scrollViewGO = BuildPageScrollView(safeArea, out scrollRect, out pageContainer);

            // ── Wire CahierRecettesUI ─────────────────────────────────────
            if (cahierComp != null)
            {
                var so = new SerializedObject(cahierComp);

                // _bookPanel — the SafeArea is the book panel (top-level content panel)
                WireField(so, "_bookPanel", safeArea.gameObject);

                // _pageScrollRect
                WireField(so, "_pageScrollRect", scrollRect);

                // _pageContainer
                WireField(so, "_pageContainer", pageContainer);

                // _collectionCounterText — legacy Text component
                var counterText = counterGO.GetComponent<Text>();
                WireField(so, "_collectionCounterText", counterText);

                // _backButton
                var backBtn = FindChildRecursive(headerGO.transform, "BackButton");
                if (backBtn != null)
                    WireField(so, "_backButton", backBtn.GetComponent<Button>());

                // _recipePagePrefab — load from assets
                var pagePrefabGO = AssetDatabase.LoadAssetAtPath<GameObject>(RECIPE_PAGE_PREFAB_PATH);
                if (pagePrefabGO != null)
                {
                    var pageUIType = FindType("RecipePageUI");
                    if (pageUIType != null)
                    {
                        var pageComp = pagePrefabGO.GetComponent(pageUIType);
                        if (pageComp != null)
                            WireField(so, "_recipePagePrefab", pageComp);
                        else
                            Debug.LogWarning("[CahierRecettesSetup] RecipePageUI component not found on RecipePage.prefab.");
                    }
                    else
                    {
                        Debug.LogWarning("[CahierRecettesSetup] RecipePageUI type not found. Wire _recipePagePrefab manually.");
                    }
                }
                else
                {
                    Debug.LogWarning($"[CahierRecettesSetup] RecipePage.prefab not found at: {RECIPE_PAGE_PREFAB_PATH}");
                }

                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(cahierComp);
            }

            // Start canvas hidden (inactive so it doesn't intercept input)
            canvasGO.SetActive(false);

            MarkDirty(canvasGO);
            EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            EditorUtility.DisplayDialog("Cahier de Recettes — Build Complete",
                $"Canvas '{CANVAS_NAME}' cree et wire.\n\n" +
                "Hierarchie:\n" +
                $"  {CANVAS_NAME} (Canvas, CanvasScaler 1080x1920, CanvasGroup)\n" +
                "  └── SafeArea (SafeAreaHandler)\n" +
                "       ├── HeaderBar (BackButton + TitleLabel)\n" +
                "       ├── CollectionCounter (Text)\n" +
                "       └── PageScrollView (ScrollRect)\n" +
                "            └── PageContainer (VerticalLayoutGroup)\n\n" +
                "Etapes suivantes:\n" +
                "1. Lancez 'Wire Cahier Level Configs' pour lier les SO_LevelConfig\n" +
                "2. Activez le canvas dans la scene quand necessaire\n" +
                "3. Sauvegardez la scene (Ctrl+S)",
                "OK");
        }

        [MenuItem("Mamie Cuisine/UI/Wire Cahier Level Configs")]
        public static void WireLevelConfigs()
        {
            if (PlayModeGuard()) return;

            // Find CahierRecettesUI in scene (including inactive objects)
            var cahierType = FindType("CahierRecettesUI");
            if (cahierType == null)
            {
                Debug.LogError("[CahierRecettesSetup] CahierRecettesUI type not found. " +
                    "Make sure the script is compiled.");
                return;
            }

            var allComps = Resources.FindObjectsOfTypeAll(cahierType);
            Component cahier = null;
            foreach (var obj in allComps)
            {
                var comp = obj as Component;
                if (comp == null) continue;
                try { if (comp.gameObject.scene.IsValid()) { cahier = comp; break; } }
                catch { continue; }
            }

            if (cahier == null)
            {
                Debug.LogError("[CahierRecettesSetup] CahierRecettesUI not found in scene. " +
                    "Run 'Build Cahier de Recettes' first.");
                EditorUtility.DisplayDialog("Erreur",
                    "CahierRecettesUI introuvable dans la scene.\n\n" +
                    "Lancez 'Mamie Cuisine / UI / Build Cahier de Recettes' en premier.",
                    "OK");
                return;
            }

            // Find all SO_LevelConfig assets
            string[] guids = AssetDatabase.FindAssets("t:SO_LevelConfig");
            if (guids.Length == 0)
            {
                Debug.LogWarning("[CahierRecettesSetup] No SO_LevelConfig assets found in project. " +
                    "Create level configs via Assets > Create > Mamie Cuisine > Data > Level Config.");
                EditorUtility.DisplayDialog("Aucune config trouvee",
                    "Aucun asset SO_LevelConfig trouve dans le projet.\n\n" +
                    "Creez des configs via:\nAssets > Create > Mamie Cuisine > Data > Level Config",
                    "OK");
                return;
            }

            // Load and sort by levelNumber
            var configs = new List<ScriptableObject>();
            var configType = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                .FirstOrDefault(t => t.Name == "SO_LevelConfig");

            if (configType == null)
            {
                Debug.LogError("[CahierRecettesSetup] SO_LevelConfig type not found in assemblies.");
                return;
            }

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var config = AssetDatabase.LoadAssetAtPath(path, configType) as ScriptableObject;
                if (config != null) configs.Add(config);
            }

            // Sort by levelNumber field (via reflection, handles the ScriptableObject generically)
            var levelNumberField = configType.GetField("levelNumber");
            if (levelNumberField != null)
            {
                configs.Sort((a, b) =>
                {
                    int la = (int)levelNumberField.GetValue(a);
                    int lb = (int)levelNumberField.GetValue(b);
                    return la.CompareTo(lb);
                });
            }
            else
            {
                Debug.LogWarning("[CahierRecettesSetup] Could not find 'levelNumber' field on SO_LevelConfig. " +
                    "Configs wired in asset discovery order.");
            }

            // Wire via SerializedObject
            var so = new SerializedObject(cahier);
            var prop = so.FindProperty("_allLevels");
            if (prop == null)
            {
                Debug.LogError("[CahierRecettesSetup] '_allLevels' field not found on CahierRecettesUI. " +
                    "Check field name matches the serialized field.");
                return;
            }

            prop.arraySize = configs.Count;
            for (int i = 0; i < configs.Count; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = configs[i];
            }
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(cahier);

            // Also wire RecipePage prefab if not already set
            var recipePageProp = so.FindProperty("_recipePagePrefab");
            if (recipePageProp != null && recipePageProp.objectReferenceValue == null)
            {
                var pagePrefabGO = AssetDatabase.LoadAssetAtPath<GameObject>(RECIPE_PAGE_PREFAB_PATH);
                if (pagePrefabGO != null)
                {
                    var pageUIType = FindType("RecipePageUI");
                    if (pageUIType != null)
                    {
                        var pageComp = pagePrefabGO.GetComponent(pageUIType);
                        if (pageComp != null)
                        {
                            recipePageProp.objectReferenceValue = pageComp;
                            so.ApplyModifiedProperties();
                            Debug.Log("[CahierRecettesSetup] Wired _recipePagePrefab from RecipePage.prefab.");
                        }
                    }
                }
            }

            EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            string summary = configs.Count > 0
                ? $"Niveaux wires ({configs.Count}):\n" +
                  string.Join("\n", configs.Take(5).Select(c =>
                  {
                      int lvl = levelNumberField != null ? (int)levelNumberField.GetValue(c) : -1;
                      return $"  - Level {lvl}: {c.name}";
                  })) +
                  (configs.Count > 5 ? $"\n  ... et {configs.Count - 5} autres" : "")
                : "Aucun niveau.";

            Debug.Log($"[CahierRecettesSetup] Wired {configs.Count} level configs to CahierRecettesUI.");

            EditorUtility.DisplayDialog("Wire Level Configs — Complete",
                $"{configs.Count} SO_LevelConfig(s) wires a CahierRecettesUI._allLevels.\n\n" +
                summary + "\n\n" +
                "Sauvegardez la scene (Ctrl+S).",
                "OK");
        }

        // ================================================================
        //  HIERARCHY BUILDERS
        // ================================================================

        /// <summary>
        /// Builds the header bar with a BackButton and TitleLabel.
        /// Height: 120px, anchored to the top of the SafeArea.
        /// </summary>
        private static GameObject BuildHeaderBar(RectTransform parent)
        {
            // Full-width, 120px tall bar anchored to top
            var headerGO = new GameObject("HeaderBar");
            Undo.RegisterCreatedObjectUndo(headerGO, "Create HeaderBar");
            headerGO.transform.SetParent(parent, false);
            var headerRect = headerGO.AddComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0f, 1f);
            headerRect.anchorMax = new Vector2(1f, 1f);
            headerRect.pivot = new Vector2(0.5f, 1f);
            headerRect.anchoredPosition = Vector2.zero;
            headerRect.sizeDelta = new Vector2(0f, 120f);
            var headerImg = headerGO.AddComponent<Image>();
            headerImg.color = COL_HEADER_BG;
            headerImg.raycastTarget = false;

            // ── BackButton (left side, 80x80, 20px margin) ───────────────
            var backBtnGO = new GameObject("BackButton");
            Undo.RegisterCreatedObjectUndo(backBtnGO, "Create BackButton");
            backBtnGO.transform.SetParent(headerGO.transform, false);
            var backRect = backBtnGO.AddComponent<RectTransform>();
            backRect.anchorMin = new Vector2(0f, 0.5f);
            backRect.anchorMax = new Vector2(0f, 0.5f);
            backRect.pivot = new Vector2(0f, 0.5f);
            backRect.anchoredPosition = new Vector2(20f, 0f);
            backRect.sizeDelta = new Vector2(80f, 80f);
            var backImg = backBtnGO.AddComponent<Image>();
            backImg.color = COL_BACK_BTN;
            var backBtn = backBtnGO.AddComponent<Button>();
            backBtn.targetGraphic = backImg;

            // Back button label "<"
            MakeLegacyText(backBtnGO.transform, "Label",
                "<", 36, COL_WHITE,
                Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);

            // ── TitleLabel (centered in header) ──────────────────────────
            MakeLegacyText(headerGO.transform, "TitleLabel",
                "Cahier de Recettes", 32, COL_GOLD,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(700f, 60f));

            return headerGO;
        }

        /// <summary>
        /// Builds the collection counter text placed below the header bar.
        /// </summary>
        private static GameObject BuildCollectionCounter(RectTransform parent)
        {
            var counterGO = new GameObject("CollectionCounter");
            Undo.RegisterCreatedObjectUndo(counterGO, "Create CollectionCounter");
            counterGO.transform.SetParent(parent, false);
            var counterRect = counterGO.AddComponent<RectTransform>();
            counterRect.anchorMin = new Vector2(0f, 1f);
            counterRect.anchorMax = new Vector2(1f, 1f);
            counterRect.pivot = new Vector2(0.5f, 1f);
            // Sits 120px (header) below the top
            counterRect.anchoredPosition = new Vector2(0f, -120f);
            counterRect.sizeDelta = new Vector2(0f, 50f);

            var text = counterGO.AddComponent<Text>();
            text.text = "0/50 recettes debloquees";
            text.fontSize = 20;
            text.color = COL_CREAM;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.raycastTarget = false;

            return counterGO;
        }

        /// <summary>
        /// Builds the vertical ScrollView that holds all RecipePage entries.
        /// Pages are NOT created here — they are instantiated at runtime by CahierRecettesUI.
        /// </summary>
        private static GameObject BuildPageScrollView(RectTransform parent,
            out ScrollRect scrollRect, out RectTransform pageContainer)
        {
            // ScrollView fills the area below header (120px) + counter (50px) = 170px from top
            var scrollGO = new GameObject("PageScrollView");
            Undo.RegisterCreatedObjectUndo(scrollGO, "Create PageScrollView");
            scrollGO.transform.SetParent(parent, false);
            var scrollRect2 = scrollGO.AddComponent<RectTransform>();
            scrollRect2.anchorMin = Vector2.zero;
            scrollRect2.anchorMax = Vector2.one;
            scrollRect2.offsetMin = new Vector2(0f, 0f);
            scrollRect2.offsetMax = new Vector2(0f, -170f);  // below header + counter
            var scrollBg = scrollGO.AddComponent<Image>();
            scrollBg.color = COL_SCROLL_BG;
            scrollBg.raycastTarget = true;  // ScrollRect needs raycast target on its background

            // Mask to clip page content
            var mask = scrollGO.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            scrollRect = scrollGO.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;
            scrollRect.elasticity = 0.1f;
            scrollRect.inertia = true;
            scrollRect.decelerationRate = 0.135f;
            scrollRect.scrollSensitivity = 10f;

            // ── Viewport ─────────────────────────────────────────────────
            var viewportGO = new GameObject("Viewport");
            Undo.RegisterCreatedObjectUndo(viewportGO, "Create Viewport");
            viewportGO.transform.SetParent(scrollGO.transform, false);
            var viewportRect = viewportGO.AddComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;
            viewportRect.pivot = new Vector2(0f, 1f);
            scrollRect.viewport = viewportRect;

            // ── PageContainer (VerticalLayoutGroup, grows with content) ──
            var containerGO = new GameObject("PageContainer");
            Undo.RegisterCreatedObjectUndo(containerGO, "Create PageContainer");
            containerGO.transform.SetParent(viewportGO.transform, false);
            pageContainer = containerGO.AddComponent<RectTransform>();
            pageContainer.anchorMin = new Vector2(0f, 1f);
            pageContainer.anchorMax = new Vector2(1f, 1f);
            pageContainer.pivot = new Vector2(0.5f, 1f);
            pageContainer.anchoredPosition = Vector2.zero;
            pageContainer.sizeDelta = Vector2.zero;

            var vlg = containerGO.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(20, 20, 20, 20);
            vlg.spacing = 20f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // ContentSizeFitter so container grows as pages are added at runtime
            var csf = containerGO.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.content = pageContainer;

            return scrollGO;
        }

        // ================================================================
        //  CANVAS HELPER
        // ================================================================

        private static GameObject FindOrCreateCahierCanvas()
        {
            var existing = FindInScene(CANVAS_NAME);
            if (existing != null)
            {
                // Remove old CahierRecettesUI script only — keep canvas infrastructure
                var cahierType = FindType("CahierRecettesUI");
                if (cahierType != null)
                {
                    var old = existing.GetComponent(cahierType);
                    if (old != null) UnityEngine.Object.DestroyImmediate(old);
                }
                return existing;
            }

            var go = new GameObject(CANVAS_NAME);
            Undo.RegisterCreatedObjectUndo(go, "Create CahierRecettes_Canvas");

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;  // Above HUD canvases (order 10)

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(REF_W, REF_H);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();

            return go;
        }

        private static RectTransform BuildSafeArea(Transform parent)
        {
            var safeArea = MakeRect(parent, "SafeArea",
                Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);

            var safeAreaType = FindType("SafeAreaHandler");
            if (safeAreaType != null)
                safeArea.gameObject.AddComponent(safeAreaType);
            else
                Debug.LogWarning("[CahierRecettesSetup] SafeAreaHandler type not found. " +
                    "Safe area will not adapt to notched devices automatically.");

            return safeArea;
        }

        // ================================================================
        //  UI PRIMITIVE HELPERS  (mirrored from HudPrefabWiringEditor)
        // ================================================================

        private static RectTransform MakeRect(Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;
            return rect;
        }

        private static GameObject MakeLegacyText(Transform parent, string name,
            string text, int fontSize, Color color,
            Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;

            var t = go.AddComponent<Text>();
            t.text = text;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.raycastTarget = false;
            return go;
        }

        // ================================================================
        //  UTILITY HELPERS  (mirrored from HudPrefabWiringEditor)
        // ================================================================

        private static void WireField(SerializedObject so, string fieldName, UnityEngine.Object obj)
        {
            if (obj == null) return;
            var prop = so.FindProperty(fieldName);
            if (prop != null)
                prop.objectReferenceValue = obj;
            else
                Debug.LogWarning($"[CahierRecettesSetup] Field '{fieldName}' not found on " +
                    $"{so.targetObject.GetType().Name}");
        }

        private static Transform FindChildRecursive(Transform parent, string childName)
        {
            var direct = parent.Find(childName);
            if (direct != null) return direct;

            for (int i = 0; i < parent.childCount; i++)
            {
                var found = FindChildRecursive(parent.GetChild(i), childName);
                if (found != null) return found;
            }
            return null;
        }

        private static GameObject FindInScene(string goName)
        {
            var go = GameObject.Find(goName);
            if (go != null) return go;

            var all = Resources.FindObjectsOfTypeAll<GameObject>();
            return Array.Find(all, g => g.name == goName && g.scene.IsValid());
        }

        private static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Undo.DestroyObjectImmediate(parent.GetChild(i).gameObject);
            }
        }

        private static void MarkDirty(GameObject go)
        {
            EditorUtility.SetDirty(go);
            var scene = go.scene;
            if (scene.IsValid())
                EditorSceneManager.MarkSceneDirty(scene);
        }

        /// <summary>
        /// Finds a type by name across all loaded assemblies.
        /// Returns types assignable to Component (MonoBehaviour, etc.) only.
        /// </summary>
        private static Type FindType(string typeName) =>
            AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                .FirstOrDefault(t => t.Name == typeName && typeof(Component).IsAssignableFrom(t));
    }
}
