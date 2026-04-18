using UnityEngine;
using UnityEditor;
using MamieCuisine.UI;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// One-click setup: imports sprites, configures 9-slice borders,
    /// creates the MarketVisualTheme SO, and wires everything.
    /// Menu: Mamie Cuisine > Market Theme > Auto-Setup All
    /// </summary>
    public static class MarketThemeAutoSetup
    {
        private const string ArtFolder = "Assets/_Project/Art/UI/MarketTheme";
        private const string ThemeAssetPath = "Assets/_Project/ScriptableObjects/MarketVisualTheme.asset";

        private struct SpriteEntry
        {
            public string FileName;
            public string ThemeField;
            public TextureImporterType ImportType;
            public Vector4 Border; // 9-slice: left, bottom, right, top
            public int MaxSize;
            public SpriteMeshType MeshType;
        }

        private static readonly SpriteEntry[] Entries = new SpriteEntry[]
        {
            new SpriteEntry
            {
                FileName = "Awning_Pagne.png",
                ThemeField = "awningSprite",
                ImportType = TextureImporterType.Sprite,
                Border = Vector4.zero, // not 9-slice
                MaxSize = 1024,
                MeshType = SpriteMeshType.FullRect
            },
            new SpriteEntry
            {
                FileName = "HeaderPill_Dark.png",
                ThemeField = "headerPillSprite",
                ImportType = TextureImporterType.Sprite,
                Border = new Vector4(40, 40, 40, 40), // 9-slice
                MaxSize = 256,
                MeshType = SpriteMeshType.FullRect
            },
            new SpriteEntry
            {
                FileName = "BasketPanel_Wood.png",
                ThemeField = "basketPanelSprite",
                ImportType = TextureImporterType.Sprite,
                Border = new Vector4(60, 50, 60, 50), // 9-slice with rope border
                MaxSize = 512,
                MeshType = SpriteMeshType.FullRect
            },
            new SpriteEntry
            {
                FileName = "GridFrame_Wood.png",
                ThemeField = "gridFrameSprite",
                ImportType = TextureImporterType.Sprite,
                Border = new Vector4(40, 40, 40, 40), // 9-slice
                MaxSize = 512,
                MeshType = SpriteMeshType.FullRect
            },
            new SpriteEntry
            {
                FileName = "Icon_Cauris_Gold.png",
                ThemeField = "caurisIconSprite",
                ImportType = TextureImporterType.Sprite,
                Border = Vector4.zero,
                MaxSize = 256,
                MeshType = SpriteMeshType.FullRect
            },
            new SpriteEntry
            {
                FileName = "TileCard_Cream.png",
                ThemeField = "tileCardSprite",
                ImportType = TextureImporterType.Sprite,
                Border = new Vector4(30, 30, 30, 30), // 9-slice rounded corners
                MaxSize = 256,
                MeshType = SpriteMeshType.FullRect
            },
        };

        [MenuItem("Mamie Cuisine/Market Theme/Auto-Setup All", priority = 50)]
        public static void RunAutoSetup()
        {
            // Step 1: Configure sprite imports
            int configured = ConfigureSpriteImports();

            // Step 2: Create or find the theme asset
            var theme = GetOrCreateTheme();

            // Step 3: Wire sprites into the theme
            WireSpritesToTheme(theme);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeObject = theme;
            EditorGUIUtility.PingObject(theme);

            EditorUtility.DisplayDialog("Market Theme Auto-Setup",
                $"Done!\n\n" +
                $"- {configured} sprites configured\n" +
                $"- Theme asset at: {ThemeAssetPath}\n\n" +
                $"Next steps:\n" +
                $"1. Open LevelPlay scene\n" +
                $"2. Menu > Mamie Cuisine > Market Theme > Add Installer to Scene\n" +
                $"3. Play!",
                "OK");
        }

        private static int ConfigureSpriteImports()
        {
            int count = 0;
            foreach (var entry in Entries)
            {
                string path = $"{ArtFolder}/{entry.FileName}";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                {
                    Debug.LogWarning($"[MarketThemeAutoSetup] Sprite not found: {path}");
                    continue;
                }

                bool changed = false;

                if (importer.textureType != entry.ImportType)
                {
                    importer.textureType = entry.ImportType;
                    changed = true;
                }

                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    changed = true;
                }

                if (entry.Border != Vector4.zero && importer.spriteBorder != entry.Border)
                {
                    importer.spriteBorder = entry.Border;
                    changed = true;
                }

                // Set max texture size
                var settings = importer.GetDefaultPlatformTextureSettings();
                if (settings.maxTextureSize != entry.MaxSize)
                {
                    settings.maxTextureSize = entry.MaxSize;
                    importer.SetPlatformTextureSettings(settings);
                    changed = true;
                }

                // Ensure transparency
                if (importer.alphaIsTransparency != true)
                {
                    importer.alphaIsTransparency = true;
                    changed = true;
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                    count++;
                    Debug.Log($"[MarketThemeAutoSetup] Configured: {entry.FileName} (border={entry.Border})");
                }
                else
                {
                    count++;
                }
            }
            return count;
        }

        private static MarketVisualTheme GetOrCreateTheme()
        {
            var existing = AssetDatabase.LoadAssetAtPath<MarketVisualTheme>(ThemeAssetPath);
            if (existing != null) return existing;

            var theme = ScriptableObject.CreateInstance<MarketVisualTheme>();
            AssetDatabase.CreateAsset(theme, ThemeAssetPath);
            Debug.Log($"[MarketThemeAutoSetup] Created theme at {ThemeAssetPath}");
            return theme;
        }

        private static void WireSpritesToTheme(MarketVisualTheme theme)
        {
            var so = new SerializedObject(theme);

            foreach (var entry in Entries)
            {
                string path = $"{ArtFolder}/{entry.FileName}";
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null)
                {
                    Debug.LogWarning($"[MarketThemeAutoSetup] Could not load sprite: {path}");
                    continue;
                }

                var prop = so.FindProperty(entry.ThemeField);
                if (prop != null)
                {
                    prop.objectReferenceValue = sprite;
                    Debug.Log($"[MarketThemeAutoSetup] Wired {entry.FileName} -> {entry.ThemeField}");
                }
                else
                {
                    Debug.LogWarning($"[MarketThemeAutoSetup] Field not found on theme: {entry.ThemeField}");
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(theme);
        }

        [MenuItem("Mamie Cuisine/Market Theme/Wire Grid Frame to Scene", priority = 60)]
        public static void WireGridFrameToScene()
        {
            var theme = AssetDatabase.LoadAssetAtPath<MarketVisualTheme>(ThemeAssetPath);
            if (theme == null)
            {
                Debug.LogError("[MarketThemeAutoSetup] Run Auto-Setup All first to create the theme.");
                return;
            }

            // Find all GridControllers in the current scene (including inactive objects)
            var gridControllers = Object.FindObjectsByType<MamieCuisine.Gameplay.GridController>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (gridControllers.Length == 0)
            {
                Debug.LogError("[MarketThemeAutoSetup] No GridController found in scene. " +
                    "Open LevelPlay scene and run 'Mamie Cuisine > Setup LevelPlay Scene (Fresh)' first, " +
                    "then re-run this command.");
                return;
            }

            int wired = 0;
            foreach (var gc in gridControllers)
            {
                var so = new SerializedObject(gc);

                // Wire grid frame sprite
                var frameProp = so.FindProperty("_gridFrameSprite");
                if (frameProp != null && theme.gridFrameSprite != null)
                    frameProp.objectReferenceValue = theme.gridFrameSprite;

                // Wire grid board color
                var boardColorProp = so.FindProperty("_gridBoardColor");
                if (boardColorProp != null)
                    boardColorProp.colorValue = theme.gridBoardColor;

                // Wire grid frame color (white to show texture)
                var frameColorProp = so.FindProperty("_gridFrameColor");
                if (frameColorProp != null)
                    frameColorProp.colorValue = Color.white;

                // Wire frame padding
                var paddingProp = so.FindProperty("_gridFramePadding");
                if (paddingProp != null)
                    paddingProp.floatValue = 0.4f;

                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(gc);
                wired++;
            }

            // Also wire BasketUI background sprite
            var basketBgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                $"{ArtFolder}/BasketPanel_Wood.png");
            var basketUIs = Object.FindObjectsByType<MamieCuisine.UI.BasketUI>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            int basketWired = 0;
            foreach (var bu in basketUIs)
            {
                var bso = new SerializedObject(bu);
                var bgProp = bso.FindProperty("_panelBgSprite");
                if (bgProp != null && basketBgSprite != null)
                {
                    bgProp.objectReferenceValue = basketBgSprite;
                    bso.ApplyModifiedProperties();
                    EditorUtility.SetDirty(bu);
                    basketWired++;
                }
            }

            Debug.Log($"[MarketThemeAutoSetup] Wired: {wired} GridController(s), {basketWired} BasketUI(s).");
            EditorUtility.DisplayDialog("Market Theme Wired",
                $"Wired:\n- {wired} GridController(s) with grid frame\n- {basketWired} BasketUI(s) with wood panel\n\nSave scene (Ctrl+S) then Play!",
                "OK");
        }
    }
}
