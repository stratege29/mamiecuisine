using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using MamieCuisine.Data;

namespace MamieCuisine.Editor
{
    public static class BeverageSetupEditor
    {
        private const string ASSET_PATH = "Assets/_Project/Data/Beverages/";

        [MenuItem("Mamie Cuisine/Beverage/Create Sample Beverage Data")]
        public static void CreateSampleBeverageData()
        {
            EnsureFolder(ASSET_PATH);

            // Create container (glass shape: narrow bottom, wide middle, narrow top)
            var container = CreateContainerIfMissing("Verre_Standard", 5, 8, new[]
            {
                new SO_ContainerGridData.RowDefinition { cellCount = 3, startCol = 1 },
                new SO_ContainerGridData.RowDefinition { cellCount = 3, startCol = 1 },
                new SO_ContainerGridData.RowDefinition { cellCount = 5, startCol = 0 },
                new SO_ContainerGridData.RowDefinition { cellCount = 5, startCol = 0 },
                new SO_ContainerGridData.RowDefinition { cellCount = 5, startCol = 0 },
                new SO_ContainerGridData.RowDefinition { cellCount = 5, startCol = 0 },
                new SO_ContainerGridData.RowDefinition { cellCount = 3, startCol = 1 },
                new SO_ContainerGridData.RowDefinition { cellCount = 3, startCol = 1 }
            });

            // Create Bissap beverage
            CreateBeverageIfMissing("Bissap", container, Color.red,
                new SO_BeverageData.BeverageIngredient[]
                {
                    new() { tileType = 105, targetCount = 5, spawnWeight = 0.25f }, // BevHibiscus
                    new() { tileType = 102, targetCount = 3, spawnWeight = 0.20f }, // BevSucre
                    new() { tileType = 109, targetCount = 2, spawnWeight = 0.15f }  // BevMenthe
                },
                "Mamie va te montrer le vrai bissap!",
                "Magnifique! Ce bissap est parfait!",
                "Ayaya, trop de liquide! On recommence.");

            // Create Gnamakoudji beverage
            CreateBeverageIfMissing("Gnamakoudji", container, new Color(0.9f, 0.8f, 0.4f),
                new SO_BeverageData.BeverageIngredient[]
                {
                    new() { tileType = 106, targetCount = 5, spawnWeight = 0.25f }, // BevGingembre
                    new() { tileType = 103, targetCount = 3, spawnWeight = 0.20f }, // BevCitron
                    new() { tileType = 102, targetCount = 2, spawnWeight = 0.15f }  // BevSucre
                },
                "Le gnamakoudji, c'est la force!",
                "Hmmm, ca pique bien! Bravo!",
                "Non non non, c'est trop plein!");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[BeverageSetupEditor] Sample beverage data created in " + ASSET_PATH);
            EditorUtility.DisplayDialog("Beverage Setup",
                "Sample beverage data created!\n\n" +
                "1. Assign a SO_BeverageData to your SO_LevelConfig 'beverageData' field\n" +
                "2. Create a BeverageSection GameObject in your scene with BeverageGameManager\n" +
                "3. Assign it to LevelFlowManager's 'Beverage Section' field",
                "OK");
        }

        [MenuItem("Mamie Cuisine/Beverage/Assign Bissap to All Levels with Mamie")]
        public static void AssignBissapToMamieLevels()
        {
            string beveragePath = ASSET_PATH + "Beverage_Bissap.asset";
            var beverageData = AssetDatabase.LoadAssetAtPath<SO_BeverageData>(beveragePath);

            if (beverageData == null)
            {
                EditorUtility.DisplayDialog("Error",
                    "Bissap beverage not found. Run 'Create Sample Beverage Data' first.", "OK");
                return;
            }

            string[] guids = AssetDatabase.FindAssets("t:SO_LevelConfig");
            int count = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var config = AssetDatabase.LoadAssetAtPath<SO_LevelConfig>(path);

                if (config != null && !config.skipMamieChallenge && config.mamie != null
                    && config.beverageData == null)
                {
                    config.beverageData = beverageData;
                    EditorUtility.SetDirty(config);
                    count++;
                    Debug.Log($"[BeverageSetupEditor] Assigned Bissap to level {config.levelNumber}");
                }
            }

