using UnityEngine;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine.U2D;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Populates existing Sprite Atlases with sprites from the project.
    /// This script adds individual sprite assets to the "Objects for Packing" list.
    /// Unity 6 compatible - uses explicit sprite loading instead of folder references.
    /// </summary>
    public static class PopulateSpriteAtlases
    {
        private const string ATLAS_OUTPUT_PATH = "Assets/_Project/SpriteAtlases/";
        private const string SPRITES_BASE_PATH = "Assets/_Project/Sprites/Tiles/";

        [MenuItem("Mamie Cuisine/Setup/Populate Sprite Atlases")]
        public static void PopulateAllAtlases()
        {
            bool success = true;
            int totalSpritesAdded = 0;

            // Load existing atlases
            string marcheAtlasPath = Path.Combine(ATLAS_OUTPUT_PATH, "MarcheAtlas.spriteatlas");
            string cuisineAtlasPath = Path.Combine(ATLAS_OUTPUT_PATH, "CuisineAtlas.spriteatlas");

            SpriteAtlas marcheAtlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(marcheAtlasPath);
            SpriteAtlas cuisineAtlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(cuisineAtlasPath);

            if (marcheAtlas == null)
            {
                Debug.LogError("[PopulateSpriteAtlases] Marche Atlas not found! Run 'Create Sprite Atlases' first.");
                success = false;
            }
            else
            {
                int spritesAdded = PopulateMarcheAtlas(marcheAtlas);
                totalSpritesAdded += spritesAdded;
                Debug.Log($"[PopulateSpriteAtlases] Added {spritesAdded} sprites to Marche Atlas");
            }

            if (cuisineAtlas == null)
            {
                Debug.LogError("[PopulateSpriteAtlases] Cuisine Atlas not found! Run 'Create Sprite Atlases' first.");
                success = false;
            }
            else
            {
                int spritesAdded = PopulateCuisineAtlas(cuisineAtlas);
                totalSpritesAdded += spritesAdded;
                Debug.Log($"[PopulateSpriteAtlases] Added {spritesAdded} sprites to Cuisine Atlas");
            }

            if (success)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                // Pack the atlases after populating
                SpriteAtlasUtility.PackAllAtlases(EditorUserBuildSettings.activeBuildTarget);

                string message = $"Successfully populated sprite atlases!\n\n";
                message += $"Total sprites added: {totalSpritesAdded}\n\n";
                message += "Atlases have been packed and are ready to use.\n";
                message += "Run 'Validate Sprite Atlases' to verify.";

                Debug.Log($"[PopulateSpriteAtlases] {message}");
                EditorUtility.DisplayDialog("Atlases Populated", message, "OK");
            }
            else
            {
                EditorUtility.DisplayDialog("Error",
                    "Failed to populate atlases. Check Console for details.",
                    "OK");
            }
        }

        private static int PopulateMarcheAtlas(SpriteAtlas atlas)
        {
            List<Object> spritesToAdd = new List<Object>();

            // 1. Load all raw ingredient sprites
            string rawIngredientsPath = SPRITES_BASE_PATH + "Ingredients/Raw/";
            var rawIngredientSprites = LoadAllSpritesFromFolder(rawIngredientsPath);

            if (rawIngredientSprites.Count == 0)
            {
                Debug.LogWarning($"[PopulateSpriteAtlases] No raw ingredient sprites found in {rawIngredientsPath}");
            }
            else
            {
                spritesToAdd.AddRange(rawIngredientSprites);
                Debug.Log($"[PopulateSpriteAtlases] Found {rawIngredientSprites.Count} raw ingredient sprites");
            }

            // 2. Load Marche background
            string marcheBackgroundPath = SPRITES_BASE_PATH + "Backgrounds/Background_Marche.png";
            Sprite marcheBackground = AssetDatabase.LoadAssetAtPath<Sprite>(marcheBackgroundPath);

            if (marcheBackground != null)
            {
                spritesToAdd.Add(marcheBackground);
                Debug.Log("[PopulateSpriteAtlases] Added Marche background sprite");
            }
            else
            {
                Debug.LogWarning($"[PopulateSpriteAtlases] Marche background not found at {marcheBackgroundPath}");
            }

            // Remove all existing objects first
            atlas.Remove(atlas.GetPackables());

            // Add all sprites to the atlas
            if (spritesToAdd.Count > 0)
            {
                atlas.Add(spritesToAdd.ToArray());
                EditorUtility.SetDirty(atlas);
                Debug.Log($"[PopulateSpriteAtlases] Added {spritesToAdd.Count} total objects to Marche Atlas");
            }

            return spritesToAdd.Count;
        }

        private static int PopulateCuisineAtlas(SpriteAtlas atlas)
        {
            List<Object> spritesToAdd = new List<Object>();

            // 1. Load all cooked ingredient sprites
            string cookedIngredientsPath = SPRITES_BASE_PATH + "Ingredients/Cooked/";
            var cookedIngredientSprites = LoadAllSpritesFromFolder(cookedIngredientsPath);

            if (cookedIngredientSprites.Count == 0)
            {
                Debug.LogWarning($"[PopulateSpriteAtlases] No cooked ingredient sprites found in {cookedIngredientsPath}");
            }
            else
            {
                spritesToAdd.AddRange(cookedIngredientSprites);
                Debug.Log($"[PopulateSpriteAtlases] Found {cookedIngredientSprites.Count} cooked ingredient sprites");
            }

            // 2. Load all filler sprites
            string fillersPath = SPRITES_BASE_PATH + "Fillers/";
            var fillerSprites = LoadAllSpritesFromFolder(fillersPath);

            if (fillerSprites.Count == 0)
            {
                Debug.LogWarning($"[PopulateSpriteAtlases] No filler sprites found in {fillersPath}");
            }
            else
            {
                spritesToAdd.AddRange(fillerSprites);
                Debug.Log($"[PopulateSpriteAtlases] Found {fillerSprites.Count} filler sprites");
            }

            // 3. Load all special sprites
            string specialsPath = SPRITES_BASE_PATH + "Specials/";
            var specialSprites = LoadAllSpritesFromFolder(specialsPath);

            if (specialSprites.Count == 0)
            {
                Debug.LogWarning($"[PopulateSpriteAtlases] No special sprites found in {specialsPath}");
            }
            else
            {
                spritesToAdd.AddRange(specialSprites);
                Debug.Log($"[PopulateSpriteAtlases] Found {specialSprites.Count} special sprites");
            }

            // 4. Load Cuisine background
            string cuisineBackgroundPath = SPRITES_BASE_PATH + "Backgrounds/Background_Cuisine.png";
            Sprite cuisineBackground = AssetDatabase.LoadAssetAtPath<Sprite>(cuisineBackgroundPath);

            if (cuisineBackground != null)
            {
                spritesToAdd.Add(cuisineBackground);
                Debug.Log("[PopulateSpriteAtlases] Added Cuisine background sprite");
            }
            else
            {
                Debug.LogWarning($"[PopulateSpriteAtlases] Cuisine background not found at {cuisineBackgroundPath}");
            }

            // Remove all existing objects first
            atlas.Remove(atlas.GetPackables());

            // Add all sprites to the atlas
            if (spritesToAdd.Count > 0)
            {
                atlas.Add(spritesToAdd.ToArray());
                EditorUtility.SetDirty(atlas);
                Debug.Log($"[PopulateSpriteAtlases] Added {spritesToAdd.Count} total objects to Cuisine Atlas");
            }

            return spritesToAdd.Count;
        }

        /// <summary>
        /// Loads all sprite assets from a given folder path.
        /// Returns a list of Sprite objects (not Texture2D).
        /// </summary>
        private static List<Object> LoadAllSpritesFromFolder(string folderPath)
        {
            List<Object> sprites = new List<Object>();

            if (!Directory.Exists(folderPath))
            {
                Debug.LogWarning($"[PopulateSpriteAtlases] Folder does not exist: {folderPath}");
                return sprites;
            }

            // Find all PNG files in the folder
            string[] pngFiles = Directory.GetFiles(folderPath, "*.png", SearchOption.TopDirectoryOnly);

            foreach (string pngFile in pngFiles)
            {
                // Convert to Unity asset path (forward slashes, relative to Assets/)
                string assetPath = pngFile.Replace("\\", "/");

                // Load the sprite asset
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);

                if (sprite != null)
                {
                    sprites.Add(sprite);
                }
                else
                {
                    Debug.LogWarning($"[PopulateSpriteAtlases] Failed to load sprite from: {assetPath}");
                }
            }

            return sprites;
        }

        [MenuItem("Mamie Cuisine/Setup/Clear All Atlases")]
        public static void ClearAllAtlases()
        {
            bool confirmed = EditorUtility.DisplayDialog("Clear Atlases",
                "This will remove all sprites from both atlases.\n\nAre you sure?",
                "Clear", "Cancel");

            if (!confirmed)
                return;

            string marcheAtlasPath = Path.Combine(ATLAS_OUTPUT_PATH, "MarcheAtlas.spriteatlas");
            string cuisineAtlasPath = Path.Combine(ATLAS_OUTPUT_PATH, "CuisineAtlas.spriteatlas");

            SpriteAtlas marcheAtlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(marcheAtlasPath);
            SpriteAtlas cuisineAtlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(cuisineAtlasPath);

            int clearedCount = 0;

            if (marcheAtlas != null)
            {
                Object[] packables = marcheAtlas.GetPackables();
                if (packables.Length > 0)
                {
                    marcheAtlas.Remove(packables);
                    EditorUtility.SetDirty(marcheAtlas);
                    clearedCount++;
                    Debug.Log($"[PopulateSpriteAtlases] Cleared {packables.Length} objects from Marche Atlas");
                }
            }

            if (cuisineAtlas != null)
            {
                Object[] packables = cuisineAtlas.GetPackables();
                if (packables.Length > 0)
                {
                    cuisineAtlas.Remove(packables);
                    EditorUtility.SetDirty(cuisineAtlas);
                    clearedCount++;
                    Debug.Log($"[PopulateSpriteAtlases] Cleared {packables.Length} objects from Cuisine Atlas");
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[PopulateSpriteAtlases] Cleared {clearedCount} atlases");
            EditorUtility.DisplayDialog("Atlases Cleared",
                $"Cleared {clearedCount} sprite atlases.",
                "OK");
        }

        [MenuItem("Mamie Cuisine/Setup/List Atlas Contents")]
        public static void ListAtlasContents()
        {
            string marcheAtlasPath = Path.Combine(ATLAS_OUTPUT_PATH, "MarcheAtlas.spriteatlas");
            string cuisineAtlasPath = Path.Combine(ATLAS_OUTPUT_PATH, "CuisineAtlas.spriteatlas");

            SpriteAtlas marcheAtlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(marcheAtlasPath);
            SpriteAtlas cuisineAtlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(cuisineAtlasPath);

            string report = "Sprite Atlas Contents\n\n";

            // Marche Atlas
            if (marcheAtlas != null)
            {
                Object[] packables = marcheAtlas.GetPackables();
                report += $"=== MARCHE ATLAS ===\n";
                report += $"Total objects: {packables.Length}\n";
                report += $"Sprite count: {marcheAtlas.spriteCount}\n";

                if (packables.Length > 0)
                {
                    report += "Objects:\n";
                    foreach (Object obj in packables)
                    {
                        report += $"  - {obj.name} ({obj.GetType().Name})\n";
                    }
                }
                report += "\n";
            }
            else
            {
                report += "Marche Atlas not found!\n\n";
            }

            // Cuisine Atlas
            if (cuisineAtlas != null)
            {
                Object[] packables = cuisineAtlas.GetPackables();
                report += $"=== CUISINE ATLAS ===\n";
                report += $"Total objects: {packables.Length}\n";
                report += $"Sprite count: {cuisineAtlas.spriteCount}\n";

                if (packables.Length > 0)
                {
                    report += "Objects:\n";
                    foreach (Object obj in packables)
                    {
                        report += $"  - {obj.name} ({obj.GetType().Name})\n";
                    }
                }
            }
            else
            {
                report += "Cuisine Atlas not found!\n";
            }

            Debug.Log(report);
            EditorUtility.DisplayDialog("Atlas Contents", report, "OK");
        }
    }
}
