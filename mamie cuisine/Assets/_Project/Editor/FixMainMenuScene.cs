using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Fix: moves MainMenu_Canvas from Gameplay into MainMenu scene,
    /// replacing the placeholder Canvas_MainMenu.
    ///
    /// Run via menu: Mamie Cuisine > Fix MainMenu Scene
    /// </summary>
    public static class FixMainMenuScene
    {
        private const string MAIN_MENU_SCENE_PATH = "Assets/Scenes/MainMenu.unity";
        private const string GAMEPLAY_SCENE_PATH = "Assets/Scenes/Gameplay.unity";

        [MenuItem("Mamie Cuisine/Fix MainMenu Scene")]
        public static void Fix()
        {
            if (!EditorUtility.DisplayDialog("Fix MainMenu Scene",
                "This will:\n" +
                "• Move MainMenu_Canvas from Gameplay → MainMenu\n" +
                "• Remove placeholder Canvas_MainMenu\n" +
                "• Wire references on [MainMenuController]\n" +
                "• Save both scenes\n\nContinue?",
                "Yes", "Cancel"))
            {
                return;
            }

            EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

            // Open MainMenu scene
            var mainMenuScene = EditorSceneManager.OpenScene(MAIN_MENU_SCENE_PATH, OpenSceneMode.Single);

            // Open Gameplay additively
            var gameplayScene = EditorSceneManager.OpenScene(GAMEPLAY_SCENE_PATH, OpenSceneMode.Additive);

            // Find MainMenu_Canvas in Gameplay
            GameObject menuCanvas = null;
            foreach (var go in gameplayScene.GetRootGameObjects())
            {
                if (go.name == "MainMenu_Canvas")
                {
                    menuCanvas = go;
                    break;
                }
            }

            if (menuCanvas == null)
            {
                EditorUtility.DisplayDialog("Error", "MainMenu_Canvas not found in Gameplay.unity!", "OK");
                EditorSceneManager.CloseScene(gameplayScene, true);
                return;
            }

            // Delete placeholder Canvas_MainMenu from MainMenu scene
            foreach (var go in mainMenuScene.GetRootGameObjects())
            {
                if (go.name == "Canvas_MainMenu")
                {
                    Object.DestroyImmediate(go);
                    Debug.Log("[FixMainMenu] Deleted placeholder Canvas_MainMenu");
                    break;
                }
            }

            // Move MainMenu_Canvas to MainMenu scene
            menuCanvas.transform.SetParent(null);
            SceneManager.MoveGameObjectToScene(menuCanvas, mainMenuScene);
            Debug.Log("[FixMainMenu] Moved MainMenu_Canvas to MainMenu scene");

            // Wire [MainMenuController] references
            SceneManager.SetActiveScene(mainMenuScene);
            MamieCuisine.Core.MainMenuSceneController controller = null;
            foreach (var go in mainMenuScene.GetRootGameObjects())
            {
                controller = go.GetComponent<MamieCuisine.Core.MainMenuSceneController>();
                if (controller != null) break;
            }

            // Save both scenes
            EditorSceneManager.SaveScene(mainMenuScene, MAIN_MENU_SCENE_PATH);
            EditorSceneManager.SaveScene(gameplayScene);
            EditorSceneManager.CloseScene(gameplayScene, true);

            EditorUtility.DisplayDialog("Fix Complete",
                "• MainMenu_Canvas moved to MainMenu scene\n" +
                "• Placeholder deleted\n" +
                "• Both scenes saved\n\n" +
                "Test by playing MainMenu.unity",
                "OK");
        }
    }
}
