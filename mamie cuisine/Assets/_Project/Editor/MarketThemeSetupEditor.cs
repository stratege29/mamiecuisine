using UnityEngine;
using UnityEditor;
using MamieCuisine.UI;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Editor utility for setting up the Market Visual Theme system.
    /// Creates the ScriptableObject asset and adds the installer to the scene.
    /// </summary>
    public static class MarketThemeSetupEditor
    {
        private const string ThemeAssetPath = "Assets/_Project/ScriptableObjects/MarketVisualTheme.asset";
        private const string ThemeResourcePath = "Assets/_Project/Resources/MarketVisualTheme.asset";

        [MenuItem("Mamie Cuisine/Market Theme/Create Theme Asset", priority = 100)]
        public static void CreateThemeAsset()
        {
            // Check if already exists
            var existing = AssetDatabase.LoadAssetAtPath<MarketVisualTheme>(ThemeAssetPath);
            if (existing != null)
            {
                Debug.Log($"[MarketThemeSetup] Theme already exists at {ThemeAssetPath}");
                Selection.activeObject = existing;
                EditorGUIUtility.PingObject(existing);
                return;
            }

            var theme = ScriptableObject.CreateInstance<MarketVisualTheme>();
            AssetDatabase.CreateAsset(theme, ThemeAssetPath);
            AssetDatabase.SaveAssets();

            Selection.activeObject = theme;
            EditorGUIUtility.PingObject(theme);
            Debug.Log($"[MarketThemeSetup] Created MarketVisualTheme at {ThemeAssetPath}");
        }

        [MenuItem("Mamie Cuisine/Market Theme/Create Resources Copy (for runtime load)", priority = 101)]
        public static void CreateResourcesCopy()
        {
            // Ensure Resources folder exists
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Resources"))
                AssetDatabase.CreateFolder("Assets/_Project", "Resources");

            var source = AssetDatabase.LoadAssetAtPath<MarketVisualTheme>(ThemeAssetPath);
            if (source == null)
            {
                Debug.LogError($"[MarketThemeSetup] No theme found at {ThemeAssetPath}. Create one first.");
                return;
            }

            AssetDatabase.CopyAsset(ThemeAssetPath, ThemeResourcePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[MarketThemeSetup] Copied theme to {ThemeResourcePath} for Resources.Load()");
        }

        [MenuItem("Mamie Cuisine/Market Theme/Add Installer to Scene", priority = 200)]
        public static void AddInstallerToScene()
        {
            // Find the MarketHudUI canvas
            var marketHud = Object.FindFirstObjectByType<MarketHudUI>(FindObjectsInactive.Include);
            if (marketHud == null)
            {
                Debug.LogError("[MarketThemeSetup] No MarketHudUI found in scene. Open the LevelPlay scene first.");
                return;
            }

            // Check if installer already exists
            var existing = marketHud.GetComponentInChildren<MarketThemeInstaller>(true);
            if (existing == null)
                existing = Object.FindFirstObjectByType<MarketThemeInstaller>(FindObjectsInactive.Include);

            if (existing != null)
            {
                Debug.Log("[MarketThemeSetup] MarketThemeInstaller already exists in scene.");
                Selection.activeGameObject = existing.gameObject;
                return;
            }

            // Add to the same canvas as MarketHudUI
            Canvas canvas = marketHud.GetComponentInParent<Canvas>();
            Transform parent = canvas != null ? canvas.transform : marketHud.transform;

            var installerGO = new GameObject("MarketThemeInstaller");
            installerGO.transform.SetParent(parent, false);
            var installer = installerGO.AddComponent<MarketThemeInstaller>();

            // Try to auto-assign theme
            var theme = AssetDatabase.LoadAssetAtPath<MarketVisualTheme>(ThemeAssetPath);
            if (theme != null)
            {
                var themeField = typeof(MarketThemeInstaller).GetField("_theme",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (themeField != null)
                    themeField.SetValue(installer, theme);
            }

            Undo.RegisterCreatedObjectUndo(installerGO, "Add MarketThemeInstaller");
            Selection.activeGameObject = installerGO;
            EditorUtility.SetDirty(installerGO);

            Debug.Log("[MarketThemeSetup] Added MarketThemeInstaller to scene. Assign sprites in the MarketVisualTheme asset.");
        }

        [MenuItem("Mamie Cuisine/Market Theme/Setup Guide", priority = 300)]
        public static void ShowSetupGuide()
        {
            EditorUtility.DisplayDialog("Market Theme Setup Guide",
                "1. Menu > Mamie Cuisine > Market Theme > Create Theme Asset\n" +
                "2. Select the created MarketVisualTheme asset\n" +
                "3. Assign your sprites in the Inspector:\n" +
                "   - Background: market scene PNG\n" +
                "   - Awning: pagne fabric strip PNG\n" +
                "   - Header Pill: 9-slice dark pill PNG\n" +
                "   - Basket Panel: 9-slice wood panel PNG\n" +
                "   - Grid Frame: 9-slice wood frame PNG\n" +
                "   - Tile Card: rounded rectangle PNG\n" +
                "   - Booster BG: circle sprite PNG\n" +
                "   - Cauris/Pause icons\n" +
                "4. Menu > Mamie Cuisine > Market Theme > Add Installer to Scene\n" +
                "5. Play the scene!\n\n" +
                "All sprites are optional — the system uses fallback colors/shapes\n" +
                "when sprites are missing, so you can test incrementally.",
                "OK");
        }
    }
}
