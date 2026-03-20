using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Unified editor tool that builds and wires all 3 HUD canvases (Market, Kitchen, Beverage)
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

        // Liquid gauge palette
        private static readonly Color COL_LIQUID_BAR_BG = new(0.10f, 0.15f, 0.25f, 0.90f);
        private static readonly Color COL_LIQUID_FILL   = new(0.20f, 0.55f, 0.90f, 1.00f); // bleu
        private static readonly Color COL_FROZEN_BG     = new(0.10f, 0.35f, 0.65f, 0.88f);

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
            BuildBeverageHud();
            EnsureGameFlowUI();

            EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            EditorUtility.DisplayDialog("HUD Build Complete",
                $"Nettoyage: {cleaned} ancien(s) objet(s) supprime(s).\n\n" +
                "Les 3 HUD canvases ont ete construits et wires:\n\n" +
                "- MarketHud_Canvas (basket, moves, power-ups)\n" +
                "- KitchenHud_Canvas (recipe, fire gauge, bonus, score)\n" +
                "- BeverageHud_Canvas (recipe, liquid gauge, timer)\n\n" +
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
            string[] hudCanvases = { "MarketHud_Canvas", "KitchenHud_Canvas", "BeverageHud_Canvas" };

            // ── 1. Destroy old/duplicate HUD objects not inside our 3 canvases ──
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
                "Sprint10UI_Canvas", "BeverageBg_Canvas",
                // Legacy deprecated
                "SharedLevelHUD",
            };

            // Exclude both our HUD canvases AND UICanvas (which has RecapScreen, etc.)
            string[] safeParents = {
                "MarketHud_Canvas", "KitchenHud_Canvas", "BeverageHud_Canvas",
                "UICanvas",
            };

            foreach (var name in oldObjectNames)
            {
                count += DestroyAllByName(name, excludeParents: safeParents);
            }

            // ── 2. Deep-clean all children of gameplay sections ──
            // MarketSection/KitchenSection/BeverageSection should ONLY contain
            // grid controllers, game managers, and world-space game objects.
            // Any Canvas, Image, Text, TMP, or HUD component is old UI.
            string[] sectionNames = { "MarketSection", "KitchenSection", "BeverageSection" };
            foreach (var sectionName in sectionNames)
            {
                var section = FindInScene(sectionName);
                if (section == null) continue;

                count += DestroyUIChildrenRecursive(section.transform, maxDepth: 2);
            }

            // ── 3. Clean old standalone root-level HUD objects ──
            // Search all root GameObjects for ones that have HUD scripts but
            // aren't our 3 HUD canvases or UICanvas
            string[] keepRoots = {
                "MarketHud_Canvas", "KitchenHud_Canvas", "BeverageHud_Canvas",
                "UICanvas", "Canvas_Map", "Canvas_RecipeBook", "Canvas_Gallery",
                "Canvas_Subtitle", "Canvas_Hostess", "LevelFlowManager",
                "EventSystem", "Main Camera", "Directional Light",
            };
            var hudScriptNames = new[]
            {
                "BasketUI", "FireGaugeUI", "RecipeTrackerUI", "ActiveBonusUI",
                "PowerUpSlotsHUD", "MarketHudUI", "KitchenHudUI", "BeverageHudUI",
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
                "MarketGrid", "KitchenGrid", "BeverageGrid",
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
                        "MarketHud_Canvas", "KitchenHud_Canvas", "BeverageHud_Canvas"))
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

            // ── Basket Panel (left side) ────────────────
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

        [MenuItem("Mamie Cuisine/HUD/Build Beverage HUD")]
        public static void BuildBeverageHud()
        {
            if (PlayModeGuard()) return;
            // Clean old beverage background canvas
            DestroyAllByName("BeverageBg_Canvas");

            var canvas = FindOrCreateCanvas("BeverageHud_Canvas");
            ClearChildren(canvas.transform);

            var hudUI = AddComponentByName(canvas, "BeverageHudUI");

            if (canvas.GetComponent<CanvasGroup>() == null)
                canvas.AddComponent<CanvasGroup>();

            var safeArea = BuildSafeArea(canvas.transform);

            // ── Header Bar ──────────────────────────────
            var header = BuildSharedHeaderBar(safeArea.transform);
            var centerSection = header.transform.Find("CenterSection");

            MakeTMP(centerSection, "ObjectiveLabel",
                "BOISSON  OBJECTIF  0/1", 22, COL_WHITE,
                new Vector2(0.5f, 0.65f), new Vector2(0.5f, 0.65f),
                Vector2.zero, new Vector2(500f, 40f));

            var drinkIcon = MakeImage(centerSection, "DrinkIcon",
                new Color(0.85f, 0.45f, 0.15f, 1f),
                new Vector2(0.85f, 0.5f), new Vector2(0.85f, 0.5f),
                Vector2.zero, new Vector2(40f, 40f));

            // ── Recipe Panel (below header) ─────────────
            var recipePanel = BuildBeverageRecipePanel(safeArea.transform);

            // ── Stage Boss Label ────────────────────────
            MakeTMP(safeArea.transform, "StageBossLabel",
                "STAGE BOSS", 24, COL_CAURIS,
                new Vector2(0.5f, 0.82f), new Vector2(0.5f, 0.82f),
                new Vector2(0f, -10f), new Vector2(300f, 40f));

            // ── Counter Container (runtime populated) ───
            var counterContainer = MakeRect(safeArea.transform, "CounterContainer",
                new Vector2(0.05f, 0.40f), new Vector2(0.25f, 0.75f),
                Vector2.zero, Vector2.zero);
            var vlg = counterContainer.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlHeight = false;
            vlg.childControlWidth = false;
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = false;

            // ── Liquid Gauge Panel (right) ──────────────
            var liquidGaugePanel = BuildLiquidGaugePanel(safeArea.transform);

            // ── Score Display ───────────────────────────
            var scoreText = MakeTMP(safeArea.transform, "ScoreText",
                "0", 36, COL_CAURIS,
                new Vector2(0.5f, 0.06f), new Vector2(0.5f, 0.06f),
                new Vector2(0f, 80f), new Vector2(200f, 50f));

            // ── Frozen Indicator ────────────────────────
            var frozenIndicator = BuildFrozenIndicator(safeArea.transform);

            // ── Power-Up Slots Bar (bottom) ─────────────
            BuildPowerUpSlotsBar(safeArea.transform);

            // ── Wire BeverageHudUI ──────────────────────
            if (hudUI != null)
            {
                var so = new SerializedObject(hudUI);
                WireField(so, "_counterContainer", counterContainer);
                WireField(so, "_scoreText", GetTmpComponent(scoreText));

                // Liquid gauge elements
                var liquidFill = liquidGaugePanel.transform.Find("LiquidBarBg/LiquidFill");
                if (liquidFill != null)
                    WireField(so, "_liquidFillImage", liquidFill.GetComponent<Image>());

                var dangerOverlay = liquidGaugePanel.transform.Find("DangerOverlay");
                if (dangerOverlay != null)
                    WireField(so, "_dangerOverlay", dangerOverlay.GetComponent<Image>());

                var timerText = liquidGaugePanel.transform.Find("TimerText");
                if (timerText != null)
                    WireField(so, "_timerText", GetTmpComponent(timerText.gameObject));

                WireField(so, "_frozenIndicator", frozenIndicator);

                // Wire counter prefab (existing BeverageCounterRow.prefab)
                var counterPrefab = FindPrefab("BeverageCounterRow");
                if (counterPrefab != null)
                    WireField(so, "_counterPrefab", counterPrefab);

                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(hudUI);
            }

            MarkDirty(canvas);
            Debug.Log("[HudPrefabWiring] BeverageHud_Canvas built and wired.");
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
            if (FindInScene("RecapScreen") != null) return;
            if (parent == null) { Debug.LogWarning("[HudPrefabWiring] UICanvas not found — cannot create RecapScreen"); return; }

            var recapType = FindType("MarketRecapUI");

            // Build a simple recap screen panel
            var recap = MakePanel(parent, "RecapScreen", new Color(0f, 0f, 0f, 0.85f),
                Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);
            recap.SetActive(false);

            // Title
            var title = MakeTMP(recap.transform, "TitleText",
                "Marche Termine", 36, COL_CAURIS,
                new Vector2(0.5f, 0.85f), new Vector2(0.5f, 0.85f),
                Vector2.zero, new Vector2(600f, 60f));

            // Reason text
            var reason = MakeTMP(recap.transform, "ReasonText",
                "Panier plein! (24/24)", 24, COL_WHITE,
                new Vector2(0.5f, 0.78f), new Vector2(0.5f, 0.78f),
                Vector2.zero, new Vector2(600f, 40f));

            // Ingredient list container
            var listContainer = MakeRect(recap.transform, "IngredientList",
                new Vector2(0.1f, 0.25f), new Vector2(0.9f, 0.72f),
                Vector2.zero, Vector2.zero);
            var vlg = listContainer.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlHeight = false;
            vlg.childControlWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = true;

            // Continue button
            var btnGO = MakePanel(recap.transform, "ContinueButton",
                new Color(0.30f, 0.75f, 0.30f, 1f),
                new Vector2(0.25f, 0.08f), new Vector2(0.75f, 0.18f),
                Vector2.zero, Vector2.zero);
            var btn = btnGO.AddComponent<Button>();
            MakeTMP(btnGO.transform, "BtnText",
                "CONTINUER", 28, COL_WHITE,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(300f, 50f));

            // Ingredient item prefab (inline — NameText + CountText + StatusText)
            var itemPrefab = BuildIngredientItemPrefab(recap.transform);
            itemPrefab.SetActive(false);

            // Add MarketRecapUI and wire
            if (recapType != null)
            {
                var recapComp = recap.AddComponent(recapType);
                var so = new SerializedObject(recapComp);
                WireField(so, "_titleText", GetTmpComponent(title));
                WireField(so, "_reasonText", GetTmpComponent(reason));
                WireField(so, "_ingredientListContainer", listContainer);
                WireField(so, "_ingredientItemPrefab", itemPrefab);
                WireField(so, "_continueButton", btn);
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(recapComp);
            }

            Debug.Log("[HudPrefabWiring] RecapScreen created in UICanvas.");
        }

        private static GameObject BuildIngredientItemPrefab(Transform parent)
        {
            var item = MakeRect(parent, "IngredientItemPrefab",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(800f, 48f));
            item.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;

            var hlg = item.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlHeight = false;
            hlg.childControlWidth = false;

            // NameText
            var nameGO = MakeTMP(item, "NameText",
                "Ingredient", 22, COL_WHITE,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(300f, 40f));
            nameGO.AddComponent<LayoutElement>().preferredWidth = 300f;

            // CountText
            var countGO = MakeTMP(item, "CountText",
                "0/8", 22, COL_WHITE,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(100f, 40f));
            countGO.AddComponent<LayoutElement>().preferredWidth = 100f;

            // StatusText
            var statusGO = MakeTMP(item, "StatusText",
                "OK", 18, COL_CAURIS,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(150f, 40f));
            statusGO.AddComponent<LayoutElement>().preferredWidth = 150f;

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
            // Wire _victoryScreen, _defeatScreen, _resultsSection, _introSection,
            // and all section references that may have been broken.
            var flowType = FindType("LevelFlowManager");
            if (flowType != null)
            {
                var flowManager = UnityEngine.Object.FindAnyObjectByType(
                    flowType, FindObjectsInactive.Include) as MonoBehaviour;
                if (flowManager != null)
                {
                    var so = new SerializedObject(flowManager);

                    // Result screens
                    var resultsSection = FindInScene("ResultsSection");
                    if (resultsSection != null)
                        WireField(so, "_resultsSection", resultsSection);

                    var victoryScreen = FindInScene("VictoryScreen");
                    if (victoryScreen != null)
                        WireField(so, "_victoryScreen", victoryScreen);

                    var defeatScreen = FindInScene("DefeatScreen");
                    if (defeatScreen != null)
                        WireField(so, "_defeatScreen", defeatScreen);

                    // Sections
                    var introSection = FindInScene("IntroScreen");
                    if (introSection != null)
                        WireField(so, "_introSection", introSection);

                    var marketSection = FindInScene("MarketSection");
                    if (marketSection != null)
                        WireField(so, "_marketSection", marketSection);

                    var kitchenSection = FindInScene("KitchenSection");
                    if (kitchenSection != null)
                        WireField(so, "_kitchenSection", kitchenSection);

                    var beverageSection = FindInScene("BeverageSection");
                    if (beverageSection != null)
                        WireField(so, "_beverageSection", beverageSection);

                    // HUD canvases
                    var beverageHud = FindInScene("BeverageHud_Canvas");
                    if (beverageHud != null)
                        WireField(so, "_beverageHudCanvas", beverageHud);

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
            SaveChildAsPrefab("BeverageHud_Canvas", "SafeArea/LiquidGaugePanel", basePath + "LiquidGaugePanel.prefab");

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
            // Left-side panel (code will reposition to right at runtime)
            var panel = MakePanel(parent, "BasketPanel", COL_PANEL_BG,
                new Vector2(0f, 0.10f), new Vector2(0f, 0.90f),
                new Vector2(75f, 0f), new Vector2(150f, 0f));
            panel.GetComponent<Image>().raycastTarget = false;

            // Panier title
            MakeTMP(panel.transform, "PanierTitle",
                "PANIER", 20, COL_CAURIS,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -12f), new Vector2(130f, 32f));

            // Ingredient container (VLG, rows added at runtime)
            var container = MakeRect(panel.transform, "IngredientContainer",
                new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(0f, 46f), new Vector2(0f, -70f));
            var vlg = container.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 4f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlHeight = false;
            vlg.childControlWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = false;
            vlg.padding = new RectOffset(6, 6, 4, 4);

            // Total count
            MakeTMP(panel.transform, "TotalCount",
                "0/24", 18, COL_WHITE,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 14f), new Vector2(80f, 28f));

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
                Vector2.zero, new Vector2(200f, 52f));
            var hlg = iconsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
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
                    Vector2.zero, new Vector2(48f, 48f));
                icons[i].AddComponent<LayoutElement>().preferredWidth = 48f;
                icons[i].GetComponent<LayoutElement>().preferredHeight = 48f;
                icons[i].GetComponent<Image>().raycastTarget = false;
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
            // Right side vertical panel
            var panel = MakeRect(parent, "FireGaugePanel",
                new Vector2(1f, 0.15f), new Vector2(1f, 0.85f),
                new Vector2(-45f, 0f), new Vector2(80f, 0f));

            var fireGaugeType = FindType("FireGaugeUI");
            Component fireComp = null;
            if (fireGaugeType != null)
                fireComp = panel.gameObject.AddComponent(fireGaugeType);

            // FEU label
            MakeTMP(panel, "FeuLabel",
                "FEU", 16, COL_CAURIS,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, 20f), new Vector2(60f, 24f));

            // Bar background
            var barBg = MakePanel(panel.transform, "BarBackground", COL_FIRE_BAR_BG,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(36f, 0f));
            // Stretch vertically within panel
            var barBgRect = barBg.GetComponent<RectTransform>();
            barBgRect.anchorMin = new Vector2(0.5f, 0.08f);
            barBgRect.anchorMax = new Vector2(0.5f, 0.88f);
            barBgRect.sizeDelta = new Vector2(36f, 0f);
            barBgRect.anchoredPosition = Vector2.zero;
            barBg.GetComponent<Image>().raycastTarget = false;

            // Fill bar (filled vertical)
            var fillBar = MakePanelStretched(barBg.transform, "FillBar", COL_FIRE_FILL,
                Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);
            var fillImg = fillBar.GetComponent<Image>();
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Vertical;
            fillImg.fillOrigin = 0; // Bottom
            fillImg.fillAmount = 0.50f;
            fillImg.raycastTarget = false;

            // Zone markers (horizontal lines at %)
            float[] markerPositions = { 0.20f, 0.33f, 0.50f, 0.66f };
            string[] markerNames = { "ColdMarker", "TepidMarker", "OkMarker", "GoodMarker" };
            RectTransform[] markers = new RectTransform[4];
            for (int i = 0; i < 4; i++)
            {
                var marker = MakePanel(barBg.transform, markerNames[i], COL_MARKER,
                    new Vector2(0f, markerPositions[i]), new Vector2(1f, markerPositions[i]),
                    Vector2.zero, new Vector2(0f, 2f));
                marker.GetComponent<Image>().raycastTarget = false;
                markers[i] = marker.GetComponent<RectTransform>();
            }

            // Danger overlay (full panel, inactive)
            var dangerOverlay = MakePanelStretched(panel.transform, "DangerOverlay", COL_DANGER,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dangerOverlay.GetComponent<Image>().raycastTarget = false;
            dangerOverlay.SetActive(false);

            // Glow overlay (alpha=0)
            var glowOverlay = MakePanelStretched(panel.transform, "GlowOverlay", COL_GLOW,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            glowOverlay.GetComponent<Image>().raycastTarget = false;

            // Multiplier text (legacy Text)
            var multiplierText = MakeLegacyText(panel.transform, "MultiplierText",
                "x1", 20, COL_WHITE,
                new Vector2(0.5f, 0.92f), new Vector2(0.5f, 0.92f),
                new Vector2(0f, -8f), new Vector2(60f, 28f));

            // Percent text (legacy Text)
            var percentText = MakeLegacyText(panel.transform, "PercentText",
                "0%", 14, COL_WHITE,
                new Vector2(0.5f, 0.06f), new Vector2(0.5f, 0.06f),
                new Vector2(0f, 8f), new Vector2(60f, 24f));

            // Zone label (TMP, hidden by default)
            var zoneLabelGO = MakeTMP(panel.transform, "ZoneLabelText",
                "", 28, COL_CAURIS,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-60f, 0f), new Vector2(200f, 40f));
            zoneLabelGO.SetActive(false);

            // Flame sprite (top)
            var flameSprite = MakeImage(panel.transform, "FlameSprite",
                COL_FLAME,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, 6f), new Vector2(32f, 40f));
            flameSprite.GetComponent<Image>().raycastTarget = false;

            // Timer text
            MakeTMP(panel.transform, "TimerText",
                "00:32", 16, COL_WHITE,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, -14f), new Vector2(80f, 24f));

            // Ember particles
            var emberGO = new GameObject("EmberParticles");
            emberGO.transform.SetParent(panel.transform, false);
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
            // Stop by default
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            // Wire FireGaugeUI
            if (fireComp != null)
            {
                var so = new SerializedObject(fireComp);
                WireField(so, "_fillImage", fillImg);
                WireField(so, "_backgroundImage", barBg.GetComponent<Image>());
                WireField(so, "_dangerOverlay", dangerOverlay.GetComponent<Image>());
                WireField(so, "_coldMarker", markers[0]);
                WireField(so, "_tepidMarker", markers[1]);
                WireField(so, "_okMarker", markers[2]);
                WireField(so, "_goodMarker", markers[3]);
                WireField(so, "_multiplierText", multiplierText.GetComponent<Text>());
                WireField(so, "_percentText", percentText.GetComponent<Text>());
                WireField(so, "_zoneLabelText", GetTmpComponent(zoneLabelGO));
                WireField(so, "_flameSprite", flameSprite.GetComponent<Image>());
                WireField(so, "_glowOverlay", glowOverlay.GetComponent<Image>());
                WireField(so, "_emberParticles", ps);
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(fireComp);
            }

            return panel.gameObject;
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
        //  BEVERAGE-SPECIFIC BUILDERS
        // ================================================================

        private static GameObject BuildBeverageRecipePanel(Transform parent)
        {
            var panel = MakePanel(parent, "RecipePanel", COL_RECIPE_BG,
                new Vector2(0.05f, 1f), new Vector2(0.95f, 1f),
                new Vector2(0f, -100f), new Vector2(0f, 70f));
            panel.GetComponent<Image>().raycastTarget = false;
            var panelRect = panel.GetComponent<RectTransform>();
            panelRect.pivot = new Vector2(0.5f, 1f);

            // Title
            MakeTMP(panel.transform, "TitleLabel",
                "BOISSON", 18, COL_CAURIS,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -4f), new Vector2(200f, 24f));

            // Icons row
            var iconsRow = MakeRect(panel.transform, "IconsRow",
                new Vector2(0.5f, 0.4f), new Vector2(0.5f, 0.4f),
                Vector2.zero, new Vector2(250f, 48f));
            var hlg = iconsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlHeight = false;
            hlg.childControlWidth = false;

            var colors = new[] {
                new Color(0.95f, 0.85f, 0.15f), // citron
                new Color(1.00f, 0.60f, 0.10f), // orange
                new Color(0.30f, 0.75f, 0.35f), // menthe
                new Color(0.70f, 0.90f, 1.00f)  // glacon
            };
            for (int i = 0; i < 4; i++)
            {
                var icon = MakeImage(iconsRow.transform, $"BevIngredientIcon_{i}",
                    colors[i],
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(40f, 40f));
                icon.AddComponent<LayoutElement>().preferredWidth = 40f;
                icon.GetComponent<LayoutElement>().preferredHeight = 40f;
                icon.GetComponent<Image>().raycastTarget = false;
            }

            return panel;
        }

        private static GameObject BuildLiquidGaugePanel(Transform parent)
        {
            var panel = MakeRect(parent, "LiquidGaugePanel",
                new Vector2(1f, 0.15f), new Vector2(1f, 0.85f),
                new Vector2(-45f, 0f), new Vector2(80f, 0f));

            // REMPLISSAGE label
            MakeTMP(panel, "RemplissageLabel",
                "REMPLISSAGE", 12, new Color(0.5f, 0.7f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, 20f), new Vector2(80f, 20f));

            // Bar background
            var barBg = MakePanel(panel.transform, "LiquidBarBg", COL_LIQUID_BAR_BG,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(36f, 0f));
            var barBgRect = barBg.GetComponent<RectTransform>();
            barBgRect.anchorMin = new Vector2(0.5f, 0.08f);
            barBgRect.anchorMax = new Vector2(0.5f, 0.88f);
            barBgRect.sizeDelta = new Vector2(36f, 0f);
            barBgRect.anchoredPosition = Vector2.zero;
            barBg.GetComponent<Image>().raycastTarget = false;

            // Fill bar (filled vertical, blue)
            var fillBar = MakePanelStretched(barBg.transform, "LiquidFill", COL_LIQUID_FILL,
                Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);
            var fillImg = fillBar.GetComponent<Image>();
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Vertical;
            fillImg.fillOrigin = 0;
            fillImg.fillAmount = 0.30f;
            fillImg.raycastTarget = false;

            // Danger overlay (inactive)
            var dangerOverlay = MakePanelStretched(panel.transform, "DangerOverlay", COL_DANGER,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dangerOverlay.GetComponent<Image>().raycastTarget = false;
            dangerOverlay.SetActive(false);

            // Timer text
            MakeTMP(panel, "TimerText",
                "02:00", 16, COL_WHITE,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, -14f), new Vector2(80f, 24f));

            // Water level icon (placeholder blue drop)
            MakeImage(panel.transform, "WaterIcon",
                COL_LIQUID_FILL,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, 6f), new Vector2(24f, 32f));

            return panel.gameObject;
        }

        private static GameObject BuildFrozenIndicator(Transform parent)
        {
            var go = MakeRect(parent, "FrozenIndicator",
                new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.55f),
                Vector2.zero, new Vector2(400f, 80f));

            MakePanelStretched(go.transform, "FrozenBg", COL_FROZEN_BG,
                Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);

            MakeTMP(go.transform, "FrozenText",
                "ROBINET GELE", 32, COL_WHITE,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(380f, 60f));

            go.gameObject.SetActive(false);
            return go.gameObject;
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
                RemoveComponentByName(existing, "BeverageHudUI");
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

        private static Type FindType(string typeName) =>
            AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                .FirstOrDefault(t => t.Name == typeName && typeof(Component).IsAssignableFrom(t));
    }
}
