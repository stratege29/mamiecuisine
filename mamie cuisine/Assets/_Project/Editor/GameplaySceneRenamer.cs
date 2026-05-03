using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Editor utility to finalize the multi-scene migration:
    ///   1. Renames LevelPlay.unity → Gameplay.unity
    ///   2. Deletes SampleScene.unity
    ///   3. Updates Build Settings to final order: Boot(0), MainMenu(1), Map(2), Gameplay(3)
    ///
    /// Run via menu: Mamie Cuisine > Finalize Scene Migration
    /// </summary>
    public static class GameplaySceneRenamer
    {
        private const string OLD_PATH = "Assets/Scenes/LevelPlay.unity";
        private const string NEW_PATH = "Assets/Scenes/Gameplay.unity";
        private const string SAMPLE_PATH = "Assets/Scenes/SampleScene.unity";

        [MenuItem("Mamie Cuisine/Finalize Scene Migration")]
        public static void FinalizeSceneMigration()
        {
            var report = new List<string>();

            // ─────────────────────────────────────────────────────────────
            // Step 1: Rename LevelPlay → Gameplay
            // ─────────────────────────────────────────────────────────────
            if (AssetDatabase.LoadAssetAtPath<Object>(OLD_PATH) != null)
            {
                string error = AssetDatabase.RenameAsset(OLD_PATH, "Gameplay");
                if (string.IsNullOrEmpty(error))
                {
                    report.Add("Renamed LevelPlay.unity → Gameplay.unity");
                    Debug.Log("[SceneMigration] Renamed LevelPlay.unity → Gameplay.unity");
                }
                else
                {
                    report.Add($"ERROR renaming LevelPlay: {error}");
                    Debug.LogError($"[SceneMigration] Failed to rename: {error}");
                }
            }
            else if (AssetDatabase.LoadAssetAtPath<Object>(NEW_PATH) != null)
            {
                report.Add("Gameplay.unity already exists (already renamed)");
            }
            else
            {
                report.Add("WARNING: LevelPlay.unity not found at expected path");
            }

            // ─────────────────────────────────────────────────────────────
            // Step 2: Delete SampleScene
            // ─────────────────────────────────────────────────────────────
            if (AssetDatabase.LoadAssetAtPath<Object>(SAMPLE_PATH) != null)
            {
                AssetDatabase.DeleteAsset(SAMPLE_PATH);
                report.Add("Deleted SampleScene.unity");
                Debug.Log("[SceneMigration] Deleted SampleScene.unity");
            }
            else
            {
                report.Add("SampleScene.unity not found (already deleted or missing)");
            }

            // ─────────────────────────────────────────────────────────────
            // Step 3: Delete prototype scenes
            // ─────────────────────────────────────────────────────────────
            string[] prototypes = {
                "Assets/Scenes/KitchenPrototype.unity",
                "Assets/Scenes/MarketPrototype.unity"
            };
            foreach (var proto in prototypes)
            {
                if (AssetDatabase.LoadAssetAtPath<Object>(proto) != null)
                {
                    AssetDatabase.DeleteAsset(proto);
                    report.Add($"Deleted {System.IO.Path.GetFileName(proto)}");
                }
            }

            // ─────────────────────────────────────────────────────────────
            // Step 4: Rebuild Build Settings in correct order
            // ─────────────────────────────────────────────────────────────
            var finalScenes = new List<EditorBuildSettingsScene>();

            string[] desiredOrder = {
                "Assets/Scenes/Boot.unity",
                "Assets/Scenes/MainMenu.unity",
                "Assets/Scenes/Map.unity",
                "Assets/Scenes/Gameplay.unity"
            };

            foreach (var path in desiredOrder)
            {
                if (AssetDatabase.LoadAssetAtPath<Object>(path) != null)
                {
                    finalScenes.Add(new EditorBuildSettingsScene(path, true));
                }
                else
                {
                    report.Add($"WARNING: {path} not found — skipped in Build Settings");
                }
            }

            EditorBuildSettings.scenes = finalScenes.ToArray();
            report.Add($"Build Settings updated: {finalScenes.Count} scenes");

            // ─────────────────────────────────────────────────────────────
            // Report
            // ─────────────────────────────────────────────────────────────
            string fullReport = "Scene Migration Finalized\n\n";
            foreach (var line in report)
                fullReport += $"• {line}\n";

            fullReport += "\nFinal Build Settings order:\n";
            for (int i = 0; i < finalScenes.Count; i++)
                fullReport += $"  [{i}] {finalScenes[i].path}\n";

            Debug.Log($"[SceneMigration] {fullReport}");
            EditorUtility.DisplayDialog("Scene Migration Complete", fullReport, "OK");

            AssetDatabase.Refresh();
        }
    }
}
