using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Editor utility to create the Boot scene with the correct setup.
    /// Run once via menu: Mamie Cuisine > Create Boot Scene.
    /// </summary>
    public static class BootSceneCreator
    {
        [MenuItem("Mamie Cuisine/Create Boot Scene")]
        public static void CreateBootScene()
        {
            // Create a new empty scene
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // --- Camera ---
            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            var cam = cameraGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.06f, 0.04f, 1f); // Dark brown (matches loading)
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cameraGo.AddComponent<AudioListener>();

            // --- Boot GameObject ---
            var bootGo = new GameObject("[Boot]");
            bootGo.AddComponent<MamieCuisine.Core.BootSequence>();

            // Save scene
            string path = "Assets/Scenes/Boot.unity";
            EditorSceneManager.SaveScene(scene, path);

            // Add to Build Settings at index 0
            var buildScenes = EditorBuildSettings.scenes;
            var newScenes = new EditorBuildSettingsScene[buildScenes.Length + 1];
            newScenes[0] = new EditorBuildSettingsScene(path, true);
            for (int i = 0; i < buildScenes.Length; i++)
                newScenes[i + 1] = buildScenes[i];
            EditorBuildSettings.scenes = newScenes;

            Debug.Log($"[BootSceneCreator] Boot scene created at {path} and added to Build Settings at index 0.");
            EditorUtility.DisplayDialog("Boot Scene Created",
                $"Scene saved to:\n{path}\n\nAdded as first scene in Build Settings.\n\nNext: Open it and configure BootSequence if needed.",
                "OK");
        }
    }
}
