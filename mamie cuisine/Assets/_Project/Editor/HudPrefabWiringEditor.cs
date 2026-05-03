using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Unified editor tool that builds and wires all 2 HUD canvases (Market, Kitchen)
    /// with placeholder visuals matching the final design layout.
    ///
    /// Menu: Mamie Cuisine / HUD / ...
    /// </summary>
    public static class HudPrefabWiringEditor
    {
        // ── Reference resolution ────────────────────────────────────────
        private const float REF_W = 1080f;
        private const float REF_H = 1920f;

        // ── Placeholder palette ─────────────────────────────────────────
        private static readonly Color COL_HEADER_BG     = new(0.35f, 0.22f, 0.12f, 0.92f); // marron bois
        private static readonly Color COL_PANEL_BG      = new(0.28f, 0.18f, 0.10f, 0.88f); // marron fonce
        private static readonly Color COL_CAURIS         = new(1.00f, 0.82f, 0.20f, 1.00f); // jaune or
        private static readonly Color COL_PAUSE_BTN     = new(0.40f, 0.40f, 0.45f, 1.00f); // gris
        private static readonly Color COL_SLOT_BG       = new(0.25f, 0.55f, 0.30f, 1.00f); // vert
        private static readonly Color COL_SLOT_EMPTY    = new(0.18f, 0.42f, 0.22f, 0.80f); // vert sombre
        private static readonly Color COL_BADGE_BG      = new(0.90f, 0.20f, 0.15f, 1.00f); // rouge badge
        private static readonly Color COL_HIGHLIGHT     = new(1.00f, 0.85f, 0.20f, 1.00f); // or highlight
        private static readonly Color COL_WHITE         = Color.white;
        private static readonly Color COL_TRANSPARENT   = new(0f, 0f, 0f, 0f);

        // Fire gauge palette
        private static readonly Color COL_FIRE_BAR_BG   = new(0.15f, 0.12f, 0.10f, 0.90f);
        private static readonly Color COL_FIRE_FILL     = new(1.00f, 0.50f, 0.10f, 1.00f); // orange
        private static readonly Color COL_DANGER        = new(0.90f, 0.10f, 0.10f, 0.25f);
        private static readonly Color COL_GLOW          = new(1.00f, 0.65f, 0.10f, 0.00f);
        private static readonly Color COL_FLAME         = new(1.00f, 0.45f, 0.05f, 1.00f);
        private static readonly Color COL_MARKER        = new(1.00f, 1.00f, 1.00f, 0.50f);

        // Bonus palette
        private static readonly Color COL_MAGGI         = new(1.00f, 0.84f, 0.00f, 1.00f); // gold
        private static readonly Color COL_PIMENT        = new(1.00f, 0.27f, 0.00f, 1.00f); // red-orange
        private static readonly Color COL_LEGENDARY     = new(0.60f, 0.20f, 0.80f, 1.00f); // purple

        // Recipe panel
        private static readonly Color COL_RECIPE_BG     = new(0.30f, 0.20f, 0.12f, 0.90f);

        // ── TMP type (reflection to avoid assembly dep) ─────────────────
        private static Type _tmpType;
        private static Type TmpType => _tmpType ??= FindType("TextMeshProUGUI");

        // ================================================================
        //  MENU ENTRIES
        // ================================================================

        private static bool PlayModeGuard()
        {
            if (!Application.isPlaying) return false;
            EditorUtility.DisplayDialog("Erreur", "Quittez le Play Mode avant de lancer cette commande.", "OK");
            return true;
        }

        [MenuItem("Mamie Cuisine/HUD/Build All HUD Canvases")]
        public static void BuildAllHuds()
        {
            if (PlayModeGuard()) return;
            int cleaned = CleanOldHudElements();
            BuildMarketHud();
            BuildKitchenHud();
            EnsureGameFlowUI();

            EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            EditorUtility.DisplayDialog("HUD Build Complete",
                $"Nettoyage: {cleaned} ancien(s) objet(s) supprime(s).\n\n" +
                "Les 2 HUD canvases ont ete construits et wires:\n\n" +
                "- MarketHud_Canvas (basket, moves, power-ups)\n" +
                "- KitchenHud_Canvas (recipe, fire gauge, bonus, score)\n\n" +
                "Sauvegardez la scene (Ctrl+S) puis testez en Play Mode.",
                "OK");
        }

        [MenuItem("Mamie Cuisine/HUD/Clean Old HUD Elements")]
        public static void CleanOldHudElementsMenu()
        {
            if (PlayModeGuard()) return;
            int count = CleanOldHudElements();
            EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorUtility.DisplayDialog("Cleanup Complete",
                $"{count} ancien(s) objet(s) HUD supprime(s).\n\n" +
                "Sauvegardez la scene (Ctrl+S).", "OK");
        }

        /// <summary>
        /// Removes all old/legacy/duplicate HUD objects from the scene.
        /// Targets objects that are NOT part of the new HUD canvas hierarchy.
        /// </summary>
        private static int CleanOldHudElements()
        {
            int count = 0;
            string[] hudCanvases = { "MarketHud_Canvas", "KitchenHud_Canvas" };

            // ── 1. Destroy old/duplicate HUD objects not inside our 2 canvases ──
            // ONLY targets HUD elements that are now built by our editor script.
            // Does NOT touch: RecapScreen, DerniereChancePopup, FlyAnimation_Canvas,
            // IngredientFlyAnimator, ScorePopupUI — these are legitimate game UI.
            string[] oldObjectNames =
            {
                // Budget/basket standalone objects
                "BudgetUI", "BudgetText", "BasketUI", "BasketPanel",
                // Power-up related
                "PowerUpSlotsBar", "PowerUpSlotsHUD",
                // Header bars
                "HeaderBar", "SharedHeaderBar", "Header",
                // Score/multiplier (only standalone ones, not inside UICanvas)
                "ScoreText", "MultiplierText", "MultiplierText_HUD",
                // Recipe/fire gauge
                "RecipeTrackerUI", "RecipeTrackerPanel",
                "FireGaugeUI", "FireGaugePanel",
                "FireEmberVFXController",
                // Active bonus
                "ActiveBonusPanel", "ActiveBonusUI",
                // Moves
                "MovesCounter", "MovesText", "MovesNumber", "MovesLabel",
                // Canvases (old sprint leftovers)
                "Sprint10UI_Canvas",
                // Legacy deprecated
                "SharedLevelHUD",
            };

            // Exclude both our HUD canvases AND UICanvas (which has RecapScreen, etc.)
            string[] safeParents = {
                "MarketHud_Canvas", "KitchenHud_Canvas",
                "UICanvas",
            };

            foreach (var name in oldObjectNames)
            {
                count += DestroyAllByName(name, excludeParents: safeParents);
            }

            // ── 2. Deep-clean all children of gameplay sections ──
            // MarketSection/KitchenSection should ONLY contain
            // grid controllers, game managers, and world-space game objects.
            // Any Canvas, Image, Text, TMP, or HUD component is old UI.
            string[] sectionNames = { "MarketSection", "KitchenSection" };
            foreach (var sectionName in sectionNames)
            {
                var section = FindInScene(sectionName);
                if (section == null) continue;

                count += DestroyUIChildrenRecursive(section.transform, maxDepth: 2);
            }

            // ── 3. Clean old standalone root-level HUD objects ──
            // Search all root GameObjects for ones that have HUD scripts but
            // aren't our 2 HUD canvases or UICanvas
            string[] keepRoots = {
                "MarketHud_Canvas", "KitchenHud_Canvas",
                "UICanvas", "Canvas_Map", "Canvas_RecipeBook", "Canvas_Gallery",
                "Canvas_Subtitle", "Canvas_Hostess", "LevelFlowManager",
                "EventSystem", "Main Camera", "Directional Light",
            };
            var hudScriptNames = new[]
            {
                "BasketUI", "FireGaugeUI", "RecipeTrackerUI", "ActiveBonusUI",
                "PowerUpSlotsHUD", "MarketHudUI", "KitchenHudUI",
                "SharedLevelHUD", "BudgetUI",
            };
            foreach (var scriptName in hudScriptNames)
            {
                var scriptType = FindType(scriptName);
                if (scriptType == null) continue;

                var allOfType = Resources.FindObjectsOfTypeAll(scriptType);
                var toDestroyScripts = new System.Collections.Generic.List<GameObject>();
                foreach (var obj in allOfType)
                {
                    var comp = obj as Component;
                    if (comp == null) continue;
                    try { _ = comp.gameObject.name; } catch { continue; }
                    if (!comp.gameObject.scene.IsValid()) continue;

                    // Is this inside one of our HUD canvases? Keep it.
                    if (IsChildOfAny(comp.transform, hudCanvases)) continue;

                    // Is this on one of the HUD canvas roots? Keep it.
                    bool isRoot = false;
                    foreach (var keep in hudCanvases)
                        if (comp.gameObject.name == keep) { isRoot = true; break; }
                    if (isRoot) continue;

                    toDestroyScripts.Add(comp.gameObject);
                }
                foreach (var go in toDestroyScripts)
                {
                    if (go == null) continue;
                    try { _ = go.name; } catch { continue; }
                    Debug.Log($"[HudCleanup] Removing stale {scriptName} on '{go.name}'");
                    Undo.DestroyObjectImmediate(go);
                    count++;
                }
            }

            // ── 4. Nullify old UI references on game managers ──
            // Only nullify HUD-related fields, NOT RecapScreen/FlyAnimator/DerniereChance
            // which are legitimate UI objects that live outside HUD canvases.
            NullifyOldUIReferences("MarketGameManager", new[]
            {
                "_basketUIObject", "_budgetUIObject", "_activeBonusUIObject"
                // NOT: _recapScreen, _flyAnimatorObject — these are in UICanvas and valid
            });
            NullifyOldUIReferences("KitchenGameManager", new[]
            {
                "_recipeTrackerUIObject", "_fireGaugeUIObject", "_activeBonusUIObject"
                // NOT: _derniereChancePopup — legitimate popup
            });

            Debug.Log($"[HudCleanup] Total: {count} old HUD object(s) removed.");
            return count;
        }

        /// <summary>
        /// Destroys all GameObjects with the given name, optionally excluding
        /// those that are children of specific parent objects.
        /// </summary>
        private static int DestroyAllByName(string goName, string[] excludeParents = null)
        {
            int count = 0;
            // Copy to list first — destroying during iteration over Resources.FindObjectsOfTypeAll
            // can cause MissingReferenceException if a child was already destroyed with its parent.
            var allObjects = Resources.FindObjectsOfTypeAll<GameObject>();
            var toDestroy = new System.Collections.Generic.List<GameObject>();

            foreach (var go in allObjects)
            {
                // Null check: object may have been destroyed by a previous call
                if (go == null) continue;
                try { _ = go.name; } catch { continue; }

                if (go.name != goName || !go.scene.IsValid()) continue;

                // Check if this object is inside an excluded parent
                if (excludeParents != null)
                {
                    bool skip = false;
                    var parent = go.transform.parent;
                    while (parent != null)
                    {
                        foreach (var exclude in excludeParents)
                        {
                            if (parent.name == exclude) { skip = true; break; }
                        }
                        if (skip) break;
                        parent = parent.parent;
                    }
                    if (skip) continue;
                }

                toDestroy.Add(go);
            }

            foreach (var go in toDestroy)
            {
                if (go == null) continue;
                try { _ = go.name; } catch { continue; }

                Debug.Log($"[HudCleanup] Destroying old '{goName}'");
                Undo.DestroyObjectImmediate(go);
                count++;
            }
            return count;
        }

        /// <summary>
        /// Destroys children of a transform that have Canvas, Image, Text, or TMP components
        /// (indicating they are UI objects that don't belong in gameplay sections).
        /// Skips children that are GridController, GridView, TilePoolManager, etc.
        /// </summary>
        private static int DestroyUIChildrenRecursive(Transform parent, int maxDepth, int currentDepth = 0)
        {
            if (parent == null || currentDepth >= maxDepth) return 0;
            int count = 0;

            // Names to keep in gameplay sections (grid, game managers, VFX, etc.)
            string[] keepNames = {
                "MarketGrid", "KitchenGrid",
                "TilePool", "GridView",
                "VFX", "Particle", "Light",
                "Manager", "Controller",
                "Camera", "EventSystem",
            };

            // Collect children first to avoid modification during iteration
            var children = new System.Collections.Generic.List<Transform>();
            for (int i = parent.childCount - 1; i >= 0; i--)
                children.Add(parent.GetChild(i));

            foreach (var child in children)
            {
                if (child == null) continue;
                try { _ = child.name; } catch { continue; }

                // Skip grid-related objects
                bool keep = false;
                foreach (var keepName in keepNames)
                {
                    if (child.name.Contains(keepName)) { keep = true; break; }
                }
                // Skip if it has a GridController component
                var gridType = FindType("GridController");
                if (gridType != null && child.GetComponent(gridType) != null)
                    keep = true;

                if (keep)
                {
                    count += DestroyUIChildrenRecursive(child, maxDepth, currentDepth + 1);
                    continue;
                }

                // Check if this child has any UI component (Canvas, Image, Text, etc.)
                bool hasUI = child.GetComponent<Canvas>() != null
                          || child.GetComponent<Image>() != null
                          || child.GetComponent<Text>() != null
                          || child.GetComponent<CanvasGroup>() != null
                          || (TmpType != null && child.GetComponent(TmpType) != null);

                if (hasUI)
                {
                    Debug.Log($"[HudCleanup] Removing UI object '{child.name}' from gameplay section '{parent.name}'");
                    Undo.DestroyObjectImmediate(child.gameObject);
                    count++;
                }
                else
                {
                    count += DestroyUIChildrenRecursive(child, maxDepth, currentDepth + 1);
                }
            }
            return count;
        }

        /// <summary>
        /// Nullifies old serialized UI references on game managers so they don't
        /// point to destroyed objects.
        /// </summary>
        private static void NullifyOldUIReferences(string managerTypeName, string[] fieldNames)
        {
            var type = FindType(managerTypeName);
            if (type == null) return;

            var manager = UnityEngine.Object.FindAnyObjectByType(
                type, FindObjectsInactive.Include) as MonoBehaviour;
            if (manager == null) return;

            var so = new SerializedObject(manager);
            bool changed = false;
            foreach (var field in fieldNames)
            {
                var prop = so.FindProperty(field);
                if (prop == null) continue;

                // Check if the referenced object still exists
                if (prop.objectReferenceValue != null)
                {
                    var refGO = prop.objectReferenceValue as GameObject;
                    var refComp = prop.objectReferenceValue as Component;
                    var targetGO = refGO ?? refComp?.gameObject;

                    // If it's NOT inside one of our HUD canvases, null it
                    if (targetGO != null && !IsChildOfAny(targetGO.transform,
                        "MarketHud_Canvas", "KitchenHud_Canvas"))
                    {
                        prop.objectReferenceValue = null;
                        changed = true;
                        Debug.Log($"[HudCleanup] Nullified {managerTypeName}.{field} (was pointing to old object)");
                    }
                }
            }
            if (changed)
            {
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(manager);
            }
        }

        private static bool IsChildOfAny(Transform t, params string[] parentNames)
        {
            var parent = t;
            while (parent != null)
            {
                foreach (var name in parentNames)
                {
                    if (parent.name == name) return true;
                }
                parent = parent.parent;
            }
            return false;
        }

        /// <summary>Finds a child by name recursively (breadth-first).</summary>
        private static Transform FindChildRecursive(Transform parent, string childName)
        {
            // Direct child first
            var direct = parent.Find(childName);
            if (direct != null) return direct;

            // Search through SafeArea or other intermediaries
            for (int i = 0; i < parent.childCount; i++)
            {
                var found = FindChildRecursive(parent.GetChild(i), childName);
                if (found != null) return found;
            }
            return null;
        }

        [MenuItem("Mamie Cuisine/HUD/Build Market HUD")]
        public static void BuildMarketHud()
        {
            if (PlayModeGuard()) return;
            // Clean old standalone basket/budget objects not inside HUD canvases
            DestroyAllByName("BudgetUI", excludeParents: new[] { "MarketHud_Canvas" });
            DestroyAllByName("BudgetText", excludeParents: new[] { "MarketHud_Canvas" });
            DestroyAllByName("BasketUI", excludeParents: new[] { "MarketHud_Canvas" });

            var canvas = FindOrCreateCanvas("MarketHud_Canvas");
            ClearChildren(canvas.transform);

            // Add scripts
            var hudUI = AddComponentByName(canvas, "MarketHudUI");

            // Ensure CanvasGroup
            if (canvas.GetComponent<CanvasGroup>() == null)
                canvas.AddComponent<CanvasGroup>();

            // SafeArea
            var safeArea = BuildSafeArea(canvas.transform);

            // ── Header Bar ──────────────────────────────
            var header = BuildSharedHeaderBar(safeArea.transform);
            var centerSection = header.transform.Find("CenterSection");

            // Market-specific center: MovesLabel + MovesNumber
            var movesLabel = MakeTMP(centerSection, "MovesLabel",
                "COUPS", 18, COL_WHITE,
                new Vector2(0.5f, 0.7f), new Vector2(0.5f, 0.7f),
                Vector2.zero, new Vector2(200f, 30f));

            var movesNumber = MakeTMP(centerSection, "MovesNumber",
                "25", 48, COL_WHITE,
                new Vector2(0.5f, 0.3f), new Vector2(0.5f, 0.3f),
                Vector2.zero, new Vector2(200f, 60f));
            SetTMPBold(movesNumber);

            var pauseBtn = header.transform.Find("PauseButton");

            // ── Basket Bar (horizontal, below header) ───
            var basketPanel = BuildBasketPanel(safeArea.transform);
            var basketUI = AddComponentByName(basketPanel, "BasketUI");

            // ── Power-Up Slots Bar (bottom) ─────────────
            var powerUpBar = BuildPowerUpSlotsBar(safeArea.transform);

            // ── Wire MarketHudUI ────────────────────────
            if (hudUI != null)
            {
                var so = new SerializedObject(hudUI);
                WireField(so, "_basketUI", basketUI);
                WireField(so, "_powerUpSlotsHUD", powerUpBar.GetComponent(FindType("PowerUpSlotsHUD")));
                WireField(so, "_movesText", GetTmpComponent(movesNumber));
                WireField(so, "_movesLabel", GetTmpComponent(movesLabel));
                if (pauseBtn != null)
                    WireField(so, "_pauseButton", pauseBtn.GetComponent<Button>());
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(hudUI);
            }

            // ── Wire BasketUI ───────────────────────────
            if (basketUI != null)
            {
                var so = new SerializedObject(basketUI);
                var ingredientContainer = basketPanel.transform.Find("IngredientContainer");
                WireField(so, "_ingredientContainer", ingredientContainer);
                WireField(so, "_totalCountText", GetTmpComponent(
                    basketPanel.transform.Find("TotalCount")?.gameObject));

                // Find SO_TileSpriteConfig asset
                var spriteConfig = FindTileSpriteConfig();
                if (spriteConfig != null)
                    WireField(so, "_tileSpriteConfig", spriteConfig);

                // Wire ingredient row prefab
                var rowPrefab = FindPrefab("BasketIngredientRow");
                if (rowPrefab != null)
                    WireField(so, "_ingredientRowPrefab", rowPrefab);
                else
                    Debug.LogWarning("[HudPrefabWiring] BasketIngredientRow prefab not found! " +
                                     "Drag it onto BasketUI._ingredientRowPrefab manually.");

                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(basketUI);
            }

            MarkDirty(canvas);
            Debug.Log("[HudPrefabWiring] MarketHud_Canvas built and wired.");
        }

        [MenuItem("Mamie Cuisine/HUD/Build Kitchen HUD")]
        public static void BuildKitchenHud()
        {
            if (PlayModeGuard()) return;
            // Clean old standalone recipe/fire objects not inside HUD canvases
            DestroyAllByName("RecipeTrackerUI", excludeParents: new[] { "KitchenHud_Canvas" });
            DestroyAllByName("FireGaugeUI", excludeParents: new[] { "KitchenHud_Canvas" });

            var canvas = FindOrCreateCanvas("KitchenHud_Canvas");
            ClearChildren(canvas.transform);

            var hudUI = AddComponentByName(canvas, "KitchenHudUI");

            if (canvas.GetComponent<CanvasGroup>() == null)
                canvas.AddComponent<CanvasGroup>();

            var safeArea = BuildSafeArea(canvas.transform);

            // ── Header Bar ──────────────────────────────
            var header = BuildSharedHeaderBar(safeArea.transform);
            var centerSection = header.transform.Find("CenterSection");

            var objectiveLabel = MakeTMP(centerSection, "ObjectiveLabel",
                "GARBA  0/5", 22, COL_WHITE,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(500f, 40f));

            var pauseBtn = header.transform.Find("PauseButton");

            // ── Recipe Tracker Panel ────────────────────
            var recipePanel = BuildRecipeTrackerPanel(safeArea.transform);
            var recipeTrackerUI = recipePanel.GetComponent(FindType("RecipeTrackerUI"));

            // ── Fire Gauge Panel (right) ────────────────
            var fireGaugePanel = BuildFireGaugePanel(safeArea.transform);
            var fireGaugeUI = fireGaugePanel.GetComponent(FindType("FireGaugeUI"));

            // ── Active Bonus Panel ──────────────────────
            var activeBonusPanel = BuildActiveBonusPanel(safeArea.transform);
            var activeBonusUI = activeBonusPanel.GetComponent(FindType("ActiveBonusUI"));

            // ── Score Display ───────────────────────────
            var scoreText = MakeLegacyText(safeArea.transform, "ScoreText",
                "0", 36, COL_WHITE,
                new Vector2(0.35f, 0.88f), new Vector2(0.35f, 0.88f),
                new Vector2(0f, -90f), new Vector2(200f, 50f));

            var multiplierText = MakeLegacyText(safeArea.transform, "MultiplierText_HUD",
                "x1", 28, COL_CAURIS,
                new Vector2(0.35f, 0.88f), new Vector2(0.35f, 0.88f),
                new Vector2(0f, -135f), new Vector2(120f, 40f));

            // ── Power-Up Slots Bar (bottom) ─────────────
            var powerUpBar = BuildPowerUpSlotsBar(safeArea.transform);

            // ── Dish Fly-To-Marmite Animator ────────────
            var dishFlyAnimator = BuildDishFlyToMarmiteAnimator(canvas, fireGaugePanel);

            // ── Wire KitchenHudUI ───────────────────────
            if (hudUI != null)
            {
                var so = new SerializedObject(hudUI);
                WireField(so, "_recipeTrackerUI", recipeTrackerUI);
                WireField(so, "_fireGaugeUI", fireGaugeUI);
                WireField(so, "_activeBonusUI", activeBonusUI);
                WireField(so, "_powerUpSlotsHUD", powerUpBar.GetComponent(FindType("PowerUpSlotsHUD")));
                WireField(so, "_objectiveLabelGO", objectiveLabel);
                WireField(so, "_scoreText", scoreText.GetComponent<Text>());
                WireField(so, "_multiplierText", multiplierText.GetComponent<Text>());
                if (pauseBtn != null)
                    WireField(so, "_pauseButton", pauseBtn.GetComponent<Button>());
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(hudUI);
            }

            MarkDirty(canvas);
            Debug.Log("[HudPrefabWiring] KitchenHud_Canvas built and wired.");
        }

        [MenuItem("Mamie Cuisine/HUD/Ensure Game Flow UI")]
        public static void EnsureGameFlowUI()
        {
            if (PlayModeGuard()) return;
            // These are legitimate UI objects used by game managers during game flow.
            // They live in UICanvas (NOT in the HUD canvases) and must exist for the
            // game to function: RecapScreen, FlyAnimation_Canvas, DerniereChancePopup.

            var uiCanvas = FindInScene("UICanvas");
            Transform flowParent = uiCanvas != null ? uiCanvas.transform : null;

            // ── 1. RecapScreen (Market → shows "Continuer" button) ──
            EnsureRecapScreen(flowParent);

            // ── 2. FlyAnimation_Canvas (Market → ingredient fly-to-basket) ──
            EnsureFlyAnimationCanvas(flowParent);

            // ── 3. DerniereChancePopup (Kitchen → rescue popup) ──
            EnsureDerniereChancePopup(flowParent);

            // ── 4. Wire game manager references to these objects ──
            WireGameFlowReferences();

            Debug.Log("[HudPrefabWiring] Game flow UI ensured (RecapScreen, FlyAnimator, DerniereChance).");
        }

        private static void EnsureRecapScreen(Transform parent)
        {
            // Delete old recap screen to rebuild with juicy version
            var oldRecap = FindInScene("RecapScreen");
            if (oldRecap != null)
            {
                UnityEngine.Object.DestroyImmediate(oldRecap);
                Debug.Log("[HudPrefabWiring] Old RecapScreen removed for rebuild.");
            }

            if (parent == null) { Debug.LogWarning("[HudPrefabWiring] UICanvas not found — cannot create RecapScreen"); return; }

            var recapType = FindType("MarketRecapUI");

            // Build fullscreen overlay with CanvasGroup for fade animation
            var recap = MakePanel(parent, "RecapScreen", new Color(0.08f, 0.06f, 0.04f, 0.92f),
                Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);
            recap.SetActive(false);
            var rootCG = recap.AddComponent<CanvasGroup>();
            rootCG.alpha = 0f;

            // Centered panel card
            var panel = MakePanel(recap.transform, "Panel", new Color(0.25f, 0.16f, 0.08f, 0.95f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0, 30f), new Vector2(920f, 1400f));

            // Title
            var title = MakeTMP(panel.transform, "TitleText",
                "Marché Terminé", 42, COL_CAURIS,
                new Vector2(0.5f, 0.92f), new Vector2(0.5f, 0.92f),
                Vector2.zero, new Vector2(700f, 60f));
            SetTMPBold(title);

            // Reason text
            var reason = MakeTMP(panel.transform, "ReasonText",
                "Panier plein! (24/24)", 28, COL_WHITE,
                new Vector2(0.5f, 0.86f), new Vector2(0.5f, 0.86f),
                Vector2.zero, new Vector2(600f, 40f));

            // Ingredient list container
            var listContainer = MakeRect(panel.transform, "IngredientList",
                new Vector2(0.05f, 0.22f), new Vector2(0.95f, 0.80f),
                Vector2.zero, Vector2.zero);
            var vlg = listContainer.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 12f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlHeight = false;
            vlg.childControlWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.padding = new RectOffset(20, 20, 10, 10);

            // Total summary text (separate from ingredient list for independent animation)
            var totalGO = MakeTMP(panel.transform, "TotalText",
                "TOTAL: 0/24", 36, COL_CAURIS,
                new Vector2(0.5f, 0.17f), new Vector2(0.5f, 0.17f),
                Vector2.zero, new Vector2(500f, 50f));
            SetTMPBold(totalGO);

            // Continue button
            var btnGO = MakePanel(panel.transform, "ContinueButton",
                new Color(0.30f, 0.75f, 0.30f, 1f),
                new Vector2(0.5f, 0.07f), new Vector2(0.5f, 0.07f),
                Vector2.zero, new Vector2(600f, 80f));
            var btn = btnGO.AddComponent<Button>();
            var btnTMP = MakeTMP(btnGO.transform, "BtnText",
                "CONTINUER", 30, COL_WHITE,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(500f, 60f));
            SetTMPBold(btnTMP);

            // Ingredient item prefab (inline — NameText + CountText + StatusText)
            var itemPrefab = BuildIngredientItemPrefab(panel.transform);
            itemPrefab.SetActive(false);

            // Add MarketRecapUI and wire all fields
            if (recapType != null)
            {
                var recapComp = recap.AddComponent(recapType);
                var so = new SerializedObject(recapComp);

                // Root
                WireField(so, "_rootCanvasGroup", rootCG);
                WireField(so, "_panelRect", panel.GetComponent<RectTransform>());

                // Text
                WireField(so, "_titleText", GetTmpComponent(title));
                WireField(so, "_titleRect", title.GetComponent<RectTransform>());
                WireField(so, "_reasonText", GetTmpComponent(reason));

                // Ingredient list
                WireField(so, "_ingredientListContainer", listContainer);
                WireField(so, "_ingredientItemPrefab", itemPrefab);

                // Summary
                WireField(so, "_totalText", GetTmpComponent(totalGO));
                WireField(so, "_totalRect", totalGO.GetComponent<RectTransform>());

                // Button
                WireField(so, "_continueButton", btn);
                WireField(so, "_continueButtonRect", btnGO.GetComponent<RectTransform>());

                // TileSpriteConfig (for ingredient icons)
                var spriteConfig = FindTileSpriteConfig();
                if (spriteConfig != null)
                    WireField(so, "_tileSpriteConfig", spriteConfig);

                // SFX (auto-find by name)
                WireRecapAudioClip(so, "_sfxItemReveal", "SFX_MatchFiller");
                WireRecapAudioClip(so, "_sfxComplete", "SFX_StarWon");
                WireRecapAudioClip(so, "_sfxTitleSlam", "SFX_BravoSlam");

                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(recapComp);
            }

            Debug.Log("[HudPrefabWiring] Juicy RecapScreen created and wired in UICanvas.");
        }

        /// <summary>Wires an AudioClip by asset name search.</summary>
        private static void WireRecapAudioClip(SerializedObject so, string fieldName, string clipName)
        {
            var guids = AssetDatabase.FindAssets($"{clipName} t:AudioClip");
            if (guids.Length > 0)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[0]);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip != null)
                    WireField(so, fieldName, clip);
            }
        }

        private static GameObject BuildIngredientItemPrefab(Transform parent)
        {
            var item = MakeRect(parent, "IngredientItemPrefab",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(800f, 88f));
            item.gameObject.AddComponent<LayoutElement>().preferredHeight = 88f;

            var hlg = item.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 16f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlHeight = false;
            hlg.childControlWidth = false;
            hlg.padding = new RectOffset(12, 12, 4, 4);

            // IconImage (ingredient sprite — large for visibility)
            var iconGO = new GameObject("IconImage");
            iconGO.transform.SetParent(item, false);
            var iconRect = iconGO.AddComponent<RectTransform>();
            iconRect.sizeDelta = new Vector2(76f, 76f);
            var iconImg = iconGO.AddComponent<Image>();
            iconImg.color = COL_WHITE;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            var iconLE = iconGO.AddComponent<LayoutElement>();
            iconLE.preferredWidth = 76f;
            iconLE.preferredHeight = 76f;

            // NameText
            var nameGO = MakeTMP(item, "NameText",
                "Ingredient", 26, COL_WHITE,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(250f, 50f));
            nameGO.AddComponent<LayoutElement>().preferredWidth = 250f;

            // CountText
            var countGO = MakeTMP(item, "CountText",
                "0/8", 28, COL_WHITE,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(80f, 50f));
            countGO.AddComponent<LayoutElement>().preferredWidth = 80f;
            SetTMPBold(countGO);

            // StatusText
            var statusGO = MakeTMP(item, "StatusText",
                "OK", 20, COL_CAURIS,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(130f, 50f));
            statusGO.AddComponent<LayoutElement>().preferredWidth = 130f;

            return item.gameObject;
        }

        private static void EnsureFlyAnimationCanvas(Transform parent)
        {
            if (FindInScene("FlyAnimation_Canvas") != null) return;

            // Create a separate overlay canvas for fly animations (above game grid)
            var canvasGO = new GameObject("FlyAnimation_Canvas");
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 15; // above HUD canvases

            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(REF_W, REF_H);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGO.AddComponent<GraphicRaycaster>().enabled = false; // no interaction needed

            // FlyingIconContainer
            var container = MakeRect(canvasGO.transform, "FlyingIconContainer",
                Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);

            // Add IngredientFlyAnimator
            var animType = FindType("IngredientFlyAnimator");
            if (animType != null)
            {
                var animComp = canvasGO.AddComponent(animType);
                var so = new SerializedObject(animComp);
                WireField(so, "_poolContainer", container);

                // Find FlyingIngredientIcon prefab
                var flyPrefab = FindPrefab("FlyingIngredientIcon");
                if (flyPrefab != null)
                    WireField(so, "_flyingIconPrefab", flyPrefab);

                var spriteConfig = FindTileSpriteConfig();
                if (spriteConfig != null)
                    WireField(so, "_tileSpriteConfig", spriteConfig);

                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(animComp);
            }

            Debug.Log("[HudPrefabWiring] FlyAnimation_Canvas created.");
        }

        private static void EnsureDerniereChancePopup(Transform parent)
        {
            if (FindInScene("DerniereChancePopup") != null) return;
            if (parent == null) { Debug.LogWarning("[HudPrefabWiring] UICanvas not found — cannot create DerniereChancePopup"); return; }

            var popupType = FindType("DerniereChancePopupUI");

            var popup = MakePanel(parent, "DerniereChancePopup", new Color(0f, 0f, 0f, 0.85f),
                Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);
            popup.SetActive(false);

            // Panel center
            var panel = MakePanel(popup.transform, "Panel", new Color(0.20f, 0.15f, 0.10f, 0.95f),
                new Vector2(0.15f, 0.30f), new Vector2(0.85f, 0.70f),
                Vector2.zero, Vector2.zero);

            // Title
            MakeTMP(panel.transform, "Title",
                "Derniere Chance!", 32, COL_CAURIS,
                new Vector2(0.5f, 0.85f), new Vector2(0.5f, 0.85f),
                Vector2.zero, new Vector2(400f, 50f));

            // Description
            var desc = MakeLegacyText(panel.transform, "DescriptionText",
                "Le feu s'est eteint!\nUtiliser une Derniere Chance pour continuer?", 20, COL_WHITE,
                new Vector2(0.5f, 0.60f), new Vector2(0.5f, 0.60f),
                Vector2.zero, new Vector2(400f, 80f));

            // Count text
            var countText = MakeLegacyText(panel.transform, "CountText",
                "Restant: x2", 18, COL_CAURIS,
                new Vector2(0.5f, 0.45f), new Vector2(0.5f, 0.45f),
                Vector2.zero, new Vector2(300f, 30f));

            // Use button
            var useBtnGO = MakePanel(panel.transform, "UseButton", new Color(0.30f, 0.75f, 0.30f, 1f),
                new Vector2(0.1f, 0.08f), new Vector2(0.48f, 0.25f),
                Vector2.zero, Vector2.zero);
            var useBtn = useBtnGO.AddComponent<Button>();
            MakeTMP(useBtnGO.transform, "UseBtnText",
                "UTILISER", 22, COL_WHITE,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(200f, 40f));

            // Abandon button
            var abandonBtnGO = MakePanel(panel.transform, "AbandonButton", new Color(0.70f, 0.20f, 0.15f, 1f),
                new Vector2(0.52f, 0.08f), new Vector2(0.9f, 0.25f),
                Vector2.zero, Vector2.zero);
            var abandonBtn = abandonBtnGO.AddComponent<Button>();
            MakeTMP(abandonBtnGO.transform, "AbandonBtnText",
                "ABANDONNER", 22, COL_WHITE,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(200f, 40f));

            // Wire DerniereChancePopupUI
            if (popupType != null)
            {
                var popupComp = popup.AddComponent(popupType);
                var so = new SerializedObject(popupComp);
                WireField(so, "_countText", countText.GetComponent<Text>());
                WireField(so, "_useButton", useBtn);
                WireField(so, "_abandonButton", abandonBtn);
                WireField(so, "_descriptionText", desc.GetComponent<Text>());
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(popupComp);
            }

            Debug.Log("[HudPrefabWiring] DerniereChancePopup created in UICanvas.");
        }

        /// <summary>
        /// Wires MarketGameManager._recapScreen, ._flyAnimatorObject,
        /// KitchenGameManager._derniereChancePopup, and
        /// LevelFlowManager result screen references.
        /// </summary>
        private static void WireGameFlowReferences()
        {
            // ── MarketGameManager ──
            var marketType = FindType("MarketGameManager");
            if (marketType != null)
            {
                var manager = UnityEngine.Object.FindAnyObjectByType(
                    marketType, FindObjectsInactive.Include) as MonoBehaviour;
                if (manager != null)
                {
                    var so = new SerializedObject(manager);

                    // Game flow UI
                    var recap = FindInScene("RecapScreen");
                    if (recap != null)
                        WireField(so, "_recapScreen", recap);

                    var flyCanvas = FindInScene("FlyAnimation_Canvas");
                    if (flyCanvas != null)
                        WireField(so, "_flyAnimatorObject", flyCanvas);

                    // HUD references — these use SendMessage so they need the GameObject
                    var marketHud = FindInScene("MarketHud_Canvas");
                    if (marketHud != null)
                    {
                        var basketPanel = FindChildRecursive(marketHud.transform, "BasketPanel");
                        if (basketPanel != null)
                            WireField(so, "_basketUIObject", basketPanel.gameObject);

                        var powerUpBar = FindChildRecursive(marketHud.transform, "PowerUpSlotsBar");
                        if (powerUpBar != null)
                            WireField(so, "_activeBonusUIObject", powerUpBar.gameObject);
                    }

                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(manager);
                }
            }

            // ── KitchenGameManager ──
            var kitchenType = FindType("KitchenGameManager");
            if (kitchenType != null)
            {
                var manager = UnityEngine.Object.FindAnyObjectByType(
                    kitchenType, FindObjectsInactive.Include) as MonoBehaviour;
                if (manager != null)
                {
                    var so = new SerializedObject(manager);

                    // Game flow UI
                    var popup = FindInScene("DerniereChancePopup");
                    if (popup != null)
                        WireField(so, "_derniereChancePopup", popup);

                    // HUD references
                    var kitchenHud = FindInScene("KitchenHud_Canvas");
                    if (kitchenHud != null)
                    {
                        var recipeTracker = FindChildRecursive(kitchenHud.transform, "RecipeTrackerPanel");
                        if (recipeTracker != null)
                            WireField(so, "_recipeTrackerUIObject", recipeTracker.gameObject);

                        var fireGauge = FindChildRecursive(kitchenHud.transform, "FireGaugePanel");
                        if (fireGauge != null)
                            WireField(so, "_fireGaugeUIObject", fireGauge.gameObject);

                        var powerUpBar = FindChildRecursive(kitchenHud.transform, "PowerUpSlotsBar");
                        if (powerUpBar != null)
                            WireField(so, "_activeBonusUIObject", powerUpBar.gameObject);
                    }

                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(manager);
                }
            }

            // ── LevelFlowManager ──
            // Wire _victoryScreen, _defeatScreen, _resultsSection,
            // and all section references that may have been broken.
            Debug.Log("[HudPrefabWiring] Wiring LevelFlowManager...");
            var flowType = FindType("LevelFlowManager");
            if (flowType == null)
            {
                Debug.LogWarning("[HudPrefabWiring] LevelFlowManager type NOT FOUND!");
            }
            else
            {
                var flowManager = UnityEngine.Object.FindAnyObjectByType(
                    flowType, FindObjectsInactive.Include) as MonoBehaviour;
                if (flowManager == null)
                {
                    Debug.LogWarning("[HudPrefabWiring] LevelFlowManager instance NOT FOUND in scene!");
                }
                else
                {
                    var so = new SerializedObject(flowManager);

                    // Result screens
                    var resultsSection = FindInScene("ResultsSection");
                    Debug.Log($"[HudPrefabWiring] ResultsSection: {(resultsSection != null ? resultsSection.name : "NULL")}");
                    if (resultsSection != null)
                        WireField(so, "_resultsSection", resultsSection);

                    var victoryScreen = FindInScene("VictoryScreen");
                    Debug.Log($"[HudPrefabWiring] VictoryScreen: {(victoryScreen != null ? victoryScreen.name : "NULL")}");
                    if (victoryScreen != null)
                        WireField(so, "_victoryScreen", victoryScreen);
                    else
                        Debug.LogError("[HudPrefabWiring] VictoryScreen GameObject NOT FOUND in scene!");

                    var defeatScreen = FindInScene("DefeatScreen");
                    Debug.Log($"[HudPrefabWiring] DefeatScreen: {(defeatScreen != null ? defeatScreen.name : "NULL")}");
                    if (defeatScreen != null)
                        WireField(so, "_defeatScreen", defeatScreen);

                    // Sections
                    var marketSection = FindInScene("MarketSection");
                    if (marketSection != null)
                        WireField(so, "_marketSection", marketSection);

                    var kitchenSection = FindInScene("KitchenSection");
                    if (kitchenSection != null)
                        WireField(so, "_kitchenSection", kitchenSection);

                    // Mamie
                    var mamieDialogue = FindInScene("MamieDialogueUI");
                    if (mamieDialogue != null)
                        WireField(so, "_mamieDialogueUIObject", mamieDialogue);

                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(flowManager);
                    Debug.Log("[HudPrefabWiring] LevelFlowManager references wired.");
                }
            }
        }

        [MenuItem("Mamie Cuisine/HUD/Wire All References")]
        public static void WireAllReferences()
        {
            if (PlayModeGuard()) return;
            WireManagerUIReferences("MarketGameManager", new[]
            {
                ("_basketUIObject",      "MarketHud_Canvas", "BasketPanel"),
                ("_activeBonusUIObject", "MarketHud_Canvas", "PowerUpSlotsBar"),
            });

            WireManagerUIReferences("KitchenGameManager", new[]
            {
                ("_recipeTrackerUIObject", "KitchenHud_Canvas", "RecipeTrackerPanel"),
                ("_fireGaugeUIObject",     "KitchenHud_Canvas", "FireGaugePanel"),
                ("_activeBonusUIObject",   "KitchenHud_Canvas", "PowerUpSlotsBar"),
            });

            // Wire game flow references (LevelFlowManager, MarketGameManager, KitchenGameManager)
            WireGameFlowReferences();

            EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            Debug.Log("[HudPrefabWiring] All manager UI references wired.");
        }

        [MenuItem("Mamie Cuisine/HUD/Save Shared Prefabs")]
        public static void SaveSharedPrefabs()
        {
            if (PlayModeGuard()) return;
            string basePath = "Assets/_Project/Prefabs/UI/";

            SaveChildAsPrefab("MarketHud_Canvas", "SafeArea/HeaderBar", basePath + "SharedHeaderBar.prefab");
            SaveChildAsPrefab("MarketHud_Canvas", "SafeArea/PowerUpSlotsBar", basePath + "PowerUpSlotsBar.prefab");
            SaveChildAsPrefab("KitchenHud_Canvas", "SafeArea/RecipeTrackerPanel", basePath + "RecipeTrackerPanel.prefab");
            SaveChildAsPrefab("KitchenHud_Canvas", "SafeArea/FireGaugePanel", basePath + "FireGaugePanel.prefab");
            SaveChildAsPrefab("KitchenHud_Canvas", "SafeArea/ActiveBonusPanel", basePath + "ActiveBonusPanel.prefab");

            AssetDatabase.Refresh();
            Debug.Log("[HudPrefabWiring] Shared prefabs saved.");
        }

        // ================================================================
        //  SHARED BUILDERS
        // ================================================================

        /// <summary>
        /// Builds the shared header bar: [CaurisIcon + Text] [CenterSection] [PauseButton]
        /// </summary>
        private static GameObject BuildSharedHeaderBar(Transform parent)
        {
            // Header root - top anchored
            var header = MakePanel(parent, "HeaderBar", COL_HEADER_BG,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, 0f), new Vector2(0f, 90f));
            var headerRect = header.GetComponent<RectTransform>();
            headerRect.pivot = new Vector2(0.5f, 1f);
            header.GetComponent<Image>().raycastTarget = false;

            // Cauris section (left)
            var caurisSection = MakeRect(header.transform, "CaurisSection",
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(60f, 0f), new Vector2(130f, 50f));

            // Cauris icon (circle placeholder)
            MakeImage(caurisSection.transform, "CaurisIcon",
                COL_CAURIS,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(16f, 0f), new Vector2(36f, 36f));

            // Cauris text
            MakeTMP(caurisSection.transform, "CaurisText",
                "150", 24, COL_WHITE,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(58f, 0f), new Vector2(80f, 36f));

            // Center section (flexible)
            MakeRect(header.transform, "CenterSection",
                new Vector2(0.22f, 0f), new Vector2(0.82f, 1f),
                Vector2.zero, Vector2.zero);

            // Pause button (right)
            var pauseGO = MakePanel(header.transform, "PauseButton", COL_PAUSE_BTN,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-40f, 0f), new Vector2(48f, 48f));
            pauseGO.AddComponent<Button>();
            pauseGO.GetComponent<Image>().raycastTarget = true;

            // Pause icon placeholder (two vertical bars)
            MakeImage(pauseGO.transform, "PauseIcon1",
                COL_WHITE,
                new Vector2(0.35f, 0.5f), new Vector2(0.35f, 0.5f),
                Vector2.zero, new Vector2(8f, 24f));
            MakeImage(pauseGO.transform, "PauseIcon2",
                COL_WHITE,
                new Vector2(0.65f, 0.5f), new Vector2(0.65f, 0.5f),
                Vector2.zero, new Vector2(8f, 24f));

            return header;
        }

        /// <summary>
        /// Builds 4 power-up slots at the bottom with PowerUpSlotsHUD + 4 PowerUpSlotView.
        /// </summary>
        private static GameObject BuildPowerUpSlotsBar(Transform parent)
        {
            var bar = MakePanel(parent, "PowerUpSlotsBar", COL_TRANSPARENT,
                new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(0f, 0f), new Vector2(0f, 90f));
            var barRect = bar.GetComponent<RectTransform>();
            barRect.pivot = new Vector2(0.5f, 0f);
            bar.GetComponent<Image>().raycastTarget = false;

            var hlg = bar.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 16f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlHeight = false;
            hlg.childControlWidth = false;
            hlg.childForceExpandHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.padding = new RectOffset(0, 0, 10, 10);

            // Add PowerUpSlotsHUD component
            var slotsHudType = FindType("PowerUpSlotsHUD");
            Component slotsHud = null;
            if (slotsHudType != null)
                slotsHud = bar.AddComponent(slotsHudType);

            var slotViewType = FindType("PowerUpSlotView");

            // Build 4 slots
            Component[] slotViews = new Component[4];
            for (int i = 0; i < 4; i++)
            {
                var slot = BuildSinglePowerUpSlot(bar.transform, $"Slot_{i}", slotViewType);
                if (slotViewType != null)
                    slotViews[i] = slot.GetComponent(slotViewType);
            }

            // Wire slots array on PowerUpSlotsHUD
            if (slotsHud != null)
            {
                var so = new SerializedObject(slotsHud);
                var slotsProp = so.FindProperty("_slots");
                if (slotsProp != null)
                {
                    slotsProp.arraySize = 4;
                    for (int i = 0; i < 4; i++)
                    {
                        slotsProp.GetArrayElementAtIndex(i).objectReferenceValue = slotViews[i];
                    }
                }
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(slotsHud);
            }

            return bar;
        }

        private static GameObject BuildSinglePowerUpSlot(Transform parent, string name, Type slotViewType)
        {
            var slot = MakePanel(parent, name, COL_SLOT_BG,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(72f, 72f));

            // Make it round-ish (placeholder)
            var slotLE = slot.AddComponent<LayoutElement>();
            slotLE.preferredWidth = 72f;
            slotLE.preferredHeight = 72f;

            // Add Button
            var button = slot.AddComponent<Button>();

            // Icon (stretch fill)
            var icon = MakeImage(slot.transform, "Icon",
                new Color(1f, 1f, 1f, 0.3f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(56f, 56f));
            icon.GetComponent<Image>().raycastTarget = false;

            // Badge (top-right)
            var badge = MakePanel(slot.transform, "Badge", COL_BADGE_BG,
                new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-6f, -6f), new Vector2(24f, 24f));
            badge.GetComponent<Image>().raycastTarget = false;

            var badgeText = MakeLegacyText(badge.transform, "BadgeText",
                "0", 14, COL_WHITE,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(24f, 24f));
            badgeText.GetComponent<Text>().alignment = TextAnchor.MiddleCenter;
            badge.SetActive(false);

            // Highlight border (hidden)
            var highlight = MakePanel(slot.transform, "HighlightBorder", COL_HIGHLIGHT,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(78f, 78f));
            highlight.GetComponent<Image>().raycastTarget = false;
            // Move behind slot content
            highlight.transform.SetAsFirstSibling();
            highlight.SetActive(false);

            // Empty overlay ("+")
            var emptyOverlay = MakeTMP(slot.transform, "EmptyOverlay",
                "+", 36, COL_WHITE,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(72f, 72f));

            // Add PowerUpSlotView and wire
            if (slotViewType != null)
            {
                var view = slot.AddComponent(slotViewType);
                var so = new SerializedObject(view);
                WireField(so, "_iconImage", icon.GetComponent<Image>());
                WireField(so, "_badgeRoot", badge);
                WireField(so, "_badgeText", badgeText.GetComponent<Text>());
                WireField(so, "_highlightBorder", highlight);
                WireField(so, "_button", button);
                WireField(so, "_emptyOverlay", emptyOverlay);
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(view);
            }

            return slot;
        }

        private static RectTransform BuildSafeArea(Transform parent)
        {
            var safeArea = MakeRect(parent, "SafeArea",
                Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);

            var safeAreaType = FindType("SafeAreaHandler");
            if (safeAreaType != null)
                safeArea.gameObject.AddComponent(safeAreaType);

            return safeArea;
        }

        // ================================================================
        //  MARKET-SPECIFIC BUILDERS
        // ================================================================

        private static GameObject BuildBasketPanel(Transform parent)
        {
            // Full-width horizontal bar (runtime repositions below header)
            var panel = MakePanel(parent, "BasketPanel", COL_PANEL_BG,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -80f), new Vector2(0f, 60f));
            var panelRect = panel.GetComponent<RectTransform>();
            panelRect.pivot = new Vector2(0.5f, 1f);
            panel.GetComponent<Image>().raycastTarget = false;

            // Ingredient container (HLG, cells added at runtime)
            var container = MakeRect(panel.transform, "IngredientContainer",
                new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(4f, 2f), new Vector2(-70f, -2f));
            var hlg = container.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlHeight = false;
            hlg.childControlWidth = false;
            hlg.childForceExpandHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.padding = new RectOffset(4, 4, 2, 2);

            // Total count (right side of bar)
            var totalCount = MakeTMP(panel.transform, "TotalCount",
                "0/24", 22, COL_CAURIS,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-8f, 0f), new Vector2(60f, 36f));
            var totalRect = totalCount.GetComponent<RectTransform>();
            totalRect.pivot = new Vector2(1f, 0.5f);

            return panel;
        }

        // ================================================================
        //  KITCHEN-SPECIFIC BUILDERS
        // ================================================================

        private static GameObject BuildRecipeTrackerPanel(Transform parent)
        {
            var panel = MakePanel(parent, "RecipeTrackerPanel", COL_RECIPE_BG,
                new Vector2(0.10f, 1f), new Vector2(0.90f, 1f),
                new Vector2(0f, -100f), new Vector2(0f, 80f));
            panel.GetComponent<Image>().raycastTarget = false;
            var panelRect = panel.GetComponent<RectTransform>();
            panelRect.pivot = new Vector2(0.5f, 1f);

            // Add RecipeTrackerUI
            var trackerType = FindType("RecipeTrackerUI");
            Component trackerComp = null;
            if (trackerType != null)
                trackerComp = panel.AddComponent(trackerType);

            // Title
            MakeTMP(panel.transform, "TitleLabel",
                "INGREDIENTS", 18, COL_CAURIS,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -4f), new Vector2(300f, 24f));

            // Icons row
            var iconsRow = MakeRect(panel.transform, "IconsRow",
                new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.55f),
                Vector2.zero, new Vector2(380f, 104f));
            var hlg = iconsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 16f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlHeight = false;
            hlg.childControlWidth = false;

            var colors = new[] {
                new Color(0.9f, 0.2f, 0.15f), // tomate rouge
                new Color(0.4f, 0.75f, 0.2f), // banane/vert
                new Color(0.3f, 0.55f, 0.85f)  // poisson bleu
            };

            GameObject[] icons = new GameObject[3];
            for (int i = 0; i < 3; i++)
            {
                icons[i] = MakeImage(iconsRow.transform, $"IngredientIcon_{i}",
                    colors[i],
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(100f, 100f));
                icons[i].AddComponent<LayoutElement>().preferredWidth = 100f;
                icons[i].GetComponent<LayoutElement>().preferredHeight = 100f;
                icons[i].GetComponent<Image>().raycastTarget = false;
                icons[i].GetComponent<Image>().preserveAspect = true;
            }

            // Dish name + counter (legacy Text)
            var dishName = MakeLegacyText(panel.transform, "DishNameText",
                "Garba", 16, COL_WHITE,
                new Vector2(0.3f, 0.05f), new Vector2(0.3f, 0.05f),
                new Vector2(0f, 6f), new Vector2(150f, 24f));

            var dishCounter = MakeLegacyText(panel.transform, "DishCounterText",
                "0/5", 22, COL_CAURIS,
                new Vector2(0.7f, 0.05f), new Vector2(0.7f, 0.05f),
                new Vector2(0f, 6f), new Vector2(80f, 30f));

            // Dish icon
            var dishIcon = MakeImage(panel.transform, "DishIcon",
                new Color(0.8f, 0.6f, 0.3f, 0.5f),
                new Vector2(0.92f, 0.5f), new Vector2(0.92f, 0.5f),
                Vector2.zero, new Vector2(40f, 40f));
            dishIcon.GetComponent<Image>().raycastTarget = false;

            // Wire RecipeTrackerUI
            if (trackerComp != null)
            {
                var so = new SerializedObject(trackerComp);
                WireField(so, "_ingredientIcon0", icons[0].GetComponent<Image>());
                WireField(so, "_ingredientIcon1", icons[1].GetComponent<Image>());
                WireField(so, "_ingredientIcon2", icons[2].GetComponent<Image>());
                WireField(so, "_dishNameText", dishName.GetComponent<Text>());
                WireField(so, "_dishCounterText", dishCounter.GetComponent<Text>());
                WireField(so, "_dishIcon", dishIcon.GetComponent<Image>());

                var spriteConfig = FindTileSpriteConfig();
                if (spriteConfig != null)
                    WireField(so, "_tileSpriteConfig", spriteConfig);

                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(trackerComp);
            }

            return panel;
        }

        private static GameObject BuildFireGaugePanel(Transform parent)
        {
            // ── Sprite loading ──
            Sprite sprFrame     = LoadFireGaugeSprite("FireGauge_Frame");
            Sprite sprInnerBG   = LoadFireGaugeSprite("FireGauge_InnerBG");
            Sprite sprFill      = LoadFireGaugeSprite("FireGauge_Fill");
            Sprite sprDrainTrail= LoadFireGaugeSprite("FireGauge_DrainTrail");
            Sprite sprFlames    = LoadFireGaugeSprite("FireGauge_Flames");
            Sprite sprMarmite   = LoadFireGaugeSprite("FireGauge_Marmite");
            Sprite sprTopBadge  = LoadFireGaugeSprite("FireGauge_TopBadge");

            // ── Root panel (right side) ──
            var panel = MakeRect(parent, "FireGaugePanel",
                new Vector2(1f, 0.12f), new Vector2(1f, 0.90f),
                new Vector2(-50f, 0f), new Vector2(100f, 0f));

            var fireGaugeType = FindType("FireGaugeUI");
            Component fireComp = null;
            if (fireGaugeType != null)
                fireComp = panel.gameObject.AddComponent(fireGaugeType);

            // ── Frame (wooden border, 9-sliced if possible) ──
            var frameGO = MakePanelStretched(panel.transform, "Frame", COL_WHITE,
                Vector2.zero, Vector2.one,
                new Vector2(-4f, -4f), new Vector2(4f, 4f));
            var frameImg = frameGO.GetComponent<Image>();
            if (sprFrame != null) { frameImg.sprite = sprFrame; frameImg.type = Image.Type.Sliced; }
            frameImg.raycastTarget = false;

            // ── TopBadge ("FEU" label image) ──
            var badgeGO = new GameObject("TopBadge");
            badgeGO.transform.SetParent(panel.transform, false);
            var badgeRect = badgeGO.AddComponent<RectTransform>();
            badgeRect.anchorMin = new Vector2(0.5f, 1f);
            badgeRect.anchorMax = new Vector2(0.5f, 1f);
            badgeRect.anchoredPosition = new Vector2(0f, 24f);
            badgeRect.sizeDelta = new Vector2(100f, 40f);
            var badgeImg = badgeGO.AddComponent<Image>();
            if (sprTopBadge != null) badgeImg.sprite = sprTopBadge;
            badgeImg.preserveAspect = true;
            badgeImg.raycastTarget = false;

            // ── Bar area (inner background with raffia texture) ──
            var barArea = MakePanel(panel.transform, "BarArea", COL_WHITE,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(46f, 0f));
            var barAreaRect = barArea.GetComponent<RectTransform>();
            barAreaRect.anchorMin = new Vector2(0.5f, 0.04f);
            barAreaRect.anchorMax = new Vector2(0.5f, 0.90f);
            barAreaRect.sizeDelta = new Vector2(46f, 0f);
            barAreaRect.anchoredPosition = Vector2.zero;
            var barAreaImg = barArea.GetComponent<Image>();
            if (sprInnerBG != null) { barAreaImg.sprite = sprInnerBG; barAreaImg.type = Image.Type.Sliced; }
            barAreaImg.raycastTarget = false;

            // ── Drain trail (ghost bar behind fill) ──
            var drainTrail = MakePanelStretched(barArea.transform, "DrainTrailBar", COL_WHITE,
                Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);
            var drainTrailImg = drainTrail.GetComponent<Image>();
            if (sprDrainTrail != null) { drainTrailImg.sprite = sprDrainTrail; drainTrailImg.type = Image.Type.Sliced; }
            drainTrailImg.color = new Color(1f, 1f, 1f, 0.6f);
            drainTrailImg.raycastTarget = false;

            // ── Fill bar (main fire fill with gradient sprite) ──
            var fillBar = MakePanelStretched(barArea.transform, "FillBar", COL_WHITE,
                Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);
            var fillImg = fillBar.GetComponent<Image>();
            if (sprFill != null) { fillImg.sprite = sprFill; fillImg.type = Image.Type.Sliced; }
            fillImg.raycastTarget = false;
            // Note: FireGaugeUI uses anchorMax.y for fill, NOT fillAmount

            // ── Zone markers (thin lines at zone thresholds) ──
            float[] markerPositions = { 0.20f, 0.33f, 0.50f, 0.66f };
            string[] markerNames = { "ColdMarker", "TepidMarker", "OkMarker", "GoodMarker" };
            RectTransform[] markers = new RectTransform[4];
            for (int i = 0; i < 4; i++)
            {
                var marker = MakePanel(barArea.transform, markerNames[i], new Color(0.3f, 0.2f, 0.1f, 0.5f),
                    new Vector2(0f, markerPositions[i]), new Vector2(1f, markerPositions[i]),
                    Vector2.zero, new Vector2(0f, 2f));
                marker.GetComponent<Image>().raycastTarget = false;
                markers[i] = marker.GetComponent<RectTransform>();
            }

            // ── Marmite group (moves vertically with fill level) ──
            // Anchored at bottom of bar area, position.y controlled by code
            var marmiteGroup = new GameObject("MarmiteGroup");
            marmiteGroup.transform.SetParent(barArea.transform, false);
            var mgRect = marmiteGroup.AddComponent<RectTransform>();
            mgRect.anchorMin = new Vector2(0.5f, 0f);
            mgRect.anchorMax = new Vector2(0.5f, 0f);
            mgRect.pivot = new Vector2(0.5f, 0f);
            mgRect.anchoredPosition = Vector2.zero;
            mgRect.sizeDelta = new Vector2(120f, 160f);

            // Flames (child of marmite group, below marmite)
            var flamesGO = new GameObject("FlameSprite");
            flamesGO.transform.SetParent(marmiteGroup.transform, false);
            var flamesRect = flamesGO.AddComponent<RectTransform>();
            flamesRect.anchorMin = new Vector2(0.5f, 0f);
            flamesRect.anchorMax = new Vector2(0.5f, 0f);
            flamesRect.anchoredPosition = new Vector2(0f, 0f);
            flamesRect.sizeDelta = new Vector2(80f, 100f);
            var flamesImg = flamesGO.AddComponent<Image>();
            if (sprFlames != null) flamesImg.sprite = sprFlames;
            flamesImg.preserveAspect = true;
            flamesImg.raycastTarget = false;

            // Marmite (child of marmite group, above flames)
            var marmiteGO = new GameObject("MarmiteImage");
            marmiteGO.transform.SetParent(marmiteGroup.transform, false);
            var marmiteRect = marmiteGO.AddComponent<RectTransform>();
            marmiteRect.anchorMin = new Vector2(0.5f, 0f);
            marmiteRect.anchorMax = new Vector2(0.5f, 0f);
            marmiteRect.anchoredPosition = new Vector2(0f, 70f);
            marmiteRect.sizeDelta = new Vector2(80f, 64f);
            var marmiteImg = marmiteGO.AddComponent<Image>();
            if (sprMarmite != null) marmiteImg.sprite = sprMarmite;
            marmiteImg.preserveAspect = true;
            marmiteImg.raycastTarget = false;

            // ── Danger overlay (full panel, inactive) ──
            var dangerOverlay = MakePanelStretched(panel.transform, "DangerOverlay", COL_DANGER,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dangerOverlay.GetComponent<Image>().raycastTarget = false;
            dangerOverlay.SetActive(false);

            // ── Glow overlay (alpha=0) ──
            var glowOverlay = MakePanelStretched(panel.transform, "GlowOverlay", COL_GLOW,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            glowOverlay.GetComponent<Image>().raycastTarget = false;

            // ── Multiplier text ──
            var multiplierGO = MakeTMP(panel.transform, "MultiplierText",
                "x1", 22, COL_WHITE,
                new Vector2(0.5f, 0.94f), new Vector2(0.5f, 0.94f),
                Vector2.zero, new Vector2(60f, 30f));
            SetTMPBold(multiplierGO);

            // ── Percent text ──
            var percentGO = MakeTMP(panel.transform, "PercentText",
                "0%", 16, COL_WHITE,
                new Vector2(0.5f, 0.02f), new Vector2(0.5f, 0.02f),
                Vector2.zero, new Vector2(60f, 24f));

            // ── Zone label (TMP, hidden by default) ──
            var zoneLabelGO = MakeTMP(panel.transform, "ZoneLabelText",
                "", 28, COL_CAURIS,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-70f, 0f), new Vector2(200f, 40f));
            zoneLabelGO.SetActive(false);

            // ── Timer text (bottom) ──
            MakeTMP(panel.transform, "TimerText",
                "00:32", 16, COL_WHITE,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, -16f), new Vector2(80f, 24f));

            // ── Ember particles ──
            var emberGO = new GameObject("EmberParticles");
            emberGO.transform.SetParent(marmiteGroup.transform, false);
            var emberRect = emberGO.AddComponent<RectTransform>();
            emberRect.anchoredPosition = new Vector2(0f, 40f);
            var ps = emberGO.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.maxParticles = 20;
            main.startLifetime = 1.5f;
            main.startSpeed = 0.5f;
            main.startSize = 0.05f;
            main.startColor = new Color(1f, 0.5f, 0.1f, 0.8f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.loop = true;
            var emission = ps.emission;
            emission.rateOverTime = 5f;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            // ── Wire FireGaugeUI ──
            if (fireComp != null)
            {
                var so = new SerializedObject(fireComp);
                WireField(so, "_fillImage", fillImg);
                WireField(so, "_backgroundImage", barAreaImg);
                WireField(so, "_drainTrailImage", drainTrailImg);
                WireField(so, "_dangerOverlay", dangerOverlay.GetComponent<Image>());
                WireField(so, "_coldMarker", markers[0]);
                WireField(so, "_tepidMarker", markers[1]);
                WireField(so, "_okMarker", markers[2]);
                WireField(so, "_goodMarker", markers[3]);
                WireField(so, "_multiplierText", GetTmpComponent(multiplierGO));
                WireField(so, "_percentText", GetTmpComponent(percentGO));
                WireField(so, "_zoneLabelText", GetTmpComponent(zoneLabelGO));
                WireField(so, "_flameSprite", flamesImg);
                WireField(so, "_marmiteImage", marmiteImg);
                WireField(so, "_marmiteGroup", mgRect);
                WireField(so, "_barAreaRect", barAreaRect);
                WireField(so, "_glowOverlay", glowOverlay.GetComponent<Image>());
                WireField(so, "_emberParticles", ps);
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(fireComp);
            }

            return panel.gameObject;
        }

        /// <summary>Loads a fire gauge sprite by name from the project.</summary>
        private static Sprite LoadFireGaugeSprite(string name)
        {
            // Search as Sprite first
            var guids = AssetDatabase.FindAssets($"{name} t:Sprite");
            if (guids.Length > 0)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[0]);
                var spr = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (spr != null) return spr;
            }
            // Fallback: search as Texture2D
            guids = AssetDatabase.FindAssets($"{name} t:Texture2D");
            if (guids.Length > 0)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[0]);
                return AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            Debug.LogWarning($"[HudPrefabWiring] Fire gauge sprite '{name}' not found. Place it in Sprites/UI/FireGauge/");
            return null;
        }

        private static GameObject BuildActiveBonusPanel(Transform parent)
        {
            var panel = MakeRect(parent, "ActiveBonusPanel",
                new Vector2(0f, 0.80f), new Vector2(0.30f, 0.88f),
                Vector2.zero, Vector2.zero);

            var bonusType = FindType("ActiveBonusUI");
            Component bonusComp = null;
            if (bonusType != null)
                bonusComp = panel.gameObject.AddComponent(bonusType);

            // ── Maggi Badge ──
            var maggiBadge = MakePanel(panel.transform, "MaggiBadge",
                COL_MAGGI,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(10f, 0f), new Vector2(120f, 32f));
            maggiBadge.SetActive(false);

            var maggiLabel = MakeLegacyText(maggiBadge.transform, "MaggiLabel",
                "NEXT x2", 16, COL_WHITE,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(110f, 28f));
            maggiLabel.GetComponent<Text>().alignment = TextAnchor.MiddleCenter;

            // ── Piment Badge ──
            var pimentBadge = MakePanel(panel.transform, "PimentBadge",
                COL_PIMENT,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(140f, 32f));
            pimentBadge.SetActive(false);

            var pimentLabel = MakeLegacyText(pimentBadge.transform, "PimentLabel",
                "x2", 16, COL_WHITE,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(8f, 0f), new Vector2(40f, 28f));

            var pimentTimer = MakeLegacyText(pimentBadge.transform, "PimentTimerText",
                "5.0s", 14, COL_WHITE,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-8f, 0f), new Vector2(50f, 28f));
            pimentTimer.GetComponent<Text>().alignment = TextAnchor.MiddleRight;

            var pimentFillBar = MakePanelStretched(pimentBadge.transform, "PimentFillBar",
                new Color(1f, 1f, 1f, 0.3f),
                new Vector2(0f, 0f), new Vector2(0.5f, 0.15f),
                Vector2.zero, Vector2.zero);
            pimentFillBar.GetComponent<Image>().raycastTarget = false;

            // ── Legendary Badge ──
            var legendaryBadge = MakePanel(panel.transform, "LegendaryBadge",
                COL_LEGENDARY,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-10f, 0f), new Vector2(140f, 32f));
            legendaryBadge.SetActive(false);

            var legendaryLabel = MakeLegacyText(legendaryBadge.transform, "LegendaryLabel",
                "", 16, COL_WHITE,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(8f, 0f), new Vector2(60f, 28f));

            var legendaryTimer = MakeLegacyText(legendaryBadge.transform, "LegendaryTimerText",
                "", 14, COL_WHITE,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-8f, 0f), new Vector2(50f, 28f));
            legendaryTimer.GetComponent<Text>().alignment = TextAnchor.MiddleRight;

            var legendaryFillBar = MakePanelStretched(legendaryBadge.transform, "LegendaryFillBar",
                new Color(1f, 1f, 1f, 0.3f),
                new Vector2(0f, 0f), new Vector2(0.5f, 0.15f),
                Vector2.zero, Vector2.zero);
            legendaryFillBar.GetComponent<Image>().raycastTarget = false;

            // Wire ActiveBonusUI
            if (bonusComp != null)
            {
                var so = new SerializedObject(bonusComp);
                WireField(so, "_maggiBadge", maggiBadge);
                WireField(so, "_maggiLabel", maggiLabel.GetComponent<Text>());
                WireField(so, "_pimentBadge", pimentBadge);
                WireField(so, "_pimentLabel", pimentLabel.GetComponent<Text>());
                WireField(so, "_pimentTimerText", pimentTimer.GetComponent<Text>());
                WireField(so, "_pimentFillBar", pimentFillBar.GetComponent<Image>());
                WireField(so, "_legendaryBadge", legendaryBadge);
                WireField(so, "_legendaryLabel", legendaryLabel.GetComponent<Text>());
                WireField(so, "_legendaryTimerText", legendaryTimer.GetComponent<Text>());
                WireField(so, "_legendaryFillBar", legendaryFillBar.GetComponent<Image>());
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(bonusComp);
            }

            return panel.gameObject;
        }

        // ================================================================
        //  MANAGER UI REFERENCE WIRING
        // ================================================================

        private static void WireManagerUIReferences(string managerTypeName,
            (string fieldName, string canvasName, string childPath)[] refs)
        {
            var managerType = FindType(managerTypeName);
            if (managerType == null) return;

            var manager = UnityEngine.Object.FindAnyObjectByType(
                managerType, FindObjectsInactive.Include) as MonoBehaviour;
            if (manager == null) return;

            var so = new SerializedObject(manager);
            foreach (var (fieldName, canvasName, childPath) in refs)
            {
                var canvasGO = FindInScene(canvasName);
                if (canvasGO == null) continue;

                var child = canvasGO.transform.Find($"SafeArea/{childPath}");
                if (child != null)
                    WireField(so, fieldName, child.gameObject);
            }
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(manager);
        }

        // ================================================================
        //  UI PRIMITIVE HELPERS
        // ================================================================

        private static GameObject MakePanel(Transform parent, string name, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;
            go.AddComponent<Image>().color = color;
            return go;
        }

        private static GameObject MakePanelStretched(Transform parent, string name, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            go.AddComponent<Image>().color = color;
            return go;
        }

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

        private static GameObject MakeImage(Transform parent, string name, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;
            go.AddComponent<Image>().color = color;
            return go;
        }

        /// <summary>Creates a TextMeshProUGUI element via reflection.</summary>
        private static GameObject MakeTMP(Transform parent, string name,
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

            if (TmpType != null)
            {
                var tmp = go.AddComponent(TmpType);
                TmpType.GetProperty("text")?.SetValue(tmp, text);
                TmpType.GetProperty("fontSize")?.SetValue(tmp, (float)fontSize);
                TmpType.GetProperty("color")?.SetValue(tmp, color);
                // TextAlignmentOptions.Center = 514
                var alignProp = TmpType.GetProperty("alignment");
                if (alignProp != null && Enum.IsDefined(alignProp.PropertyType, 514))
                    alignProp.SetValue(tmp, Enum.ToObject(alignProp.PropertyType, 514));
            }
            return go;
        }

        // Overload for RectTransform parent
        private static GameObject MakeTMP(RectTransform parent, string name,
            string text, int fontSize, Color color,
            Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 sizeDelta)
            => MakeTMP(parent.transform, name, text, fontSize, color,
                anchorMin, anchorMax, anchoredPos, sizeDelta);

        /// <summary>Creates a legacy UnityEngine.UI.Text element.</summary>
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
            t.raycastTarget = false;

            return go;
        }

        // ================================================================
        //  UTILITY HELPERS
        // ================================================================

        private static void WireField(SerializedObject so, string fieldName, UnityEngine.Object obj)
        {
            if (obj == null) return;
            var prop = so.FindProperty(fieldName);
            if (prop != null)
                prop.objectReferenceValue = obj;
            else
                Debug.LogWarning($"[HudPrefabWiring] Field '{fieldName}' not found on {so.targetObject.GetType().Name}");
        }

        private static Component GetTmpComponent(GameObject go)
        {
            if (go == null || TmpType == null) return null;
            return go.GetComponent(TmpType);
        }

        private static void SetTMPBold(GameObject tmpGO)
        {
            if (tmpGO == null || TmpType == null) return;
            var tmp = tmpGO.GetComponent(TmpType);
            if (tmp == null) return;
            // FontStyles.Bold = 1
            var stylesProp = TmpType.GetProperty("fontStyle");
            if (stylesProp != null && Enum.IsDefined(stylesProp.PropertyType, 1))
                stylesProp.SetValue(tmp, Enum.ToObject(stylesProp.PropertyType, 1));
        }

        private static GameObject FindOrCreateCanvas(string canvasName)
        {
            var existing = FindInScene(canvasName);
            if (existing != null)
            {
                // Remove old script components but keep the canvas base
                RemoveComponentByName(existing, "MarketHudUI");
                RemoveComponentByName(existing, "KitchenHudUI");
                // Keep Canvas, CanvasScaler, GraphicRaycaster
                return existing;
            }

            var go = new GameObject(canvasName);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(REF_W, REF_H);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();

            return go;
        }

        private static Component AddComponentByName(GameObject go, string typeName)
        {
            var type = FindType(typeName);
            if (type == null)
            {
                Debug.LogWarning($"[HudPrefabWiring] Type '{typeName}' not found.");
                return null;
            }
            // Remove existing first
            var existing = go.GetComponent(type);
            if (existing != null)
                UnityEngine.Object.DestroyImmediate(existing);

            return go.AddComponent(type);
        }

        private static void RemoveComponentByName(GameObject go, string typeName)
        {
            var type = FindType(typeName);
            if (type == null) return;
            var comp = go.GetComponent(type);
            if (comp != null)
                UnityEngine.Object.DestroyImmediate(comp);
        }

        private static void ClearChildren(Transform parent)
        {
            // Destroy all children except Canvas/CanvasScaler/GraphicRaycaster on root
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

        private static GameObject FindInScene(string goName)
        {
            var go = GameObject.Find(goName);
            if (go != null) return go;

            // Search inactive
            var all = Resources.FindObjectsOfTypeAll<GameObject>();
            return Array.Find(all, g => g.name == goName && g.scene.IsValid());
        }

        private static UnityEngine.Object FindTileSpriteConfig()
        {
            var guids = AssetDatabase.FindAssets("t:SO_TileSpriteConfig");
            if (guids.Length == 0)
            {
                // Fallback: search by name
                guids = AssetDatabase.FindAssets("TileSpriteConfig");
            }
            if (guids.Length > 0)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[0]);
                return AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path);
            }
            Debug.LogWarning("[HudPrefabWiring] SO_TileSpriteConfig not found.");
            return null;
        }

        private static GameObject FindPrefab(string prefabName)
        {
            var guids = AssetDatabase.FindAssets($"{prefabName} t:Prefab");
            if (guids.Length > 0)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[0]);
                return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            return null;
        }

        private static void SaveChildAsPrefab(string canvasName, string childPath, string savePath)
        {
            var canvasGO = FindInScene(canvasName);
            if (canvasGO == null) return;

            var child = canvasGO.transform.Find(childPath);
            if (child == null)
            {
                Debug.LogWarning($"[HudPrefabWiring] Child '{childPath}' not found in '{canvasName}'");
                return;
            }

            PrefabUtility.SaveAsPrefabAsset(child.gameObject, savePath);
            Debug.Log($"[HudPrefabWiring] Saved prefab: {savePath}");
        }

        /// <summary>
        /// Creates a DishFlyToMarmiteAnimator on the kitchen canvas with a pool container
        /// and wires it to the marmite target from the fire gauge panel.
        /// </summary>
        private static Component BuildDishFlyToMarmiteAnimator(GameObject canvasGO, GameObject fireGaugePanel)
        {
            var animType = FindType("DishFlyToMarmiteAnimator");
            if (animType == null)
            {
                Debug.LogWarning("[HudPrefabWiring] DishFlyToMarmiteAnimator type not found. Skipping.");
                return null;
            }

            // Pool container for flying icons (stretches across canvas)
            var container = MakeRect(canvasGO.transform, "DishFlyIconContainer",
                Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);
            container.SetAsLastSibling();

            var animComp = canvasGO.AddComponent(animType);
            var so = new SerializedObject(animComp);
            WireField(so, "_poolContainer", container);

            // Reuse the same FlyingIngredientIcon prefab from the market fly system
            var flyPrefab = FindPrefab("FlyingIngredientIcon");
            if (flyPrefab != null)
                WireField(so, "_flyingIconPrefab", flyPrefab);
            else
                Debug.LogWarning("[HudPrefabWiring] FlyingIngredientIcon prefab not found for DishFlyToMarmiteAnimator.");

            // Wire marmite target from the fire gauge panel
            if (fireGaugePanel != null)
            {
                var marmiteImg = fireGaugePanel.transform.Find("BarArea/MarmiteGroup/MarmiteImage");
                if (marmiteImg != null)
                    WireField(so, "_marmiteTarget", marmiteImg.GetComponent<RectTransform>());
                else
                    Debug.LogWarning("[HudPrefabWiring] MarmiteImage not found in fire gauge hierarchy.");
            }

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(animComp);

            Debug.Log("[HudPrefabWiring] DishFlyToMarmiteAnimator wired on KitchenHud_Canvas.");
            return animComp;
        }

        private static Type FindType(string typeName) =>
            AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                .FirstOrDefault(t => t.Name == typeName && typeof(Component).IsAssignableFrom(t));
    }
}
