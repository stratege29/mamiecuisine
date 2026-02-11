using UnityEngine;
using UnityEditor;
using UnityEngine.U2D;
using System.IO;
using System.Text;
using MamieCuisine.Data;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Quick sprite validation utility.
    /// Provides instant status check for sprite setup without opening the full wizard.
    /// </summary>
    public static class QuickSpriteValidator
    {
        [MenuItem("Mamie Cuisine/Setup/Quick Sprite Validation")]
        public static void ValidateQuick()
        {
            StringBuilder report = new StringBuilder();
            report.AppendLine("=== MAMIE CUISINE SPRITE VALIDATION ===");
            report.AppendLine();

            bool allPassed = true;

            // 1. Sprite Files
            report.AppendLine("1. SPRITE FILES:");
            int rawCount = CountSprites("Assets/_Project/Sprites/Tiles/Ingredients/Raw");
            int cookedCount = CountSprites("Assets/_Project/Sprites/Tiles/Ingredients/Cooked");
            int fillerCount = CountSprites("Assets/_Project/Sprites/Tiles/Fillers");
            int specialCount = CountSprites("Assets/_Project/Sprites/Tiles/Specials");

            bool spritesPass = rawCount >= 7 && cookedCount >= 6 && fillerCount >= 5 && specialCount >= 1;
            report.AppendLine($"   {(rawCount >= 7 ? "✓" : "✗")} Raw Ingredients: {rawCount}/7");
            report.AppendLine($"   {(cookedCount >= 6 ? "✓" : "✗")} Cooked Ingredients: {cookedCount}/6");
            report.AppendLine($"   {(fillerCount >= 5 ? "✓" : "✗")} Fillers: {fillerCount}/5");
            report.AppendLine($"   {(specialCount >= 1 ? "✓" : "✗")} Specials: {specialCount}/3 (min 1)");
            report.AppendLine($"   Status: {(spritesPass ? "PASS" : "FAIL")}");
            report.AppendLine();

            if (!spritesPass) allPassed = false;

            // 2. Tile Sprite Config
            report.AppendLine("2. TILE SPRITE CONFIG:");
            SO_TileSpriteConfig config = FindTileSpriteConfig();
            bool configExists = config != null;
            bool configPopulated = configExists && IsConfigPopulated(config);

            report.AppendLine($"   {(configExists ? "✓" : "✗")} Config asset exists");
            if (configExists)
            {
                report.AppendLine($"   {(configPopulated ? "✓" : "✗")} Config populated with sprites");
                string configPath = AssetDatabase.GetAssetPath(config);
                report.AppendLine($"   Location: {configPath}");
            }
            else
            {
                report.AppendLine("   ⚠ Run: Mamie Cuisine > Setup > Sprite Setup Wizard");
            }
            report.AppendLine($"   Status: {(configPopulated ? "PASS" : "FAIL")}");
            report.AppendLine();

            if (!configPopulated) allPassed = false;

            // 3. Sprite Atlases
            report.AppendLine("3. SPRITE ATLASES:");
            SpriteAtlas marcheAtlas = LoadAtlas("MarcheAtlas.spriteatlas");
            SpriteAtlas cuisineAtlas = LoadAtlas("CuisineAtlas.spriteatlas");

            bool marcheExists = marcheAtlas != null;
            bool cuisineExists = cuisineAtlas != null;
            bool atlasesPass = marcheExists && cuisineExists;

            report.AppendLine($"   {(marcheExists ? "✓" : "✗")} Marche Atlas");
            if (marcheExists)
            {
                report.AppendLine($"      - Sprite count: {marcheAtlas.spriteCount}");
            }

            report.AppendLine($"   {(cuisineExists ? "✓" : "✗")} Cuisine Atlas");
            if (cuisineExists)
            {
                report.AppendLine($"      - Sprite count: {cuisineAtlas.spriteCount}");
            }

            if (!marcheExists || !cuisineExists)
            {
                report.AppendLine("   ⚠ Run: Mamie Cuisine > Setup > Create Sprite Atlases");
            }

            report.AppendLine($"   Status: {(atlasesPass ? "PASS" : "FAIL")}");
            report.AppendLine();

            if (!atlasesPass) allPassed = false;

            // 4. Import Settings Check
            report.AppendLine("4. IMPORT SETTINGS:");
            bool importSettingsValid = ValidateImportSettings(ref report);
            report.AppendLine($"   Status: {(importSettingsValid ? "PASS" : "WARN")}");
            report.AppendLine();

            // Final Summary
            report.AppendLine("=====================================");
            if (allPassed)
            {
                report.AppendLine("✓✓✓ ALL CHECKS PASSED ✓✓✓");
                report.AppendLine();
                report.AppendLine("The sprite system is fully configured and ready to use!");
            }
            else
            {
                report.AppendLine("✗ VALIDATION FAILED");
                report.AppendLine();
                report.AppendLine("Action required:");
                if (!spritesPass)
                    report.AppendLine("  • Add missing sprite files");
                if (!configPopulated)
                    report.AppendLine("  • Create/populate Tile Sprite Config");
                if (!atlasesPass)
                    report.AppendLine("  • Create sprite atlases");

                report.AppendLine();
                report.AppendLine("Open the Sprite Setup Wizard for step-by-step guidance:");
                report.AppendLine("  Menu > Mamie Cuisine > Setup > Sprite Setup Wizard");
            }

            string reportString = report.ToString();
            Debug.Log(reportString);

            // Show dialog
            EditorUtility.DisplayDialog(
                allPassed ? "Sprite Validation - PASSED" : "Sprite Validation - FAILED",
                reportString,
                "OK"
            );
        }

        [MenuItem("Mamie Cuisine/Setup/Print Sprite Inventory")]
        public static void PrintSpriteInventory()
        {
            StringBuilder inventory = new StringBuilder();
            inventory.AppendLine("=== SPRITE INVENTORY ===");
            inventory.AppendLine();

            // Raw ingredients
            inventory.AppendLine("RAW INGREDIENTS:");
            PrintSpritesInFolder("Assets/_Project/Sprites/Tiles/Ingredients/Raw", ref inventory);
            inventory.AppendLine();

            // Cooked ingredients
            inventory.AppendLine("COOKED INGREDIENTS:");
            PrintSpritesInFolder("Assets/_Project/Sprites/Tiles/Ingredients/Cooked", ref inventory);
            inventory.AppendLine();

            // Fillers
            inventory.AppendLine("FILLERS:");
            PrintSpritesInFolder("Assets/_Project/Sprites/Tiles/Fillers", ref inventory);
            inventory.AppendLine();

            // Specials
            inventory.AppendLine("SPECIALS:");
            PrintSpritesInFolder("Assets/_Project/Sprites/Tiles/Specials", ref inventory);
            inventory.AppendLine();

            // Backgrounds
            inventory.AppendLine("BACKGROUNDS:");
            PrintSpritesInFolder("Assets/_Project/Sprites/Tiles/Backgrounds", ref inventory);
            inventory.AppendLine();

            string inventoryString = inventory.ToString();
            Debug.Log(inventoryString);

            EditorUtility.DisplayDialog("Sprite Inventory", inventoryString, "OK");
        }

        [MenuItem("Mamie Cuisine/Setup/Check Atlas Performance")]
        public static void CheckAtlasPerformance()
        {
            StringBuilder report = new StringBuilder();
            report.AppendLine("=== SPRITE ATLAS PERFORMANCE REPORT ===");
            report.AppendLine();

            SpriteAtlas marcheAtlas = LoadAtlas("MarcheAtlas.spriteatlas");
            SpriteAtlas cuisineAtlas = LoadAtlas("CuisineAtlas.spriteatlas");

            if (marcheAtlas != null)
            {
                report.AppendLine("MARCHE ATLAS:");
                AnalyzeAtlasPerformance(marcheAtlas, ref report);
                report.AppendLine();
            }

            if (cuisineAtlas != null)
            {
                report.AppendLine("CUISINE ATLAS:");
                AnalyzeAtlasPerformance(cuisineAtlas, ref report);
                report.AppendLine();
            }

            // Recommendations
            report.AppendLine("RECOMMENDATIONS:");
            report.AppendLine("  • Target: <10 draw calls per frame");
            report.AppendLine("  • Both atlases should fit in 2048x2048");
            report.AppendLine("  • ASTC 6x6 compression for Android (budget devices)");
            report.AppendLine("  • Disable sprite rotation for consistent alignment");
            report.AppendLine();

            string reportString = report.ToString();
            Debug.Log(reportString);

            EditorUtility.DisplayDialog("Atlas Performance", reportString, "OK");
        }

        // Helper Methods

        private static int CountSprites(string folderPath)
        {
            if (!Directory.Exists(folderPath))
                return 0;

            string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { folderPath });
            return guids.Length;
        }

        private static SO_TileSpriteConfig FindTileSpriteConfig()
        {
            string[] guids = AssetDatabase.FindAssets("t:SO_TileSpriteConfig");
            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                return AssetDatabase.LoadAssetAtPath<SO_TileSpriteConfig>(path);
            }
            return null;
        }

        private static bool IsConfigPopulated(SO_TileSpriteConfig config)
        {
            if (config == null)
                return false;

            // Check a few key sprites
            return config.GetSprite("Tomate_Raw") != null &&
                   config.GetSprite("Tomate_Cooked") != null &&
                   config.GetSprite("Charbon") != null;
        }

        private static SpriteAtlas LoadAtlas(string atlasFileName)
        {
            string path = $"Assets/_Project/SpriteAtlases/{atlasFileName}";
            return AssetDatabase.LoadAssetAtPath<SpriteAtlas>(path);
        }

        private static bool ValidateImportSettings(ref StringBuilder report)
        {
            int validCount = 0;
            int invalidCount = 0;

            string[] allTileGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project/Sprites/Tiles" });

            foreach (string guid in allTileGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;

                if (importer == null)
                    continue;

                bool isBackground = path.Contains("Backgrounds");
                float expectedPPU = isBackground ? 100f : 32f;

                bool isValid = importer.textureType == TextureImporterType.Sprite &&
                               Mathf.Abs(importer.spritePixelsPerUnit - expectedPPU) < 0.01f;

                if (isValid)
                    validCount++;
                else
                    invalidCount++;
            }

            report.AppendLine($"   ✓ Valid: {validCount}");
            if (invalidCount > 0)
            {
                report.AppendLine($"   ⚠ Invalid: {invalidCount}");
                report.AppendLine("   → Run: Mamie Cuisine > Sprites > Reimport All Tile Sprites");
            }

            return invalidCount == 0;
        }

        private static void PrintSpritesInFolder(string folderPath, ref StringBuilder inventory)
        {
            if (!Directory.Exists(folderPath))
            {
                inventory.AppendLine("   (folder not found)");
                return;
            }

            string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { folderPath });

            if (guids.Length == 0)
            {
                inventory.AppendLine("   (no sprites)");
                return;
            }

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string fileName = Path.GetFileNameWithoutExtension(path);
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);

                if (sprite != null)
                {
                    inventory.AppendLine($"   ✓ {fileName}");
                }
            }
        }

        private static void AnalyzeAtlasPerformance(SpriteAtlas atlas, ref StringBuilder report)
        {
            // Unity 6 compatible version - simplified performance analysis
            report.AppendLine($"   Sprite Count: {atlas.spriteCount}");

            // Use SerializedObject to access settings (Unity 6 compatible)
            SerializedObject so = new SerializedObject(atlas);

            // Get texture settings
            SerializedProperty textureSettingsProp = so.FindProperty("m_EditorData.textureSettings");
            if (textureSettingsProp != null)
            {
                SerializedProperty filterModeProp = textureSettingsProp.FindPropertyRelative("filterMode");
                SerializedProperty generateMipMapsProp = textureSettingsProp.FindPropertyRelative("generateMipMaps");

                if (filterModeProp != null)
                    report.AppendLine($"   Filter Mode: {filterModeProp.intValue}");
                if (generateMipMapsProp != null)
                    report.AppendLine($"   Mipmaps: {(generateMipMapsProp.boolValue ? "⚠ Enabled" : "✓ Disabled")}");
            }

            // Platform settings (Unity 6 compatible - using SerializedObject)
            SerializedProperty platformSettings = so.FindProperty("m_EditorData.platformSettings");
            if (platformSettings != null && platformSettings.arraySize > 0)
            {
                for (int i = 0; i < platformSettings.arraySize; i++)
                {
                    SerializedProperty setting = platformSettings.GetArrayElementAtIndex(i);
                    SerializedProperty nameProp = setting.FindPropertyRelative("m_Name");

                    if (nameProp != null && nameProp.stringValue == "Android")
                    {
                        SerializedProperty overriddenProp = setting.FindPropertyRelative("m_Overridden");
                        if (overriddenProp != null && overriddenProp.boolValue)
                        {
                            report.AppendLine($"   Android: Platform override active");
                        }
                        break;
                    }
                }
            }
        }
    }
}
