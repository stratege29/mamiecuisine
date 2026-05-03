using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Editor utility that automatically creates the MainMenu scene by:
    ///   1. Creating a fresh MainMenu.unity with Camera + MainMenuSceneController
    ///   2. Opening LevelPlay additively
    ///   3. Moving Canvas_Splash and Canvas_MainMenu into MainMenu scene
    ///   4. Wiring all references on MainMenuSceneController
    ///   5. Saving both scenes
    ///   6. Updating Build Settings
    ///
    /// Run via menu: Mamie Cuisine > Create MainMenu Scene
    /// </summary>
    public static class MainMenuSceneCreator
    {
        private const string MAIN_MENU_SCENE_PATH = "Assets/Scenes/MainMenu.unity";
        private const string LEVEL_PLAY_SCENE_PATH = "Assets/Scenes/LevelPlay.unity";
        private const string GAMEPLAY_SCENE_PATH = "Assets/Scenes/Gameplay.unity";

        [MenuItem("Mamie Cuisine/Create MainMenu Scene")]
        public static void CreateMainMenuScene()
        {
            if (!EditorUtility.DisplayDialog("Create MainMenu Scene",
                "This will:\n" +
                "• Create a new MainMenu.unity scene\n" +
                "• MOVE Canvas_Splash and Canvas_MainMenu from LevelPlay into it\n" +
                "• Wire all references automatically\n" +
                "• Save both scenes\n\n" +
                "Make sure LevelPlay has no unsaved changes.\n\nContinue?",
                "Yes, Create", "Cancel"))
            {
                return;
            }

            // Save current scene if dirty
            EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

            // ─────────────────────────────────────────────────────────────
            // Step 1: Create the MainMenu scene
            // ─────────────────────────────────────────────────────────────
            var mainMenuScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SceneManager.SetActiveScene(mainMenuScene);

            // Camera
            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            var cam = cameraGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.92f, 0.87f, 0.76f, 1f); // Warm beige
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cameraGo.AddComponent<AudioListener>();

            // Scene Controller
            var controllerGo = new GameObject("[MainMenuController]");
            var controller = controllerGo.AddComponent<MamieCuisine.Core.MainMenuSceneController>();

            // Save MainMenu scene first (so it has a path for move operations)
            EditorSceneManager.SaveScene(mainMenuScene, MAIN_MENU_SCENE_PATH);

            // ─────────────────────────────────────────────────────────────
            // Step 2: Open LevelPlay additively to extract objects
            // ─────────────────────────────────────────────────────────────
            // Support both old (LevelPlay) and new (Gameplay) names
            string sourceScenePath = AssetDatabase.LoadAssetAtPath<Object>(LEVEL_PLAY_SCENE_PATH) != null
                ? LEVEL_PLAY_SCENE_PATH
                : GAMEPLAY_SCENE_PATH;
            var levelPlayScene = EditorSceneManager.OpenScene(sourceScenePath, OpenSceneMode.Additive);

            // Find Canvas_Splash and MainMenu canvas in LevelPlay
            // Support multiple naming conventions
            GameObject splashGo = null;
            GameObject mainMenuGo = null;
            string[] splashNames = { "Canvas_Splash", "Splash_Canvas", "SplashScreen" };
            string[] menuNames = { "MainMenu_Canvas", "Canvas_MainMenu", "MainMenuCanvas" };

            foreach (var rootGo in levelPlayScene.GetRootGameObjects())
            {
                if (splashGo == null)
                {
                    foreach (var name in splashNames)
                    {
                        splashGo = FindInHierarchy(rootGo, name);
                        if (splashGo != null) break;
                    }
                }
                if (mainMenuGo == null)
                {
                    foreach (var name in menuNames)
                    {
                        mainMenuGo = FindInHierarchy(rootGo, name);
                        if (mainMenuGo != null) break;
                    }
                }

                if (splashGo != null && mainMenuGo != null)
                    break;
            }

            bool movedSplash = false;
            bool movedMenu = false;

            // ─────────────────────────────────────────────────────────────
            // Step 3: Move objects to MainMenu scene
            // ─────────────────────────────────────────────────────────────
            if (splashGo != null)
            {
                // Unparent if nested
                splashGo.transform.SetParent(null);
                SceneManager.MoveGameObjectToScene(splashGo, mainMenuScene);
                splashGo.SetActive(false); // Controller will activate it
                movedSplash = true;
                Debug.Log("[MainMenuSceneCreator] Moved Canvas_Splash to MainMenu scene.");
            }
            else
            {
                Debug.LogWarning("[MainMenuSceneCreator] Canvas_Splash not found in LevelPlay! Creating placeholder.");
                splashGo = CreatePlaceholder("Canvas_Splash", mainMenuScene);
            }

            if (mainMenuGo != null)
            {
                mainMenuGo.transform.SetParent(null);
                SceneManager.MoveGameObjectToScene(mainMenuGo, mainMenuScene);
                movedMenu = true;
                Debug.Log("[MainMenuSceneCreator] Moved Canvas_MainMenu to MainMenu scene.");
            }
            else
            {
                Debug.LogWarning("[MainMenuSceneCreator] Canvas_MainMenu not found in LevelPlay! Creating placeholder.");
                mainMenuGo = CreatePlaceholder("Canvas_MainMenu", mainMenuScene);
            }

            // ─────────────────────────────────────────────────────────────
            // Step 4: Wire references on MainMenuSceneController
            // ─────────────────────────────────────────────────────────────
            SceneManager.SetActiveScene(mainMenuScene);

            // Wire splash reference
            var so = new SerializedObject(controller);
            var splashProp = so.FindProperty("_splashScreenObject");
            if (splashProp != null && splashGo != null)
            {
                splashProp.objectReferenceValue = splashGo;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            // Wire SplashScreenUI callback target → [MainMenuController]
            if (splashGo != null)
            {
                var splashUI = splashGo.GetComponent<MamieCuisine.UI.SplashScreenUI>();
                if (splashUI != null)
                {
                    var splashSO = new SerializedObject(splashUI);
                    var callbackTargetProp = splashSO.FindProperty("_callbackTarget");
                    var callbackMsgProp = splashSO.FindProperty("_callbackMessage");

                    if (callbackTargetProp != null)
                        callbackTargetProp.objectReferenceValue = controllerGo;
                    if (callbackMsgProp != null)
                        callbackMsgProp.stringValue = "OnSplashComplete";

                    splashSO.ApplyModifiedPropertiesWithoutUndo();
                    Debug.Log("[MainMenuSceneCreator] Wired SplashScreenUI callback → [MainMenuController]");
                }
            }

            // ─────────────────────────────────────────────────────────────
            // Step 5: Save both scenes
            // ─────────────────────────────────────────────────────────────
            EditorSceneManager.SaveScene(mainMenuScene, MAIN_MENU_SCENE_PATH);

            if (movedSplash || movedMenu)
            {
                EditorSceneManager.SaveScene(levelPlayScene);
                Debug.Log("[MainMenuSceneCreator] Saved LevelPlay (objects removed).");
            }

            // Close LevelPlay (keep MainMenu open)
            EditorSceneManager.CloseScene(levelPlayScene, true);

            // ─────────────────────────────────────────────────────────────
            // Step 6: Update Build Settings
            // ─────────────────────────────────────────────────────────────
            AddToBuildSettings(MAIN_MENU_SCENE_PATH, 1);

            // ─────────────────────────────────────────────────────────────
            // Done
            // ─────────────────────────────────────────────────────────────
            string report = "MainMenu scene created successfully!\n\n";
            report += $"• Canvas_Splash: {(movedSplash ? "MOVED" : "NOT FOUND (placeholder created)")}\n";
            report += $"• Canvas_MainMenu: {(movedMenu ? "MOVED" : "NOT FOUND (placeholder created)")}\n";
            report += $"• SplashScreenUI callback: wired to [MainMenuController]\n";
            report += $"• Build Settings: MainMenu added at index 1\n\n";
            report += "Scene saved to: " + MAIN_MENU_SCENE_PATH;

            Debug.Log($"[MainMenuSceneCreator] {report}");
            EditorUtility.DisplayDialog("MainMenu Scene Created", report, "OK");
        }

        // ─────────────────────────────────────────────────────────────────
        // Helpers
        // ─────────────────────────────────────────────────────────────────

        /// <summary>
        /// Recursively searches for a GameObject by name in the hierarchy.
        /// Returns null if not found.
        /// </summary>
        private static GameObject FindInHierarchy(GameObject root, string name)
        {
            if (root.name == name)
                return root;

            for (int i = 0; i < root.transform.childCount; i++)
            {
                var result = FindInHierarchy(root.transform.GetChild(i).gameObject, name);
                if (result != null)
                    return result;
            }

            return null;
        }

        /// <summary>
        /// Creates a placeholder Canvas with a label indicating manual setup is needed.
        /// </summary>
        private static GameObject CreatePlaceholder(string name, Scene targetScene)
        {
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, targetScene);

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            go.AddComponent<CanvasScaler>();
            go.AddComponent<GraphicRaycaster>();

            var textGo = new GameObject("PlaceholderText");
            textGo.transform.SetParent(go.transform, false);
            var text = textGo.AddComponent<Text>();
            text.text = $"PLACEHOLDER: {name}\nManually replace with actual content.";
            text.alignment = TextAnchor.MiddleCenter;
            text.fontSize = 24;
            text.color = Color.red;
            var textRect = textGo.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            return go;
        }

        private static void AddToBuildSettings(string scenePath, int targetIndex)
        {
            var existing = EditorBuildSettings.scenes;

            // Check if already present
            foreach (var s in existing)
            {
                if (s.path == scenePath) return;
            }

            var list = new List<EditorBuildSettingsScene>(existing);
            var newEntry = new EditorBuildSettingsScene(scenePath, true);

            if (targetIndex >= list.Count)
                list.Add(newEntry);
            else
                list.Insert(targetIndex, newEntry);

            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
