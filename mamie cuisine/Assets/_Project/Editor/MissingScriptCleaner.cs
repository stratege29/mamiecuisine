using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace MamieCuisine.Editor
{
    public static class MissingScriptCleaner
    {
        [MenuItem("Mamie Cuisine/Clean Missing Scripts in Open Scene")]
        public static void CleanMissingScripts()
        {
            var scene = SceneManager.GetActiveScene();
            int totalRemoved = 0;

            foreach (var root in scene.GetRootGameObjects())
            {
                totalRemoved += CleanRecursive(root);
            }

            if (totalRemoved > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"[MissingScriptCleaner] Removed {totalRemoved} missing script components. Scene saved.");
            }
            else
            {
                Debug.Log("[MissingScriptCleaner] No missing scripts found.");
            }
        }

        private static int CleanRecursive(GameObject go)
        {
            int removed = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
            if (removed > 0)
                Debug.Log($"  Cleaned {removed} missing scripts from '{go.name}'");

            foreach (Transform child in go.transform)
            {
                removed += CleanRecursive(child.gameObject);
            }

            return removed;
        }
    }
}
