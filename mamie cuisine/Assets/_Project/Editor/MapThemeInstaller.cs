using UnityEngine;
using UnityEditor;
using MamieCuisine.Data;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Editor tool to create and populate the MapSpriteConfig ScriptableObject
    /// with all map theme sprites from Art/UI/Map/.
    /// Menu: Mamie Cuisine > Map Theme > Create Sprite Config
    /// </summary>
    public static class MapThemeInstaller
    {
        private const string ArtRoot = "Assets/_Project/Art/UI/Map/";
        private const string ConfigPath = "Assets/_Project/Data/MapSpriteConfig.asset";

        [MenuItem("Mamie Cuisine/Map Theme/Create and Populate Sprite Config")]
        public static void CreateAndPopulateSpriteConfig()
        {
            // Ensure Data folder exists
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Data"))
                AssetDatabase.CreateFolder("Assets/_Project", "Data");

            // Load existing or create new
            var config = AssetDatabase.LoadAssetAtPath<MapSpriteConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<MapSpriteConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
                Debug.Log("[MapThemeInstaller] Created new MapSpriteConfig at " + ConfigPath);
            }

            // Populate all sprite references
            PopulateSprites(config);

            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Select it in the inspector
            Selection.activeObject = config;
            EditorGUIUtility.PingObject(config);

            Debug.Log("[MapThemeInstaller] MapSpriteConfig populated with all map sprites!");
        }

        [MenuItem("Mamie Cuisine/Map Theme/Reimport Map Sprites")]
        public static void ReimportMapSprites()
        {
            AssetDatabase.ImportAsset(ArtRoot, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            Debug.Log("[MapThemeInstaller] Reimported all sprites under " + ArtRoot);
        }

        private static void PopulateSprites(MapSpriteConfig config)
        {
            // Background
            config.bgPageWarm = LoadSprite("Background/bg_page_warm");
            config.bgGradientTop = LoadSprite("Background/bg_gradient_top");
            config.cornerFoldSubtle = LoadSprite("Background/corner_fold_subtle");
            config.zoneDividerModern = LoadSprite("Background/zone_divider_modern");
            config.zoneAccentLine = LoadSprite("Background/zone_accent_line");
            config.zoneAccentDots = LoadSprite("Background/zone_accent_dots");

            // Nodes
            config.nodeCardUnlocked = LoadSprite("Nodes/node_card_unlocked");
            config.nodeCardLocked = LoadSprite("Nodes/node_card_locked");
            config.nodeCardCurrentGlow = LoadSprite("Nodes/node_card_current_glow");
            config.nodePhotoMask = LoadSprite("Nodes/node_photo_mask");

            // Stars
            config.starFilled = LoadSprite("Nodes/star_filled");
            config.starEmpty = LoadSprite("Nodes/star_empty");

            // Badges & Stamps
            config.badgeLevelNumber = LoadSprite("Nodes/badge_level_number");
            config.stampCheck = LoadSprite("Nodes/stamp_check");
            config.stampGold = LoadSprite("Nodes/stamp_gold");

            // Deco
            config.decoPiment = LoadSprite("Deco/deco_piment");
            config.decoPlantain = LoadSprite("Deco/deco_plantain");
            config.decoAttieke = LoadSprite("Deco/deco_attieke");
            config.decoLeaf = LoadSprite("Deco/deco_leaf");
            config.mamieMiniHappy = LoadSprite("Deco/mamie_mini_happy");

            // FX
            config.particleSpark = LoadSprite("FX/particle_spark");
            config.confettiCircle = LoadSprite("FX/confetti_circle");
            config.badgeNew = LoadSprite("FX/badge_new");
            config.progressRing = LoadSprite("FX/progress_ring");
            config.pathDot = LoadSprite("FX/path_dot");
            config.pathDotDone = LoadSprite("FX/path_dot_done");

            // NavBar
            config.navbarBg = LoadSprite("NavBar/navbar_bg");
            config.iconRecettes = LoadSprite("NavBar/icon_recettes");
            config.iconBoutique = LoadSprite("NavBar/icon_boutique");
            config.iconBonus = LoadSprite("NavBar/icon_bonus");
            config.iconEvents = LoadSprite("NavBar/icon_events");
            config.navIndicator = LoadSprite("NavBar/nav_indicator");
            config.navBadge = LoadSprite("NavBar/nav_badge");

            // Header
            config.headerBg = LoadSprite("Header/header_bg");
            config.iconCauris = LoadSprite("Header/icon_cauris");
            config.counterPillBg = LoadSprite("Header/counter_pill_bg");
            config.iconHeart = LoadSprite("Header/icon_heart");
            config.iconSettings = LoadSprite("Header/icon_settings");

            // Popup
            config.popupBg = LoadSprite("Popup/popup_bg");
            config.btnPlay = LoadSprite("Popup/btn_play");
            config.btnClose = LoadSprite("Popup/btn_close");
            config.backdrop = LoadSprite("Popup/backdrop");

            // Social
            config.btnShare = LoadSprite("Social/btn_share");
            config.shareCardBg = LoadSprite("Social/share_card_bg");
            config.avatarDefault = LoadSprite("Social/avatar_default");
        }

        private static Sprite LoadSprite(string relativePath)
        {
            string fullPath = ArtRoot + relativePath + ".png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(fullPath);
            if (sprite == null)
                Debug.LogWarning($"[MapThemeInstaller] Sprite not found: {fullPath}");
            return sprite;
        }
    }
}
