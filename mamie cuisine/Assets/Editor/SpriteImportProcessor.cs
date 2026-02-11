using UnityEngine;
using UnityEditor;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Automatically configures import settings for sprites in the Tiles folder.
    /// Ensures consistent compression, size, and format for budget device optimization.
    /// </summary>
    public class SpriteImportProcessor : AssetPostprocessor
    {
        private const string TILE_SPRITES_PATH = "Assets/_Project/Sprites/Tiles";
        private const string BACKGROUND_SPRITES_PATH = "Assets/_Project/Sprites/Tiles/Backgrounds";

        private const int TILE_MAX_SIZE = 256;
        private const int BACKGROUND_MAX_SIZE = 2048;
        private const float TILE_PIXELS_PER_UNIT = 32f;
        private const float BACKGROUND_PIXELS_PER_UNIT = 100f;

        void OnPreprocessTexture()
        {
            // Only process textures in the Tiles folder
            if (!assetPath.Contains(TILE_SPRITES_PATH))
                return;

            TextureImporter importer = (TextureImporter)assetImporter;

            // Common settings for all sprites
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;

            // Determine if this is a background or tile sprite
            bool isBackground = assetPath.Contains(BACKGROUND_SPRITES_PATH);

            if (isBackground)
            {
                ConfigureBackgroundSprite(importer);
            }
            else
            {
                ConfigureTileSprite(importer);
            }

            Debug.Log($"[SpriteImportProcessor] Configured: {assetPath}");
        }

        private void ConfigureTileSprite(TextureImporter importer)
        {
            importer.spritePixelsPerUnit = TILE_PIXELS_PER_UNIT;
            importer.maxTextureSize = TILE_MAX_SIZE;

            // Default platform settings
            var defaultSettings = importer.GetDefaultPlatformTextureSettings();
            defaultSettings.maxTextureSize = TILE_MAX_SIZE;
            defaultSettings.format = TextureImporterFormat.Automatic;
            defaultSettings.textureCompression = TextureImporterCompression.Compressed;
            importer.SetPlatformTextureSettings(defaultSettings);

            // Android settings - ASTC for budget devices
            var androidSettings = importer.GetPlatformTextureSettings("Android");
            androidSettings.overridden = true;
            androidSettings.maxTextureSize = TILE_MAX_SIZE;
            androidSettings.format = TextureImporterFormat.ASTC_6x6;
            androidSettings.textureCompression = TextureImporterCompression.Compressed;
            importer.SetPlatformTextureSettings(androidSettings);

            // iOS settings - PVRTC fallback
            var iosSettings = importer.GetPlatformTextureSettings("iPhone");
            iosSettings.overridden = true;
            iosSettings.maxTextureSize = TILE_MAX_SIZE;
            iosSettings.format = TextureImporterFormat.PVRTC_RGBA4;
            iosSettings.textureCompression = TextureImporterCompression.Compressed;
            importer.SetPlatformTextureSettings(iosSettings);
        }

        private void ConfigureBackgroundSprite(TextureImporter importer)
        {
            importer.spritePixelsPerUnit = BACKGROUND_PIXELS_PER_UNIT;
            importer.maxTextureSize = BACKGROUND_MAX_SIZE;

            // Default settings
            var defaultSettings = importer.GetDefaultPlatformTextureSettings();
            defaultSettings.maxTextureSize = BACKGROUND_MAX_SIZE;
            defaultSettings.format = TextureImporterFormat.Automatic;
            defaultSettings.textureCompression = TextureImporterCompression.Compressed;
            importer.SetPlatformTextureSettings(defaultSettings);

            // Android settings - Higher quality ASTC for backgrounds
            var androidSettings = importer.GetPlatformTextureSettings("Android");
            androidSettings.overridden = true;
            androidSettings.maxTextureSize = BACKGROUND_MAX_SIZE;
            androidSettings.format = TextureImporterFormat.ASTC_6x6;
            androidSettings.textureCompression = TextureImporterCompression.Compressed;
            importer.SetPlatformTextureSettings(androidSettings);

            // iOS settings
            var iosSettings = importer.GetPlatformTextureSettings("iPhone");
            iosSettings.overridden = true;
            iosSettings.maxTextureSize = BACKGROUND_MAX_SIZE;
            iosSettings.format = TextureImporterFormat.PVRTC_RGBA4;
            iosSettings.textureCompression = TextureImporterCompression.Compressed;
            importer.SetPlatformTextureSettings(iosSettings);
        }
    }

    /// <summary>
    /// Menu items for batch processing sprites.
    /// </summary>
    public static class SpriteImportMenu
    {
        [MenuItem("Mamie Cuisine/Sprites/Reimport All Tile Sprites")]
        public static void ReimportAllTileSprites()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project/Sprites/Tiles" });

            int count = 0;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                count++;
            }

            AssetDatabase.Refresh();
            Debug.Log($"[SpriteImportMenu] Reimported {count} tile sprites");
            EditorUtility.DisplayDialog("Sprite Import", $"Reimported {count} tile sprites successfully.", "OK");
        }

        [MenuItem("Mamie Cuisine/Sprites/Validate Sprite Settings")]
        public static void ValidateSpriteSettings()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project/Sprites/Tiles" });

            int validCount = 0;
            int invalidCount = 0;
            string report = "Sprite Settings Validation Report\n\n";

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;

                if (importer == null)
                    continue;

                bool isValid = ValidateImporter(importer, path, ref report);
                if (isValid)
                    validCount++;
                else
                    invalidCount++;
            }

            report += $"\n\nSummary:\n";
            report += $"✅ Valid: {validCount}\n";
            report += $"❌ Invalid: {invalidCount}\n";

            Debug.Log(report);
            EditorUtility.DisplayDialog("Sprite Validation", report, "OK");
        }

        private static bool ValidateImporter(TextureImporter importer, string path, ref string report)
        {
            bool isValid = true;

            if (importer.textureType != TextureImporterType.Sprite)
            {
                report += $"❌ {path}: Wrong texture type (should be Sprite)\n";
                isValid = false;
            }

            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                report += $"❌ {path}: Wrong sprite mode (should be Single)\n";
                isValid = false;
            }

            bool isBackground = path.Contains("Backgrounds");
            float expectedPPU = isBackground ? 100f : 32f;

            if (Mathf.Abs(importer.spritePixelsPerUnit - expectedPPU) > 0.01f)
            {
                report += $"❌ {path}: Wrong PPU (expected {expectedPPU}, got {importer.spritePixelsPerUnit})\n";
                isValid = false;
            }

            if (isValid)
            {
                report += $"✅ {path}\n";
            }

            return isValid;
        }
    }
}
