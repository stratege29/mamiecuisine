using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using MamieCuisine.Data;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Editor utility to create Sprint 8 Mamie Data assets and update levels 4-6.
    /// Creates 6 SO_MamieData assets and configures Mamie challenges for levels 4, 5, and 6.
    /// </summary>
    public static class Sprint8LevelSetup
    {
        [MenuItem("Mamie Cuisine/Create Sprint 8 Mamie Data")]
        public static void CreateSprint8MamieData()
        {
            // Base paths
            string mamiesPath = "Assets/_Project/ScriptableObjects/Mamies";
            string dishesPath = "Assets/_Project/ScriptableObjects/Dishes";
            string levelsPath = "Assets/_Project/ScriptableObjects/Levels";

            // Ensure directories exist
            EnsureDirectoryExists("Assets/_Project");
            EnsureDirectoryExists("Assets/_Project/ScriptableObjects");
            EnsureDirectoryExists(mamiesPath);
            EnsureDirectoryExists(dishesPath);
            EnsureDirectoryExists(levelsPath);

            int createdCount = 0;
            int updatedCount = 0;
            List<SO_MamieData> createdMamies = new List<SO_MamieData>();

            // Create 6 Mamie Data assets

            // Mamie Adjoua (Abidjan)
            SO_MamieData adjoua = CreateOrUpdateMamie(mamiesPath, "Mamie_Adjoua", "Adjoua", "Abidjan",
                "Exigeante mais bienveillante", "Sans Maggi !",
                new List<string> { "Ah petit(e), tu crois tu sais cuisiner la ?", "On va voir ca... SANS Maggi cette fois !" },
                new List<string> { "Hmm, c'est mangeable..." },
                new List<string> { "Pas mal du tout !" },
                new List<string> { "Djaah ! Tu cuisines comme une vraie Abidjanaise !" },
                new List<string> { "C'est pas grave, recommence !" },
                ref createdCount, ref updatedCount);
            if (adjoua == null) { Debug.LogError("Failed to create Mamie Adjoua. Aborting."); return; }
            createdMamies.Add(adjoua);

            // Mamie Affoue (Bouake)
            SO_MamieData affoue = CreateOrUpdateMamie(mamiesPath, "Mamie_Affoue", "Affoue", "Bouake",
                "Calme et patiente", "Vite vite !",
                new List<string> { "Bienvenue dans ma cuisine !", "Le feu s'eteint deux fois plus vite... Depeche-toi !" },
                new List<string> { "Tu peux mieux faire." },
                new List<string> { "Bien joue mon enfant !" },
                new List<string> { "Magnifique ! Tu as le talent !" },
                new List<string> { "Prends ton temps la prochaine fois. Enfin... pas trop !" },
                ref createdCount, ref updatedCount);
            if (affoue == null) { Debug.LogError("Failed to create Mamie Affoue. Aborting."); return; }
            createdMamies.Add(affoue);

            // Mamie Lou (Man)
            SO_MamieData lou = CreateOrUpdateMamie(mamiesPath, "Mamie_Lou", "Lou", "Man",
                "Joueuse et malicieuse", "Avec les restes !",
                new List<string> { "Tu vois ces quelques ingredients ?", "Fais un miracle avec ca !" },
                new List<string> { "Au moins tu as essaye !" },
                new List<string> { "Ah, tu te debrouilles bien !" },
                new List<string> { "Woow ! Tu es un chef !" },
                new List<string> { "Meme Mamie a commence quelque part !" },
                ref createdCount, ref updatedCount);
            if (lou == null) { Debug.LogError("Failed to create Mamie Lou. Aborting."); return; }
            createdMamies.Add(lou);

            // Mamie Awa (Korhogo)
            SO_MamieData awa = CreateOrUpdateMamie(mamiesPath, "Mamie_Awa", "Awa", "Korhogo",
                "Royale et genereuse", "Plat VIP !",
                new List<string> { "Aujourd'hui, on prepare un plat de roi !", "4 ingredients differents, rien de moins !" },
                new List<string> { "Le roi aurait mange... avec du sel." },
                new List<string> { "Le roi est satisfait !" },
                new List<string> { "Un festin royal ! Bravo !" },
                new List<string> { "Le roi peut attendre, essaie encore !" },
                ref createdCount, ref updatedCount);
            if (awa == null) { Debug.LogError("Failed to create Mamie Awa. Aborting."); return; }
            createdMamies.Add(awa);

            // Mamie Therese (Yamoussoukro)
            SO_MamieData therese = CreateOrUpdateMamie(mamiesPath, "Mamie_Therese", "Therese", "Yamoussoukro",
                "Precise et methodique", "Commande speciale !",
                new List<string> { "J'ai une commande urgente !", "Cuisine en 15 coups maximum !" },
                new List<string> { "La commande est livree... tout juste." },
                new List<string> { "Commande acceptee avec le sourire !" },
                new List<string> { "Service parfait ! Le client est ravi !" },
                new List<string> { "Trop de coups ! Essaie avec moins de gestes." },
                ref createdCount, ref updatedCount);
            if (therese == null) { Debug.LogError("Failed to create Mamie Therese. Aborting."); return; }
            createdMamies.Add(therese);

            // Mamie Kadi (San-Pedro)
            SO_MamieData kadi = CreateOrUpdateMamie(mamiesPath, "Mamie_Kadi", "Kadi", "San-Pedro",
                "Perfectionniste et fiere", "Gout parfait !",
                new List<string> { "Ici, on fait dans la qualite !", "Garde le feu au bon niveau, 80% du temps minimum !" },
                new List<string> { "Le gout est... correct." },
                new List<string> { "Ca, c'est du bon travail !" },
                new List<string> { "Parfait ! Le gout est PARFAIT !" },
                new List<string> { "Le feu dansait trop, recommence !" },
                ref createdCount, ref updatedCount);
            if (kadi == null) { Debug.LogError("Failed to create Mamie Kadi. Aborting."); return; }
            createdMamies.Add(kadi);

            // Update Level 4: Placali Sauce Graine with Mamie Adjoua (SansMaggi)
            SO_LevelConfig level4 = AssetDatabase.LoadAssetAtPath<SO_LevelConfig>(
                "Assets/_Project/ScriptableObjects/Levels/Level_04_PlacaliSauceGraine.asset");
            if (level4 != null)
            {
                level4.skipMamieChallenge = false;
                level4.mamie = adjoua;
                level4.mamieConstraintType = MamieConstraintType.SansMaggi;
                level4.mamieObstacleCount = 4;
                EditorUtility.SetDirty(level4);
                updatedCount++;
                Debug.Log("Updated Level 4 with Mamie Adjoua (SansMaggi, 4 obstacles)");
            }
            else
            {
                Debug.LogWarning("Level 4 config not found. Make sure Sprint7LevelSetup was run first.");
            }

            // Update Level 5: Kedjenou with Mamie Affoue (ViteVite)
            SO_LevelConfig level5 = AssetDatabase.LoadAssetAtPath<SO_LevelConfig>(
                "Assets/_Project/ScriptableObjects/Levels/Level_05_Kedjenou.asset");
            if (level5 != null)
            {
                level5.skipMamieChallenge = false;
                level5.mamie = affoue;
                level5.mamieConstraintType = MamieConstraintType.ViteVite;
                EditorUtility.SetDirty(level5);
                updatedCount++;
                Debug.Log("Updated Level 5 with Mamie Affoue (ViteVite)");
            }
            else
            {
                Debug.LogWarning("Level 5 config not found. Make sure Sprint7LevelSetup was run first.");
            }

            // Create Level 6: Foutou Banane with Mamie Lou (AvecLesRestes)
            SO_DishData foutouBanane = CreateOrUpdateDish(dishesPath, "FoutouBanane", "Abobo",
                new List<string> { "BananePlantain", "Viande", "Ail" }, ref createdCount, ref updatedCount);
            if (foutouBanane == null) { Debug.LogError("Failed to create Foutou Banane dish. Aborting."); return; }

            SO_LevelConfig level6 = CreateOrUpdateLevel(levelsPath, 6, "FoutouBanane", foutouBanane,
                budget: 180f, target: 4, fireStart: 50f, fireDecay: 1.0f,
                star1: 1000, star2: 2500, star3: 5000,
                isTutorial: false, skipMamie: false, marketTiles: 3,
                marketMessages: new List<string>(),
                kitchenMessages: new List<string>(),
                mamie: lou, mamieConstraint: MamieConstraintType.AvecLesRestes,
                ref createdCount, ref updatedCount);
            if (level6 == null) { Debug.LogError("Failed to create Level 6. Aborting."); return; }

            // Save and refresh
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Show summary dialog
            string summary = $"Sprint 8 Mamie Data Setup Complete\n\n" +
                           $"Created: {createdCount} new assets\n" +
                           $"Updated: {updatedCount} existing assets\n\n" +
                           $"Mamies Created:\n" +
                           $"  1. Mamie Adjoua (Abidjan) - Sans Maggi\n" +
                           $"  2. Mamie Affoue (Bouake) - Vite Vite\n" +
                           $"  3. Mamie Lou (Man) - Avec Les Restes\n" +
                           $"  4. Mamie Awa (Korhogo) - Plat VIP\n" +
                           $"  5. Mamie Therese (Yamoussoukro) - Commande Speciale\n" +
                           $"  6. Mamie Kadi (San-Pedro) - Gout Parfait\n\n" +
                           $"Levels Updated:\n" +
                           $"  - Level 4: Placali Sauce Graine + Mamie Adjoua\n" +
                           $"  - Level 5: Kedjenou + Mamie Affoue\n" +
                           $"  - Level 6: Foutou Banane + Mamie Lou (NEW)\n\n" +
                           $"All assets saved to:\n" +
                           $"  - Mamies: {mamiesPath}\n" +
                           $"  - Dishes: {dishesPath}\n" +
                           $"  - Levels: {levelsPath}";

            EditorUtility.DisplayDialog("Sprint 8 Setup Complete", summary, "OK");
            Debug.Log(summary);

            // Select the first created Mamie in the project window
            if (createdMamies.Count > 0)
            {
                Selection.activeObject = createdMamies[0];
                EditorGUIUtility.PingObject(createdMamies[0]);
            }
        }

        private static SO_MamieData CreateOrUpdateMamie(string basePath, string fileName, string mamieName, string cityName,
            string personality, string constraintAnnouncement,
            List<string> intro, List<string> victory1, List<string> victory2, List<string> victory3, List<string> defeat,
            ref int createdCount, ref int updatedCount)
        {
            string assetPath = $"{basePath}/{fileName}.asset";

            // Check if asset already exists
            SO_MamieData existingMamie = AssetDatabase.LoadAssetAtPath<SO_MamieData>(assetPath);
            if (existingMamie != null)
            {
                Debug.LogWarning($"{fileName} already exists at {assetPath}. Updating values.");
                existingMamie.mamieName = mamieName;
                existingMamie.cityName = cityName;
                existingMamie.personality = personality;
                existingMamie.constraintAnnouncement = constraintAnnouncement;
                existingMamie.introDialogues = intro;
                existingMamie.victory1StarDialogues = victory1;
                existingMamie.victory2StarDialogues = victory2;
                existingMamie.victory3StarDialogues = victory3;
                existingMamie.defeatDialogues = defeat;
                EditorUtility.SetDirty(existingMamie);
                updatedCount++;
                return existingMamie;
            }

            // Create new Mamie
            SO_MamieData mamie = ScriptableObject.CreateInstance<SO_MamieData>();
            mamie.mamieName = mamieName;
            mamie.cityName = cityName;
            mamie.personality = personality;
            mamie.constraintAnnouncement = constraintAnnouncement;
            mamie.introDialogues = intro;
            mamie.victory1StarDialogues = victory1;
            mamie.victory2StarDialogues = victory2;
            mamie.victory3StarDialogues = victory3;
            mamie.defeatDialogues = defeat;

            // Save asset
            AssetDatabase.CreateAsset(mamie, assetPath);
            EditorUtility.SetDirty(mamie);
            createdCount++;

            Debug.Log($"Created {fileName} at {assetPath}");
            return mamie;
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
            SO_MamieData mamie, MamieConstraintType mamieConstraint,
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
                existingLevel.mamie = mamie;
                existingLevel.mamieConstraintType = mamieConstraint;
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
            levelConfig.mamie = mamie;
            levelConfig.mamieConstraintType = mamieConstraint;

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
