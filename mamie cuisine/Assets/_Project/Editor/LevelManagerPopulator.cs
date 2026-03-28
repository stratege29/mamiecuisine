using UnityEngine;
using UnityEditor;
using System.Linq;
using MamieCuisine.Core;
using MamieCuisine.Data;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Editor tool to auto-populate the LevelManager._allLevels array
    /// with ALL SO_LevelConfig assets in the project, sorted by levelNumber.
    /// </summary>
    public static class LevelManagerPopulator
    {
        [MenuItem("Mamie Cuisine/Populate LevelManager Levels")]
        public static void PopulateLevels()
        {
            if (Application.isPlaying)
            {
                Debug.LogError("[LevelManagerPopulator] Stop Play Mode first, then run this tool.");
                return;
            }

            // Find the LevelManager in the current scene
            var levelManager = Object.FindFirstObjectByType<LevelManager>();
            if (levelManager == null)
            {
                Debug.LogError("[LevelManagerPopulator] No LevelManager found in the current scene.");
                return;
            }

            // Find ALL SO_LevelConfig assets in the project
            var guids = AssetDatabase.FindAssets("t:SO_LevelConfig");
            var configs = guids
                .Select(guid => AssetDatabase.LoadAssetAtPath<SO_LevelConfig>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(c => c != null)
                .OrderBy(c => c.levelNumber)
                .ToArray();

            // Remove duplicates (keep the numbered ones, not the named duplicates)
            var unique = configs
                .GroupBy(c => c.levelNumber)
                .Select(g =>
                {
                    if (g.Count() > 1)
                    {
                        // Prefer the numbered variant (Level_001) over the named one (Level_01_Alloco)
                        var numbered = g.FirstOrDefault(c => !c.name.Contains("_") || c.name.Count(ch => ch == '_') == 1);
                        if (numbered != null)
                        {
                            Debug.LogWarning($"[LevelManagerPopulator] Duplicate levelNumber {g.Key}: keeping '{numbered.name}', skipping: {string.Join(", ", g.Where(c => c != numbered).Select(c => c.name))}");
                            return numbered;
                        }
                    }
                    return g.First();
                })
                .OrderBy(c => c.levelNumber)
                .ToArray();

            // Assign to the serialized field via SerializedObject for proper Undo/dirty
            var so = new SerializedObject(levelManager);
            var prop = so.FindProperty("_allLevels");
            prop.arraySize = unique.Length;
            for (int i = 0; i < unique.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = unique[i];
            }
            so.ApplyModifiedProperties();

            // Mark scene dirty
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(levelManager.gameObject.scene);

            Debug.Log($"[LevelManagerPopulator] Assigned {unique.Length} level configs to LevelManager._allLevels (levels {unique.First().levelNumber}-{unique.Last().levelNumber}).");

            // Log any gaps
            for (int i = 0; i < unique.Length - 1; i++)
            {
                int expected = unique[i].levelNumber + 1;
                int actual = unique[i + 1].levelNumber;
                if (actual != expected)
                {
                    Debug.LogWarning($"[LevelManagerPopulator] Gap detected: level {unique[i].levelNumber} → {unique[i + 1].levelNumber} (missing {expected}-{actual - 1})");
                }
            }
        }
    }
}
