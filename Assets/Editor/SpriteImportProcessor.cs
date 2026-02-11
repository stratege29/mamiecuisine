using UnityEditor;
using UnityEngine;

/// <summary>
/// Automatically applies correct import settings for sprites under Assets/_Project/Sprites/.
///
/// Rules by subfolder:
///   Tiles/       : 256x256 max, ASTC 6x6, Point filter, no mipmaps
///   UI/          : 1024x1024 max, ASTC 4x4, Bilinear filter, no mipmaps
///   Backgrounds/ : 2048x2048 max, ASTC 6x6, Bilinear filter, no mipmaps
///   Default      : 512x512 max, ASTC 6x6, Bilinear filter, no mipmaps
/// </summary>
public class SpriteImportProcessor : AssetPostprocessor
{
    private const string SPRITES_ROOT = "Assets/_Project/Sprites/";

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(SPRITES_ROOT))
            return;

        var importer = (TextureImporter)assetImporter;

        // Common settings for all sprites
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100;
        importer.mipmapEnabled = false;
        importer.isReadable = false;
        importer.alphaIsTransparency = true;

        // Determine subfolder-specific settings
        string subPath = assetPath.Substring(SPRITES_ROOT.Length);
        int maxSize;
        TextureImporterFormat format;
        FilterMode filterMode;

        if (subPath.StartsWith("Tiles/"))
        {
            maxSize = 256;
            format = TextureImporterFormat.ASTC_6x6;
            filterMode = FilterMode.Point;
        }
        else if (subPath.StartsWith("UI/"))
        {
            maxSize = 1024;
            format = TextureImporterFormat.ASTC_4x4;
            filterMode = FilterMode.Bilinear;
        }
        else if (subPath.StartsWith("Backgrounds/"))
        {
            maxSize = 2048;
            format = TextureImporterFormat.ASTC_6x6;
            filterMode = FilterMode.Bilinear;
        }
        else
        {
            maxSize = 512;
            format = TextureImporterFormat.ASTC_6x6;
            filterMode = FilterMode.Bilinear;
        }

        importer.maxTextureSize = maxSize;
        importer.filterMode = filterMode;

        // Android platform override
        var androidSettings = new TextureImporterPlatformSettings
        {
            name = "Android",
            overridden = true,
            maxTextureSize = maxSize,
            format = format,
            compressionQuality = 50
        };
        importer.SetPlatformTextureSettings(androidSettings);

        // iOS platform override
        var iosSettings = new TextureImporterPlatformSettings
        {
            name = "iPhone",
            overridden = true,
            maxTextureSize = maxSize,
            format = format,
            compressionQuality = 50
        };
        importer.SetPlatformTextureSettings(iosSettings);

        Debug.Log($"[SpriteImportProcessor] Applied settings for: {assetPath} (max={maxSize}, format={format}, filter={filterMode})");
    }
}