            AssetDatabase.SaveAssets();

            EditorUtility.DisplayDialog("Beverage Setup",
                $"Assigned Bissap beverage to {count} level(s) that had Mamie challenge enabled.",
                "OK");
        }

        [MenuItem("Mamie Cuisine/Beverage/Setup Beverage Section in Scene")]
        public static void SetupBeverageSectionInScene()
        {
            // Find BeverageGameManager type via reflection (avoids circular asmdef dependency)
            var beverageManagerType = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a =>
                {
                    try { return a.GetTypes(); }
                    catch { return Type.EmptyTypes; }
                })
                .FirstOrDefault(t => t.Name == "BeverageGameManager" && typeof(MonoBehaviour).IsAssignableFrom(t));

            if (beverageManagerType == null)
            {
                EditorUtility.DisplayDialog("Error",
                    "BeverageGameManager type not found. Make sure the Beverage scripts are compiled.", "OK");
                return;
            }

            // Find or create BeverageSection GameObject
            var existingManager = UnityEngine.Object.FindAnyObjectByType(beverageManagerType) as MonoBehaviour;
            GameObject beverageSection;

            if (existingManager != null)
            {
                beverageSection = existingManager.gameObject;
                Debug.Log("[BeverageSetupEditor] Found existing BeverageSection: " + beverageSection.name);
            }
            else
            {
                beverageSection = new GameObject("BeverageSection");
                beverageSection.AddComponent(beverageManagerType);
                beverageSection.SetActive(false);
                Debug.Log("[BeverageSetupEditor] Created BeverageSection GameObject with BeverageGameManager.");
            }

