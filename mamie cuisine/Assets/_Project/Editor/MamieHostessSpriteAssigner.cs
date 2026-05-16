using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.UI;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Reassigns every MamieHostessUI in the currently open scene to use the
    /// static MamieCharacter sprite for all five emotion poses, disables the
    /// Live2D and FaceController paths, and ensures the portrait Image has
    /// preserveAspect enabled.
    ///
    /// Run via "Mamie Cuisine/UI/Use MamieCharacter For Hostess".
    /// Open the scene that holds the hostess (typically Gameplay.unity) first.
    /// </summary>
    public static class MamieHostessSpriteAssigner
    {
        private const string MAMIE_SPRITE_PATH = "Assets/_Project/Sprites/UI/MamieCharacter.png";

        private static readonly string[] POSE_FIELDS =
        {
            "_idleSprite",
            "_talkingSprite",
            "_moueSprite",
            "_smileSprite",
            "_danceSprite",
        };

        [MenuItem("Mamie Cuisine/UI/Use MamieCharacter For Hostess")]
        public static void Apply()
        {
            var mamieSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MAMIE_SPRITE_PATH);
            if (mamieSprite == null)
            {
                EditorUtility.DisplayDialog(
                    "MamieCharacter not found",
                    $"Could not locate sprite at:\n{MAMIE_SPRITE_PATH}",
                    "OK");
                return;
            }

            var hostesses = Object.FindObjectsByType<MamieHostessUI>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);

            if (hostesses == null || hostesses.Length == 0)
            {
                EditorUtility.DisplayDialog(
                    "No hostess found",
                    "No MamieHostessUI component in the currently open scene(s).\n\n" +
                    "Open Gameplay.unity (or whichever scene holds the hostess), " +
                    "then re-run this command.",
                    "OK");
                return;
            }

            int updatedCount = 0;
            foreach (var hostess in hostesses)
            {
                if (UpdateHostess(hostess, mamieSprite))
                    updatedCount++;
            }

            if (updatedCount > 0)
            {
                // Mark every modified scene dirty so the user's next save persists changes.
                for (int i = 0; i < EditorSceneManager.sceneCount; i++)
                {
                    var scene = EditorSceneManager.GetSceneAt(i);
                    EditorSceneManager.MarkSceneDirty(scene);
                }
            }

            EditorUtility.DisplayDialog(
                "Hostess updated",
                $"Updated {updatedCount} MamieHostessUI component(s).\n\n" +
                "Save the scene (Cmd+S) to persist the changes.",
                "OK");

            Debug.Log($"[MamieHostessSpriteAssigner] Updated {updatedCount} hostess component(s). Save the scene to persist.");
        }

        private static bool UpdateHostess(MamieHostessUI hostess, Sprite sprite)
        {
            var so = new SerializedObject(hostess);
            bool changed = false;

            // 1. Assign MamieCharacter to all 5 pose sprite fields.
            foreach (var field in POSE_FIELDS)
            {
                var prop = so.FindProperty(field);
                if (prop == null) continue;
                if (prop.objectReferenceValue != sprite)
                {
                    prop.objectReferenceValue = sprite;
                    changed = true;
                }
            }

            // 2. Disable Live2D + FaceController paths so only the static
            //    portrait is rendered.
            var useLive2D = so.FindProperty("_useLive2D");
            if (useLive2D != null && useLive2D.boolValue)
            {
                useLive2D.boolValue = false;
                changed = true;
            }

            var useFaceController = so.FindProperty("_useFaceController");
            if (useFaceController != null && useFaceController.boolValue)
            {
                useFaceController.boolValue = false;
                changed = true;
            }

            if (changed)
                so.ApplyModifiedProperties();

            // 3. Ensure the portrait Image has preserveAspect = true so the
            //    tall MamieCharacter (208×554) isn't squashed inside whatever
            //    box the prefab gives it.
            var portraitProp = so.FindProperty("_mamiePortrait");
            if (portraitProp != null && portraitProp.objectReferenceValue is Image portrait)
            {
                var portraitSo = new SerializedObject(portrait);
                var preserveProp = portraitSo.FindProperty("m_PreserveAspect");
                if (preserveProp != null && !preserveProp.boolValue)
                {
                    preserveProp.boolValue = true;
                    portraitSo.ApplyModifiedProperties();
                    changed = true;
                }
            }

            return changed;
        }
    }
}
