using UnityEngine;
using UnityEditor;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Automatically configures Map UI sprites on import.
    /// Sets texture type, 9-slice borders, max size, and compression for mobile.
    /// </summary>
    public class MapSpriteImporter : AssetPostprocessor
    {
        private const string MapArtPath = "Art/UI/Map/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.Contains(MapArtPath)) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;

            string fileName = System.IO.Path.GetFileNameWithoutExtension(assetPath);

            // --- Background ---
            switch (fileName)
            {
                case "bg_page_warm":
                    importer.wrapMode = TextureWrapMode.Repeat;
                    importer.maxTextureSize = 1024;
                    break;
                case "bg_gradient_top":
                    importer.maxTextureSize = 512;
                    break;
                case "corner_fold_subtle":
                    importer.maxTextureSize = 128;
                    break;
                case "zone_divider_modern":
                    importer.spriteBorder = new Vector4(40, 0, 40, 0);
                    importer.maxTextureSize = 512;
                    break;
                case "zone_accent_line":
                    importer.spriteBorder = new Vector4(4, 0, 4, 0);
                    importer.maxTextureSize = 64;
                    break;
                case "zone_accent_dots":
                    importer.maxTextureSize = 64;
                    break;

                // --- Nodes ---
                case "node_card_unlocked":
                    importer.spriteBorder = new Vector4(16, 16, 16, 16);
                    importer.maxTextureSize = 256;
                    break;
                case "node_card_locked":
                    importer.spriteBorder = new Vector4(16, 16, 16, 16);
                    importer.maxTextureSize = 256;
                    break;
                case "node_card_current_glow":
                    importer.maxTextureSize = 256;
                    break;
                case "node_photo_mask":
                    importer.spriteBorder = new Vector4(12, 12, 12, 12);
                    importer.maxTextureSize = 256;
                    break;
                case "star_filled":
                case "star_empty":
                    importer.maxTextureSize = 64;
                    break;
                case "badge_level_number":
                    importer.maxTextureSize = 64;
                    break;
                case "stamp_check":
                case "stamp_gold":
                    importer.maxTextureSize = 128;
                    break;

                // --- Deco ---
                case "deco_piment":
                case "deco_plantain":
                case "deco_attieke":
                case "deco_leaf":
                    importer.maxTextureSize = 128;
                    break;
                case "mamie_mini_happy":
                    importer.maxTextureSize = 256;
                    break;

                // --- FX ---
                case "particle_spark":
                case "confetti_circle":
                    importer.maxTextureSize = 32;
                    break;
                case "badge_new":
                    importer.spriteBorder = new Vector4(18, 0, 18, 0);
                    importer.maxTextureSize = 128;
                    break;
                case "progress_ring":
                    importer.maxTextureSize = 128;
                    break;
                case "path_dot":
                case "path_dot_done":
                    importer.maxTextureSize = 16;
                    break;

                // --- NavBar ---
                case "navbar_bg":
                    importer.spriteBorder = new Vector4(24, 24, 24, 0);
                    importer.maxTextureSize = 256;
                    break;
                case "icon_recettes":
                case "icon_boutique":
                case "icon_bonus":
                case "icon_events":
                    importer.maxTextureSize = 128;
                    break;
                case "nav_indicator":
                    importer.spriteBorder = new Vector4(24, 0, 24, 0);
                    importer.maxTextureSize = 64;
                    break;
                case "nav_badge":
                    importer.maxTextureSize = 64;
                    break;

                // --- Header ---
                case "header_bg":
                    importer.spriteBorder = new Vector4(20, 0, 20, 20);
                    importer.maxTextureSize = 512;
                    break;
                case "icon_cauris":
                case "icon_heart":
                case "icon_settings":
                    importer.maxTextureSize = 64;
                    break;
                case "counter_pill_bg":
                    importer.spriteBorder = new Vector4(22, 0, 22, 0);
                    importer.maxTextureSize = 128;
                    break;

                // --- Popup ---
                case "popup_bg":
                    importer.spriteBorder = new Vector4(24, 24, 24, 24);
                    importer.maxTextureSize = 256;
                    break;
                case "btn_play":
                    importer.spriteBorder = new Vector4(50, 0, 50, 0);
                    importer.maxTextureSize = 256;
                    break;
                case "btn_close":
                    importer.maxTextureSize = 64;
                    break;
                case "backdrop":
                    importer.maxTextureSize = 8;
                    break;

                // --- Social ---
                case "btn_share":
                    importer.spriteBorder = new Vector4(24, 0, 24, 0);
                    importer.maxTextureSize = 128;
                    break;
                case "share_card_bg":
                    importer.spriteBorder = new Vector4(40, 40, 40, 40);
                    importer.maxTextureSize = 512;
                    break;
                case "avatar_default":
                    importer.maxTextureSize = 64;
                    break;

                default:
                    importer.maxTextureSize = 256;
                    break;
            }

            // Mobile compression: ETC2 for Android, ASTC for iOS
            var androidSettings = importer.GetPlatformTextureSettings("Android");
            androidSettings.overridden = true;
            androidSettings.format = TextureImporterFormat.ETC2_RGBA8;
            androidSettings.maxTextureSize = importer.maxTextureSize;
            importer.SetPlatformTextureSettings(androidSettings);

            var iosSettings = importer.GetPlatformTextureSettings("iPhone");
            iosSettings.overridden = true;
            iosSettings.format = TextureImporterFormat.ASTC_6x6;
            iosSettings.maxTextureSize = importer.maxTextureSize;
            importer.SetPlatformTextureSettings(iosSettings);
        }
    }
}
