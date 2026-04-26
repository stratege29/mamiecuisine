using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using MamieCuisine.Data;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Editor tool that imports dish images from the external folder into the Unity project,
    /// configures them as Sprites, and assigns them to all matching SO_DishData assets.
    /// </summary>
    public static class DishSpriteAssigner
    {
        // Source folder (outside Unity project)
        private const string SourceFolder = "/Users/arnaudkossea/development/Mamie cuisine/plats/generated_openai";

        // Destination inside Unity Assets
        private const string DestFolder = "Assets/_Project/Art/Dishes";

        // Mapping: image number prefix → dishName as it appears in SO_DishData
        private static readonly Dictionary<int, string> NumberToDishName = new()
        {
            { 1, "Alloco" },
            { 2, "Attieke Poisson" },
            { 3, "Choukouya" },
            { 4, "Foutou banane" },
            { 5, "Foutou igname" },
            { 6, "Garba" },
            { 7, "Kabato" },
            { 8, "Kedjenou" },
            { 9, "Placali sauce graine" },
            { 10, "Poisson braise" },
            { 11, "Riz gras" },
            { 12, "Riz sauce graine" },
            { 13, "Sauce arachide" },
            { 14, "Sauce claire" },
            { 15, "Toh sauce dah" },
            { 16, "Sauce Djoumble" },
            { 17, "Foutou Banane (var.)" },
            { 18, "Sauce Graine" },
            { 19, "Poisson Braise (var.)" },
            { 20, "Biekosseu" },
            { 21, "Placali Sauce Kope" },
            { 22, "Attiessou" },
            { 23, "Sauce Aubergine" },
            { 24, "Kedjenou Escargot" },
            { 25, "Tchep Ivoirien" },
            { 26, "Toh (var.)" },
            { 27, "Kabato (var.)" },
            { 28, "Sauce Arachide (var.)" },
            { 29, "Riz Gras du Nord" },
            { 30, "Deguee" },
            { 31, "Foufou Igname" },
            { 32, "Soupe Claire du Nord" },
            { 33, "Brochettes Suya" },
            { 34, "Riz Sauce Feuilles" },
            { 35, "Ragout PDT" },
            { 36, "Ragout Igname" },
            { 37, "Poulet Bicyclette" },
            { 38, "Soupe de Poisson" },
            { 39, "Garba Special" },
            { 40, "Riz Couche" },
            { 41, "Sauce Kplala" },
            { 42, "Foutou Sauce Kope" },
            { 43, "Poisson Fume Grille" },
            { 44, "Alloco Grand Modele" },
            { 45, "Kedjenou Royal" },
            { 46, "Placali Festival" },
            { 47, "Attiessou Deluxe" },
            { 48, "Sauce Legumes Speciale" },
            { 49, "Riz Festival" },
            { 50, "APF" },
        };

        [MenuItem("Mamie Cuisine/Dishes/Import & Assign Dish Sprites")]
        public static void ImportAndAssign()
        {
            // 1. Ensure destination folder exists
            CreateFolderRecursive(DestFolder);

            // 2. Copy images into project
            var sourceFiles = Directory.GetFiles(SourceFolder, "*.png");
            if (sourceFiles.Length == 0)
            {
                Debug.LogError($"[DishSpriteAssigner] No PNG files found in {SourceFolder}");
                return;
            }

            Debug.Log($"[DishSpriteAssigner] Found {sourceFiles.Length} images to import.");

            var importedPaths = new List<string>();
            foreach (var srcPath in sourceFiles)
            {
                string fileName = Path.GetFileName(srcPath);
                string destPath = Path.Combine(DestFolder, fileName);
                string fullDest = Path.Combine(Application.dataPath, "..", destPath);

                File.Copy(srcPath, fullDest, overwrite: true);
                importedPaths.Add(destPath);
            }

            // 3. Reimport all and configure as Sprites
            AssetDatabase.Refresh();

            foreach (var assetPath in importedPaths)
            {
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null) continue;

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = 512;

                // Mobile-friendly compression
                var platformSettings = importer.GetPlatformTextureSettings("Android");
                platformSettings.overridden = true;
                platformSettings.maxTextureSize = 512;
                platformSettings.format = TextureImporterFormat.ASTC_6x6;
                importer.SetPlatformTextureSettings(platformSettings);

                var iosSettings = importer.GetPlatformTextureSettings("iPhone");
                iosSettings.overridden = true;
                iosSettings.maxTextureSize = 512;
                iosSettings.format = TextureImporterFormat.ASTC_6x6;
                importer.SetPlatformTextureSettings(iosSettings);

                importer.SaveAndReimport();
            }

            Debug.Log($"[DishSpriteAssigner] Imported and configured {importedPaths.Count} sprites.");

            // 4. Build sprite lookup: number → Sprite
            var spriteByNumber = new Dictionary<int, Sprite>();
            foreach (var assetPath in importedPaths)
            {
                string fileName = Path.GetFileNameWithoutExtension(assetPath);
                int number = ExtractNumber(fileName);
                if (number <= 0) continue;

                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                if (sprite != null)
                    spriteByNumber[number] = sprite;
            }

            // 5. Build dishName → Sprite lookup (case-insensitive)
            var dishNameToSprite = new Dictionary<string, Sprite>();
            foreach (var kvp in NumberToDishName)
            {
                if (spriteByNumber.TryGetValue(kvp.Key, out var sprite))
                    dishNameToSprite[NormalizeName(kvp.Value)] = sprite;
            }

            // 6. Find all SO_DishData and assign sprites
            var guids = AssetDatabase.FindAssets("t:SO_DishData");
            int assigned = 0;
            int skipped = 0;

            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var dish = AssetDatabase.LoadAssetAtPath<SO_DishData>(path);
                if (dish == null) continue;

                string normalized = NormalizeName(dish.dishName);
                if (dishNameToSprite.TryGetValue(normalized, out var sprite))
                {
                    dish.dishSprite = sprite;
                    EditorUtility.SetDirty(dish);
                    assigned++;
                    Debug.Log($"  ✓ {dish.dishName} → {sprite.name}");
                }
                else
                {
                    skipped++;
                    Debug.LogWarning($"  ✗ No image found for: \"{dish.dishName}\" (normalized: \"{normalized}\")");
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[DishSpriteAssigner] Done! Assigned: {assigned}, Skipped: {skipped}");
        }

        [MenuItem("Mamie Cuisine/Dishes/Assign Dish Sprites Only (no import)")]
        public static void AssignOnly()
        {
            // Same as above but skips the copy/import step — assumes images are already in DestFolder
            var imagePaths = AssetDatabase.FindAssets("t:Sprite", new[] { DestFolder });
            if (imagePaths.Length == 0)
            {
                Debug.LogError($"[DishSpriteAssigner] No sprites found in {DestFolder}. Run 'Import & Assign' first.");
                return;
            }

            var spriteByNumber = new Dictionary<int, Sprite>();
            foreach (var guid in imagePaths)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                string fileName = Path.GetFileNameWithoutExtension(path);
                int number = ExtractNumber(fileName);
                if (number <= 0) continue;

                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite != null)
                    spriteByNumber[number] = sprite;
            }

            var dishNameToSprite = new Dictionary<string, Sprite>();
            foreach (var kvp in NumberToDishName)
            {
                if (spriteByNumber.TryGetValue(kvp.Key, out var sprite))
                    dishNameToSprite[NormalizeName(kvp.Value)] = sprite;
            }

            var guids = AssetDatabase.FindAssets("t:SO_DishData");
            int assigned = 0;

            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var dish = AssetDatabase.LoadAssetAtPath<SO_DishData>(path);
                if (dish == null) continue;

                string normalized = NormalizeName(dish.dishName);
                if (dishNameToSprite.TryGetValue(normalized, out var sprite))
                {
                    dish.dishSprite = sprite;
                    EditorUtility.SetDirty(dish);
                    assigned++;
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[DishSpriteAssigner] Assign-only done! {assigned} dishes updated.");
        }

        private static int ExtractNumber(string fileName)
        {
            // Filenames like "01_alloco Background Removed Large Medium"
            var parts = fileName.Split('_');
            if (parts.Length >= 1 && int.TryParse(parts[0], out int num))
                return num;
            return -1;
        }

        private static string NormalizeName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            return name.ToLowerInvariant()
                .Replace(" ", "")
                .Replace("-", "")
                .Replace("(", "")
                .Replace(")", "")
                .Replace(".", "")
                .Replace("é", "e")
                .Replace("è", "e")
                .Replace("ê", "e")
                .Replace("ô", "o")
                .Replace("û", "u")
                .Replace("à", "a")
                .Replace("ï", "i");
        }

        private static void CreateFolderRecursive(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;

            var parts = folderPath.Split('/');
            string current = parts[0]; // "Assets"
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
