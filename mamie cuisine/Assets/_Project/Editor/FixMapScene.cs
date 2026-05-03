using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Deactivates all sub-screen canvases in Map.unity that should only be
    /// visible when explicitly opened via button clicks (Recettes, Shop, etc.).
    /// Also ensures CoteIvoireMap_Canvas is active and has the right sorting.
    ///
    /// Run via menu: Mamie Cuisine > Fix Map Scene
    /// </summary>
    public static class FixMapScene
    {
        // Sub-screens that must start INACTIVE (SetActive false + Canvas disabled)
        private static readonly string[] INACTIVE_CANVASES =
        {
            "CahierRecettes_Canvas",
            "Canvas_RecipeBook",
            "Settings_Canvas",
            "Shop_Canvas",
            "DailyReward_Canvas",
            "Events_Canvas",
            "LevelInfoPopup_Canvas",
        };

        [MenuItem("Mamie Cuisine/Fix Map Scene")]
        public static void Fix()
        {
            EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

            var mapScene = EditorSceneManager.OpenScene("Assets/Scenes/Map.unity", OpenSceneMode.Single);

            int deactivated = 0;

            foreach (var rootGo in mapScene.GetRootGameObjects())
            {
                // Deactivate sub-screen canvases
                foreach (string name in INACTIVE_CANVASES)
                {
                    var found = FindInHierarchy(rootGo, name);
                    if (found != null && found.activeSelf)
                    {
                        found.SetActive(false);
                        deactivated++;
                        Debug.Log($"[FixMapScene] Deactivated '{name}'");
                    }
                }

                // Ensure CoteIvoireMap_Canvas is active
                if (rootGo.name == "CoteIvoireMap_Canvas")
                {
                    if (!rootGo.activeSelf)
                    {
                        rootGo.SetActive(true);
                        Debug.Log("[FixMapScene] Activated CoteIvoireMap_Canvas");
                    }

                    // Ensure sorting order is appropriate
                    var canvas = rootGo.GetComponent<Canvas>();
                    if (canvas != null && canvas.sortingOrder < 10)
                    {
                        canvas.sortingOrder = 10;
                        Debug.Log("[FixMapScene] Set CoteIvoireMap_Canvas sortingOrder to 10");
                    }
                }
            }

            EditorSceneManager.SaveScene(mapScene);

            EditorUtility.DisplayDialog("Map Scene Fixed",
                $"• Deactivated {deactivated} sub-screen canvases\n" +
                "• CoteIvoireMap_Canvas ensured active\n\n" +
                "Scene saved.",
                "OK");
        }

        private static GameObject FindInHierarchy(GameObject root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.transform.childCount; i++)
            {
                var result = FindInHierarchy(root.transform.GetChild(i).gameObject, name);
                if (result != null) return result;
            }
            return null;
        }
    }
}
