using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Sprint 18 content setup: Creates 35 dishes (Zone 3-5) and 30 levels (21-50)
    /// Extends gameplay to advanced difficulty zones with Mamie boss challenges
    /// </summary>
    public class Sprint18ContentSetup : UnityEditor.Editor
    {
        private static int dishesCreated = 0;
        private static int dishesUpdated = 0;
        private static int levelsCreated = 0;
        private static int levelsUpdated = 0;

        private const string DISH_PATH = "Assets/_Project/ScriptableObjects/Dishes/";
        private const string LEVEL_PATH = "Assets/_Project/ScriptableObjects/Levels/";

        #region Menu Items

        [MenuItem("Mamie Cuisine/Sprint 18/Setup Complet")]
        public static void SetupComplet()
        {
            ResetCounters();

            if (!EditorUtility.DisplayDialog("Sprint 18 Setup Complet",
                "Créer 35 nouveaux plats et 30 niveaux (21-50) ?\n\n" +
                "Zone 3 - Centre-Ouest (Niveaux 16-25)\n" +
                "Zone 4 - Nord-Est (Niveaux 26-35)\n" +
                "Zone 5 - Avancé (Niveaux 36-50)",
                "Créer", "Annuler"))
                return;

            CreateDishesOnly();
            CreateLevelsOnly();

            EditorUtility.DisplayDialog("Sprint 18 Setup Terminé",
                $"Plats créés: {dishesCreated}\n" +
                $"Plats mis à jour: {dishesUpdated}\n" +
                $"Niveaux créés: {levelsCreated}\n" +
                $"Niveaux mis à jour: {levelsUpdated}",
                "OK");
        }

        [MenuItem("Mamie Cuisine/Sprint 18/Create Dishes Only")]
        public static void CreateDishesOnly()
        {
            ResetCounters();
            CreateAllDishes();
            Debug.Log($"[Sprint18] Dishes created: {dishesCreated}, updated: {dishesUpdated}");
        }

        [MenuItem("Mamie Cuisine/Sprint 18/Create Levels Only")]
        public static void CreateLevelsOnly()
        {
            ResetCounters();
            CreateAllLevels();
            Debug.Log($"[Sprint18] Levels created: {levelsCreated}, updated: {levelsUpdated}");
        }

        [MenuItem("Mamie Cuisine/Sprint 18/Validate Deliverables")]
        public static void ValidateDeliverables()
        {
            List<string> errors = new List<string>();

            // Validate dishes 16-50
            for (int i = 16; i <= 50; i++)
            {
                string dishPath = $"{DISH_PATH}Dish_{i:D2}.asset";
                if (!File.Exists(Path.Combine(Application.dataPath.Replace("Assets", ""), dishPath)))
                {
                    errors.Add($"Missing: {dishPath}");
                }
            }

            // Validate levels 21-50
            for (int i = 21; i <= 50; i++)
            {
                string levelPath = $"{LEVEL_PATH}Level_{i:D2}.asset";
                if (!File.Exists(Path.Combine(Application.dataPath.Replace("Assets", ""), levelPath)))
                {
                    errors.Add($"Missing: {levelPath}");
                }
            }

            if (errors.Count > 0)
            {
                EditorUtility.DisplayDialog("Validation Errors",
                    $"Found {errors.Count} missing assets:\n\n" + string.Join("\n", errors.ToArray()),
                    "OK");
            }
            else
            {
                EditorUtility.DisplayDialog("Validation Success",
                    "All Sprint 18 deliverables validated:\n" +
                    "✓ 35 dishes (16-50)\n" +
                    "✓ 30 levels (21-50)",
                    "OK");
            }
        }

        #endregion

        #region Dish Creation

        private static void CreateAllDishes()
        {
            EnsureDirectoryExists(DISH_PATH);

            // Zone 3 - Centre-Ouest (Dishes 16-25)
            CreateOrUpdateDish(16, "Sauce Djoumble", "San-Pedro", "Gombo", "Crabe", "Huile");
            CreateOrUpdateDish(17, "Foutou Banane", "Gagnoa", "BananePlantain", "Huile", "Sauce");
            CreateOrUpdateDish(18, "Sauce Graine", "Divo", "GrainePalme", "Viande", "Tomate");
            CreateOrUpdateDish(19, "Poisson Braise", "San-Pedro", "Poisson", "Oignon", "Tomate");
            CreateOrUpdateDish(20, "Biekosseu", "Soubre", "Riz", "PoissonFume", "Tomate");
            CreateOrUpdateDish(21, "Placali Sauce Kopee", "Gagnoa", "Placali", "Aubergine", "PoissonFume");
            CreateOrUpdateDish(22, "Attiessou", "Divo", "FarineMais", "Sucre", "Huile");
            CreateOrUpdateDish(23, "Sauce Aubergine", "Soubre", "Aubergine", "Tomate", "Oignon");
            CreateOrUpdateDish(24, "Kedjenou Escargot", "San-Pedro", "Epices", "Tomate", "Oignon");
            CreateOrUpdateDish(25, "Tchep Ivoirien", "Gagnoa", "Riz", "Poisson", "Tomate");

            // Zone 4 - Nord-Est (Dishes 26-35)
            CreateOrUpdateDish(26, "Toh", "Odienne", "FarineMil", "Sauce", "Gombo");
            CreateOrUpdateDish(27, "Kabato", "Boundiali", "FarineMais", "Arachide", "Sucre");
            CreateOrUpdateDish(28, "Sauce Arachide", "Ferkessedougou", "Arachide", "Poulet", "Tomate");
            CreateOrUpdateDish(29, "Riz Gras du Nord", "Korhogo", "Riz", "Viande", "Oignon");
            CreateOrUpdateDish(30, "Deguee", "Odienne", "FarineMil", "Sucre", "Huile");
            CreateOrUpdateDish(31, "Foufou Igname", "Bondoukou", "Igname", "Sauce", "Gombo");
            CreateOrUpdateDish(32, "Soupe Claire du Nord", "Ferkessedougou", "Poulet", "Oignon", "Epices");
            CreateOrUpdateDish(33, "Brochettes Suya", "Korhogo", "Viande", "Arachide", "Epices");
            CreateOrUpdateDish(34, "Riz Sauce Feuilles", "Bondoukou", "Riz", "Gombo", "PoissonFume");
            CreateOrUpdateDish(35, "Tchapalo Ragout", "Boundiali", "Viande", "Tomate", "Aubergine");

            // Zone 5 - Avancé (Dishes 36-50)
            CreateOrUpdateDish(36, "Ragout d'Igname", "Yamoussoukro", "Igname", "Viande", "Tomate");
            CreateOrUpdateDish(37, "Poulet Bicyclette", "Bouake", "Poulet", "Oignon", "Epices");
            CreateOrUpdateDish(38, "Soupe Kandia", "Abidjan", "Gombo", "Crabe", "PoissonFume");
            CreateOrUpdateDish(39, "Garba Special", "Adjame", "Thon", "Attieke", "Oignon");
            CreateOrUpdateDish(40, "Riz Couche Couche", "Treichville", "Riz", "Poulet", "Tomate");
            CreateOrUpdateDish(41, "Sauce Kplala", "Yamoussoukro", "Gombo", "GrainePalme", "Crabe");
            CreateOrUpdateDish(42, "Foutou Sauce Kopee", "Bouake", "BananePlantain", "Aubergine", "PoissonFume");
            CreateOrUpdateDish(43, "Poisson Fume Grille", "Sassandra", "PoissonFume", "Tomate", "Oignon");
            CreateOrUpdateDish(44, "Alloco Grand Modele", "Cocody", "BananePlantain", "Huile", "Epices");
            CreateOrUpdateDish(45, "Kedjenou Royal", "Bouake", "Poulet", "Tomate", "Epices");
            CreateOrUpdateDish(46, "Placali Festival", "Plateau", "Placali", "GrainePalme", "Crabe");
            CreateOrUpdateDish(47, "Attiessou Deluxe", "Grand-Bassam", "FarineMais", "Arachide", "Sucre");
            CreateOrUpdateDish(48, "Sauce Legumes Speciale", "Marcory", "Aubergine", "Gombo", "Tomate");
            CreateOrUpdateDish(49, "Riz Festival", "Yamoussoukro", "Riz", "Viande", "GrainePalme");
            CreateOrUpdateDish(50, "Le Grand Festin de Mamie", "Abidjan", "Poulet", "Riz", "GrainePalme");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void CreateOrUpdateDish(int dishNumber, string dishName, string cityName, params string[] ingredients)
        {
            string path = $"{DISH_PATH}Dish_{dishNumber:D2}.asset";
            SO_DishData dish = AssetDatabase.LoadAssetAtPath<SO_DishData>(path);

            if (dish == null)
            {
                dish = CreateInstance<SO_DishData>();
                AssetDatabase.CreateAsset(dish, path);
                dishesCreated++;
            }
            else
            {
                dishesUpdated++;
            }

            dish.dishName = dishName;
            dish.cityName = cityName;
            dish.requiredIngredients = new List<string>(ingredients);

            EditorUtility.SetDirty(dish);
        }

        #endregion

        #region Level Creation

        private static void CreateAllLevels()
        {
            EnsureDirectoryExists(LEVEL_PATH);

            // Find available Mamie assets
            SO_MamieData[] mamies = LoadMamieAssets();

            // Wire dishes to existing levels 18-20 (created by earlier sprints without dish refs)
            WireDishToExistingLevel(18, 18);
            WireDishToExistingLevel(19, 19);
            WireDishToExistingLevel(20, 20);

            // Zone 3 - Centre-Ouest (Levels 21-25) - Note: Dishes start at 16 but levels at 21
            CreateZone3Level(21, 16, 250f, 5, 50f, 1.2f, false, null);
            CreateZone3Level(22, 17, 250f, 5, 50f, 1.2f, false, null);
            CreateZone3Level(23, 18, 250f, 6, 50f, 1.3f, false, null);
            CreateZone3Level(24, 19, 250f, 6, 50f, 1.4f, false, null);
            CreateZone3Level(25, 20, 250f, 7, 50f, 1.5f, true, mamies.Length > 0 ? mamies[0] : null, MamieConstraintType.ViteVite);

            // Zone 3 continued (Levels 26-30 use dishes 21-25)
            CreateZone3Level(26, 21, 250f, 6, 50f, 1.3f, false, null);
            CreateZone3Level(27, 22, 250f, 6, 50f, 1.3f, false, null);
            CreateZone3Level(28, 23, 250f, 7, 50f, 1.4f, false, null);
            CreateZone3Level(29, 24, 250f, 7, 50f, 1.4f, false, null);
            CreateZone3Level(30, 25, 250f, 7, 50f, 1.5f, true, mamies.Length > 1 ? mamies[1] : null, MamieConstraintType.SansMaggi);

            // Zone 4 - Nord-Est (Levels 31-35 use dishes 26-30)
            CreateZone4Level(31, 26, 300f, 6, 45f, 1.5f, false, null);
            CreateZone4Level(32, 27, 300f, 6, 45f, 1.6f, false, null);
            CreateZone4Level(33, 28, 300f, 7, 45f, 1.7f, false, null);
            CreateZone4Level(34, 29, 300f, 7, 45f, 1.8f, false, null);
            CreateZone4Level(35, 30, 300f, 8, 45f, 1.8f, true, mamies.Length > 2 ? mamies[2] : null, MamieConstraintType.CommandeSpeciale);

            // Zone 4 continued (Levels 36-40 use dishes 31-35)
            CreateZone4Level(36, 31, 300f, 7, 45f, 1.8f, false, null);
            CreateZone4Level(37, 32, 300f, 7, 45f, 1.8f, false, null);
            CreateZone4Level(38, 33, 300f, 8, 45f, 1.9f, false, null);
            CreateZone4Level(39, 34, 300f, 8, 45f, 1.9f, false, null);
            CreateZone4Level(40, 35, 300f, 8, 45f, 2.0f, true, mamies.Length > 3 ? mamies[3] : null, MamieConstraintType.AvecLesRestes);

            // Zone 5 - Avancé (Levels 41-45 use dishes 36-40)
            CreateZone5Level(41, 36, 300f, 7, 40f, 2.0f, false, null);
            CreateZone5Level(42, 37, 300f, 8, 40f, 2.0f, false, null);
            CreateZone5Level(43, 38, 300f, 8, 40f, 2.1f, false, null);
            CreateZone5Level(44, 39, 300f, 9, 40f, 2.1f, false, null);
            CreateZone5Level(45, 40, 300f, 9, 40f, 2.2f, true, mamies.Length > 4 ? mamies[4] : null, MamieConstraintType.GoutParfait);

            // Zone 5 continued (Levels 46-50 use dishes 41-45)
            CreateZone5Level(46, 41, 300f, 9, 40f, 2.2f, false, null);
            CreateZone5Level(47, 42, 300f, 9, 40f, 2.3f, false, null);
            CreateZone5Level(48, 43, 300f, 10, 40f, 2.4f, false, null);
            CreateZone5Level(49, 44, 300f, 10, 40f, 2.4f, false, null);
            CreateZone5Level(50, 45, 300f, 10, 40f, 2.5f, true, mamies.Length > 5 ? mamies[5] : null, MamieConstraintType.PlatVIP);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void CreateZone3Level(int levelNumber, int dishNumber, float budget, int targetDishes,
            float fireStart, float fireDecay, bool hasMamie, SO_MamieData mamie, MamieConstraintType constraintType = MamieConstraintType.None)
        {
            CreateOrUpdateLevel(levelNumber, dishNumber, budget, targetDishes, fireStart, fireDecay,
                1200, 3000, 6000, 5, hasMamie, mamie, constraintType);
        }

        private static void CreateZone4Level(int levelNumber, int dishNumber, float budget, int targetDishes,
            float fireStart, float fireDecay, bool hasMamie, SO_MamieData mamie, MamieConstraintType constraintType = MamieConstraintType.None)
        {
            CreateOrUpdateLevel(levelNumber, dishNumber, budget, targetDishes, fireStart, fireDecay,
                1500, 4000, 8000, 5, hasMamie, mamie, constraintType);
        }

        private static void CreateZone5Level(int levelNumber, int dishNumber, float budget, int targetDishes,
            float fireStart, float fireDecay, bool hasMamie, SO_MamieData mamie, MamieConstraintType constraintType = MamieConstraintType.None)
        {
            CreateOrUpdateLevel(levelNumber, dishNumber, budget, targetDishes, fireStart, fireDecay,
                2000, 5000, 10000, 6, hasMamie, mamie, constraintType);
        }

        private static void CreateOrUpdateLevel(int levelNumber, int dishNumber, float budget, int targetDishes,
            float fireStart, float fireDecay, int star1, int star2, int star3, int tileTypes,
            bool hasMamie, SO_MamieData mamie, MamieConstraintType constraintType)
        {
            string levelPath = $"{LEVEL_PATH}Level_{levelNumber:D2}.asset";
            SO_LevelConfig level = AssetDatabase.LoadAssetAtPath<SO_LevelConfig>(levelPath);

            if (level == null)
            {
                level = CreateInstance<SO_LevelConfig>();
                AssetDatabase.CreateAsset(level, levelPath);
                levelsCreated++;
            }
            else
            {
                levelsUpdated++;
            }

            // Load dish reference
            string dishPath = $"{DISH_PATH}Dish_{dishNumber:D2}.asset";
            SO_DishData dish = AssetDatabase.LoadAssetAtPath<SO_DishData>(dishPath);

            level.levelNumber = levelNumber;
            level.dish = dish;
            level.marketBudget = budget;
            level.targetDishes = targetDishes;
            level.fireStartValue = fireStart;
            level.fireDecayMultiplier = fireDecay;
            level.star1Threshold = star1;
            level.star2Threshold = star2;
            level.star3Threshold = star3;
            level.isTutorialLevel = false;
            level.marketTileTypes = tileTypes;
            level.skipMamieChallenge = !hasMamie;

            if (hasMamie && mamie != null)
            {
                level.mamie = mamie;
                level.mamieConstraintType = constraintType;
                level.mamieObstacleCount = 8 + (levelNumber / 10); // Scales with difficulty
                level.mamieMoveLimit = 20 + (levelNumber / 5);
                level.mamieTargetDishes = targetDishes;
                level.mamieFireStartValue = fireStart * 0.8f;
            }
            else
            {
                level.mamie = null;
                level.mamieConstraintType = MamieConstraintType.None;
                level.mamieObstacleCount = 0;
                level.mamieMoveLimit = 0;
                level.mamieTargetDishes = 0;
                level.mamieFireStartValue = 0f;
            }

            EditorUtility.SetDirty(level);
        }

        #endregion

        /// <summary>
        /// Wires a dish reference to an existing level asset without overwriting other fields.
        /// Used for levels created by earlier sprints that are missing dish references.
        /// </summary>
        private static void WireDishToExistingLevel(int levelNumber, int dishNumber)
        {
            string levelPath = $"{LEVEL_PATH}Level_{levelNumber:D3}.asset";
            SO_LevelConfig level = AssetDatabase.LoadAssetAtPath<SO_LevelConfig>(levelPath);

            if (level == null)
            {
                Debug.LogWarning($"[Sprint18] Level asset not found at {levelPath}, skipping dish wiring.");
                return;
            }

            string dishPath = $"{DISH_PATH}Dish_{dishNumber:D2}.asset";
            SO_DishData dish = AssetDatabase.LoadAssetAtPath<SO_DishData>(dishPath);

            if (dish == null)
            {
                Debug.LogWarning($"[Sprint18] Dish asset not found at {dishPath}, skipping dish wiring for level {levelNumber}.");
                return;
            }

            level.dish = dish;
            EditorUtility.SetDirty(level);
            levelsUpdated++;
        }

        #region Helpers

        private static void ResetCounters()
        {
            dishesCreated = 0;
            dishesUpdated = 0;
            levelsCreated = 0;
            levelsUpdated = 0;
        }

        private static void EnsureDirectoryExists(string path)
        {
            string fullPath = Path.Combine(Application.dataPath.Replace("Assets", ""), path);
            if (!Directory.Exists(fullPath))
            {
                Directory.CreateDirectory(fullPath);
            }
        }

        private static SO_MamieData[] LoadMamieAssets()
        {
            string[] guids = AssetDatabase.FindAssets("t:SO_MamieData");
            List<SO_MamieData> mamies = new List<SO_MamieData>();

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                SO_MamieData mamie = AssetDatabase.LoadAssetAtPath<SO_MamieData>(path);
                if (mamie != null)
                {
                    mamies.Add(mamie);
                }
            }

            // Sort by name for consistent assignment
            mamies.Sort((a, b) => string.Compare(a.name, b.name));

            if (mamies.Count == 0)
            {
                Debug.LogWarning("[Sprint18] No SO_MamieData assets found. Mamie boss levels will have null references.");
            }

            return mamies.ToArray();
        }

        #endregion
    }
}
