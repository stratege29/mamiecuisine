using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Gameplay;
using MamieCuisine.UI;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Editor tool that wires the complete tutorial system into the LevelPlay scene:
    ///   1. Adds <see cref="SpotlightTarget"/> on MarketGrid, KitchenGrid, BasketPanel, FireGaugePanel
    ///   2. Creates Tutorial_Canvas with SpotlightController, TutorialInputGate, TutorialOverlayUI
    ///   3. Adds TutorialManager component on the canvas
    ///   4. Wires LevelFlowManager._tutorialManager and _tutorialOverlay via SerializedObject
    ///
    /// Uses scene-wide search that includes INACTIVE GameObjects (critical because
    /// LevelFlowManager deactivates Market/Kitchen sections at edit time).
    ///
    /// Menu: Mamie Cuisine / Tutorial / Wire Tutorial System
    /// </summary>
    public static class TutorialWiringEditor
    {
        // ── Spotlight target definitions ─────────────────────────────────
        // Each entry: (targetId, exactName in scene, parent section hint)
        private static readonly (string targetId, string sceneName, string parentHint)[] TargetDefs =
        {
            ("MarketGrid",  "MarketGrid",      "MarketSection"),
            ("KitchenGrid", "KitchenGrid",     "KitchenSection"),
            ("Basket",      "BasketPanel",     "MarketHud_Canvas"),
            ("FireGauge",   "FireGaugePanel",  "KitchenHud_Canvas"),
        };

        // ================================================================
        //  MENU ENTRIES
        // ================================================================

        [MenuItem("Mamie Cuisine/Tutorial/Wire Tutorial System")]
        public static void WireTutorialSystem()
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Erreur",
                    "Quittez le Play Mode avant de lancer cette commande.", "OK");
                return;
            }

            int targetsAdded = 0;
            int targetsSkipped = 0;
            int componentsAdded = 0;

            // Build a lookup of ALL transforms in the scene (including inactive)
            var allTransforms = GetAllSceneTransforms();

            // ── Step 1: Add SpotlightTarget components ──────────────────
            foreach (var def in TargetDefs)
            {
                var go = FindByName(allTransforms, def.sceneName, def.parentHint);
                if (go == null)
                {
                    Debug.LogWarning($"[TutorialWiring] Could not find '{def.sceneName}' " +
                                     $"under '{def.parentHint}'. Add SpotlightTarget '{def.targetId}' manually.");
                    targetsSkipped++;
                    continue;
                }

                // Check existing SpotlightTarget
                var existing = go.GetComponent<SpotlightTarget>();
                if (existing != null && existing.targetId == def.targetId)
                {
                    Debug.Log($"[TutorialWiring] SpotlightTarget '{def.targetId}' already on '{go.name}', skipping.");
                    targetsSkipped++;
                    continue;
                }

                if (existing != null)
                {
                    existing.targetId = def.targetId;
                    EditorUtility.SetDirty(existing);
                    Debug.Log($"[TutorialWiring] Updated SpotlightTarget ID on '{go.name}' to '{def.targetId}'.");
                    targetsAdded++;
                    continue;
                }

                // If the GO has a RectTransform, attach directly; otherwise create a proxy child
                if (go.GetComponent<RectTransform>() != null)
                {
                    var target = Undo.AddComponent<SpotlightTarget>(go);
                    target.targetId = def.targetId;
                    Debug.Log($"[TutorialWiring] Added SpotlightTarget '{def.targetId}' on '{go.name}'.");
                }
                else
                {
                    var proxyName = $"SpotlightProxy_{def.targetId}";
                    var proxyT = go.transform.Find(proxyName);
                    GameObject proxy;
                    if (proxyT != null)
                    {
                        proxy = proxyT.gameObject;
                    }
                    else
                    {
                        proxy = new GameObject(proxyName);
                        Undo.RegisterCreatedObjectUndo(proxy, $"Create {proxyName}");
                        proxy.transform.SetParent(go.transform, false);
                    }

                    if (proxy.GetComponent<RectTransform>() == null)
                        Undo.AddComponent<RectTransform>(proxy);

                    var target = Undo.AddComponent<SpotlightTarget>(proxy);
                    target.targetId = def.targetId;
                    Debug.Log($"[TutorialWiring] Added SpotlightTarget '{def.targetId}' on proxy child of '{go.name}'.");
                }

                targetsAdded++;
            }

            // ── Step 2: Find or create tutorial canvas ──────────────────
            var tutorialCanvas = FindTutorialCanvas(allTransforms);
            if (tutorialCanvas == null)
            {
                tutorialCanvas = CreateTutorialCanvas();
                componentsAdded++;
                Debug.Log("[TutorialWiring] Created Tutorial_Canvas.");
            }

            // Fix scale bug (Undo can leave scale at 0,0,0)
            FixCanvasScale(tutorialCanvas);

            // ── Step 3: SpotlightController ─────────────────────────────
            if (FindComponentInChildren<SpotlightController>(tutorialCanvas.transform) == null)
            {
                var spotGO = CreateFullStretchChild(tutorialCanvas.transform, "SpotlightController");
                Undo.AddComponent<CanvasGroup>(spotGO);
                Undo.AddComponent<SpotlightController>(spotGO);
                // Stays active — SpotlightController hides itself via CanvasGroup alpha
                componentsAdded++;
                Debug.Log("[TutorialWiring] Created SpotlightController.");
            }

            // ── Step 4: TutorialInputGate ───────────────────────────────
            if (FindComponentInChildren<TutorialInputGate>(tutorialCanvas.transform) == null)
            {
                var gateGO = CreateFullStretchChild(tutorialCanvas.transform, "TutorialInputGate");
                var img = Undo.AddComponent<Image>(gateGO);
                img.color = Color.clear;
                img.raycastTarget = true;
                Undo.AddComponent<TutorialInputGate>(gateGO);
                // Stays active — TutorialInputGate hides itself via raycastTarget toggle
                componentsAdded++;
                Debug.Log("[TutorialWiring] Created TutorialInputGate.");
            }

            // ── Step 5: TutorialOverlayUI ───────────────────────────────
            GameObject overlayGO;
            TutorialOverlayUI overlayUI;
            var existingOverlay = FindComponentInChildren<TutorialOverlayUI>(tutorialCanvas.transform);
            if (existingOverlay == null)
            {
                overlayGO = CreateFullStretchChild(tutorialCanvas.transform, "TutorialOverlay");
                overlayUI = Undo.AddComponent<TutorialOverlayUI>(overlayGO);
                overlayGO.transform.SetAsLastSibling();
                componentsAdded++;
                Debug.Log("[TutorialWiring] Created TutorialOverlayUI.");
            }
            else
            {
                overlayGO = existingOverlay.gameObject;
                overlayUI = existingOverlay;
            }

            // Wire Mamie face sprite and displays-to-hide on the overlay
            WireMamieAssetsOnOverlay(overlayUI, allTransforms);

            // ── Step 6: TutorialManager on the canvas root ──────────────
            var tutorialMgr = tutorialCanvas.GetComponent<TutorialManager>();
            if (tutorialMgr == null)
            {
                tutorialMgr = Undo.AddComponent<TutorialManager>(tutorialCanvas.gameObject);
                componentsAdded++;
                Debug.Log("[TutorialWiring] Added TutorialManager on Tutorial_Canvas.");
            }

            // ── Step 6b: TutorialFillerTargetProvider for dynamic filler spotlight ──
            if (tutorialCanvas.GetComponent<TutorialFillerTargetProvider>() == null)
            {
                Undo.AddComponent<TutorialFillerTargetProvider>(tutorialCanvas.gameObject);
                componentsAdded++;
                Debug.Log("[TutorialWiring] Added TutorialFillerTargetProvider on Tutorial_Canvas.");
            }

            // ── Step 7: Wire LevelFlowManager references ───────────────
            bool lfmWired = false;
            var lfmGO = FindByName(allTransforms, "LevelFlowManager", null);
            if (lfmGO != null)
            {
                var lfm = lfmGO.GetComponent<LevelFlowManager>();
                if (lfm != null)
                {
                    var so = new SerializedObject(lfm);

                    var propMgr = so.FindProperty("_tutorialManager");
                    if (propMgr != null && propMgr.objectReferenceValue == null)
                    {
                        propMgr.objectReferenceValue = tutorialMgr;
                        Debug.Log("[TutorialWiring] Wired _tutorialManager on LevelFlowManager.");
                    }

                    var propOverlay = so.FindProperty("_tutorialOverlay");
                    if (propOverlay != null && propOverlay.objectReferenceValue == null)
                    {
                        propOverlay.objectReferenceValue = overlayGO;
                        Debug.Log("[TutorialWiring] Wired _tutorialOverlay on LevelFlowManager.");
                    }

                    so.ApplyModifiedProperties();
                    lfmWired = true;
                }
            }

            if (!lfmWired)
            {
                Debug.LogWarning("[TutorialWiring] Could not find LevelFlowManager to wire references. " +
                                 "Wire _tutorialManager and _tutorialOverlay manually in the Inspector.");
            }

            // ── Done ────────────────────────────────────────────────────
            EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            string report =
                $"Tutorial Wiring Complete!\n\n" +
                $"SpotlightTarget: {targetsAdded} added, {targetsSkipped} skipped\n" +
                $"Canvas components: {componentsAdded} added\n" +
                $"LevelFlowManager wired: {(lfmWired ? "YES" : "NO — do it manually!")}\n\n" +
                "Hierarchy:\n" +
                "  Tutorial_Canvas (sortingOrder 100)\n" +
                "    +-- SpotlightController\n" +
                "    +-- TutorialInputGate\n" +
                "    +-- TutorialOverlay\n" +
                "    +-- [TutorialManager] (component on canvas root)\n\n" +
                "LevelFlowManager:\n" +
                "  _tutorialManager -> TutorialManager\n" +
                "  _tutorialOverlay -> TutorialOverlay\n\n" +
                "SpotlightTarget IDs:\n" +
                "  MarketGrid, KitchenGrid, Basket, FireGauge";

            Debug.Log($"[TutorialWiring] {report}");
            EditorUtility.DisplayDialog("Tutorial Wiring", report, "OK");
        }

        // ── Validation ──────────────────────────────────────────────────

        [MenuItem("Mamie Cuisine/Tutorial/Validate Tutorial Wiring")]
        public static void ValidateTutorialWiring()
        {
            int issues = 0;
            var allTransforms = GetAllSceneTransforms();

            // Check SpotlightTargets (including inactive)
            foreach (var def in TargetDefs)
            {
                bool found = false;
                foreach (var t in allTransforms)
                {
                    var st = t.GetComponent<SpotlightTarget>();
                    if (st != null && st.targetId == def.targetId)
                    {
                        found = true;
                        break;
                    }
                }
                if (!found)
                {
                    Debug.LogWarning($"[TutorialValidation] Missing SpotlightTarget '{def.targetId}'");
                    issues++;
                }
            }

            // Check canvas and children
            var canvas = FindTutorialCanvas(allTransforms);
            if (canvas == null)
            {
                Debug.LogError("[TutorialValidation] No tutorial canvas found!");
                issues++;
            }
            else
            {
                if (FindComponentInChildren<SpotlightController>(canvas.transform) == null)
                {
                    Debug.LogError("[TutorialValidation] Missing SpotlightController");
                    issues++;
                }
                if (FindComponentInChildren<TutorialInputGate>(canvas.transform) == null)
                {
                    Debug.LogError("[TutorialValidation] Missing TutorialInputGate");
                    issues++;
                }
                if (FindComponentInChildren<TutorialOverlayUI>(canvas.transform) == null)
                {
                    Debug.LogError("[TutorialValidation] Missing TutorialOverlayUI");
                    issues++;
                }
                if (canvas.GetComponent<TutorialManager>() == null)
                {
                    Debug.LogError("[TutorialValidation] Missing TutorialManager on tutorial canvas");
                    issues++;
                }
            }

            // Check LevelFlowManager wiring
            var lfmGO = FindByName(allTransforms, "LevelFlowManager", null);
            if (lfmGO != null)
            {
                var lfm = lfmGO.GetComponent<LevelFlowManager>();
                if (lfm != null)
                {
                    var so = new SerializedObject(lfm);
                    var propMgr = so.FindProperty("_tutorialManager");
                    if (propMgr == null || propMgr.objectReferenceValue == null)
                    {
                        Debug.LogError("[TutorialValidation] LevelFlowManager._tutorialManager is NOT wired!");
                        issues++;
                    }
                    var propOverlay = so.FindProperty("_tutorialOverlay");
                    if (propOverlay == null || propOverlay.objectReferenceValue == null)
                    {
                        Debug.LogError("[TutorialValidation] LevelFlowManager._tutorialOverlay is NOT wired!");
                        issues++;
                    }
                }
            }
            else
            {
                Debug.LogWarning("[TutorialValidation] LevelFlowManager not found in scene");
                issues++;
            }

            if (issues == 0)
            {
                Debug.Log("[TutorialValidation] All OK!");
                EditorUtility.DisplayDialog("Tutorial Validation",
                    "All OK! Tutorial system is properly wired.", "OK");
            }
            else
            {
                EditorUtility.DisplayDialog("Tutorial Validation",
                    $"{issues} issue(s) found. Check Console.\n\n" +
                    "Run 'Mamie Cuisine > Tutorial > Wire Tutorial System' to fix.", "OK");
            }
        }

        // ================================================================
        //  SCENE SEARCH HELPERS (includes inactive objects)
        // ================================================================

        /// <summary>
        /// Returns ALL transforms in the active scene, including inactive GameObjects.
        /// Uses scene root objects + GetComponentsInChildren(true).
        /// </summary>
        private static List<Transform> GetAllSceneTransforms()
        {
            var result = new List<Transform>(512);
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            foreach (var root in roots)
            {
                root.GetComponentsInChildren(true, result);
                // GetComponentsInChildren appends, but we need a flat list from all roots
            }
            // The above appends for each root, but actually GetComponentsInChildren
            // with a list clears then adds. We need to collect manually.
            result.Clear();
            foreach (var root in roots)
            {
                var children = root.GetComponentsInChildren<Transform>(true);
                result.AddRange(children);
            }
            return result;
        }

        /// <summary>
        /// Finds a GameObject by exact name, preferring one under a specific parent hierarchy.
        /// Works on inactive objects.
        /// </summary>
        private static GameObject FindByName(List<Transform> allTransforms, string name, string parentHint)
        {
            GameObject fallback = null;

            foreach (var t in allTransforms)
            {
                if (t.name != name) continue;

                // Prefer match under the expected parent
                if (IsUnderParent(t, parentHint))
                    return t.gameObject;

                if (fallback == null)
                    fallback = t.gameObject;
            }

            return fallback;
        }

        private static bool IsUnderParent(Transform t, string parentHint)
        {
            var parent = t.parent;
            while (parent != null)
            {
                if (parent.name == parentHint)
                    return true;
                parent = parent.parent;
            }
            return false;
        }

        /// <summary>
        /// Finds the tutorial canvas. Checks all transforms (including inactive) for
        /// a Canvas named Tutorial_Canvas or containing TutorialOverlayUI.
        /// </summary>
        private static Canvas FindTutorialCanvas(List<Transform> allTransforms)
        {
            // By name
            foreach (var t in allTransforms)
            {
                if (t.name == "Tutorial_Canvas")
                {
                    var c = t.GetComponent<Canvas>();
                    if (c != null) return c;
                }
            }

            // By component
            foreach (var t in allTransforms)
            {
                var overlay = t.GetComponent<TutorialOverlayUI>();
                if (overlay != null)
                {
                    var c = overlay.GetComponentInParent<Canvas>(true);
                    if (c != null) return c;
                }
            }

            return null;
        }

        /// <summary>
        /// Finds a component of type T in children, including inactive objects.
        /// </summary>
        private static T FindComponentInChildren<T>(Transform parent) where T : Component
        {
            return parent.GetComponentInChildren<T>(true);
        }

        // ================================================================
        //  CREATION HELPERS
        // ================================================================

        private static Canvas CreateTutorialCanvas()
        {
            var go = new GameObject("Tutorial_Canvas");
            Undo.RegisterCreatedObjectUndo(go, "Create Tutorial_Canvas");

            // Force scale to 1 — Undo.RegisterCreatedObjectUndo can leave it at (0,0,0)
            go.transform.localScale = Vector3.one;

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        /// <summary>
        /// Ensures the tutorial canvas has correct scale (fixes (0,0,0) scale bug).
        /// </summary>
        private static void FixCanvasScale(Canvas canvas)
        {
            if (canvas == null) return;
            var t = canvas.transform;
            if (t.localScale == Vector3.zero || t.localScale.x < 0.01f)
            {
                t.localScale = Vector3.one;
                EditorUtility.SetDirty(canvas.gameObject);
                Debug.Log("[TutorialWiring] Fixed Tutorial_Canvas scale from (0,0,0) to (1,1,1).");
            }
        }

        /// <summary>
        /// Loads a PNG as Sprite (reimporting if needed) and assigns it to the
        /// given SerializedProperty by name.
        /// </summary>
        private static void WireFaceSprite(SerializedObject so, string propertyName, string assetPath)
        {
            var prop = so.FindProperty(propertyName);
            if (prop == null || prop.objectReferenceValue != null) return;

            if (!System.IO.File.Exists(assetPath))
            {
                Debug.LogWarning($"[TutorialWiring] Face sprite not found: {assetPath}");
                return;
            }

            // Ensure texture is imported as Sprite
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
                Debug.Log($"[TutorialWiring] Reimported as Sprite: {assetPath}");
            }

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sprite != null)
            {
                prop.objectReferenceValue = sprite;
                Debug.Log($"[TutorialWiring] Wired {propertyName} from {assetPath}");
            }
            else
            {
                Debug.LogWarning($"[TutorialWiring] Could not load Sprite at {assetPath}");
            }
        }

        /// <summary>
        /// Loads the Mamie face sprite by GUID and the MamieBubble_Canvas GameObject,
        /// then wires them onto the TutorialOverlayUI via SerializedObject.
        /// </summary>
        private static void WireMamieAssetsOnOverlay(TutorialOverlayUI overlay, List<Transform> allTransforms)
        {
            if (overlay == null) return;

            var so = new SerializedObject(overlay);

            // 1. Load face sprites from the NAN folder, reimporting as Sprite if needed
            const string nanFolder = "Assets/_Project/Art/Characters/Mamie/NAN";
            WireFaceSprite(so, "_mamieFaceSprite",      $"{nanFolder}/nan_face_base.png");
            WireFaceSprite(so, "_mamieFaceHair",        $"{nanFolder}/nan_hair.png");
            WireFaceSprite(so, "_mamieFaceEyeLeft",     $"{nanFolder}/nan_eye_left.png");
            WireFaceSprite(so, "_mamieFaceEyeRight",    $"{nanFolder}/nan_eye_right.png");
            WireFaceSprite(so, "_mamieFacePupilLeft",   $"{nanFolder}/nan_pupil_left.png");
            WireFaceSprite(so, "_mamieFacePupilRight",  $"{nanFolder}/nan_pupil_right.png");
            WireFaceSprite(so, "_mamieFaceEyebrowLeft", $"{nanFolder}/nan_eyebrow_left.png");
            WireFaceSprite(so, "_mamieFaceEyebrowRight",$"{nanFolder}/nan_eyebrow_right.png");
            WireFaceSprite(so, "_mamieFaceUpperLip",    $"{nanFolder}/nan_upper_lip.png");
            WireFaceSprite(so, "_mamieFaceLowerLip",    $"{nanFolder}/nan_lower_lip.png");

            // 2. Find MamieBubble_Canvas and similar Mamie displays to hide during tutorial
            var displaysProp = so.FindProperty("_mamieDisplaysToHide");
            if (displaysProp != null && displaysProp.arraySize == 0)
            {
                var displays = new List<GameObject>();

                // MamieBubble_Canvas (the bottom-of-screen Mamie bubble)
                var bubbleCanvas = FindByName(allTransforms, "MamieBubble_Canvas", null);
                if (bubbleCanvas != null) displays.Add(bubbleCanvas);

                displaysProp.arraySize = displays.Count;
                for (int i = 0; i < displays.Count; i++)
                {
                    displaysProp.GetArrayElementAtIndex(i).objectReferenceValue = displays[i];
                    Debug.Log($"[TutorialWiring] Wired Mamie display to hide: {displays[i].name}");
                }
            }

            so.ApplyModifiedProperties();
        }

        private static GameObject CreateFullStretchChild(Transform parent, string childName)
        {
            var go = new GameObject(childName);
            Undo.RegisterCreatedObjectUndo(go, $"Create {childName}");
            go.transform.SetParent(parent, false);

            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            return go;
        }
    }
}
