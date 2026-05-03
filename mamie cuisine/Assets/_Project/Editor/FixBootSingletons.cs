using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Adds singleton GameObjects ([GameManager], [SceneLoader], [LevelManager])
    /// directly into Boot.unity so they are created from the scene with inspector data,
    /// instead of being auto-created empty by the Singleton base class.
    ///
    /// Specifically, [LevelManager] needs its _allLevels array populated.
    ///
    /// Run via menu: Mamie Cuisine > Fix Boot Singletons
    /// </summary>
    public static class FixBootSingletons
    {
        [MenuItem("Mamie Cuisine/Fix Boot Singletons")]
        public static void Fix()
        {
            EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

            var bootScene = EditorSceneManager.OpenScene("Assets/Scenes/Boot.unity", OpenSceneMode.Single);

            // Check if singletons already exist in scene
            bool hasGM = false, hasSL = false, hasLM = false;
            foreach (var go in bootScene.GetRootGameObjects())
            {
                if (go.GetComponent<MamieCuisine.Core.GameManager>() != null) hasGM = true;
                if (go.GetComponent<MamieCuisine.Core.SceneLoader>() != null) hasSL = true;
                if (go.GetComponent<MamieCuisine.Core.LevelManager>() != null) hasLM = true;
            }

            // Create GameManager
            if (!hasGM)
            {
                var go = new GameObject("[GameManager]");
                go.AddComponent<MamieCuisine.Core.GameManager>();
                Debug.Log("[FixBootSingletons] Created [GameManager]");
            }

            // Create SceneLoader
            if (!hasSL)
            {
                var go = new GameObject("[SceneLoader]");
                go.AddComponent<MamieCuisine.Core.SceneLoader>();
                Debug.Log("[FixBootSingletons] Created [SceneLoader]");
            }

            // Create LevelManager with all level configs
            if (!hasLM)
            {
                var go = new GameObject("[LevelManager]");
                var lm = go.AddComponent<MamieCuisine.Core.LevelManager>();

                // Find all SO_LevelConfig assets in the project
                var guids = AssetDatabase.FindAssets("t:SO_LevelConfig");
                var configs = guids
                    .Select(g => AssetDatabase.LoadAssetAtPath<MamieCuisine.Data.SO_LevelConfig>(
                        AssetDatabase.GUIDToAssetPath(g)))
                    .Where(c => c != null)
                    .OrderBy(c => c.levelNumber)
                    .ToArray();

                // Wire via SerializedObject
                var so = new SerializedObject(lm);
                var prop = so.FindProperty("_allLevels");
                prop.arraySize = configs.Length;
                for (int i = 0; i < configs.Length; i++)
                {
                    prop.GetArrayElementAtIndex(i).objectReferenceValue = configs[i];
                }
                so.ApplyModifiedPropertiesWithoutUndo();

                Debug.Log($"[FixBootSingletons] Created [LevelManager] with {configs.Length} level configs");
            }
            else
            {
                // LevelManager exists but might need levels wired
                MamieCuisine.Core.LevelManager lm = null;
                foreach (var go in bootScene.GetRootGameObjects())
                {
                    lm = go.GetComponent<MamieCuisine.Core.LevelManager>();
                    if (lm != null) break;
                }

                if (lm != null)
                {
                    var so = new SerializedObject(lm);
                    var prop = so.FindProperty("_allLevels");
                    if (prop.arraySize == 0)
                    {
                        var guids = AssetDatabase.FindAssets("t:SO_LevelConfig");
                        var configs = guids
                            .Select(g => AssetDatabase.LoadAssetAtPath<MamieCuisine.Data.SO_LevelConfig>(
                                AssetDatabase.GUIDToAssetPath(g)))
                            .Where(c => c != null)
                            .OrderBy(c => c.levelNumber)
                            .ToArray();

                        prop.arraySize = configs.Length;
                        for (int i = 0; i < configs.Length; i++)
                        {
                            prop.GetArrayElementAtIndex(i).objectReferenceValue = configs[i];
                        }
                        so.ApplyModifiedPropertiesWithoutUndo();
                        Debug.Log($"[FixBootSingletons] Wired {configs.Length} level configs to existing LevelManager");
                    }
                }
            }

            EditorSceneManager.SaveScene(bootScene);

            EditorUtility.DisplayDialog("Boot Singletons Fixed",
                $"Singletons added to Boot.unity:\n" +
                $"• [GameManager]: {(hasGM ? "already existed" : "created")}\n" +
                $"• [SceneLoader]: {(hasSL ? "already existed" : "created")}\n" +
                $"• [LevelManager]: wired with level configs\n\n" +
                "They will now initialize from the scene with inspector data\n" +
                "instead of being auto-created empty.",
                "OK");
        }
    }
}
