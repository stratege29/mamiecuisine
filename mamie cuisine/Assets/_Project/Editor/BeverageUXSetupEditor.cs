using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Builds the complete Beverage stage UI in the scene according to plan-boisson.md:
    ///
    ///   BeverageHud_Canvas (Screen Space Overlay)
    ///     ├─ DarkBackground         (full screen, semi-transparent)
    ///     ├─ ContainerSection       (upper 60%, centered)
    ///     │   ├─ ContainerFrame     (glass shape, dark border)
    ///     │   ├─ LiquidFill         (Image.Filled vertical, rises from bottom)
    ///     │   ├─ LiquidOverlay      (color tint matching the drink)
    ///     │   ├─ FaucetArea         (top of container, robinet)
    ///     │   │   └─ FaucetIcon
    ///     │   └─ DangerOverlay      (red flash when liquid > 75%, inactive)
    ///     ├─ RecipePanel            (bottom area, recipe counters)
    ///     │   ├─ RecipeTitle
    ///     │   └─ RecipeCounters     (VerticalLayoutGroup, filled at runtime)
    ///     ├─ TopHUD
    ///     │   ├─ TimerText          (center-top)
    ///     │   └─ ScoreText          (right-top)
    ///     └─ FrozenIndicator        (center, "❄ GELÉ ❄", inactive)
    ///
    /// Also rebuilds BeverageSection with a proper background panel so the
    /// game world (skybox) is covered.
    ///
    /// Menu: Mamie Cuisine → Beverage → Build Full Beverage UX
    /// </summary>
    public static class BeverageUXSetupEditor
    {
        // ── Reference resolution (portrait mobile) ──────────────────────
        private const float REF_W = 1080f;
        private const float REF_H = 1920f;

        // ── Palette ──────────────────────────────────────────────────────
        private static readonly Color COL_BG           = new Color(0.05f, 0.05f, 0.10f, 0.92f);
        private static readonly Color COL_CONTAINER_BG = new Color(0.10f, 0.14f, 0.22f, 0.95f);
        private static readonly Color COL_CONTAINER_BORDER = new Color(0.30f, 0.45f, 0.70f, 1.00f);
        private static readonly Color COL_LIQUID       = new Color(0.85f, 0.12f, 0.15f, 0.80f); // rouge bissap par défaut
        private static readonly Color COL_LIQUID_DARK  = new Color(0.55f, 0.07f, 0.09f, 0.60f);
        private static readonly Color COL_FAUCET       = new Color(0.50f, 0.65f, 0.85f, 1.00f);
        private static readonly Color COL_DANGER       = new Color(0.90f, 0.10f, 0.10f, 0.20f);
        private static readonly Color COL_FROZEN       = new Color(0.50f, 0.80f, 1.00f, 0.90f);
        private static readonly Color COL_RECIPE_BG    = new Color(0.08f, 0.10f, 0.16f, 0.90f);
        private static readonly Color COL_BAR_BG       = new Color(0.20f, 0.20f, 0.28f, 1.00f);
        private static readonly Color COL_BAR_FILL     = new Color(0.25f, 0.75f, 0.40f, 1.00f);
        private static readonly Color COL_WHITE        = Color.white;
        private static readonly Color COL_GOLD         = new Color(1.00f, 0.82f, 0.20f, 1.00f);
        private static readonly Color COL_SECTION_BG   = new Color(0.04f, 0.04f, 0.08f, 1.00f);

        // ── TMP type (reflection) ────────────────────────────────────────
        private static Type _tmpType;
        private static Type TmpType => _tmpType ??= FindType("TextMeshProUGUI");

        // ────────────────────────────────────────────────────────────────
        //  Menu entry
        // ────────────────────────────────────────────────────────────────

        /// <summary>
        /// Makes the container inner area transparent so world-space tiles show through.
        /// Run this after "Build Full Beverage UX" if tiles are hidden behind the canvas.
        /// </summary>
        [MenuItem("Mamie Cuisine/Beverage/Fix Canvas Transparency (show tiles)")]
        public static void FixCanvasTransparency()
        {
            int count = 0;
            // ContainerBorder fills its entire rect with opaque blue → must be transparent
            count += SetImageAlpha("ContainerBorder",    0.00f);
            count += SetImageAlpha("ContainerBg",        0.00f); // inner bg → transparent
            count += SetImageAlpha("LiquidFill",         0.28f); // semi-transparent overlay on tiles
            count += SetImageAlpha("LiquidDepthOverlay", 0.15f);
            count += SetImageAlpha("DarkBackground",     0.50f); // less dark so tiles aren't too dim
            // BeverageBg_Canvas "Background" is Screen Space Overlay → renders OVER world-space
            // SpriteRenderers (tiles). Make it transparent; the camera background color replaces it.
            count += SetImageAlpha("Background",         0.00f);
            // Also disable BeverageBg_Canvas entirely — camera SolidColor handles the background
            DisableCanvasBackground("BeverageBg_Canvas");

            // ── Critical: disable raycastTarget on ALL HUD canvas Images ──────────
            // GraphicRaycaster on BeverageHud_Canvas intercepts every pointer event,
            // making SwipeInputManager.IsPointerOverGameObject() always return true
            // → tiles are never swipeable. Fix: raycastTarget=false on all bg panels.
            int raycastFixed = DisableAllRaycastTargets("BeverageHud_Canvas");
            Debug.Log($"[BeverageUXSetup] Disabled raycastTarget on {raycastFixed} HUD images.");

            if (count > 0)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
                Debug.Log($"[BeverageUXSetup] Fixed transparency on {count} objects.");
                EditorUtility.DisplayDialog("Done",
                    $"Transparency fixed ({count} objects), raycast disabled on {raycastFixed} images.\n" +
                    "Tuiles visibles + swipe actif.\n\n" +
                    "Save (Ctrl+S) puis Play Mode.", "OK");
            }
            else
            {
                EditorUtility.DisplayDialog("Not found",
                    "Aucun objet trouvé. Lance 'Build Full Beverage UX' d'abord.", "OK");
            }
        }

        /// <summary>
        /// Disables the GraphicRaycaster and makes the canvas group invisible
        /// (Background image transparent) so it doesn't occlude world-space objects.
        /// </summary>
        private static void DisableCanvasBackground(string canvasName)
        {
            var go = GameObject.Find(canvasName);
            if (go == null)
            {
                var all = Resources.FindObjectsOfTypeAll<GameObject>();
                go = System.Array.Find(all, g => g.name == canvasName && g.scene.IsValid());
            }
            if (go == null) return;
            // Disable GraphicRaycaster so it doesn't block input
            var gr = go.GetComponent<UnityEngine.UI.GraphicRaycaster>();
            if (gr != null) { gr.enabled = false; EditorUtility.SetDirty(go); }
        }

        /// <summary>
        /// Sets raycastTarget=false on every Image component inside the named canvas.
        /// This allows SwipeInputManager to receive pointer events through the canvas.
        /// </summary>
        private static int DisableAllRaycastTargets(string canvasName)
        {
            var canvasGO = GameObject.Find(canvasName);
            if (canvasGO == null)
            {
                var all = Resources.FindObjectsOfTypeAll<GameObject>();
                canvasGO = System.Array.Find(all, g => g.name == canvasName && g.scene.IsValid());
            }
            if (canvasGO == null) return 0;

            int count = 0;
            foreach (var img in canvasGO.GetComponentsInChildren<UnityEngine.UI.Image>(true))
            {
                if (img.raycastTarget)
                {
                    img.raycastTarget = false;
                    EditorUtility.SetDirty(img.gameObject);
                    count++;
                }
            }
            // Also kill the GraphicRaycaster on the canvas root — no interactive buttons yet
            var gr = canvasGO.GetComponent<UnityEngine.UI.GraphicRaycaster>();
            if (gr != null)
            {
                gr.enabled = false;
                EditorUtility.SetDirty(canvasGO);
            }
            return count;
        }

        private static int SetImageAlpha(string goName, float alpha)
        {
            var go = GameObject.Find(goName);
            if (go == null)
            {
                var all = Resources.FindObjectsOfTypeAll<GameObject>();
                go = System.Array.Find(all, g => g.name == goName && g.scene.IsValid());
            }
            if (go == null) return 0;
            var img = go.GetComponent<UnityEngine.UI.Image>();
            if (img == null) return 0;
            var c = img.color;
            c.a = alpha;
            img.color = c;
            EditorUtility.SetDirty(go);
            return 1;
        }

        [MenuItem("Mamie Cuisine/Beverage/Build Full Beverage UX")]
        public static void BuildFullBeverageUX()
        {
            // 1. Ensure BeverageSection has a background panel
            BuildBeverageSectionBackground();

            // 2. Delete old BeverageHud_Canvas if present
            DestroyExisting("BeverageHud_Canvas");

            // 3. Build the full HUD canvas
            var canvas = BuildBeverageHudCanvas();

            // 4. Wire LevelFlowManager._beverageHudCanvas
            WireHudCanvasToLevelFlow(canvas);

            // 5. Add BeverageGridController to BeverageSection
            SetupBeverageGridController();

            EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
            AssetDatabase.SaveAssets();

            EditorUtility.DisplayDialog(
                "Beverage UX Built",
                "BeverageHud_Canvas créé avec:\n" +
                "• Fond opaque (cache la skybox)\n" +
                "• Zone container + liquide montant\n" +
                "• Robinet en haut\n" +
                "• Overlay danger (rouge)\n" +
                "• Panneau recette (compteurs runtime)\n" +
                "• Timer + Score en haut\n" +
                "• Indicateur gelé\n\n" +
                "Étapes suivantes:\n" +
                "1. Save the scene (Ctrl+S)\n" +
                "2. Assigner les sprites/couleurs dans l'Inspector\n" +
                "3. Créer le BeverageCounterItem prefab pour les compteurs",
                "OK");
        }

        // ────────────────────────────────────────────────────────────────
        //  BeverageSection — ajoute un fond opaque pour couvrir la skybox
        // ────────────────────────────────────────────────────────────────

        private static void BuildBeverageSectionBackground()
        {
            var beverageSection = GameObject.Find("BeverageSection");
            if (beverageSection == null)
            {
                Debug.LogWarning("[BeverageUXSetup] BeverageSection not found — run 'Setup Beverage Section' first.");
                return;
            }

            // Already has a canvas?
            var existingCanvas = beverageSection.GetComponentInChildren<Canvas>(true);
            if (existingCanvas != null) return;

            // Create a full-screen background canvas inside BeverageSection
            var bgCanvasGO = new GameObject("BeverageBg_Canvas");
            bgCanvasGO.transform.SetParent(beverageSection.transform, false);

            var bgCanvas = bgCanvasGO.AddComponent<Canvas>();
            bgCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            bgCanvas.sortingOrder = 8; // below HUD (10)
            bgCanvasGO.AddComponent<CanvasScaler>().uiScaleMode =
                CanvasScaler.ScaleMode.ScaleWithScreenSize;
            bgCanvasGO.GetComponent<CanvasScaler>().referenceResolution = new Vector2(REF_W, REF_H);
            bgCanvasGO.AddComponent<GraphicRaycaster>();

            // Full-screen black background
            var bg = MakePanelStretched(bgCanvasGO.transform, "Background",
                COL_SECTION_BG,
                Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);

            // "Boisson" label (placeholder — art to replace later)
            MakeTMP(bgCanvasGO.transform, "BeverageLabel",
                "🍹 BOISSON", 48, COL_GOLD,
                new Vector2(0.5f, 0.85f), new Vector2(0.5f, 0.85f),
                Vector2.zero, new Vector2(600f, 80f));

            Debug.Log("[BeverageUXSetup] BeverageBg_Canvas created in BeverageSection.");
        }

        // ────────────────────────────────────────────────────────────────
        //  Main HUD canvas
        // ────────────────────────────────────────────────────────────────

        private static Canvas BuildBeverageHudCanvas()
        {
            // Root canvas
            var root = new GameObject("BeverageHud_Canvas");

            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(REF_W, REF_H);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            root.AddComponent<GraphicRaycaster>();

            // BeverageHudUI component
            var hudType = FindType("BeverageHudUI");
            MonoBehaviour hudComp = null;
            if (hudType != null)
                hudComp = root.AddComponent(hudType) as MonoBehaviour;
            else
                Debug.LogWarning("[BeverageUXSetup] BeverageHudUI type not found — add it manually.");

            // ── 1. Dark full-screen background (semi-transparent) ─────────
            MakePanelStretched(root.transform, "DarkBackground",
                COL_BG,
                Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);

            // ── 2. Container section (upper center) ───────────────────────
            var containerSection = MakeRect(root.transform, "ContainerSection",
                new Vector2(0.50f, 0.58f), new Vector2(0.50f, 0.58f),
                Vector2.zero, new Vector2(520f, 820f));

            var containerFrame = BuildContainerFrame(containerSection.transform);
            var liquidFill     = BuildLiquidFill(containerSection.transform);
            var faucetGO       = BuildFaucet(containerSection.transform);
            var dangerOverlay  = BuildDangerOverlay(containerSection.transform);

            // ── 3. Recipe panel (lower area) ──────────────────────────────
            var recipeCounters = BuildRecipePanel(root.transform);

            // ── 4. Top HUD (timer + score) ────────────────────────────────
            var (timerGO, scoreGO) = BuildTopHUD(root.transform);

            // ── 5. Frozen indicator (center, hidden) ──────────────────────
            var frozenGO = BuildFrozenIndicator(root.transform);

            // ── Wire BeverageHudUI serialized fields ──────────────────────
            if (hudComp != null)
            {
                var so = new SerializedObject(hudComp);
                WireField(so, "_counterContainer", recipeCounters.transform);
                WireField(so, "_liquidFillImage",  liquidFill.GetComponent<Image>());
                WireField(so, "_dangerOverlay",    dangerOverlay.GetComponent<Image>());
                WireField(so, "_frozenIndicator",  frozenGO);
                // TMP fields via reflection
                WireField(so, "_timerText",  GetTmpComponent(timerGO));
                WireField(so, "_scoreText",  GetTmpComponent(scoreGO));
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(hudComp);
            }

            Debug.Log("[BeverageUXSetup] BeverageHud_Canvas built successfully.");
            return canvas;
        }

        // ────────────────────────────────────────────────────────────────
        //  Sub-builders
        // ────────────────────────────────────────────────────────────────

        /// <summary>Container frame (dark bordered rectangle — art replaces later)</summary>
        private static GameObject BuildContainerFrame(Transform parent)
        {
            // Outer border (slightly larger)
            var border = MakePanel(parent, "ContainerBorder",
                COL_CONTAINER_BORDER,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(510f, 810f));

            // Inner fill
            MakePanelStretched(border.transform, "ContainerBg",
                COL_CONTAINER_BG,
                new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(4f, 4f), new Vector2(-8f, -8f));

            // "GRILLE ICI" placeholder label (visible en développement)
            MakeTMP(border.transform, "GridPlaceholder",
                "[ Grille tuiles ici ]", 28, new Color(0.4f, 0.5f, 0.6f, 0.6f),
                new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.6f),
                Vector2.zero, new Vector2(400f, 60f));

            return border;
        }

        /// <summary>Liquid fill — rises from bottom (Image.Filled, Vertical)</summary>
        private static GameObject BuildLiquidFill(Transform parent)
        {
            var go = MakePanel(parent, "LiquidFill",
                COL_LIQUID,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(480f, 780f));

            var img = go.GetComponent<Image>();
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Vertical;
            img.fillOrigin = 0; // Bottom
            img.fillAmount = 0.25f; // Starts at 25% for visual preview

            // Dark tint overlay on top of liquid (depth effect)
            var overlay = MakePanelStretched(go.transform, "LiquidDepthOverlay",
                COL_LIQUID_DARK,
                new Vector2(0f, 0.6f), new Vector2(1f, 1f),
                Vector2.zero, Vector2.zero);
            overlay.GetComponent<Image>().raycastTarget = false;

            // "SURFACE" line
            var surfaceLine = MakePanelStretched(go.transform, "LiquidSurfaceLine",
                new Color(1f, 1f, 1f, 0.35f),
                new Vector2(0f, 0f), new Vector2(1f, 0f),
                Vector2.zero, new Vector2(0f, 4f));
            surfaceLine.GetComponent<Image>().raycastTarget = false;

            return go;
        }

        /// <summary>Faucet / robinet at top of container</summary>
        private static GameObject BuildFaucet(Transform parent)
        {
            var faucetRoot = MakeRect(parent, "FaucetArea",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, 30f), new Vector2(160f, 120f));

            // Faucet body
            var body = MakePanel(faucetRoot.transform, "FaucetBody",
                COL_FAUCET,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(80f, 70f));

            // Spout (nozzle pointing down)
            MakePanel(body.transform, "FaucetNozzle",
                new Color(0.35f, 0.55f, 0.75f, 1f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, -8f), new Vector2(30f, 30f));

            // Drip indicator (pulsing visual)
            var drip = MakePanel(faucetRoot.transform, "FaucetDrip",
                new Color(COL_LIQUID.r, COL_LIQUID.g, COL_LIQUID.b, 0.70f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, -20f), new Vector2(14f, 30f));
            drip.GetComponent<Image>().raycastTarget = false;

            // Label
            MakeTMP(faucetRoot.transform, "FaucetLabel",
                "ROBINET", 16, new Color(0.6f, 0.8f, 1f, 0.8f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, -50f), new Vector2(140f, 30f));

            return faucetRoot.gameObject;
        }

        /// <summary>Red danger overlay — shown when liquid > 75%, starts inactive</summary>
        private static GameObject BuildDangerOverlay(Transform parent)
        {
            var go = MakePanelStretched(parent, "DangerOverlay",
                COL_DANGER,
                new Vector2(0f, 0f), new Vector2(1f, 1f),
                Vector2.zero, Vector2.zero);
            go.GetComponent<Image>().raycastTarget = false;

            MakeTMP(go.transform, "DangerText",
                "⚠ ATTENTION !", 42, new Color(1f, 0.3f, 0.1f, 0.9f),
                new Vector2(0.5f, 0.9f), new Vector2(0.5f, 0.9f),
                Vector2.zero, new Vector2(450f, 60f));

            go.SetActive(false);
            return go;
        }

        /// <summary>
        /// Recipe panel — VerticalLayoutGroup.
        /// Counters are instantiated at runtime by BeverageHudUI from _counterPrefab.
        /// 3 placeholder rows shown here for editor preview.
        /// </summary>
        private static GameObject BuildRecipePanel(Transform parent)
        {
            // Panel background
            var panel = MakePanelStretched(parent, "RecipePanel",
                COL_RECIPE_BG,
                new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.28f),
                Vector2.zero, Vector2.zero);

            // Title
            MakeTMP(panel.transform, "RecipeTitle",
                "RECETTE", 28, COL_GOLD,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -12f), new Vector2(300f, 40f));

            // Counters container (VerticalLayoutGroup)
            var countersRoot = MakeRect(panel.transform, "RecipeCounters",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -10f), new Vector2(900f, 270f));

            var vlg = countersRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlHeight = false;
            vlg.childControlWidth = false;
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = false;
            vlg.padding = new RectOffset(10, 10, 4, 4);

            // Preview rows (3 placeholder counters for editor visibility)
            string[] previewNames = { "Ingredient_1", "Ingredient_2", "Ingredient_3" };
            string[] labels = { "🌺 Hibiscus", "🍬 Sucre", "🧊 Glaçon" };
            for (int i = 0; i < 3; i++)
                BuildCounterPreviewRow(countersRoot.transform, previewNames[i], labels[i]);

            return countersRoot.gameObject;
        }

        /// <summary>Preview row: icon label + progress bar + fraction text</summary>
        private static void BuildCounterPreviewRow(Transform parent, string name, string label)
        {
            var row = MakeRect(parent, name,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(880f, 56f));
            row.gameObject.AddComponent<HorizontalLayoutGroup>().spacing = 8f;
            var hlg = row.gameObject.GetComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlHeight = false;
            hlg.childControlWidth = false;

            // Icon label
            MakeTMP(row, "IngredientLabel", label, 26, COL_WHITE,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(8f, 0f), new Vector2(220f, 48f));

            // Bar background
            var barBg = MakePanel(row, "BarBackground", COL_BAR_BG,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(230f, 0f), new Vector2(460f, 28f));

            // Bar fill (starts at 40% for preview)
            var fill = MakePanelStretched(barBg.transform, "BarFill", COL_BAR_FILL,
                new Vector2(0f, 0f), new Vector2(0f, 1f),
                Vector2.zero, new Vector2(184f, 0f)); // 40% of 460
            fill.GetComponent<Image>().raycastTarget = false;

            // Fraction text
            MakeTMP(row, "CountText", "4/10", 24, COL_WHITE,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(698f, 0f), new Vector2(120f, 48f));
        }

        /// <summary>Top HUD — timer (center) + score (right)</summary>
        private static (GameObject timer, GameObject score) BuildTopHUD(Transform parent)
        {
            // Safe-area top strip
            var topBar = MakePanelStretched(parent, "TopHUD",
                new Color(0f, 0f, 0f, 0.45f),
                new Vector2(0f, 0.88f), new Vector2(1f, 1f),
                Vector2.zero, Vector2.zero);

            // Timer (center)
            var timer = MakeTMP(topBar.transform, "TimerText",
                "00:00", 56, COL_WHITE,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(260f, 80f));

            // Timer label above
            MakeTMP(topBar.transform, "TimerLabel",
                "TEMPS", 20, new Color(0.7f, 0.7f, 0.8f, 0.8f),
                new Vector2(0.5f, 0.8f), new Vector2(0.5f, 0.8f),
                Vector2.zero, new Vector2(200f, 30f));

            // Score (right)
            var score = MakeTMP(topBar.transform, "ScoreText",
                "0", 44, COL_GOLD,
                new Vector2(0.88f, 0.5f), new Vector2(0.88f, 0.5f),
                Vector2.zero, new Vector2(220f, 70f));

            MakeTMP(topBar.transform, "ScoreLabel",
                "SCORE", 20, new Color(0.7f, 0.7f, 0.8f, 0.8f),
                new Vector2(0.88f, 0.8f), new Vector2(0.88f, 0.8f),
                Vector2.zero, new Vector2(160f, 30f));

            // Stars placeholder (left) — will show level stars target
            MakeTMP(topBar.transform, "StarsLabel",
                "⭐⭐⭐", 32, new Color(0.8f, 0.7f, 0.2f, 0.5f),
                new Vector2(0.12f, 0.5f), new Vector2(0.12f, 0.5f),
                Vector2.zero, new Vector2(180f, 60f));

            return (timer, score);
        }

        /// <summary>Frozen indicator — shown when faucet is frozen</summary>
        private static GameObject BuildFrozenIndicator(Transform parent)
        {
            var go = MakeRect(parent, "FrozenIndicator",
                new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.62f),
                Vector2.zero, new Vector2(480f, 100f));

            MakePanelStretched(go.transform, "FrozenBg",
                new Color(0.10f, 0.35f, 0.65f, 0.88f),
                new Vector2(0f, 0f), new Vector2(1f, 1f),
                Vector2.zero, Vector2.zero);

            MakeTMP(go.transform, "FrozenText",
                "❄  ROBINET GELÉ  ❄", 38, COL_FROZEN,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(460f, 70f));

            go.gameObject.SetActive(false);
            return go.gameObject;
        }

        // ────────────────────────────────────────────────────────────────
        //  Wire canvas to LevelFlowManager
        // ────────────────────────────────────────────────────────────────

        private static void WireHudCanvasToLevelFlow(Canvas hudCanvas)
        {
            var levelFlowType = FindType("LevelFlowManager");
            if (levelFlowType == null) return;

            var lf = UnityEngine.Object.FindAnyObjectByType(
                levelFlowType, FindObjectsInactive.Include) as MonoBehaviour;
            if (lf == null) return;

            var so = new SerializedObject(lf);
            var prop = so.FindProperty("_beverageHudCanvas");
            if (prop != null && prop.objectReferenceValue == null)
            {
                prop.objectReferenceValue = hudCanvas.gameObject;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(lf);
                Debug.Log("[BeverageUXSetup] Wired _beverageHudCanvas on LevelFlowManager.");
            }
        }

        // ────────────────────────────────────────────────────────────────
        //  UI primitive helpers
        // ────────────────────────────────────────────────────────────────

        private static GameObject MakePanel(Transform parent, string name, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin      = anchorMin;
            rect.anchorMax      = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta      = sizeDelta;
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
            rect.anchorMin        = anchorMin;
            rect.anchorMax        = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta        = sizeDelta;
            return rect;
        }

        private static RectTransform MakeRect(Transform parent, string name,
            Vector2 anchor, Vector2 anchoredPos, Vector2 sizeDelta)
            => MakeRect(parent, name, anchor, anchor, anchoredPos, sizeDelta);

        /// <summary>Creates a TextMeshProUGUI via reflection.</summary>
        private static GameObject MakeTMP(Transform parent, string name,
            string text, int fontSize, Color color,
            Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin        = anchorMin;
            rect.anchorMax        = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta        = sizeDelta;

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

        // ── Overload: MakeTMP using Transform target (layout group children) ─
        private static GameObject MakeTMP(RectTransform parent, string name,
            string text, int fontSize, Color color,
            Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 sizeDelta)
            => MakeTMP(parent.transform, name, text, fontSize, color,
                anchorMin, anchorMax, anchoredPos, sizeDelta);

        private static Component GetTmpComponent(GameObject go)
        {
            if (go == null || TmpType == null) return null;
            return go.GetComponent(TmpType);
        }

        // ────────────────────────────────────────────────────────────────
        //  Wiring helpers
        // ────────────────────────────────────────────────────────────────

        // ────────────────────────────────────────────────────────────────
        //  BeverageGridController setup
        // ────────────────────────────────────────────────────────────────

        private static void SetupBeverageGridController()
        {
            var beverageSection = GameObject.Find("BeverageSection");
            if (beverageSection == null)
            {
                Debug.LogWarning("[BeverageUXSetup] BeverageSection not found — skipping grid controller setup.");
                return;
            }

            var controllerType = FindType("BeverageGridController");
            if (controllerType == null)
            {
                Debug.LogWarning("[BeverageUXSetup] BeverageGridController type not found — compile first.");
                return;
            }

            // Find or create child BeverageGrid
            var existing = beverageSection.transform.Find("BeverageGrid");
            GameObject gridGO;
            if (existing != null)
            {
                gridGO = existing.gameObject;
                Debug.Log("[BeverageUXSetup] BeverageGrid already exists — reusing.");
            }
            else
            {
                gridGO = new GameObject("BeverageGrid");
                gridGO.transform.SetParent(beverageSection.transform, false);
                gridGO.transform.localPosition = new Vector3(0f, 1.2f, 0f); // slightly above center
                Debug.Log("[BeverageUXSetup] Created BeverageGrid child.");
            }

            // Add BeverageGridController if missing
            if (gridGO.GetComponent(controllerType) == null)
                gridGO.AddComponent(controllerType);

            // Wire _beverageManager field
            var managerType = FindType("BeverageGameManager");
            if (managerType != null)
            {
                var manager = beverageSection.GetComponent(managerType) as MonoBehaviour
                              ?? UnityEngine.Object.FindAnyObjectByType(managerType, FindObjectsInactive.Include) as MonoBehaviour;

                if (manager != null)
                {
                    var controller = gridGO.GetComponent(controllerType) as MonoBehaviour;
                    if (controller != null)
                    {
                        var so = new SerializedObject(controller);
                        var prop = so.FindProperty("_beverageManager");
                        if (prop != null && prop.objectReferenceValue == null)
                        {
                            prop.objectReferenceValue = manager;
                            so.ApplyModifiedProperties();
                            EditorUtility.SetDirty(controller);
                            Debug.Log("[BeverageUXSetup] Wired _beverageManager on BeverageGridController.");
                        }
                    }
                }
            }

            EditorUtility.SetDirty(gridGO);
        }

        private static void WireField(SerializedObject so, string fieldName, UnityEngine.Object obj)
        {
            if (obj == null) return;
            var prop = so.FindProperty(fieldName);
            if (prop != null) prop.objectReferenceValue = obj;
        }

        private static void DestroyExisting(string goName)
        {
            var go = GameObject.Find(goName);
            if (go == null)
            {
                var all = Resources.FindObjectsOfTypeAll<GameObject>();
                go = Array.Find(all, g => g.name == goName && g.scene.IsValid());
            }
            if (go != null)
            {
                Undo.DestroyObjectImmediate(go);
                Debug.Log($"[BeverageUXSetup] Removed existing '{goName}'.");
            }
        }

        private static Type FindType(string typeName) =>
            AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                .FirstOrDefault(t => t.Name == typeName && typeof(Component).IsAssignableFrom(t));
    }
}
