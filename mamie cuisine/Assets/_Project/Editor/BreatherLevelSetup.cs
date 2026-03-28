using UnityEngine;
using UnityEditor;
using MamieCuisine.Data;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Editor tool to configure "breather" levels — easier levels placed every 5-6 levels
    /// to give players a moment of power before the next difficulty ramp.
    ///
    /// Menu: Mamie Cuisine > Balance > Setup Breather Levels
    /// </summary>
    public static class BreatherLevelSetup
    {
        // Breather levels (1-indexed)
        private static readonly int[] BREATHER_LEVELS = { 5, 11, 17, 23, 30, 37, 44 };

        [MenuItem("Mamie Cuisine/Balance/Setup Breather Levels")]
        public static void SetupBreatherLevels()
        {
            // Find all SO_LevelConfig assets
            string[] guids = AssetDatabase.FindAssets("t:SO_LevelConfig");
            int configured = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var config = AssetDatabase.LoadAssetAtPath<SO_LevelConfig>(path);
                if (config == null) continue;

                bool isBreather = false;
                foreach (int level in BREATHER_LEVELS)
                {
                    if (config.levelNumber == level)
                    {
                        isBreather = true;
                        break;
                    }
                }

                if (!isBreather) continue;

                Undo.RecordObject(config, "Setup Breather Level");

                // Breather adjustments:
                // - Fewer target dishes (-1 from default, minimum 3)
                config.targetDishes = Mathf.Max(3, config.targetDishes - 1);

                // - Lower fire decay (easier)
                config.fireDecayMultiplier = Mathf.Min(config.fireDecayMultiplier, 1.0f);

                // - Higher fire start (more forgiving)
                config.fireStartValue = Mathf.Max(config.fireStartValue, 60f);

                // - More market moves (+5)
                config.marketMoves = config.marketMoves > 0
                    ? config.marketMoves + 5
                    : 35; // generous default

                // - No caisses on breather levels
                config.marketCaisseCount = 0;

                // - No parasites on breather levels
                config.marketParasiteCount = 0;

                // - Fewer fillers (only easy ones: Charbon + Eau + Ustensile)
                config.activeFillerNames = new string[] { "Charbon", "Eau", "Ustensile" };

                EditorUtility.SetDirty(config);
                configured++;

                Debug.Log($"[BreatherLevelSetup] Configured Level {config.levelNumber} as breather: " +
                    $"dishes={config.targetDishes}, decay={config.fireDecayMultiplier}, " +
                    $"moves={config.marketMoves}, caisses=0, fillers=3");
            }

            AssetDatabase.SaveAssets();

            if (configured > 0)
                Debug.Log($"[BreatherLevelSetup] Done! Configured {configured} breather levels.");
            else
                Debug.LogWarning("[BreatherLevelSetup] No matching level configs found. " +
                    "Ensure SO_LevelConfig assets exist with levelNumber matching: " +
                    string.Join(", ", BREATHER_LEVELS));
        }
    }
}
