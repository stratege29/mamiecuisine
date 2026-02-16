using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using MamieCuisine.Data;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Editor utility to generate the first 5 levels of Mamie Cuisine (Sprint 7).
    /// Creates both SO_DishData and SO_LevelConfig assets for Levels 1-5.
    /// </summary>
    public static class Sprint7LevelSetup
    {
        [MenuItem("Mamie Cuisine/Create Sprint 7 Levels (1-5)")]
        public static void CreateSprint7Levels()
        {
            // Base paths
            string dishesPath = "Assets/_Project/ScriptableObjects/Dishes";
            string levelsPath = "Assets/_Project/ScriptableObjects/Levels";

            // Ensure directories exist
            EnsureDirectoryExists("Assets/_Project");
            EnsureDirectoryExists("Assets/_Project/ScriptableObjects");
            EnsureDirectoryExists(dishesPath);
            EnsureDirectoryExists(levelsPath);

            int createdCount = 0;
            int updatedCount = 0;
            List<SO_LevelConfig> createdLevels = new List<SO_LevelConfig>();

            // Level 1: Alloco
            SO_DishData alloco = CreateOrUpdateDish(dishesPath, "Alloco", "Cocody",
                new List<string> { "BananePlantain", "Tomate", "Oignon" }, ref createdCount, ref updatedCount);
            if (alloco == null) { Debug.LogError("Failed to create Alloco dish. Aborting."); return; }

            SO_LevelConfig level1 = CreateOrUpdateLevel(levelsPath, 1, "Alloco", alloco,
                budget: 150f, target: 2, fireStart: 60f, fireDecay: 0.3f,
                star1: 500, star2: 1500, star3: 3000,
                isTutorial: true, skipMamie: true, marketTiles: 3,
                marketMessages: new List<string>
                {
                    "Glisse pour echanger les ingredients !",
                    "Bravo ! Tu as collecte un ingredient",
                    "Remplis ton panier avant la fin du budget !"
                },
                kitchenMessages: new List<string>
                {
                    "Aligne 3 ingredients differents de ta recette",
                    "Le feu baisse tout seul, cuisine vite !"
                },
                ref createdCount, ref updatedCount);
            if (level1 == null) { Debug.LogError("Failed to create Level 1. Aborting."); return; }
            createdLevels.Add(level1);

            // Level 2: Attieke Poisson
            SO_DishData attiekePoisson = CreateOrUpdateDish(dishesPath, "AttiekePoisson", "Treichville",
                new List<string> { "Attieke", "Poisson", "Oignon" }, ref createdCount, ref updatedCount);
            if (attiekePoisson == null) { Debug.LogError("Failed to create Attieke Poisson dish. Aborting."); return; }

            SO_LevelConfig level2 = CreateOrUpdateLevel(levelsPath, 2, "AttiekePoisson", attiekePoisson,
                budget: 150f, target: 3, fireStart: 55f, fireDecay: 0.5f,
                star1: 800, star2: 2000, star3: 4000,
                isTutorial: true, skipMamie: true, marketTiles: 3,
                marketMessages: new List<string>(),
                kitchenMessages: new List<string>
                {
                    "Les cubes Maggi doublent ton prochain plat !",
                    "Le Piment donne un bonus de score temporaire !"
                },
                ref createdCount, ref updatedCount);
            if (level2 == null) { Debug.LogError("Failed to create Level 2. Aborting."); return; }
            createdLevels.Add(level2);

            // Level 3: Garba
            SO_DishData garba = CreateOrUpdateDish(dishesPath, "Garba", "Adjame",
                new List<string> { "Attieke", "Poisson", "Ail" }, ref createdCount, ref updatedCount);
            if (garba == null) { Debug.LogError("Failed to create Garba dish. Aborting."); return; }

            SO_LevelConfig level3 = CreateOrUpdateLevel(levelsPath, 3, "Garba", garba,
                budget: 150f, target: 3, fireStart: 50f, fireDecay: 0.7f,
                star1: 1000, star2: 2500, star3: 5000,
                isTutorial: true, skipMamie: true, marketTiles: 3,
                marketMessages: new List<string>
                {
                    "Aligne 4 tuiles pour creer un Elan !",
                    "Les tuiles speciales detruisent les fillers en cuisine"
                },
                kitchenMessages: new List<string>(),
                ref createdCount, ref updatedCount);
            if (level3 == null) { Debug.LogError("Failed to create Level 3. Aborting."); return; }
            createdLevels.Add(level3);

            // Level 4: Placali Sauce Graine
            SO_DishData placali = CreateOrUpdateDish(dishesPath, "PlacaliSauceGraine", "Yopougon",
                new List<string> { "BananePlantain", "Viande", "Tomate" }, ref createdCount, ref updatedCount);
            if (placali == null) { Debug.LogError("Failed to create Placali Sauce Graine dish. Aborting."); return; }

            SO_LevelConfig level4 = CreateOrUpdateLevel(levelsPath, 4, "PlacaliSauceGraine", placali,
                budget: 150f, target: 4, fireStart: 50f, fireDecay: 0.8f,
                star1: 1000, star2: 2500, star3: 5000,
                isTutorial: false, skipMamie: true, marketTiles: 3,
                marketMessages: new List<string>(),
                kitchenMessages: new List<string>(),
                ref createdCount, ref updatedCount);
            if (level4 == null) { Debug.LogError("Failed to create Level 4. Aborting."); return; }
            createdLevels.Add(level4);

            // Level 5: Kedjenou
            SO_DishData kedjenou = CreateOrUpdateDish(dishesPath, "Kedjenou", "Marcory",
                new List<string> { "Poisson", "Tomate", "Oignon" }, ref createdCount, ref updatedCount);
            if (kedjenou == null) { Debug.LogError("Failed to create Kedjenou dish. Aborting."); return; }

            SO_LevelConfig level5 = CreateOrUpdateLevel(levelsPath, 5, "Kedjenou", kedjenou,
                budget: 150f, target: 4, fireStart: 45f, fireDecay: 1.0f,
                star1: 1000, star2: 2500, star3: 5000,
                isTutorial: false, skipMamie: true, marketTiles: 3,
                marketMessages: new List<string>(),
                kitchenMessages: new List<string>(),
                ref createdCount, ref updatedCount);
            if (level5 == null) { Debug.LogError("Failed to create Level 5. Aborting."); return; }
            createdLevels.Add(level5);

            // Save and refresh
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Show summary dialog
            string summary = $"Sprint 7 Levels (1-5) Setup Complete\n\n" +
                           $"Created: {createdCount} new assets\n" +
                           $"Updated: {updatedCount} existing assets\n\n" +
                           $"Levels:\n" +
                           $"  1. Alloco (Cocody)\n" +
                           $"  2. Attieke Poisson (Treichville)\n" +
                           $"  3. Garba (Adjame)\n" +
                           $"  4. Placali Sauce Graine (Yopougon)\n" +
                           $"  5. Kedjenou (Marcory)\n\n" +
                           $"All assets saved to:\n" +
                           $"  - Dishes: {dishesPath}\n" +
                           $"  - Levels: {levelsPath}";

            EditorUtility.DisplayDialog("Sprint 7 Setup Complete", summary, "OK");
            Debug.Log(summary);

            // Select the last created level config in the project window
            if (createdLevels.Count > 0)
            {
                Selection.activeObject = createdLevels[createdLevels.Count - 1];
                EditorGUIUtility.PingObject(createdLevels[createdLevels.Count - 1]);
            }
        }

        private static SO_DishData CreateOrUpdateDish(string basePath, string fileName, string cityName,
            List<string> ingredients, ref int createdCount, ref int updatedCount)
        {
            string assetPath = $"{basePath}/{fileName}.asset";

            // Check if asset already exists
            SO_DishData existingDish = AssetDatabase.LoadAssetAtPath<SO_DishData>(assetPath);
            if (existingDish != null)
            {
                Debug.LogWarning($"{fileName} dish already exists at {assetPath}. Updating values.");
                existingDish.dishName = fileName;
                existingDish.cityName = cityName;
                existingDish.requiredIngredients = ingredients;
                EditorUtility.SetDirty(existingDish);
                updatedCount++;
                return existingDish;
            }

            // Create new dish
            SO_DishData dish = ScriptableObject.CreateInstance<SO_DishData>();
            dish.dishName = fileName;
            dish.cityName = cityName;
            dish.requiredIngredients = ingredients;

            // Save asset
            AssetDatabase.CreateAsset(dish, assetPath);
            EditorUtility.SetDirty(dish);
            createdCount++;

            Debug.Log($"Created {fileName} dish at {assetPath}");
            return dish;
        }

        private static SO_LevelConfig CreateOrUpdateLevel(string basePath, int levelNumber, string levelName,
            SO_DishData dish, float budget, int target, float fireStart, float fireDecay,
            int star1, int star2, int star3, bool isTutorial, bool skipMamie, int marketTiles,
            List<string> marketMessages, List<string> kitchenMessages,
            ref int createdCount, ref int updatedCount)
        {
            string assetPath = $"{basePath}/Level_{levelNumber:D2}_{levelName}.asset";

            // Check if asset already exists
            SO_LevelConfig existingLevel = AssetDatabase.LoadAssetAtPath<SO_LevelConfig>(assetPath);
            if (existingLevel != null)
            {
                Debug.LogWarning($"Level {levelNumber} config already exists at {assetPath}. Updating values.");
                existingLevel.levelNumber = levelNumber;
                existingLevel.dish = dish;
                existingLevel.marketBudget = budget;
                existingLevel.targetDishes = target;
                existingLevel.fireStartValue = fireStart;
                existingLevel.fireDecayMultiplier = fireDecay;
                existingLevel.star1Threshold = star1;
                existingLevel.star2Threshold = star2;
                existingLevel.star3Threshold = star3;
                existingLevel.isTutorialLevel = isTutorial;
                existingLevel.skipMamieChallenge = skipMamie;
                existingLevel.marketTileTypes = marketTiles;
                existingLevel.tutorialMarketMessages = marketMessages;
                existingLevel.tutorialKitchenMessages = kitchenMessages;
                EditorUtility.SetDirty(existingLevel);
                updatedCount++;
                return existingLevel;
            }

            // Create new level config
            SO_LevelConfig levelConfig = ScriptableObject.CreateInstance<SO_LevelConfig>();
            levelConfig.levelNumber = levelNumber;
            levelConfig.dish = dish;
            levelConfig.marketBudget = budget;
            levelConfig.targetDishes = target;
            levelConfig.fireStartValue = fireStart;
            levelConfig.fireDecayMultiplier = fireDecay;
            levelConfig.star1Threshold = star1;
            levelConfig.star2Threshold = star2;
            levelConfig.star3Threshold = star3;
            levelConfig.isTutorialLevel = isTutorial;
            levelConfig.skipMamieChallenge = skipMamie;
            levelConfig.marketTileTypes = marketTiles;
            levelConfig.tutorialMarketMessages = marketMessages;
            levelConfig.tutorialKitchenMessages = kitchenMessages;

            // Save asset
            AssetDatabase.CreateAsset(levelConfig, assetPath);
            EditorUtility.SetDirty(levelConfig);
            createdCount++;

            Debug.Log($"Created Level {levelNumber} config at {assetPath}");
            return levelConfig;
        }

        /// <summary>
        /// Ensures a directory exists in the Unity project. Creates it if needed.
        /// </summary>
        private static void EnsureDirectoryExists(string path)
        {
            // Remove "Assets/" prefix for checking physical path
            string relativePath = path.StartsWith("Assets/") ? path.Substring("Assets/".Length) : path;
            string fullPath = Path.Combine(Application.dataPath, relativePath);

            if (!Directory.Exists(fullPath))
            {
                // Create using AssetDatabase for proper Unity tracking
                string parentPath = Path.GetDirectoryName(path).Replace("\\", "/");
                string folderName = Path.GetFileName(path);

                // Ensure parent exists first (recursive)
                if (!string.IsNullOrEmpty(parentPath) && parentPath != "Assets")
                {
                    EnsureDirectoryExists(parentPath);
                }

                // Create folder
                AssetDatabase.CreateFolder(parentPath, folderName);
                Debug.Log($"Created directory: {path}");
            }
        }
    }
}