            // Find LevelFlowManager in scene
            var levelFlowType = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a =>
                {
                    try { return a.GetTypes(); }
                    catch { return Type.EmptyTypes; }
                })
                .FirstOrDefault(t => t.Name == "LevelFlowManager" && typeof(MonoBehaviour).IsAssignableFrom(t));

            if (levelFlowType == null)
            {
                EditorUtility.DisplayDialog("Warning",
                    "BeverageSection created but LevelFlowManager type not found.\n" +
                    "Manually assign it to LevelFlowManager's '_beverageSection' field.", "OK");
                return;
            }

            var levelFlow = UnityEngine.Object.FindAnyObjectByType(levelFlowType) as MonoBehaviour;

            if (levelFlow == null)
            {
                EditorUtility.DisplayDialog("Warning",
                    "BeverageSection created but no LevelFlowManager found in scene.\n" +
                    "Manually assign it to LevelFlowManager's '_beverageSection' field.", "OK");
                return;
            }

            // Assign _beverageSection field via SerializedObject
            var so = new SerializedObject(levelFlow);
            var prop = so.FindProperty("_beverageSection");

            if (prop == null)
            {
                EditorUtility.DisplayDialog("Warning",
                    "BeverageSection created but '_beverageSection' field not found on LevelFlowManager.\n" +
                    "Manually assign it.", "OK");
                return;
            }

            prop.objectReferenceValue = beverageSection;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(levelFlow);
            EditorSceneManager.MarkSceneDirty(levelFlow.gameObject.scene);

            Debug.Log($"[BeverageSetupEditor] Assigned BeverageSection to {levelFlow.gameObject.name}/LevelFlowManager._beverageSection");

            EditorUtility.DisplayDialog("Beverage Setup",
                "BeverageSection setup complete!\n\n" +
                $"- GameObject: {beverageSection.name}\n" +
                $"- BeverageGameManager: added\n" +
                $"- LevelFlowManager: wired\n\n" +
                "Save the scene to persist changes.",
                "OK");
        }

        [MenuItem("Mamie Cuisine/Beverage/Full Setup (All 3 Steps)")]
        public static void FullBeverageSetup()
        {
            CreateSampleBeverageData();
            AssignBissapToMamieLevels();
            SetupBeverageSectionInScene();
        }

        // ─────────────────────────────────────────────────────────────
        //  Create BeverageHud_Canvas in scene
        // ─────────────────────────────────────────────────────────────

        [MenuItem("Mamie Cuisine/Beverage/Create BeverageHud Canvas in Scene")]
        public static void CreateBeverageHudCanvas()
        {
            // Skip if already exists
            var existing = GameObject.Find("BeverageHud_Canvas");
            if (existing == null)
            {
                var allGOs = Resources.FindObjectsOfTypeAll<GameObject>();
                existing = Array.Find(allGOs, g => g.name == "BeverageHud_Canvas" && g.scene.IsValid());
            }
            if (existing != null)
            {
                EditorUtility.DisplayDialog("BeverageHud Canvas",
                    "BeverageHud_Canvas already exists in the scene.\nRun 'Wire LevelFlowManager' to assign it.", "OK");
                return;
            }

            // Find BeverageHudUI type via reflection
            var beverageHudType = FindType("BeverageHudUI");
            if (beverageHudType == null)
            {
                EditorUtility.DisplayDialog("Error",
                    "BeverageHudUI type not found. Make sure the Beverage HUD script is compiled.", "OK");
                return;
            }

            // Find or pick a parent canvas in the scene
            var parentCanvas = UnityEngine.Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
            Transform parent = parentCanvas != null ? parentCanvas.transform.parent ?? parentCanvas.transform : null;

            // Create root canvas
            var canvasGO = new GameObject("BeverageHud_Canvas");
            if (parent != null) canvasGO.transform.SetParent(parent, false);

            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            canvasGO.AddComponent<UnityEngine.UI.CanvasScaler>();
            canvasGO.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            // Add BeverageHudUI component
            var hudComp = canvasGO.AddComponent(beverageHudType) as MonoBehaviour;

            // ── Background panel ──────────────────────────────────────────
            var bg = CreateUIPanel(canvasGO.transform, "BeverageHud_Background",
                new Color(0f, 0f, 0f, 0.6f),
                new Vector2(0, 0), new Vector2(1, 1),
                Vector2.zero, Vector2.zero);

            // ── Timer text ────────────────────────────────────────────────
            var timerGO = CreateTextObject(canvasGO.transform, "TimerText",
                "00:00", 28,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -20f), new Vector2(200f, 50f));

            // ── Score text ────────────────────────────────────────────────
            var scoreGO = CreateTextObject(canvasGO.transform, "ScoreText",
                "0", 24,
                new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-20f, -20f), new Vector2(200f, 50f));

            // ── Liquid fill image (vertical bar on left) ───────────────────
            var liquidBarBg = CreateUIPanel(canvasGO.transform, "LiquidBar_Background",
                new Color(0.2f, 0.2f, 0.2f, 0.8f),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(30f, 0f), new Vector2(40f, 300f));

            var liquidFillGO = CreateUIPanel(liquidBarBg.transform, "LiquidFill",
                new Color(0.2f, 0.5f, 1f, 0.9f),
                new Vector2(0f, 0f), new Vector2(1f, 0f),
                Vector2.zero, new Vector2(0f, 300f));
            var fillImg = liquidFillGO.GetComponent<UnityEngine.UI.Image>();
            if (fillImg != null)
            {
                fillImg.type = UnityEngine.UI.Image.Type.Filled;
                fillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Vertical;
                fillImg.fillAmount = 0.3f;
            }

            // ── Danger overlay ────────────────────────────────────────────
            var dangerGO = CreateUIPanel(canvasGO.transform, "DangerOverlay",
                new Color(1f, 0f, 0f, 0.15f),
                new Vector2(0f, 0f), new Vector2(1f, 1f),
                Vector2.zero, Vector2.zero);
            dangerGO.SetActive(false);

            // ── Frozen indicator ──────────────────────────────────────────
            var frozenGO = CreateTextObject(canvasGO.transform, "FrozenIndicator",
                "❄ GELÉ ❄", 32,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(300f, 60f));
            frozenGO.SetActive(false);

            // ── Counter container (compact vertical list, left side) ─────────
            var counterContainer = new GameObject("RecipeCounters");
            counterContainer.transform.SetParent(canvasGO.transform, false);
            var counterRect = counterContainer.AddComponent<RectTransform>();
            counterRect.anchorMin = new Vector2(0f, 0.3f);
            counterRect.anchorMax = new Vector2(0f, 0.7f);
            counterRect.anchoredPosition = new Vector2(70f, 0f);
            counterRect.sizeDelta = new Vector2(130f, 0f);
            var vlg = counterContainer.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vlg.spacing = 4f;
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // Recipe header label
            var headerGO = CreateTextObject(counterContainer.transform, "RecipeHeader",
                "RECETTE", 12,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                Vector2.zero, new Vector2(0f, 18f));
            var headerLE = headerGO.AddComponent<UnityEngine.UI.LayoutElement>();
            headerLE.preferredHeight = 18f;

            // Background panel for recipe area
            var recipeBg = CreateUIPanel(counterContainer.transform, "RecipeBg",
                new Color(0f, 0f, 0f, 0.4f),
                new Vector2(0f, 0f), new Vector2(1f, 1f),
                Vector2.zero, Vector2.zero);
            recipeBg.transform.SetAsFirstSibling();

            // Wire serialized fields on BeverageHudUI via SerializedObject
            var so = new SerializedObject(hudComp);
            WireHudField(so, "_counterContainer", counterContainer.transform);
            WireHudField(so, "_liquidFillImage", liquidFillGO.GetComponent<UnityEngine.UI.Image>());
            WireHudField(so, "_dangerOverlay", dangerGO.GetComponent<UnityEngine.UI.Image>());
            // TMP via reflection to avoid hard assembly dependency
            WireHudField(so, "_timerText", timerGO.GetComponents<Component>().FirstOrDefault(c => c.GetType().Name == "TextMeshProUGUI"));
            WireHudField(so, "_scoreText", scoreGO.GetComponents<Component>().FirstOrDefault(c => c.GetType().Name == "TextMeshProUGUI"));
            WireHudField(so, "_frozenIndicator", frozenGO);
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(hudComp);

            EditorSceneManager.MarkSceneDirty(canvasGO.scene);

            Debug.Log("[BeverageSetupEditor] BeverageHud_Canvas created with BeverageHudUI.");

            EditorUtility.DisplayDialog("BeverageHud Canvas Created",
                "BeverageHud_Canvas created in scene!\n\n" +
                "Next steps:\n" +
                "1. Save the scene (Ctrl+S)\n" +
                "2. Run 'Mamie Cuisine > Beverage > Wire LevelFlowManager (Auto)'\n" +
                "3. Save again",
                "OK");
        }

        // ── UI creation helpers ───────────────────────────────────────────

        private static GameObject CreateUIPanel(Transform parent, string name, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.color = color;
            return go;
        }

        private static GameObject CreateTextObject(Transform parent, string name, string text,
            int fontSize, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;

            // Add TextMeshProUGUI via reflection to avoid hard assembly dependency on TMPro
            var tmpType = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                .FirstOrDefault(t => t.Name == "TextMeshProUGUI");

            if (tmpType != null)
            {
                var tmp = go.AddComponent(tmpType);
                // Set text, fontSize, alignment, color via reflection
                tmpType.GetProperty("text")?.SetValue(tmp, text);
                tmpType.GetProperty("fontSize")?.SetValue(tmp, (float)fontSize);
                tmpType.GetProperty("color")?.SetValue(tmp, Color.white);
                // TextAlignmentOptions.Center = 514
                var alignProp = tmpType.GetProperty("alignment");
                if (alignProp != null)
                {
                    var alignType = alignProp.PropertyType;
                    if (System.Enum.IsDefined(alignType, 514))
                        alignProp.SetValue(tmp, System.Enum.ToObject(alignType, 514));
                }
            }
            else
            {
                Debug.LogWarning($"[BeverageSetupEditor] TextMeshProUGUI not found — {name} created without text component.");
            }

            return go;
        }

        private static void WireHudField(SerializedObject so, string fieldName, UnityEngine.Object obj)
        {
            if (obj == null) return;
            var prop = so.FindProperty(fieldName);
            if (prop != null) prop.objectReferenceValue = obj;
        }

        // ─────────────────────────────────────────────────────────────
        //  Patch: Add "Recommencer la Boisson" button to DefeatScreen
        // ─────────────────────────────────────────────────────────────

        [MenuItem("Mamie Cuisine/Beverage/Patch DefeatScreen → Add Retry Beverage Button")]
        public static void PatchDefeatScreenAddRetryBeverageButton()
        {
            // Find DefeatScreen GO (active or inactive)
            var allGOs = Resources.FindObjectsOfTypeAll<GameObject>();
            var defeatScreenGO = Array.Find(allGOs, g => g.name == "DefeatScreen" && g.scene.IsValid());
            if (defeatScreenGO == null)
            {
                EditorUtility.DisplayDialog("Error",
                    "DefeatScreen GameObject not found in the open scene.", "OK");
                return;
            }

            // Check if button already exists
            var existing = defeatScreenGO.transform.Find("RetryBeverageButton");
            if (existing != null)
            {
                EditorUtility.DisplayDialog("Already done",
                    "RetryBeverageButton already exists in DefeatScreen.", "OK");
                return;
            }

            // Find the existing RetryKitchenButton to duplicate it
            var kitchenBtn = defeatScreenGO.transform.Find("RetryKitchenButton");
            if (kitchenBtn == null)
            {
                // Try any child with a Button component as fallback
                var btn = defeatScreenGO.GetComponentInChildren<UnityEngine.UI.Button>(true);
                if (btn != null) kitchenBtn = btn.transform;
            }

            GameObject beverageBtn;
            if (kitchenBtn != null)
            {
                beverageBtn = UnityEngine.Object.Instantiate(kitchenBtn.gameObject, defeatScreenGO.transform);
                // Insert right below the kitchen button
                beverageBtn.transform.SetSiblingIndex(kitchenBtn.GetSiblingIndex() + 1);
            }
            else
            {
                // No button to duplicate — create a bare GO
                beverageBtn = new GameObject("RetryBeverageButton");
                beverageBtn.transform.SetParent(defeatScreenGO.transform, false);
                beverageBtn.AddComponent<UnityEngine.UI.Image>();
                beverageBtn.AddComponent<UnityEngine.UI.Button>();
                Debug.LogWarning("[PatchDefeatScreen] No RetryKitchenButton found to duplicate — created bare GO.");
            }

            beverageBtn.name = "RetryBeverageButton";
            beverageBtn.SetActive(false); // hidden by default — shown at runtime by DefeatScreenUI

            // Update button label text
            var tmpType = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                .FirstOrDefault(t => t.Name == "TextMeshProUGUI");
            if (tmpType != null)
            {
                var tmp = beverageBtn.GetComponentInChildren(tmpType) as Component;
                if (tmp != null)
                {
                    var textProp = tmpType.GetProperty("text");
                    textProp?.SetValue(tmp, "Recommencer la Boisson");
                }
            }

            // Wire _retryBeverageButton in DefeatScreenUI (via reflection to avoid assembly dependency)
            var defeatUIType = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                .FirstOrDefault(t => t.Name == "DefeatScreenUI");
            if (defeatUIType != null)
            {
                var defeatUI = defeatScreenGO.GetComponent(defeatUIType) as MonoBehaviour;
                if (defeatUI != null)
                {
                    var so = new SerializedObject(defeatUI);
                    var prop = so.FindProperty("_retryBeverageButton");
                    if (prop != null)
                    {
                        prop.objectReferenceValue = beverageBtn.GetComponent<UnityEngine.UI.Button>();
                        so.ApplyModifiedProperties();
                        EditorUtility.SetDirty(defeatUI);
                    }
                    else Debug.LogWarning("[PatchDefeatScreen] _retryBeverageButton field not found on DefeatScreenUI — wire manually.");
                }
            }

            EditorSceneManager.MarkSceneDirty(defeatScreenGO.scene);
            Debug.Log("[PatchDefeatScreen] RetryBeverageButton created and wired. Save the scene.");
            EditorUtility.DisplayDialog("Done",
                "RetryBeverageButton added to DefeatScreen.\nSave the scene (Ctrl+S).", "OK");
        }

        // ─────────────────────────────────────────────────────────────
        //  Auto-wire LevelFlowManager
        // ─────────────────────────────────────────────────────────────

        [MenuItem("Mamie Cuisine/Beverage/Wire LevelFlowManager (Auto)")]
        public static void WireLevelFlowManager()
        {
            // Find LevelFlowManager via reflection
            var levelFlowType = FindType("LevelFlowManager");
            if (levelFlowType == null)
            {
                EditorUtility.DisplayDialog("Error", "LevelFlowManager type not found.", "OK");
                return;
            }

            var levelFlow = UnityEngine.Object.FindAnyObjectByType(levelFlowType, FindObjectsInactive.Include) as MonoBehaviour;
            if (levelFlow == null)
            {
                EditorUtility.DisplayDialog("Error", "No LevelFlowManager found in the open scene.", "OK");
                return;
            }

            var so = new SerializedObject(levelFlow);
            int wired = 0;

            // ── Section Root GameObjects (find by GO name) ──────────────
            wired += WireGoByName(so, "_introSection",    "IntroScreen");
            wired += WireGoByName(so, "_marketSection",   "MarketSection");
            wired += WireGoByName(so, "_kitchenSection",  "KitchenSection");
            wired += WireGoByName(so, "_beverageSection", "BeverageSection");
            wired += WireGoByName(so, "_mamieSection",    "MamieSection");
            wired += WireGoByName(so, "_resultsSection",  "ResultsSection");

            // ── Result sub-screens ───────────────────────────────────────
            wired += WireGoByName(so, "_victoryScreen", "VictoryScreen");
            wired += WireGoByName(so, "_defeatScreen",  "DefeatScreen");

            // ── Beverage HUD canvas — find by BeverageHudUI component ───
            var beverageHudType = FindType("BeverageHudUI");
            if (beverageHudType != null)
            {
                var hudComp = UnityEngine.Object.FindAnyObjectByType(beverageHudType, FindObjectsInactive.Include) as MonoBehaviour;
                if (hudComp != null)
                {
                    // Walk up to the root Canvas
                    var canvas = hudComp.GetComponentInParent<Canvas>(true);
                    var target = canvas != null ? canvas.gameObject : hudComp.gameObject;
                    wired += WireObject(so, "_beverageHudCanvas", target);
                    Debug.Log($"[WireLFM] _beverageHudCanvas → {target.name}");
                }
                else Debug.LogWarning("[WireLFM] BeverageHudUI not found in scene — _beverageHudCanvas skipped.");
            }

            // ── Managers (find by component type) ───────────────────────
            wired += WireComponentByType(so, "_marketManager",  "MarketGameManager");
            wired += WireComponentByType(so, "_kitchenManager", "KitchenGameManager");
            wired += WireComponentByType(so, "_mamieManager",   "MamieChallengeManager");
            wired += WireComponentByType(so, "_voiceManager",   "VoiceManager");

            // ── Mamie UI GameObjects ─────────────────────────────────────
            wired += WireGoByName(so, "_mamieDialogueUIObject",  "MamieDialogueUI");
            wired += WireGoByName(so, "_mamieHostessUIObject",   "MamieHostessUI");

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(levelFlow);
            EditorSceneManager.MarkSceneDirty(levelFlow.gameObject.scene);

            EditorUtility.DisplayDialog("Wire LevelFlowManager",
                $"Done! {wired} field(s) wired.\n\nSave the scene to persist.",
                "OK");
        }

        // ── Helpers ──────────────────────────────────────────────────────

        private static Type FindType(string typeName) =>
            AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                .FirstOrDefault(t => t.Name == typeName && typeof(Component).IsAssignableFrom(t));

        private static int WireGoByName(SerializedObject so, string fieldName, string goName)
        {
            var prop = so.FindProperty(fieldName);
            if (prop == null) return 0;
            if (prop.objectReferenceValue != null) return 0; // already wired

            var go = GameObject.Find(goName);
            if (go == null)
            {
                // Also search inactive objects
                var allGOs = Resources.FindObjectsOfTypeAll<GameObject>();
                go = Array.Find(allGOs, g => g.name == goName && g.scene.IsValid());
            }
            if (go == null) { Debug.LogWarning($"[WireLFM] GameObject '{goName}' not found — {fieldName} skipped."); return 0; }

            prop.objectReferenceValue = go;
            Debug.Log($"[WireLFM] {fieldName} → {go.name}");
            return 1;
        }

        private static int WireComponentByType(SerializedObject so, string fieldName, string typeName)
        {
            var prop = so.FindProperty(fieldName);
            if (prop == null) return 0;
            if (prop.objectReferenceValue != null) return 0;

            var type = FindType(typeName);
            if (type == null) { Debug.LogWarning($"[WireLFM] Type '{typeName}' not found — {fieldName} skipped."); return 0; }

            var comp = UnityEngine.Object.FindAnyObjectByType(type, FindObjectsInactive.Include) as Component;
            if (comp == null) { Debug.LogWarning($"[WireLFM] No '{typeName}' in scene — {fieldName} skipped."); return 0; }

            prop.objectReferenceValue = comp;
            Debug.Log($"[WireLFM] {fieldName} → {comp.gameObject.name}/{typeName}");
            return 1;
        }

        private static int WireObject(SerializedObject so, string fieldName, UnityEngine.Object obj)
        {
            var prop = so.FindProperty(fieldName);
            if (prop == null || prop.objectReferenceValue != null) return 0;
            prop.objectReferenceValue = obj;
            return 1;
        }

        private static SO_ContainerGridData CreateContainerIfMissing(
            string name, int maxCols, int maxRows, SO_ContainerGridData.RowDefinition[] rows)
        {
            string path = ASSET_PATH + "Container_" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<SO_ContainerGridData>(path);
            if (existing != null) return existing;

            var container = ScriptableObject.CreateInstance<SO_ContainerGridData>();
            container.containerName = name;
            container.maxCols = maxCols;
            container.maxRows = maxRows;
            container.rows = rows;
            container.spawnRow = maxRows - 1;
            AssetDatabase.CreateAsset(container, path);
            return container;
        }

        private static void CreateBeverageIfMissing(
            string name, SO_ContainerGridData container, Color color,
            SO_BeverageData.BeverageIngredient[] ingredients,
            string introDialogue, string victoryDialogue, string defeatDialogue)
        {
            string path = ASSET_PATH + "Beverage_" + name + ".asset";
            if (AssetDatabase.LoadAssetAtPath<SO_BeverageData>(path) != null) return;

            var beverage = ScriptableObject.CreateInstance<SO_BeverageData>();
            beverage.beverageName = name;
            beverage.isHot = false;
            beverage.liquidColor = color;
            beverage.container = container;
            beverage.ingredients = ingredients;
            beverage.fillerTypes = new[] { 130, 131 }; // BevPepin, BevPeauDeFruit
            beverage.faucetBaseSpeed = 0.012f;
            beverage.faucetAcceleration = 0.001f;
            beverage.faucetMaxSpeed = 0.035f;
            beverage.maxDuration = 60f;
            beverage.mamieIntroDialogue = introDialogue;
            beverage.mamieVictoryDialogue = victoryDialogue;
            beverage.mamieDefeatDialogue = defeatDialogue;
            AssetDatabase.CreateAsset(beverage, path);
        }

        private static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
