using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Deletes all MidGamePowerUpPopup instances from the scene so they get
    /// recreated fresh by MidGamePopupFactory at runtime.
    ///
    /// Run via menu: Mamie Cuisine > Delete MidGame Popups (will auto-recreate)
    /// </summary>
    public static class FixDeleteMidGamePopups
    {
        [MenuItem("Mamie Cuisine/Delete MidGame Popups (will auto-recreate)")]
        public static void DeleteAll()
        {
            int count = 0;
            var allTransforms = Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);

            foreach (var t in allTransforms)
            {
                if (t.name == "MidGamePowerUpPopup")
                {
                    Object.DestroyImmediate(t.gameObject);
                    count++;
                }
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            Debug.Log($"[FixDeleteMidGamePopups] Deleted {count} MidGamePowerUpPopup instances.");
            EditorUtility.DisplayDialog("Done",
                $"Deleted {count} MidGamePowerUpPopup instances.\n\n" +
                "They will be auto-created by MidGamePopupFactory at runtime.\n\n" +
                "Save the scene (Ctrl+S).",
                "OK");
        }
    }
}
