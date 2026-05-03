using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Adds CanvasGroup with blocksRaycasts=false to overlay canvases in Gameplay
    /// that should not intercept input when they have no visible content.
    ///
    /// Run via menu: Mamie Cuisine > Fix Gameplay Canvas Raycasts
    /// </summary>
    public static class FixGameplayCanvasRaycasts
    {
        // Canvases that are overlays and should NOT block raycasts by default.
        // They will enable blocksRaycasts themselves when they show content.
        private static readonly string[] NON_BLOCKING_CANVASES =
        {
            "Canvas_Subtitle",
            "Canvas_Hostess",
            "Canvas_Gallery",
            "Transition_Canvas",
            "FlyAnimation_Canvas",
            "MamieCanvas",
            "Tutorial_Canvas",
            "UICanvas",
            "Popup_Canvas",
            "PauseMenu_Canvas",
            "MamieBubble_Canvas",
            "KitchenHud_Canvas",
        };

        [MenuItem("Mamie Cuisine/Fix Gameplay Canvas Raycasts")]
        public static void Fix()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.name.Contains("Gameplay") && !scene.name.Contains("LevelPlay"))
            {
                EditorUtility.DisplayDialog("Wrong Scene",
                    "Open Gameplay.unity first!", "OK");
                return;
            }

            int fixed_ = 0;
            var allCanvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            // Fix named overlay canvases
            foreach (var canvas in allCanvases)
            {
                foreach (var name in NON_BLOCKING_CANVASES)
                {
                    if (canvas.gameObject.name != name) continue;

                    var cg = canvas.GetComponent<CanvasGroup>();
                    if (cg == null)
                        cg = canvas.gameObject.AddComponent<CanvasGroup>();

                    cg.blocksRaycasts = false;
                    cg.interactable = false;
                    cg.alpha = 1f;

                    EditorUtility.SetDirty(canvas.gameObject);
                    fixed_++;
                    Debug.Log($"[FixCanvasRaycasts] Set blocksRaycasts=false on '{name}' (sortOrder={canvas.sortingOrder})");
                    break;
                }
            }

            // Also deactivate stray IngredientPurchasePopup instances
            // (the setup script may have created extras)
            int popupsDeactivated = 0;
            var allTransforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var t in allTransforms)
            {
                if (t.name == "IngredientPurchasePopup" && t.gameObject.activeSelf)
                {
                    t.gameObject.SetActive(false);
                    EditorUtility.SetDirty(t.gameObject);
                    popupsDeactivated++;
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);

            EditorUtility.DisplayDialog("Canvas Raycasts Fixed",
                $"Fixed {fixed_} overlay canvases (blocksRaycasts=false).\n" +
                $"Deactivated {popupsDeactivated} stray IngredientPurchasePopup instances.\n\n" +
                "Save the scene (Ctrl+S).",
                "OK");
        }
    }
}
