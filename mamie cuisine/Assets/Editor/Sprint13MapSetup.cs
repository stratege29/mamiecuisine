using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using System.IO;
using System.Collections.Generic;
using MamieCuisine.Data;
using MamieCuisine.UI;
using MamieCuisine.Core;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Editor utility for Sprint 13: Map, Levels, Sprites, and Scene Wiring.
    ///
    /// Menu: Mamie Cuisine > Sprint 13 > Setup Complet
    /// Menu: Mamie Cuisine > Sprint 13 > Create Level & Dish Data
    /// Menu: Mamie Cuisine > Sprint 13 > Create Placeholder Sprites
    /// Menu: Mamie Cuisine > Sprint 13 > Setup Scene Objects & Wiring
    /// Menu: Mamie Cuisine > Sprint 13 > Validate Deliverables
    /// </summary>
    public static class Sprint13MapSetup
    {
        #region Constants

        private const string DISH_PATH = "Assets/_Project/ScriptableObjects/Dishes";
        private const string LEVEL_PATH = "Assets/_Project/ScriptableObjects/Levels";
        private const string SPRITE_PATH = "Assets/_Project/Sprites/Tiles/Ingredients";
        private const string RAW_PATH = "Assets/_Project/Sprites/Tiles/Ingredients/Raw";
        private const string COOKED_PATH = "Assets/_Project/Sprites/Tiles/Ingredients/Cooked";
        private const string PREFAB_PATH = "Assets/_Project/Prefabs/UI";

        private const float REFERENCE_WIDTH = 1080f;
        private const float REFERENCE_HEIGHT = 1920f;

        #endregion

        #region Menu Items

        [MenuItem("Mamie Cuisine/Sprint 13/Setup Complet")]
        public static void SetupAll()
        {
            CreateAllData();
            CreatePlaceholderSprites();
            SetupSceneObjects();

            EditorUtility.DisplayDialog("Sprint 13",
                "Setup complet termine !\n\n" +
                "- 15 SO_DishData crees\n" +
                "- 20 SO_LevelConfig crees\n" +
                "- 17 placeholder sprites (raw + cooked)\n" +
                "- Map Canvas + 20 MapNodeUI crees\n" +
                "- Recipe Book Canvas cree\n" +
                "- LevelManager et MainMenuUI cables\n\n" +
                "Sauvegardez la scene !",
                "OK");
        }

        [MenuItem("Mamie Cuisine/Sprint 13/Create Level & Dish Data")]
        public static void CreateAllData()
        {
            EnsureDirectoryExists(DISH_PATH);
            EnsureDirectoryExists(LEVEL_PATH);

            int dishCreated = 0, dishUpdated = 0;
            int levelCreated = 0, levelUpdated = 0;

            var dishes = CreateDishes(ref dishCreated, ref dishUpdated);
            CreateLevels(dishes, ref levelCreated, ref levelUpdated);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[Sprint13] Data: {dishCreated} dishes created, {dishUpdated} updated. " +
                      $"{levelCreated} levels created, {levelUpdated} updated.");
        }

        [MenuItem("Mamie Cuisine/Sprint 13/Create Placeholder Sprites")]
        public static void CreatePlaceholderSprites()
        {
            EnsureDirectoryExists(RAW_PATH);
            EnsureDirectoryExists(COOKED_PATH);

            var newIngredients = new Dictionary<string, Color>
            {
                { "Poulet",        new Color(0.96f, 0.87f, 0.70f) },
                { "Aubergine",     new Color(0.56f, 0.27f, 0.68f) },
                { "Igname",        new Color(0.87f, 0.79f, 0.64f) },
                { "Riz",           new Color(0.98f, 0.98f, 0.94f) },
                { "GrainePalme",   new Color(0.80f, 0.36f, 0.13f) },
                { "Gombo",         new Color(0.33f, 0.55f, 0.18f) },
                { "Epices",        new Color(0.80f, 0.20f, 0.10f) },
                { "Huile",         new Color(1.00f, 0.85f, 0.20f) },
                { "Thon",          new Color(0.60f, 0.40f, 0.35f) },
                { "Placali",       new Color(0.95f, 0.93f, 0.85f) },
                { "FarineMais",    new Color(1.00f, 0.95f, 0.70f) },
                { "Sucre",         new Color(1.00f, 1.00f, 1.00f) },
                { "FarineMil",     new Color(0.85f, 0.75f, 0.55f) },
                { "PoissonFume",   new Color(0.55f, 0.35f, 0.20f) },
                { "Crabe",         new Color(0.90f, 0.40f, 0.20f) },
                { "Arachide",      new Color(0.76f, 0.60f, 0.38f) },
                { "Sauce",         new Color(0.70f, 0.25f, 0.10f) }
            };

            int created = 0;

            foreach (var kvp in newIngredients)
            {
                string rawFile = $"{RAW_PATH}/Ingredient_{kvp.Key}_Raw.png";
                string cookedFile = $"{COOKED_PATH}/Ingredient_{kvp.Key}_Cooked.png";

                if (!File.Exists(ToAbsolutePath(rawFile)))
                {
                    CreatePlaceholderPNG(rawFile, kvp.Value, kvp.Key[0]);
                    created++;
                }

                if (!File.Exists(ToAbsolutePath(cookedFile)))
                {
                    // Cooked version: slightly darker/warmer
                    Color cooked = new Color(
                        kvp.Value.r * 0.85f,
                        kvp.Value.g * 0.75f,
                        kvp.Value.b * 0.65f
                    );
                    CreatePlaceholderPNG(cookedFile, cooked, kvp.Key[0]);
                    created++;
                }
            }

            AssetDatabase.Refresh();

            // Set all new sprites to Sprite import mode
            foreach (var kvp in newIngredients)
            {
                SetSpriteImportSettings($"{RAW_PATH}/Ingredient_{kvp.Key}_Raw.png");
                SetSpriteImportSettings($"{COOKED_PATH}/Ingredient_{kvp.Key}_Cooked.png");
            }

            Debug.Log($"[Sprint13] Created {created} placeholder sprite PNGs.");
        }

        [MenuItem("Mamie Cuisine/Sprint 13/Setup Scene Objects & Wiring")]
        public static void SetupSceneObjects()
        {
            Undo.SetCurrentGroupName("Sprint 13 Scene Setup");

            // 1. Load all level configs
            var levelConfigs = LoadAllLevelConfigs();

            // 2. Wire LevelManager
            WireLevelManager(levelConfigs);

            // 3. Create Map Canvas with nodes
            var mapUI = CreateMapCanvas(levelConfigs);

            // 4. Create Recipe Book Canvas
            var recipeBookUI = CreateRecipeBookCanvas(levelConfigs);

            // 5. Wire MainMenuUI
            WireMainMenuUI(mapUI, recipeBookUI);

            // Mark scene dirty
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());

            Debug.Log("[Sprint13] Scene setup complete. Save the scene to persist changes.");
        }

        [MenuItem("Mamie Cuisine/Sprint 13/Recreate Map Canvas (Fix Nodes)")]
        public static void RecreateMapCanvas()
        {
            // Delete existing map canvas
            var existing = Object.FindFirstObjectByType<CoteIvoireMapUI>();
            if (existing != null)
            {
                Undo.DestroyObjectImmediate(existing.gameObject);
                Debug.Log("[Sprint13] Deleted existing Canvas_Map.");
            }

            // Also delete existing recipe book canvas to rewire
            var existingRecipe = Object.FindFirstObjectByType<CahierRecettesUI>();
            if (existingRecipe != null)
            {
                Undo.DestroyObjectImmediate(existingRecipe.gameObject);
                Debug.Log("[Sprint13] Deleted existing Canvas_RecipeBook.");
            }

            // Recreate
            SetupSceneObjects();

            EditorUtility.DisplayDialog("Sprint 13",
                "Map et Recipe Book re-crees avec les noeuds corriges.\nSauvegardez la scene !",
                "OK");
        }

        [MenuItem("Mamie Cuisine/Sprint 13/Validate Deliverables")]
        public static void ValidateDeliverables()
        {
            int issues = 0;
            string report = "=== Sprint 13 Validation Report ===\n\n";

            // Check dish assets
            string[] dishGuids = AssetDatabase.FindAssets("t:SO_DishData", new[] { DISH_PATH });
            report += $"[Dish Assets] Found {dishGuids.Length}/15\n";
            if (dishGuids.Length < 15) issues++;

            // Check level assets
            string[] levelGuids = AssetDatabase.FindAssets("t:SO_LevelConfig", new[] { LEVEL_PATH });
            report += $"[Level Assets] Found {levelGuids.Length}/20\n";
            if (levelGuids.Length < 20) issues++;

            // Check sprites
            int spriteCount = 0;
            string[] rawGuids = AssetDatabase.FindAssets("t:Sprite", new[] { RAW_PATH });
            string[] cookedGuids = AssetDatabase.FindAssets("t:Sprite", new[] { COOKED_PATH });
            spriteCount = rawGuids.Length + cookedGuids.Length;
            report += $"[Sprites] Found {rawGuids.Length} raw + {cookedGuids.Length} cooked = {spriteCount} total\n";

            // Check scene objects
            var levelMgr = Object.FindFirstObjectByType<LevelManager>();
            report += $"\n[Scene] LevelManager: {(levelMgr != null ? "FOUND" : "MISSING")}\n";
            if (levelMgr == null) issues++;
            else
            {
                var so = new SerializedObject(levelMgr);
                var prop = so.FindProperty("_allLevels");
                int count = prop != null ? prop.arraySize : 0;
                report += $"  _allLevels: {count}/20 assigned\n";
                if (count < 20) issues++;
            }

            var mapUI = Object.FindFirstObjectByType<CoteIvoireMapUI>();
            report += $"[Scene] CoteIvoireMapUI: {(mapUI != null ? "FOUND" : "MISSING")}\n";
            if (mapUI == null) issues++;

            var recipeUI = Object.FindFirstObjectByType<CahierRecettesUI>();
            report += $"[Scene] CahierRecettesUI: {(recipeUI != null ? "FOUND" : "MISSING")}\n";
            if (recipeUI == null) issues++;

            var mainMenu = Object.FindFirstObjectByType<MainMenuUI>();
            if (mainMenu != null)
            {
                var so = new SerializedObject(mainMenu);
                var mapProp = so.FindProperty("_mapScreen");
                var recipeProp = so.FindProperty("_recipeBookScreen");
                report += $"[Scene] MainMenuUI._mapScreen: {(mapProp?.objectReferenceValue != null ? "WIRED" : "NOT WIRED")}\n";
                report += $"[Scene] MainMenuUI._recipeBookScreen: {(recipeProp?.objectReferenceValue != null ? "WIRED" : "NOT WIRED")}\n";
                if (mapProp?.objectReferenceValue == null) issues++;
                if (recipeProp?.objectReferenceValue == null) issues++;
            }
            else
            {
                report += "[Scene] MainMenuUI: NOT FOUND\n";
                issues++;
            }

            report += $"\n=== {issues} issue(s) found ===";
            Debug.Log(report);
            EditorUtility.DisplayDialog("Sprint 13 Validation",
                $"{issues} issue(s) found.\n\nSee Console for full report.", "OK");
        }

        #endregion

        #region Dish Creation

        private static Dictionary<string, SO_DishData> CreateDishes(ref int created, ref int updated)
        {
            var dishes = new Dictionary<string, SO_DishData>();

            // Zone 1 - Abidjan
            dishes["Alloco"] = CreateOrUpdateDish("Alloco", "Cocody",
                new List<string> { "BananePlantain", "Huile", "Epices" }, ref created, ref updated);
            dishes["Attieke Poisson"] = CreateOrUpdateDish("Attieke Poisson", "Treichville",
                new List<string> { "Attieke", "Poisson", "Oignon" }, ref created, ref updated);
            dishes["Garba"] = CreateOrUpdateDish("Garba", "Adjame",
                new List<string> { "Attieke", "Thon", "Huile" }, ref created, ref updated);
            dishes["Placali sauce graine"] = CreateOrUpdateDish("Placali sauce graine", "Yopougon",
                new List<string> { "Placali", "GrainePalme", "Viande" }, ref created, ref updated);
            dishes["Kedjenou"] = CreateOrUpdateDish("Kedjenou", "Marcory",
                new List<string> { "Poulet", "Tomate", "Aubergine" }, ref created, ref updated);
            dishes["Foutou igname"] = CreateOrUpdateDish("Foutou igname", "Abobo",
                new List<string> { "Igname", "GrainePalme", "Viande" }, ref created, ref updated);
            dishes["Riz gras"] = CreateOrUpdateDish("Riz gras", "Port-Bouet",
                new List<string> { "Riz", "Tomate", "Poulet" }, ref created, ref updated);
            dishes["Sauce claire"] = CreateOrUpdateDish("Sauce claire", "Plateau",
                new List<string> { "Poisson", "Gombo", "Aubergine" }, ref created, ref updated);
            dishes["Choukouya"] = CreateOrUpdateDish("Choukouya", "Koumassi",
                new List<string> { "Viande", "Epices", "Oignon" }, ref created, ref updated);
            dishes["Poisson braise"] = CreateOrUpdateDish("Poisson braise", "Vridi",
                new List<string> { "Poisson", "Epices", "Attieke" }, ref created, ref updated);

            // Zone 2 - Interieur
            dishes["Kabato"] = CreateOrUpdateDish("Kabato", "Bouake",
                new List<string> { "FarineMais", "Sucre", "BananePlantain" }, ref created, ref updated);
            dishes["To sauce dah"] = CreateOrUpdateDish("To sauce dah", "Korhogo",
                new List<string> { "FarineMil", "Gombo", "PoissonFume" }, ref created, ref updated);
            dishes["Riz sauce graine"] = CreateOrUpdateDish("Riz sauce graine", "Man",
                new List<string> { "Riz", "GrainePalme", "Crabe" }, ref created, ref updated);
            dishes["Foutou banane"] = CreateOrUpdateDish("Foutou banane", "Daloa",
                new List<string> { "BananePlantain", "Igname", "Sauce" }, ref created, ref updated);
            dishes["Sauce arachide"] = CreateOrUpdateDish("Sauce arachide", "Bondoukou",
                new List<string> { "Arachide", "Poulet", "Tomate" }, ref created, ref updated);

            return dishes;
        }

        private static SO_DishData CreateOrUpdateDish(string dishName, string cityName,
            List<string> ingredients, ref int created, ref int updated)
        {
            string safeName = dishName.Replace(" ", "_").Replace("'", "");
            string assetPath = $"{DISH_PATH}/Dish_{safeName}.asset";

            SO_DishData dish = AssetDatabase.LoadAssetAtPath<SO_DishData>(assetPath);
            if (dish == null)
            {
                dish = ScriptableObject.CreateInstance<SO_DishData>();
                AssetDatabase.CreateAsset(dish, assetPath);
                created++;
            }
            else
            {
                updated++;
            }

            dish.dishName = dishName;
            dish.cityName = cityName;
            dish.requiredIngredients = new List<string>(ingredients);
            EditorUtility.SetDirty(dish);
            return dish;
        }

        #endregion

        #region Level Creation

        private static void CreateLevels(Dictionary<string, SO_DishData> dishes,
            ref int created, ref int updated)
        {
            // Zone 1 - Abidjan (levels 1-10)
            CreateLevel(1, dishes["Alloco"], 150f, 2, MamieConstraintType.None, true, ref created, ref updated);
            CreateLevel(2, dishes["Attieke Poisson"], 150f, 3, MamieConstraintType.ViteVite, false, ref created, ref updated);
            CreateLevel(3, dishes["Garba"], 150f, 3, MamieConstraintType.SansMaggi, false, ref created, ref updated);
            CreateLevel(4, dishes["Placali sauce graine"], 150f, 4, MamieConstraintType.AvecLesRestes, false, ref created, ref updated);
            CreateLevel(5, dishes["Kedjenou"], 150f, 4, MamieConstraintType.CommandeSpeciale, false, ref created, ref updated);
            CreateLevel(6, dishes["Foutou igname"], 150f, 4, MamieConstraintType.ViteVite, false, ref created, ref updated);
            CreateLevel(7, dishes["Riz gras"], 150f, 5, MamieConstraintType.SansMaggi, false, ref created, ref updated);
            CreateLevel(8, dishes["Sauce claire"], 150f, 5, MamieConstraintType.GoutParfait, false, ref created, ref updated);
            CreateLevel(9, dishes["Choukouya"], 150f, 5, MamieConstraintType.AvecLesRestes, false, ref created, ref updated);
            CreateLevel(10, dishes["Poisson braise"], 150f, 6, MamieConstraintType.PlatVIP, false, ref created, ref updated);

            // Zone 2 - Interieur (levels 11-15)
            CreateLevel(11, dishes["Kabato"], 200f, 4, MamieConstraintType.ViteVite, false, ref created, ref updated);
            CreateLevel(12, dishes["To sauce dah"], 200f, 5, MamieConstraintType.SansMaggi, false, ref created, ref updated);
            CreateLevel(13, dishes["Riz sauce graine"], 200f, 5, MamieConstraintType.CommandeSpeciale, false, ref created, ref updated);
            CreateLevel(14, dishes["Foutou banane"], 200f, 5, MamieConstraintType.GoutParfait, false, ref created, ref updated);
            CreateLevel(15, dishes["Sauce arachide"], 200f, 6, MamieConstraintType.PlatVIP, false, ref created, ref updated);

            // Levels 16-20: Placeholder configs
            for (int i = 16; i <= 20; i++)
            {
                CreateLevel(i, null, 250f, 6, MamieConstraintType.None, false, ref created, ref updated);
            }
        }

        private static void CreateLevel(int levelNumber, SO_DishData dish, float budget,
            int targetDishes, MamieConstraintType constraint, bool isTutorial,
            ref int created, ref int updated)
        {
            string assetPath = $"{LEVEL_PATH}/Level_{levelNumber:D3}.asset";

            SO_LevelConfig config = AssetDatabase.LoadAssetAtPath<SO_LevelConfig>(assetPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<SO_LevelConfig>();
                AssetDatabase.CreateAsset(config, assetPath);
                created++;
            }
            else
            {
                updated++;
            }

            config.levelNumber = levelNumber;
            config.dish = dish;
            config.marketBudget = budget;
            config.targetDishes = targetDishes;
            config.isTutorialLevel = isTutorial;
            config.fireStartValue = levelNumber <= 5 ? 60f : 50f;
            config.fireDecayMultiplier = 1f + (levelNumber - 1) * 0.05f;

            if (constraint != MamieConstraintType.None)
            {
                config.skipMamieChallenge = false;
                config.mamieConstraintType = constraint;
                config.mamieTargetDishes = Mathf.Max(2, targetDishes - 1);
            }
            else
            {
                config.skipMamieChallenge = true;
                config.mamieConstraintType = MamieConstraintType.None;
            }

            EditorUtility.SetDirty(config);
        }

        #endregion

        #region Placeholder Sprites

        private static void CreatePlaceholderPNG(string assetPath, Color color, char letter)
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

            // Fill with base color
            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = color;

            // Draw a simple border (2px)
            Color borderColor = new Color(color.r * 0.5f, color.g * 0.5f, color.b * 0.5f, 1f);
            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    if (x < 2 || x >= size - 2 || y < 2 || y >= size - 2)
                        pixels[y * size + x] = borderColor;
                }
            }

            // Draw letter initial in center (simple 5x7 pixel font, scaled 3x)
            DrawLetterOnTexture(pixels, size, letter, Color.white);

            tex.SetPixels(pixels);
            tex.Apply();

            byte[] pngBytes = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);

            string absPath = ToAbsolutePath(assetPath);
            string dir = Path.GetDirectoryName(absPath);
            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            File.WriteAllBytes(absPath, pngBytes);
        }

        private static void DrawLetterOnTexture(Color[] pixels, int texSize, char letter, Color letterColor)
        {
            // Simple block letter rendering: draw a filled rectangle as initial marker
            int centerX = texSize / 2;
            int centerY = texSize / 2;
            int halfSize = 16;

            // Draw a circle-ish shape for the letter background
            Color darkColor = new Color(0f, 0f, 0f, 0.3f);
            for (int x = centerX - halfSize; x <= centerX + halfSize; x++)
            {
                for (int y = centerY - halfSize; y <= centerY + halfSize; y++)
                {
                    if (x >= 0 && x < texSize && y >= 0 && y < texSize)
                    {
                        float dist = Mathf.Sqrt((x - centerX) * (x - centerX) + (y - centerY) * (y - centerY));
                        if (dist <= halfSize)
                        {
                            pixels[y * texSize + x] = Color.Lerp(pixels[y * texSize + x], darkColor, 0.4f);
                        }
                    }
                }
            }
        }

        private static void SetSpriteImportSettings(string assetPath)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 128;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = 128;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        #endregion

        #region Scene Setup

        private static SO_LevelConfig[] LoadAllLevelConfigs()
        {
            var configs = new List<SO_LevelConfig>();
            for (int i = 1; i <= 20; i++)
            {
                string path = $"{LEVEL_PATH}/Level_{i:D3}.asset";
                var config = AssetDatabase.LoadAssetAtPath<SO_LevelConfig>(path);
                if (config != null)
                    configs.Add(config);
                else
                    Debug.LogWarning($"[Sprint13] Level config not found: {path}. Run 'Create Level & Dish Data' first.");
            }
            return configs.ToArray();
        }

        private static void WireLevelManager(SO_LevelConfig[] configs)
        {
            var levelMgr = Object.FindFirstObjectByType<LevelManager>();
            if (levelMgr == null)
            {
                Debug.LogWarning("[Sprint13] LevelManager not found in scene. Creating one.");
                var go = new GameObject("LevelManager");
                Undo.RegisterCreatedObjectUndo(go, "Create LevelManager");
                levelMgr = go.AddComponent<LevelManager>();
            }

            var so = new SerializedObject(levelMgr);
            var prop = so.FindProperty("_allLevels");
            if (prop != null)
            {
                prop.arraySize = configs.Length;
                for (int i = 0; i < configs.Length; i++)
                {
                    prop.GetArrayElementAtIndex(i).objectReferenceValue = configs[i];
                }
                so.ApplyModifiedProperties();
                Debug.Log($"[Sprint13] LevelManager: assigned {configs.Length} level configs.");
            }
            else
            {
                Debug.LogError("[Sprint13] LevelManager._allLevels property not found!");
            }
        }

        private static CoteIvoireMapUI CreateMapCanvas(SO_LevelConfig[] configs)
        {
            // Check if already exists
            var existing = Object.FindFirstObjectByType<CoteIvoireMapUI>();
            if (existing != null)
            {
                Debug.Log("[Sprint13] CoteIvoireMapUI already exists. Wiring nodes.");
                WireMapNodes(existing, configs);
                return existing;
            }

            // Create Canvas
            var canvasGO = new GameObject("Canvas_Map");
            Undo.RegisterCreatedObjectUndo(canvasGO, "Create Canvas_Map");

            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 15;

            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(REFERENCE_WIDTH, REFERENCE_HEIGHT);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGO.AddComponent<GraphicRaycaster>();

            // Map Panel
            var mapPanelGO = CreateUIChild(canvasGO, "MapPanel", true);
            var mapPanelImage = mapPanelGO.AddComponent<Image>();
            mapPanelImage.color = new Color(0.85f, 0.78f, 0.65f, 1f); // Parchment-like

            // ScrollRect
            var scrollGO = CreateUIChild(mapPanelGO, "ScrollView", true);
            var scrollRect = scrollGO.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;

            // Viewport
            var viewportGO = CreateUIChild(scrollGO, "Viewport", true);
            viewportGO.AddComponent<Image>().color = Color.clear;
            viewportGO.AddComponent<Mask>().showMaskGraphic = false;
            scrollRect.viewport = viewportGO.GetComponent<RectTransform>();

            // Content
            var contentGO = CreateUIChild(viewportGO, "Content", false);
            var contentRect = contentGO.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0, 1);
            contentRect.anchorMax = new Vector2(1, 1);
            contentRect.pivot = new Vector2(0.5f, 1);
            contentRect.sizeDelta = new Vector2(0, 3000); // tall scrollable content
            scrollRect.content = contentRect;

            // Back button
            var backBtnGO = CreateButton(mapPanelGO, "BackButton", "< Retour",
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(20, -20), new Vector2(200, 60));

            // Zone name text
            var zoneTextGO = CreateUIChild(mapPanelGO, "ZoneNameText", false);
            var zoneRect = zoneTextGO.GetComponent<RectTransform>();
            zoneRect.anchorMin = new Vector2(0.3f, 0.95f);
            zoneRect.anchorMax = new Vector2(0.7f, 1f);
            zoneRect.offsetMin = Vector2.zero;
            zoneRect.offsetMax = Vector2.zero;
            var zoneText = zoneTextGO.AddComponent<Text>();
            zoneText.text = "Abidjan";
            zoneText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            zoneText.fontSize = 32;
            zoneText.alignment = TextAnchor.MiddleCenter;
            zoneText.color = new Color(0.3f, 0.2f, 0.1f);

            // Create 20 MapNodeUI objects inside content
            var nodeUIs = new MapNodeUI[20];
            // City names for positioning reference
            string[] cityNames = {
                "Cocody", "Treichville", "Adjame", "Yopougon", "Marcory",
                "Abobo", "Port-Bouet", "Plateau", "Koumassi", "Vridi",
                "Bouake", "Korhogo", "Man", "Daloa", "Bondoukou",
                "San-Pedro", "Yamoussoukro", "Gagnoa", "Divo", "Abengourou"
            };

            for (int i = 0; i < 20; i++)
            {
                int levelNum = i + 1;
                string nodeName = $"MapNode_{levelNum:D2}";
                var nodeGO = new GameObject(nodeName);
                nodeGO.transform.SetParent(contentGO.transform, false);

                var nodeRect = nodeGO.AddComponent<RectTransform>();
                // Anchor to top-center of Content so positions are relative to the top
                nodeRect.anchorMin = new Vector2(0.5f, 1f);
                nodeRect.anchorMax = new Vector2(0.5f, 1f);
                nodeRect.pivot = new Vector2(0.5f, 0.5f);
                // Zigzag layout: alternate left/right, flowing down from top
                float xPos = (i % 2 == 0) ? -150f : 150f;
                float yPos = -100f - (i * 130f);
                nodeRect.anchoredPosition = new Vector2(xPos, yPos);
                nodeRect.sizeDelta = new Vector2(120, 120);

                // Node background image
                var nodeImage = nodeGO.AddComponent<Image>();
                nodeImage.color = new Color(0.95f, 0.85f, 0.65f);

                // Button
                var nodeButton = nodeGO.AddComponent<Button>();
                nodeButton.targetGraphic = nodeImage;

                // Level number text
                var numTextGO = CreateUIChild(nodeGO, "LevelNumber", true);
                var numText = numTextGO.AddComponent<Text>();
                numText.text = levelNum.ToString();
                numText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                numText.fontSize = 28;
                numText.alignment = TextAnchor.MiddleCenter;
                numText.color = Color.black;

                // Lock icon
                var lockGO = CreateUIChild(nodeGO, "LockIcon", true);
                var lockImage = lockGO.AddComponent<Image>();
                lockImage.color = new Color(0.4f, 0.4f, 0.4f);

                // Glow effect
                var glowGO = CreateUIChild(nodeGO, "GlowEffect", false);
                glowGO.GetComponent<RectTransform>().sizeDelta = new Vector2(140, 140);
                var glowImage = glowGO.AddComponent<Image>();
                glowImage.color = new Color(1f, 0.9f, 0.4f, 0.3f);
                glowGO.SetActive(false);

                // Stars (3)
                var starsParent = CreateUIChild(nodeGO, "Stars", false);
                var starsRect = starsParent.GetComponent<RectTransform>();
                starsRect.anchorMin = new Vector2(0, 0);
                starsRect.anchorMax = new Vector2(1, 0);
                starsRect.pivot = new Vector2(0.5f, 1);
                starsRect.sizeDelta = new Vector2(0, 30);
                starsRect.anchoredPosition = new Vector2(0, -5);

                Image[] starImages = new Image[3];
                for (int s = 0; s < 3; s++)
                {
                    var starGO = new GameObject($"Star_{s + 1}");
                    starGO.transform.SetParent(starsParent.transform, false);
                    var starRect = starGO.AddComponent<RectTransform>();
                    starRect.anchoredPosition = new Vector2(-25 + s * 25, 0);
                    starRect.sizeDelta = new Vector2(20, 20);
                    starImages[s] = starGO.AddComponent<Image>();
                    starImages[s].color = new Color(1f, 0.84f, 0f);
                }

                // City label under node
                var cityLabelGO = CreateUIChild(nodeGO, "CityLabel", false);
                var cityRect = cityLabelGO.GetComponent<RectTransform>();
                cityRect.anchorMin = new Vector2(0, 0);
                cityRect.anchorMax = new Vector2(1, 0);
                cityRect.pivot = new Vector2(0.5f, 1);
                cityRect.sizeDelta = new Vector2(150, 25);
                cityRect.anchoredPosition = new Vector2(0, -35);
                var cityText = cityLabelGO.AddComponent<Text>();
                cityText.text = i < cityNames.Length ? cityNames[i] : "";
                cityText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                cityText.fontSize = 16;
                cityText.alignment = TextAnchor.MiddleCenter;
                cityText.color = new Color(0.3f, 0.2f, 0.1f);

                // Add MapNodeUI component and wire
                var mapNodeUI = nodeGO.AddComponent<MapNodeUI>();
                var nodeSO = new SerializedObject(mapNodeUI);
                SetProperty(nodeSO, "_nodeButton", nodeButton);
                SetProperty(nodeSO, "_levelNumberText", numText);
                SetProperty(nodeSO, "_nodeIcon", nodeImage);
                SetProperty(nodeSO, "_lockIcon", lockImage);
                SetProperty(nodeSO, "_glowEffect", glowGO);

                // Wire star images array
                var starsProp = nodeSO.FindProperty("_starImages");
                if (starsProp != null)
                {
                    starsProp.arraySize = 3;
                    for (int s = 0; s < 3; s++)
                        starsProp.GetArrayElementAtIndex(s).objectReferenceValue = starImages[s];
                }

                nodeSO.ApplyModifiedProperties();
                nodeUIs[i] = mapNodeUI;
            }

            // Create LevelInfoPopup
            var popupGO = CreateUIChild(mapPanelGO, "LevelInfoPopup", false);
            var popup = CreateLevelInfoPopup(popupGO);

            // Path line (decorative)
            var pathLineGO = CreateUIChild(contentGO, "PathLine", true);
            var pathLineImage = pathLineGO.AddComponent<Image>();
            pathLineImage.color = new Color(0.6f, 0.5f, 0.3f, 0.5f);
            pathLineGO.transform.SetAsFirstSibling();

            // Add CoteIvoireMapUI component and wire
            var mapUI = canvasGO.AddComponent<CoteIvoireMapUI>();
            var mapSO = new SerializedObject(mapUI);
            SetProperty(mapSO, "_mapPanel", mapPanelGO);
            SetProperty(mapSO, "_scrollRect", scrollRect);
            SetProperty(mapSO, "_mapContent", contentRect);
            SetProperty(mapSO, "_backButton", backBtnGO.GetComponent<Button>());
            SetProperty(mapSO, "_zoneNameText", zoneText);
            SetProperty(mapSO, "_levelInfoPopup", popup);
            SetProperty(mapSO, "_pathLine", pathLineImage);

            // Wire level nodes array
            var nodesProp = mapSO.FindProperty("_levelNodes");
            if (nodesProp != null)
            {
                nodesProp.arraySize = 20;
                for (int i = 0; i < 20; i++)
                    nodesProp.GetArrayElementAtIndex(i).objectReferenceValue = nodeUIs[i];
            }

            mapSO.ApplyModifiedProperties();

            // Start hidden
            mapPanelGO.SetActive(false);

            Debug.Log("[Sprint13] Map Canvas created with 20 nodes.");
            return mapUI;
        }

        private static void WireMapNodes(CoteIvoireMapUI mapUI, SO_LevelConfig[] configs)
        {
            // Just ensure the node array is properly sized
            var so = new SerializedObject(mapUI);
            var nodesProp = so.FindProperty("_levelNodes");
            if (nodesProp != null && nodesProp.arraySize < 20)
            {
                Debug.LogWarning("[Sprint13] Map has fewer than 20 nodes. Consider re-running full setup.");
            }
            so.ApplyModifiedProperties();
        }

        private static LevelInfoPopupUI CreateLevelInfoPopup(GameObject parent)
        {
            var popupRect = parent.GetComponent<RectTransform>();
            popupRect.anchorMin = new Vector2(0.1f, 0.3f);
            popupRect.anchorMax = new Vector2(0.9f, 0.7f);
            popupRect.offsetMin = Vector2.zero;
            popupRect.offsetMax = Vector2.zero;

            var popupImage = parent.AddComponent<Image>();
            popupImage.color = new Color(1f, 0.97f, 0.90f, 0.95f);

            // Level number
            var levelTextGO = CreateUIChild(parent, "LevelNumberText", false);
            var ltRect = levelTextGO.GetComponent<RectTransform>();
            ltRect.anchorMin = new Vector2(0.1f, 0.8f);
            ltRect.anchorMax = new Vector2(0.9f, 0.95f);
            ltRect.offsetMin = Vector2.zero;
            ltRect.offsetMax = Vector2.zero;
            var levelText = levelTextGO.AddComponent<Text>();
            levelText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            levelText.fontSize = 28;
            levelText.alignment = TextAnchor.MiddleCenter;
            levelText.color = new Color(0.3f, 0.2f, 0.1f);

            // Dish name
            var dishTextGO = CreateUIChild(parent, "DishNameText", false);
            var dtRect = dishTextGO.GetComponent<RectTransform>();
            dtRect.anchorMin = new Vector2(0.1f, 0.6f);
            dtRect.anchorMax = new Vector2(0.9f, 0.8f);
            dtRect.offsetMin = Vector2.zero;
            dtRect.offsetMax = Vector2.zero;
            var dishText = dishTextGO.AddComponent<Text>();
            dishText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            dishText.fontSize = 36;
            dishText.alignment = TextAnchor.MiddleCenter;
            dishText.color = Color.black;

            // City name
            var cityTextGO = CreateUIChild(parent, "CityNameText", false);
            var ctRect = cityTextGO.GetComponent<RectTransform>();
            ctRect.anchorMin = new Vector2(0.1f, 0.5f);
            ctRect.anchorMax = new Vector2(0.9f, 0.6f);
            ctRect.offsetMin = Vector2.zero;
            ctRect.offsetMax = Vector2.zero;
            var cityText = cityTextGO.AddComponent<Text>();
            cityText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            cityText.fontSize = 22;
            cityText.alignment = TextAnchor.MiddleCenter;
            cityText.color = new Color(0.4f, 0.3f, 0.2f);

            // Best score
            var scoreTextGO = CreateUIChild(parent, "BestScoreText", false);
            var stRect = scoreTextGO.GetComponent<RectTransform>();
            stRect.anchorMin = new Vector2(0.1f, 0.35f);
            stRect.anchorMax = new Vector2(0.9f, 0.5f);
            stRect.offsetMin = Vector2.zero;
            stRect.offsetMax = Vector2.zero;
            var scoreText = scoreTextGO.AddComponent<Text>();
            scoreText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            scoreText.fontSize = 20;
            scoreText.alignment = TextAnchor.MiddleCenter;
            scoreText.color = new Color(0.3f, 0.3f, 0.3f);

            // Stars
            Image[] stars = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var starGO = CreateUIChild(parent, $"Star_{i + 1}", false);
                var sr = starGO.GetComponent<RectTransform>();
                sr.anchorMin = new Vector2(0.35f + i * 0.1f, 0.22f);
                sr.anchorMax = new Vector2(0.45f + i * 0.1f, 0.35f);
                sr.offsetMin = Vector2.zero;
                sr.offsetMax = Vector2.zero;
                stars[i] = starGO.AddComponent<Image>();
                stars[i].color = new Color(1f, 0.84f, 0f);
            }

            // Play button
            var playBtnGO = CreateButton(parent, "PlayButton", "Jouer !",
                new Vector2(0.25f, 0.05f), new Vector2(0.75f, 0.2f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            var playRect = playBtnGO.GetComponent<RectTransform>();
            playRect.offsetMin = Vector2.zero;
            playRect.offsetMax = Vector2.zero;

            // Close button
            var closeBtnGO = CreateButton(parent, "CloseButton", "X",
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-10, -10), new Vector2(50, 50));

            // Add component and wire
            var popup = parent.AddComponent<LevelInfoPopupUI>();
            var so = new SerializedObject(popup);
            SetProperty(so, "_popupPanel", parent);
            SetProperty(so, "_levelNumberText", levelText);
            SetProperty(so, "_dishNameText", dishText);
            SetProperty(so, "_cityNameText", cityText);
            SetProperty(so, "_bestScoreText", scoreText);
            SetProperty(so, "_playButton", playBtnGO.GetComponent<Button>());
            SetProperty(so, "_closeButton", closeBtnGO.GetComponent<Button>());

            var starsProp = so.FindProperty("_starImages");
            if (starsProp != null)
            {
                starsProp.arraySize = 3;
                for (int i = 0; i < 3; i++)
                    starsProp.GetArrayElementAtIndex(i).objectReferenceValue = stars[i];
            }

            so.ApplyModifiedProperties();

            parent.SetActive(false);
            return popup;
        }

        private static CahierRecettesUI CreateRecipeBookCanvas(SO_LevelConfig[] configs)
        {
            var existing = Object.FindFirstObjectByType<CahierRecettesUI>();
            if (existing != null)
            {
                Debug.Log("[Sprint13] CahierRecettesUI already exists. Wiring level configs.");
                var exSO = new SerializedObject(existing);
                var exProp = exSO.FindProperty("_allLevels");
                if (exProp != null)
                {
                    exProp.arraySize = configs.Length;
                    for (int i = 0; i < configs.Length; i++)
                        exProp.GetArrayElementAtIndex(i).objectReferenceValue = configs[i];
                    exSO.ApplyModifiedProperties();
                }
                return existing;
            }

            // Create Canvas
            var canvasGO = new GameObject("Canvas_RecipeBook");
            Undo.RegisterCreatedObjectUndo(canvasGO, "Create Canvas_RecipeBook");

            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 16;

            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(REFERENCE_WIDTH, REFERENCE_HEIGHT);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGO.AddComponent<GraphicRaycaster>();

            // Book panel
            var bookPanelGO = CreateUIChild(canvasGO, "BookPanel", true);
            var bookImage = bookPanelGO.AddComponent<Image>();
            bookImage.color = new Color(1f, 0.97f, 0.90f); // Warm book color

            // Title
            var titleGO = CreateUIChild(bookPanelGO, "Title", false);
            var titleRect = titleGO.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.1f, 0.92f);
            titleRect.anchorMax = new Vector2(0.9f, 0.98f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;
            var titleText = titleGO.AddComponent<Text>();
            titleText.text = "Cahier de Recettes";
            titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            titleText.fontSize = 36;
            titleText.alignment = TextAnchor.MiddleCenter;
            titleText.color = new Color(0.3f, 0.2f, 0.1f);

            // Collection counter
            var counterGO = CreateUIChild(bookPanelGO, "CollectionCounter", false);
            var counterRect = counterGO.GetComponent<RectTransform>();
            counterRect.anchorMin = new Vector2(0.2f, 0.88f);
            counterRect.anchorMax = new Vector2(0.8f, 0.92f);
            counterRect.offsetMin = Vector2.zero;
            counterRect.offsetMax = Vector2.zero;
            var counterText = counterGO.AddComponent<Text>();
            counterText.text = "0/20 recettes debloquees";
            counterText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            counterText.fontSize = 22;
            counterText.alignment = TextAnchor.MiddleCenter;
            counterText.color = new Color(0.5f, 0.4f, 0.3f);

            // ScrollRect for pages
            var scrollGO = CreateUIChild(bookPanelGO, "PageScrollView", false);
            var scrollRectComp = scrollGO.GetComponent<RectTransform>();
            scrollRectComp.anchorMin = new Vector2(0.02f, 0.05f);
            scrollRectComp.anchorMax = new Vector2(0.98f, 0.87f);
            scrollRectComp.offsetMin = Vector2.zero;
            scrollRectComp.offsetMax = Vector2.zero;
            var scrollView = scrollGO.AddComponent<ScrollRect>();
            scrollView.horizontal = false;
            scrollView.vertical = true;

            var viewportGO = CreateUIChild(scrollGO, "Viewport", true);
            viewportGO.AddComponent<Image>().color = Color.clear;
            viewportGO.AddComponent<Mask>().showMaskGraphic = false;
            scrollView.viewport = viewportGO.GetComponent<RectTransform>();

            var contentGO = CreateUIChild(viewportGO, "PageContainer", false);
            var contentR = contentGO.GetComponent<RectTransform>();
            contentR.anchorMin = new Vector2(0, 1);
            contentR.anchorMax = new Vector2(1, 1);
            contentR.pivot = new Vector2(0.5f, 1);
            contentR.sizeDelta = new Vector2(0, 0);

            var vlg = contentGO.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 20;
            vlg.padding = new RectOffset(10, 10, 10, 10);
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            var csf = contentGO.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollView.content = contentR;

            // Back button
            var backBtnGO = CreateButton(bookPanelGO, "BackButton", "< Retour",
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(20, -20), new Vector2(200, 60));

            // Create RecipePage prefab
            var recipePagePrefab = CreateRecipePagePrefab();

            // Add CahierRecettesUI and wire
            var recipeUI = canvasGO.AddComponent<CahierRecettesUI>();
            var so = new SerializedObject(recipeUI);
            SetProperty(so, "_bookPanel", bookPanelGO);
            SetProperty(so, "_pageScrollRect", scrollView);
            SetProperty(so, "_pageContainer", contentR);
            SetProperty(so, "_collectionCounterText", counterText);
            SetProperty(so, "_backButton", backBtnGO.GetComponent<Button>());

            if (recipePagePrefab != null)
                SetProperty(so, "_recipePagePrefab", recipePagePrefab);

            // Wire level configs
            var levelsProp = so.FindProperty("_allLevels");
            if (levelsProp != null)
            {
                levelsProp.arraySize = configs.Length;
                for (int i = 0; i < configs.Length; i++)
                    levelsProp.GetArrayElementAtIndex(i).objectReferenceValue = configs[i];
            }

            so.ApplyModifiedProperties();

            bookPanelGO.SetActive(false);

            Debug.Log("[Sprint13] Recipe Book Canvas created.");
            return recipeUI;
        }

        private static RecipePageUI CreateRecipePagePrefab()
        {
            EnsureDirectoryExists(PREFAB_PATH);
            string prefabPath = $"{PREFAB_PATH}/RecipePage.prefab";

            // Check existing prefab
            var existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (existingPrefab != null)
            {
                var existingComponent = existingPrefab.GetComponent<RecipePageUI>();
                if (existingComponent != null)
                    return existingComponent;
            }

            // Build prefab hierarchy
            var root = new GameObject("RecipePage");
            var rootRect = root.AddComponent<RectTransform>();
            rootRect.sizeDelta = new Vector2(0, 400);

            var rootLayout = root.AddComponent<LayoutElement>();
            rootLayout.preferredHeight = 400;

            var rootImage = root.AddComponent<Image>();
            rootImage.color = new Color(1f, 0.98f, 0.93f);

            // Dish image placeholder
            var dishImgGO = CreateUIChild(root, "DishImage", false);
            var diRect = dishImgGO.GetComponent<RectTransform>();
            diRect.anchorMin = new Vector2(0.05f, 0.5f);
            diRect.anchorMax = new Vector2(0.4f, 0.95f);
            diRect.offsetMin = Vector2.zero;
            diRect.offsetMax = Vector2.zero;
            var dishImage = dishImgGO.AddComponent<Image>();
            dishImage.color = new Color(0.9f, 0.85f, 0.75f);

            // Dish name
            var dishNameGO = CreateUIChild(root, "DishName", false);
            var dnRect = dishNameGO.GetComponent<RectTransform>();
            dnRect.anchorMin = new Vector2(0.42f, 0.8f);
            dnRect.anchorMax = new Vector2(0.95f, 0.95f);
            dnRect.offsetMin = Vector2.zero;
            dnRect.offsetMax = Vector2.zero;
            var dishNameText = dishNameGO.AddComponent<Text>();
            dishNameText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            dishNameText.fontSize = 28;
            dishNameText.fontStyle = FontStyle.Bold;
            dishNameText.color = new Color(0.2f, 0.15f, 0.1f);

            // City name
            var cityNameGO = CreateUIChild(root, "CityName", false);
            var cnRect = cityNameGO.GetComponent<RectTransform>();
            cnRect.anchorMin = new Vector2(0.42f, 0.7f);
            cnRect.anchorMax = new Vector2(0.95f, 0.8f);
            cnRect.offsetMin = Vector2.zero;
            cnRect.offsetMax = Vector2.zero;
            var cityNameText = cityNameGO.AddComponent<Text>();
            cityNameText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            cityNameText.fontSize = 20;
            cityNameText.color = new Color(0.4f, 0.3f, 0.2f);

            // Ingredient list
            var ingredGO = CreateUIChild(root, "IngredientList", false);
            var igRect = ingredGO.GetComponent<RectTransform>();
            igRect.anchorMin = new Vector2(0.42f, 0.35f);
            igRect.anchorMax = new Vector2(0.95f, 0.7f);
            igRect.offsetMin = Vector2.zero;
            igRect.offsetMax = Vector2.zero;
            var ingredText = ingredGO.AddComponent<Text>();
            ingredText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            ingredText.fontSize = 18;
            ingredText.color = new Color(0.3f, 0.25f, 0.15f);

            // Recipe description
            var descGO = CreateUIChild(root, "RecipeDescription", false);
            var descRect = descGO.GetComponent<RectTransform>();
            descRect.anchorMin = new Vector2(0.05f, 0.2f);
            descRect.anchorMax = new Vector2(0.95f, 0.48f);
            descRect.offsetMin = Vector2.zero;
            descRect.offsetMax = Vector2.zero;
            var descText = descGO.AddComponent<Text>();
            descText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            descText.fontSize = 16;
            descText.fontStyle = FontStyle.Italic;
            descText.color = new Color(0.4f, 0.35f, 0.25f);

            // Mamie comment
            var mamieGO = CreateUIChild(root, "MamieComment", false);
            var mcRect = mamieGO.GetComponent<RectTransform>();
            mcRect.anchorMin = new Vector2(0.05f, 0.05f);
            mcRect.anchorMax = new Vector2(0.65f, 0.2f);
            mcRect.offsetMin = Vector2.zero;
            mcRect.offsetMax = Vector2.zero;
            var mamieText = mamieGO.AddComponent<Text>();
            mamieText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            mamieText.fontSize = 16;
            mamieText.fontStyle = FontStyle.Italic;
            mamieText.color = new Color(0.5f, 0.3f, 0.1f);

            // Stars
            Image[] starImages = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var starGO = CreateUIChild(root, $"Star_{i + 1}", false);
                var sr = starGO.GetComponent<RectTransform>();
                sr.anchorMin = new Vector2(0.42f + i * 0.06f, 0.22f);
                sr.anchorMax = new Vector2(0.48f + i * 0.06f, 0.33f);
                sr.offsetMin = Vector2.zero;
                sr.offsetMax = Vector2.zero;
                starImages[i] = starGO.AddComponent<Image>();
                starImages[i].color = new Color(1f, 0.84f, 0f);
            }

            // Best score
            var scoreGO = CreateUIChild(root, "BestScore", false);
            var bsRect = scoreGO.GetComponent<RectTransform>();
            bsRect.anchorMin = new Vector2(0.65f, 0.05f);
            bsRect.anchorMax = new Vector2(0.95f, 0.15f);
            bsRect.offsetMin = Vector2.zero;
            bsRect.offsetMax = Vector2.zero;
            var scoreText = scoreGO.AddComponent<Text>();
            scoreText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            scoreText.fontSize = 16;
            scoreText.alignment = TextAnchor.MiddleRight;
            scoreText.color = new Color(0.3f, 0.3f, 0.3f);

            // Replay button
            var replayBtnGO = CreateButton(root, "ReplayButton", "Rejouer",
                new Vector2(0.7f, 0.15f), new Vector2(0.95f, 0.3f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            var replayRect = replayBtnGO.GetComponent<RectTransform>();
            replayRect.offsetMin = Vector2.zero;
            replayRect.offsetMax = Vector2.zero;

            // Locked overlay
            var lockedGO = CreateUIChild(root, "LockedOverlay", true);
            var lockedImage = lockedGO.AddComponent<Image>();
            lockedImage.color = new Color(0f, 0f, 0f, 0.6f);

            var lockIconGO = CreateUIChild(lockedGO, "LockIcon", false);
            var liRect = lockIconGO.GetComponent<RectTransform>();
            liRect.anchorMin = new Vector2(0.4f, 0.3f);
            liRect.anchorMax = new Vector2(0.6f, 0.7f);
            liRect.offsetMin = Vector2.zero;
            liRect.offsetMax = Vector2.zero;
            var lockIcon = lockIconGO.AddComponent<Image>();
            lockIcon.color = new Color(0.8f, 0.8f, 0.8f);

            // Add RecipePageUI and wire
            var recipePage = root.AddComponent<RecipePageUI>();
            var rso = new SerializedObject(recipePage);
            SetProperty(rso, "_dishImage", dishImage);
            SetProperty(rso, "_dishNameText", dishNameText);
            SetProperty(rso, "_cityNameText", cityNameText);
            SetProperty(rso, "_ingredientListText", ingredText);
            SetProperty(rso, "_recipeDescriptionText", descText);
            SetProperty(rso, "_mamieCommentText", mamieText);
            SetProperty(rso, "_bestScoreText", scoreText);
            SetProperty(rso, "_replayButton", replayBtnGO.GetComponent<Button>());
            SetProperty(rso, "_lockedOverlay", lockedGO);
            SetProperty(rso, "_lockedIcon", lockIcon);

            var starsProp = rso.FindProperty("_starImages");
            if (starsProp != null)
            {
                starsProp.arraySize = 3;
                for (int i = 0; i < 3; i++)
                    starsProp.GetArrayElementAtIndex(i).objectReferenceValue = starImages[i];
            }

            rso.ApplyModifiedProperties();

            // Save as prefab
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);

            Debug.Log($"[Sprint13] RecipePage prefab saved to {prefabPath}");
            return prefab.GetComponent<RecipePageUI>();
        }

        private static void WireMainMenuUI(CoteIvoireMapUI mapUI, CahierRecettesUI recipeUI)
        {
            var mainMenu = Object.FindFirstObjectByType<MainMenuUI>();
            if (mainMenu == null)
            {
                Debug.LogWarning("[Sprint13] MainMenuUI not found in scene. Skipping wiring.");
                return;
            }

            var so = new SerializedObject(mainMenu);
            if (mapUI != null)
                SetProperty(so, "_mapScreen", mapUI);
            if (recipeUI != null)
                SetProperty(so, "_recipeBookScreen", recipeUI);
            so.ApplyModifiedProperties();

            Debug.Log("[Sprint13] MainMenuUI wired with map and recipe book references.");
        }

        #endregion

        #region UI Helpers

        private static GameObject CreateUIChild(GameObject parent, string name, bool stretchFill)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);

            var rect = go.AddComponent<RectTransform>();
            if (stretchFill)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }

            return go;
        }

        private static GameObject CreateButton(GameObject parent, string name, string label,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var btnGO = new GameObject(name);
            btnGO.transform.SetParent(parent.transform, false);

            var rect = btnGO.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;

            var image = btnGO.AddComponent<Image>();
            image.color = new Color(0.85f, 0.55f, 0.20f);

            var button = btnGO.AddComponent<Button>();
            button.targetGraphic = image;

            var textGO = new GameObject("Text");
            textGO.transform.SetParent(btnGO.transform, false);
            var textRect = textGO.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            var text = textGO.AddComponent<Text>();
            text.text = label;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 22;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;

            return btnGO;
        }

        private static void SetProperty(SerializedObject so, string name, Object value)
        {
            var prop = so.FindProperty(name);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
            }
            else
            {
                Debug.LogWarning($"[Sprint13] Property '{name}' not found on {so.targetObject.GetType().Name}");
            }
        }

        #endregion

        #region Utility

        private static void EnsureDirectoryExists(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                string[] parts = path.Split('/');
                string current = parts[0];
                for (int i = 1; i < parts.Length; i++)
                {
                    string next = current + "/" + parts[i];
                    if (!AssetDatabase.IsValidFolder(next))
                    {
                        AssetDatabase.CreateFolder(current, parts[i]);
                    }
                    current = next;
                }
            }
        }

        private static string ToAbsolutePath(string assetPath)
        {
            return Path.Combine(Application.dataPath, "..", assetPath);
        }

        #endregion
    }
}
