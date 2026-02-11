using UnityEngine;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine.U2D;
using System.IO;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Automated creation and configuration of Sprite Atlases for Mamie Cuisine.
    /// Creates two atlases: Marche (raw ingredients) and Cuisine (cooked + fillers + specials).
    /// </summary>
    public static class CreateSpriteAtlases
    {
        private const string ATLAS_OUTPUT_PATH = "Assets/_Project/SpriteAtlases/";
        private const string SPRITES_BASE_PATH = "Assets/_Project/Sprites/Tiles/";

        private const int MAX_ATLAS_SIZE = 2048;
        private const int TILE_PADDING = 4;

        [MenuItem("Mamie Cuisine/Setup/Create Sprite Atlases")]
        public static void CreateAllAtlases()
        {
            if (!Directory.Exists(ATLAS_OUTPUT_PATH))
            {
                Directory.CreateDirectory(ATLAS_OUTPUT_PATH);
                AssetDatabase.Refresh();
            }

            int created = 0;

            // Create Marche atlas (raw ingredients only)
            if (CreateMarcheAtlas())
                created++;

            // Create Cuisine atlas (cooked ingredients + fillers + specials)
            if (CreateCuisineAtlas())
                created++;

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string message = $"Sprite Atlas setup complete!\n\n";
            message += $"Created {created} atlases:\n";
            message += created > 0 ? "• Marche Atlas (Raw ingredients)\n" : "";
            message += created > 1 ? "• Cuisine Atlas (Cooked + Fillers + Specials)\n" : "";
            message += "\nAtlases are configured for:\n";
            message += "• Max Size: 2048x2048\n";
            message += "• Android: ASTC 6x6 compression\n";
            message += "• Tight packing with 4px padding\n\n";
            message += "NEXT STEP:\n";
            message += "Run 'Mamie Cuisine > Setup > Populate Sprite Atlases'\n";
            message += "to add sprites to the atlases.";

            Debug.Log($"[CreateSpriteAtlases] {message}");
            EditorUtility.DisplayDialog("Sprite Atlases Created", message, "OK");
        }

        private static bool CreateMarcheAtlas()
        {
            string atlasPath = Path.Combine(ATLAS_OUTPUT_PATH, "MarcheAtlas.spriteatlas");

            // Check if already exists
            SpriteAtlas existingAtlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(atlasPath);
            if (existingAtlas != null)
            {
                Debug.Log("[CreateSpriteAtlases] Marche Atlas already exists, reconfiguring...");
                ConfigureAtlas(existingAtlas, "Marche");
                AddMarcheSprites(existingAtlas);
                EditorUtility.SetDirty(existingAtlas);
                return true;
            }

            // Create new atlas
            SpriteAtlas atlas = new SpriteAtlas();
            ConfigureAtlas(atlas, "Marche");
            AddMarcheSprites(atlas);

            AssetDatabase.CreateAsset(atlas, atlasPath);
            Debug.Log($"[CreateSpriteAtlases] Created Marche Atlas at {atlasPath}");
            return true;
        }

        private static bool CreateCuisineAtlas()
        {
            string atlasPath = Path.Combine(ATLAS_OUTPUT_PATH, "CuisineAtlas.spriteatlas");

            // Check if already exists
            SpriteAtlas existingAtlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(atlasPath);
            if (existingAtlas != null)
            {
                Debug.Log("[CreateSpriteAtlases] Cuisine Atlas already exists, reconfiguring...");
                ConfigureAtlas(existingAtlas, "Cuisine");
                AddCuisineSprites(existingAtlas);
                EditorUtility.SetDirty(existingAtlas);
                return true;
            }

            // Create new atlas
            SpriteAtlas atlas = new SpriteAtlas();
            ConfigureAtlas(atlas, "Cuisine");
            AddCuisineSprites(atlas);

            AssetDatabase.CreateAsset(atlas, atlasPath);
            Debug.Log($"[CreateSpriteAtlases] Created Cuisine Atlas at {atlasPath}");
            return true;
        }

        private static void ConfigureAtlas(SpriteAtlas atlas, string atlasName)
        {
            // Unity 6 compatible configuration using SerializedObject
            SerializedObject so = new SerializedObject(atlas);

            // Packing settings
            SerializedProperty packingSettings = so.FindProperty("m_EditorData.packingSettings");
            if (packingSettings != null)
            {
                packingSettings.FindPropertyRelative("blockOffset").intValue = 1;
                packingSettings.FindPropertyRelative("enableRotation").boolValue = false;
                packingSettings.FindPropertyRelative("enableTightPacking").boolValue = true;
                packingSettings.FindPropertyRelative("padding").intValue = TILE_PADDING;
            }

            // Texture settings
            SerializedProperty textureSettings = so.FindProperty("m_EditorData.textureSettings");
            if (textureSettings != null)
            {
                textureSettings.FindPropertyRelative("readable").boolValue = false;
                textureSettings.FindPropertyRelative("generateMipMaps").boolValue = false;
                textureSettings.FindPropertyRelative("sRGB").boolValue = true;
                textureSettings.FindPropertyRelative("filterMode").intValue = (int)FilterMode.Bilinear;
            }

            so.ApplyModifiedProperties();

            // Default platform settings
            TextureImporterPlatformSettings defaultPlatform = atlas.GetPlatformSettings("DefaultTexturePlatform");
            defaultPlatform.overridden = false;
            defaultPlatform.maxTextureSize = MAX_ATLAS_SIZE;
            defaultPlatform.format = TextureImporterFormat.Automatic;
            defaultPlatform.textureCompression = TextureImporterCompression.Compressed;
            atlas.SetPlatformSettings(defaultPlatform);

            // Android platform settings - optimized for budget devices
            TextureImporterPlatformSettings androidPlatform = new TextureImporterPlatformSettings()
            {
                name = "Android",
                overridden = true,
                maxTextureSize = MAX_ATLAS_SIZE,
                format = TextureImporterFormat.ASTC_6x6,
                textureCompression = TextureImporterCompression.Compressed,
                compressionQuality = 50 // Medium quality for balance
            };
            atlas.SetPlatformSettings(androidPlatform);

            // iOS platform settings
            TextureImporterPlatformSettings iosPlatform = new TextureImporterPlatformSettings()
            {
                name = "iPhone",
                overridden = true,
                maxTextureSize = MAX_ATLAS_SIZE,
                format = TextureImporterFormat.PVRTC_RGBA4,
                textureCompression = TextureImporterCompression.Compressed,
                compressionQuality = 50
            };
            atlas.SetPlatformSettings(iosPlatform);

            Debug.Log($"[CreateSpriteAtlases] Configured {atlasName} Atlas settings");
        }

        private static void AddMarcheSprites(SpriteAtlas atlas)
        {
            // NOTE: In Unity 6, adding folder references may not work reliably.
            // Use the "Populate Sprite Atlases" menu item after creation to add individual sprites.
            // This method is kept for atlas creation, but sprites should be added via PopulateSpriteAtlases.cs

            Debug.Log("[CreateSpriteAtlases] Marche Atlas created. Use 'Populate Sprite Atlases' to add sprites.");
        }

        private static void AddCuisineSprites(SpriteAtlas atlas)
        {
            // NOTE: In Unity 6, adding folder references may not work reliably.
            // Use the "Populate Sprite Atlases" menu item after creation to add individual sprites.
            // This method is kept for atlas creation, but sprites should be added via PopulateSpriteAtlases.cs

            Debug.Log("[CreateSpriteAtlases] Cuisine Atlas created. Use 'Populate Sprite Atlases' to add sprites.");
        }

        [MenuItem("Mamie Cuisine/Setup/Pack Sprite Atlases")]
        public static void PackAtlases()
        {
            SpriteAtlasUtility.PackAllAtlases(EditorUserBuildSettings.activeBuildTarget);
            AssetDatabase.Refresh();

            Debug.Log("[CreateSpriteAtlases] Packed all sprite atlases");
            EditorUtility.DisplayDialog("Sprite Atlases",
                "All sprite atlases have been packed.\n\nCheck the Console for packing statistics.",
                "OK");
        }

        [MenuItem("Mamie Cuisine/Setup/Validate Sprite Atlases")]
        public static void ValidateAtlases()
        {
            string report = "Sprite Atlas Validation Report\n\n";
            bool allValid = true;

            // Check Marche Atlas
            string marcheAtlasPath = Path.Combine(ATLAS_OUTPUT_PATH, "MarcheAtlas.spriteatlas");
            SpriteAtlas marcheAtlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(marcheAtlasPath);

            if (marcheAtlas == null)
            {
                report += "❌ Marche Atlas: NOT FOUND\n";
                allValid = false;
            }
            else
            {
                int spriteCount = marcheAtlas.spriteCount;
                report += $"✅ Marche Atlas: {spriteCount} sprites\n";
                if (spriteCount < 7) // At least 7 raw ingredients
                {
                    report += "   ⚠️  Warning: Expected at least 7 raw ingredients\n";
                }
            }

            // Check Cuisine Atlas
            string cuisineAtlasPath = Path.Combine(ATLAS_OUTPUT_PATH, "CuisineAtlas.spriteatlas");
            SpriteAtlas cuisineAtlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(cuisineAtlasPath);

            if (cuisineAtlas == null)
            {
                report += "❌ Cuisine Atlas: NOT FOUND\n";
                allValid = false;
            }
            else
            {
                int spriteCount = cuisineAtlas.spriteCount;
                report += $"✅ Cuisine Atlas: {spriteCount} sprites\n";
                if (spriteCount < 14) // At least 6 cooked + 5 fillers + 3 specials
                {
                    report += "   ⚠️  Warning: Expected at least 14 sprites (cooked + fillers + specials)\n";
                }
            }

            report += "\n";
            report += allValid ? "✅ All atlases are present and configured." : "❌ Some atlases are missing or incomplete.";

            Debug.Log(report);
            EditorUtility.DisplayDialog("Atlas Validation", report, "OK");
        }
    }
}
