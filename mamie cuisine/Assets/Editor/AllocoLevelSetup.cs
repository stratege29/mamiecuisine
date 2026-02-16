using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using MamieCuisine.Data;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Editor utility to generate Level 1 (Alloco) ScriptableObject assets.
    /// Creates both the SO_DishData for Alloco and SO_LevelConfig for Level 1.
    /// </summary>
    public static class AllocoLevelSetup
    {
        [MenuItem("Mamie Cuisine/Create Level 1 Alloco")]
        public static void CreateLevel1Alloco()
        {
            // Base paths
            string dishesPath = "Assets/_Project/ScriptableObjects/Dishes";
            string levelsPath = "Assets/_Project/ScriptableObjects/Levels";

            // Ensure directories exist
            EnsureDirectoryExists("Assets/_Project");
            EnsureDirectoryExists("Assets/_Project/ScriptableObjects");
            EnsureDirectoryExists(dishesPath);
            EnsureDirectoryExists(levelsPath);

            // 1. Create Alloco dish data
            SO_DishData allocoDish = CreateAllocoDish(dishesPath);
            if (allocoDish == null)
            {
                Debug.LogError("Failed to create Alloco dish data. Aborting.");
                return;
            }

            // 2. Create Level 1 config
            SO_LevelConfig level1Config = CreateLevel1Config(levelsPath, allocoDish);
            if (level1Config == null)
            {
                Debug.LogError("Failed to create Level 1 config. Aborting.");
                return;
            }

            // Save and refresh
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("✓ Level 1 Alloco assets created successfully:\n" +
                      $"  - Dish: {AssetDatabase.GetAssetPath(allocoDish)}\n" +
                      $"  - Level: {AssetDatabase.GetAssetPath(level1Config)}");

            // Select the level config in the project window
            Selection.activeObject = level1Config;
            EditorGUIUtility.PingObject(level1Config);
        }

        private static SO_DishData CreateAllocoDish(string basePath)
        {
            string assetPath = $"{basePath}/Alloco.asset";

            // Check if asset already exists
            SO_DishData existingDish = AssetDatabase.LoadAssetAtPath<SO_DishData>(assetPath);
            if (existingDish != null)
            {
                Debug.LogWarning($"Alloco dish already exists at {assetPath}. Using existing asset.");
                return existingDish;
            }

            // Create new dish
            SO_DishData dish = ScriptableObject.CreateInstance<SO_DishData>();
            dish.dishName = "Alloco";
            dish.cityName = "Cocody";
            dish.requiredIngredients = new List<string> { "BananePlantain", "Tomate", "Oignon" };

            // Save asset
            AssetDatabase.CreateAsset(dish, assetPath);
            EditorUtility.SetDirty(dish);

            Debug.Log($"Created Alloco dish at {assetPath}");
            return dish;
        }

        private static SO_LevelConfig CreateLevel1Config(string basePath, SO_DishData allocoDish)
        {
            string assetPath = $"{basePath}/Level_01_Alloco.asset";

            // Check if asset already exists
            SO_LevelConfig existingLevel = AssetDatabase.LoadAssetAtPath<SO_LevelConfig>(assetPath);
            if (existingLevel != null)
            {
                Debug.LogWarning($"Level 1 config already exists at {assetPath}. Overwriting values.");
                existingLevel.levelNumber = 1;
                existingLevel.dish = allocoDish;
                existingLevel.marketBudget = 150f;
                existingLevel.targetDishes = 3;
                existingLevel.fireStartValue = 50f;
                existingLevel.fireDecayMultiplier = 0.5f;
                existingLevel.star1Threshold = 1000;
                existingLevel.star2Threshold = 2500;
                existingLevel.star3Threshold = 5000;
                EditorUtility.SetDirty(existingLevel);
                return existingLevel;
            }

            // Create new level config
            SO_LevelConfig levelConfig = ScriptableObject.CreateInstance<SO_LevelConfig>();
            levelConfig.levelNumber = 1;
            levelConfig.dish = allocoDish;
            levelConfig.marketBudget = 150f;
            levelConfig.targetDishes = 3;
            levelConfig.fireStartValue = 50f;
            levelConfig.fireDecayMultiplier = 0.5f; // Tutorial - half decay speed
            levelConfig.star1Threshold = 1000;
            levelConfig.star2Threshold = 2500;
            levelConfig.star3Threshold = 5000;

            // Save asset
            AssetDatabase.CreateAsset(levelConfig, assetPath);
            EditorUtility.SetDirty(levelConfig);

            Debug.Log($"Created Level 1 config at {assetPath}");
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
