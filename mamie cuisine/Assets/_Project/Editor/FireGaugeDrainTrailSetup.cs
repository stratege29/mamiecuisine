using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// One-shot editor script that patches an existing FireGaugePanel
    /// to add the DrainTrailBar image without rebuilding the full HUD.
    /// Automatically opens the LevelPlay scene if not already loaded.
    /// Menu: Mamie Cuisine / HUD / Patch: Add Fire Drain Trail
    /// </summary>
    public static class FireGaugeDrainTrailSetup
    {
        private const string LEVEL_PLAY_SCENE = "Assets/Scenes/LevelPlay.unity";

        [MenuItem("Mamie Cuisine/HUD/Patch: Add Fire Drain Trail")]
        public static void PatchDrainTrail()
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Erreur", "Quittez le Play Mode avant de lancer cette commande.", "OK");
                return;
            }

            // Try to find KitchenHud_Canvas (may be inactive, so use FindInSceneIncludingInactive)
            var kitchenHud = FindGameObjectInScene("KitchenHud_Canvas");

            // If not found, propose to open LevelPlay scene
            if (kitchenHud == null)
            {
                bool open = EditorUtility.DisplayDialog("Scene requise",
                    "KitchenHud_Canvas introuvable dans la scene actuelle.\n\n" +
                    "Voulez-vous ouvrir la scene LevelPlay.unity ?\n" +
                    "(Les changements non sauvegardes de la scene actuelle seront proposes a la sauvegarde)",
                    "Ouvrir LevelPlay", "Annuler");

                if (!open) return;

                if (SceneManager.GetActiveScene().isDirty)
                {
                    EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
                }

                EditorSceneManager.OpenScene(LEVEL_PLAY_SCENE);
                kitchenHud = FindGameObjectInScene("KitchenHud_Canvas");

                if (kitchenHud == null)
                {
                    EditorUtility.DisplayDialog("Erreur",
                        "KitchenHud_Canvas introuvable meme dans LevelPlay.unity.", "OK");
                    return;
                }
            }

            var fireGaugePanel = FindChildRecursive(kitchenHud.transform, "FireGaugePanel");
            if (fireGaugePanel == null)
            {
                EditorUtility.DisplayDialog("Erreur",
                    "FireGaugePanel introuvable dans KitchenHud_Canvas.", "OK");
                return;
            }

            // Find the BarBackground > FillBar
            var barBg = FindChildRecursive(fireGaugePanel, "BarBackground");
            if (barBg == null)
            {
                EditorUtility.DisplayDialog("Erreur",
                    "BarBackground introuvable dans FireGaugePanel.", "OK");
                return;
            }

            var fillBar = barBg.Find("FillBar");
            if (fillBar == null)
            {
                EditorUtility.DisplayDialog("Erreur",
                    "FillBar introuvable dans BarBackground.", "OK");
                return;
            }

            // Check if DrainTrailBar already exists
            var existing = barBg.Find("DrainTrailBar");
            if (existing != null)
            {
                EditorUtility.DisplayDialog("Deja present",
                    "DrainTrailBar existe deja dans BarBackground.\n" +
                    "Supprimez-le manuellement si vous voulez le recreer.", "OK");
                return;
            }

            // Create DrainTrailBar as a stretched child of BarBackground
            var drainTrailGO = new GameObject("DrainTrailBar");
            drainTrailGO.transform.SetParent(barBg, false);

            var rect = drainTrailGO.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var drainImg = drainTrailGO.AddComponent<Image>();
            drainImg.color = new Color(1f, 0.4f, 0.1f, 0.5f);
            drainImg.type = Image.Type.Filled;
            drainImg.fillMethod = Image.FillMethod.Vertical;
            drainImg.fillOrigin = 0; // Bottom
            drainImg.fillAmount = 0.50f;
            drainImg.raycastTarget = false;

            // Place DrainTrailBar BEHIND FillBar (sibling index just before)
            drainTrailGO.transform.SetSiblingIndex(fillBar.GetSiblingIndex());

            // Wire to FireGaugeUI component
            var fireGaugeComp = fireGaugePanel.GetComponent("FireGaugeUI");
            if (fireGaugeComp != null)
            {
                var so = new SerializedObject(fireGaugeComp);
                var prop = so.FindProperty("_drainTrailImage");
                if (prop != null)
                {
                    prop.objectReferenceValue = drainImg;
                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(fireGaugeComp);
                }
                else
                {
                    Debug.LogWarning("[FireGaugeDrainTrailSetup] Champ _drainTrailImage non trouve sur FireGaugeUI. " +
                                     "Verifiez que le script FireGaugeUI.cs est a jour.");
                }
            }
            else
            {
                Debug.LogWarning("[FireGaugeDrainTrailSetup] FireGaugeUI component non trouve sur FireGaugePanel.");
            }

            // Register undo for safe rollback
            Undo.RegisterCreatedObjectUndo(drainTrailGO, "Add Fire Drain Trail");

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

            Debug.Log("[FireGaugeDrainTrailSetup] DrainTrailBar ajoute et wire avec succes.");
            EditorUtility.DisplayDialog("Succes",
                "DrainTrailBar ajoute dans BarBackground (derriere FillBar).\n" +
                "Le champ _drainTrailImage est wire sur FireGaugeUI.\n\n" +
                "N'oubliez pas de sauvegarder la scene (Ctrl+S).\n" +
                "Ctrl+Z pour annuler si besoin.", "OK");
        }

        /// <summary>
        /// Finds a GameObject by name in the active scene, including inactive objects.
        /// </summary>
        private static GameObject FindGameObjectInScene(string name)
        {
            var scene = SceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == name) return root;

                var found = FindChildRecursive(root.transform, name);
                if (found != null) return found.gameObject;
            }
            return null;
        }

        private static Transform FindChildRecursive(Transform parent, string childName)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i);
                if (child.name == childName) return child;

                var found = FindChildRecursive(child, childName);
                if (found != null) return found;
            }
            return null;
        }
    }
}
