using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Editor utility that automatically creates the Map scene by:
    ///   1. Creating a fresh Map.unity with Camera + MapSceneController
    ///   2. Opening LevelPlay additively
    ///   3. Moving CoteIvoireMap_Canvas (and related map objects) into Map scene
    ///   4. Wiring references on MapSceneController
    ///   5. Saving both scenes
    ///   6. Updating Build Settings
    ///
    /// Run via menu: Mamie Cuisine > Create Map Scene
    /// </summary>
    public static class MapSceneCreator
    {
        private const string MAP_SCENE_PATH = "Assets/Scenes/Map.unity";
        private const string LEVEL_PLAY_SCENE_PATH = "Assets/Scenes/LevelPlay.unity";
        private const string GAMEPLAY_SCENE_PATH = "Assets/Scenes/Gameplay.unity";

        // GameObjects to extract from LevelPlay into Map scene.
        // These are root-level or near-root Canvas names related to the map.
        private static readonly string[] MAP_OBJECT_NAMES =
        {
            "CoteIvoireMap_Canvas",
            "Canvas_Map",
            "MapAudioController",
            "LevelInfoPopup_Canvas",
            "Settings_Canvas",
            "CahierRecettes_Canvas",
            "Canvas_RecipeBook",
            "Shop_Canvas",
            "DailyReward_Canvas",
            "Events_Canvas",
        };

        [MenuItem("Mamie Cuisine/Create Map Scene")]
        public static void CreateMapScene()
        {
            if (!EditorUtility.DisplayDialog("Create Map Scene",
                "This will:\n" +
                "• Create a new Map.unity scene\n" +
                "• MOVE CoteIvoireMap_Canvas and related objects from LevelPlay\n" +
                "• Wire MapSceneController references\n" +
                "• Save both scenes\n\n" +
                "Make sure LevelPlay has no unsaved changes.\n\nContinue?",
                "Yes, Create", "Cancel"))
            {
                return;
            }

            EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

            // ─────────────────────────────────────────────────────────────
            // Step 1: Create the Map scene
            // ─────────────────────────────────────────────────────────────
            var mapScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SceneManager.SetActiveScene(mapScene);

            // Camera
            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            var cam = cameraGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.95f, 0.91f, 0.82f, 1f); // Warm parchment
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cameraGo.AddComponent<AudioListener>();

            // Scene Controller
            var controllerGo = new GameObject("[MapController]");
            var controller = controllerGo.AddComponent<MamieCuisine.Core.MapSceneController>();

            // Save Map scene (so it has a path)
            EditorSceneManager.SaveScene(mapScene, MAP_SCENE_PATH);

            // ─────────────────────────────────────────────────────────────
            // Step 2: Open LevelPlay additively
            // ─────────────────────────────────────────────────────────────
            // Support both old (LevelPlay) and new (Gameplay) names
            string sourceScenePath = AssetDatabase.LoadAssetAtPath<Object>(LEVEL_PLAY_SCENE_PATH) != null
                ? LEVEL_PLAY_SCENE_PATH
                : GAMEPLAY_SCENE_PATH;
            var levelPlayScene = EditorSceneManager.OpenScene(sourceScenePath, OpenSceneMode.Additive);

            // ─────────────────────────────────────────────────────────────
            // Step 3: Find and move map-related objects
            // ─────────────────────────────────────────────────────────────
            var movedObjects = new List<string>();
            var notFound = new List<string>();

            foreach (var rootGo in levelPlayScene.GetRootGameObjects())
            {
                TryMoveByNames(rootGo, mapScene, movedObjects, MAP_OBJECT_NAMES);
            }

            // Second pass: search inside hierarchy (some may be nested)
            if (movedObjects.Count == 0)
            {
                foreach (var rootGo in levelPlayScene.GetRootGameObjects())
                {
                    foreach (string name in MAP_OBJECT_NAMES)
                    {
                        var found = FindInHierarchy(rootGo, name);
                        if (found != null && found.scene == levelPlayScene)
                        {
                            found.transform.SetParent(null);
                            SceneManager.MoveGameObjectToScene(found, mapScene);
                            movedObjects.Add(name);
                            Debug.Log($"[MapSceneCreator] Moved (nested) '{name}' to Map scene.");
                        }
                    }
                }
            }

            // Report what wasn't found
            foreach (string name in MAP_OBJECT_NAMES)
            {
                if (!movedObjects.Contains(name))
                    notFound.Add(name);
            }

            // ─────────────────────────────────────────────────────────────
            // Step 4: Wire MapSceneController references via SerializedObject
            // ─────────────────────────────────────────────────────────────
            SceneManager.SetActiveScene(mapScene);

            var so = new SerializedObject(controller);
            so.ApplyModifiedPropertiesWithoutUndo();

            // ─────────────────────────────────────────────────────────────
            // Step 5: Save both scenes
            // ─────────────────────────────────────────────────────────────
            EditorSceneManager.SaveScene(mapScene, MAP_SCENE_PATH);

            if (movedObjects.Count > 0)
            {
                EditorSceneManager.SaveScene(levelPlayScene);
                Debug.Log("[MapSceneCreator] Saved LevelPlay (map objects removed).");
            }

            EditorSceneManager.CloseScene(levelPlayScene, true);

            // ─────────────────────────────────────────────────────────────
            // Step 6: Update Build Settings
            // ─────────────────────────────────────────────────────────────
            AddToBuildSettings(MAP_SCENE_PATH, 2); // Boot=0, MainMenu=1, Map=2

            // ─────────────────────────────────────────────────────────────
            // Report
            // ─────────────────────────────────────────────────────────────
            string report = "Map scene created successfully!\n\n";
            report += "Objects moved:\n";
            foreach (var name in movedObjects)
                report += $"  • {name}\n";

            if (notFound.Count > 0)
            {
                report += "\nNot found (may not exist or have different names):\n";
                foreach (var name in notFound)
                    report += $"  • {name}\n";
            }

            report += $"\n• Build Settings: Map added at index 2\n";
            report += $"• Scene saved to: {MAP_SCENE_PATH}\n\n";
            report += "IMPORTANT: After this, rename LevelPlay.unity to Gameplay.unity\n";
            report += "and update Build Settings accordingly (index 3).";

            Debug.Log($"[MapSceneCreator] {report}");
            EditorUtility.DisplayDialog("Map Scene Created", report, "OK");
        }

        // ─────────────────────────────────────────────────────────────────
        // Helpers
        // ─────────────────────────────────────────────────────────────────

        private static void TryMoveByNames(GameObject rootGo, Scene targetScene,
            List<string> movedList, string[] names)
        {
            foreach (string name in names)
            {
                if (rootGo.name == name && !movedList.Contains(name))
                {
                    rootGo.transform.SetParent(null);
                    SceneManager.MoveGameObjectToScene(rootGo, targetScene);
                    movedList.Add(name);
                    Debug.Log($"[MapSceneCreator] Moved '{name}' to Map scene.");
                    return; // rootGo is now in another scene, stop checking names for it
                }
            }
        }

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

        private static void AddToBuildSettings(string scenePath, int targetIndex)
        {
            var existing = EditorBuildSettings.scenes;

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
