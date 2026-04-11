using UnityEditor;
using UnityEngine;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Auto-configures textures in Resources/PowerUpIcons/ as Sprite assets
    /// with mobile-friendly settings (64x64 icons).
    /// </summary>
    public class PowerUpIconImporter : AssetPostprocessor
    {
        private const string IconFolder = "Assets/_Project/Resources/PowerUpIcons/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(IconFolder)) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.maxTextureSize = 256;
            importer.npotScale = TextureImporterNPOTScale.None;

            // Mobile platform override
            var androidSettings = importer.GetPlatformTextureSettings("Android");
            androidSettings.overridden = true;
            androidSettings.maxTextureSize = 128;
            androidSettings.format = TextureImporterFormat.ASTC_6x6;
            importer.SetPlatformTextureSettings(androidSettings);

            var iosSettings = importer.GetPlatformTextureSettings("iPhone");
            iosSettings.overridden = true;
            iosSettings.maxTextureSize = 128;
            iosSettings.format = TextureImporterFormat.ASTC_6x6;
            importer.SetPlatformTextureSettings(iosSettings);
        }
    }
}
