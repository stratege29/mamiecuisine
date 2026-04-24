using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Editor window to preview Market or Kitchen HUD in the Scene view
    /// without entering Play Mode. Shows/hides canvases and applies theme styling.
    ///
    /// Menu: Mamie Cuisine > HUD > Preview Window
    /// </summary>
    public class HudPreviewWindow : EditorWindow
    {
        private enum PreviewPhase { None, Market, Kitchen }
        private PreviewPhase _currentPreview = PreviewPhase.None;

        [MenuItem("Mamie Cuisine/HUD/Preview Window")]
        public static void ShowWindow()
        {
            var win = GetWindow<HudPreviewWindow>("HUD Preview");
            win.minSize = new Vector2(300, 200);
        }

        private void OnGUI()
        {
            GUILayout.Label("HUD Preview", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Affiche/cache les Canvas HUD dans la Scene View.\n" +
                "Utile pour ajuster les positions, tailles et sprites sans lancer le jeu.",
                MessageType.Info);

            EditorGUILayout.Space(10);

            // --- Show/Hide buttons ---
            EditorGUILayout.LabelField("Afficher un HUD :", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            GUI.backgroundColor = _currentPreview == PreviewPhase.Market ? Color.green : Color.white;
            if (GUILayout.Button("Market", GUILayout.Height(35)))
                TogglePreview(PreviewPhase.Market);

            GUI.backgroundColor = _currentPreview == PreviewPhase.Kitchen ? Color.green : Color.white;
            if (GUILayout.Button("Kitchen", GUILayout.Height(35)))
                TogglePreview(PreviewPhase.Kitchen);

            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(5);

            if (GUILayout.Button("Tout cacher", GUILayout.Height(25)))
                TogglePreview(PreviewPhase.None);

            EditorGUILayout.Space(15);

            // --- Quick navigation ---
            EditorGUILayout.LabelField("Navigation rapide :", EditorStyles.boldLabel);

            if (GUILayout.Button("Selectionner MarketHud_Canvas"))
                SelectByName("MarketHud_Canvas");

            if (GUILayout.Button("Selectionner KitchenHud_Canvas"))
                SelectByName("KitchenHud_Canvas");

            if (GUILayout.Button("Selectionner HeaderBar"))
                SelectByName("HeaderBar");

            if (GUILayout.Button("Selectionner BasketUI"))
                SelectByComponentType("MamieCuisine.UI.BasketUI");

            if (GUILayout.Button("Selectionner RecipeTrackerUI"))
                SelectByComponentType("MamieCuisine.UI.RecipeTrackerUI");

            if (GUILayout.Button("Selectionner PowerUpSlotsHUD"))
                SelectByComponentType("MamieCuisine.UI.PowerUpSlotsHUD");

            EditorGUILayout.Space(15);

            // --- Canvas info ---
            EditorGUILayout.LabelField("Status :", EditorStyles.boldLabel);
            ShowCanvasStatus("MarketHud_Canvas");
            ShowCanvasStatus("KitchenHud_Canvas");

            EditorGUILayout.Space(10);

            // --- Tips ---
            EditorGUILayout.HelpBox(
                "Astuce : En Play Mode, pause le jeu puis utilise les boutons\n" +
                "ci-dessus pour naviguer rapidement vers les elements UI.\n" +
                "Clic droit sur un composant > Copy Component pour sauver\n" +
                "les valeurs modifiees en Play Mode.",
                MessageType.None);
        }

        private void TogglePreview(PreviewPhase phase)
        {
            if (_currentPreview == phase)
                phase = PreviewPhase.None;

            _currentPreview = phase;

            SetCanvasVisible("MarketHud_Canvas", phase == PreviewPhase.Market);
            SetCanvasVisible("KitchenHud_Canvas", phase == PreviewPhase.Kitchen);

            SceneView.RepaintAll();
            Repaint();
        }

        private static void SetCanvasVisible(string canvasName, bool visible)
        {
            var go = GameObject.Find(canvasName);
            if (go == null)
            {
                // Try finding inactive
                var all = Resources.FindObjectsOfTypeAll<Canvas>();
                foreach (var c in all)
                {
                    if (c.gameObject.name == canvasName && !EditorUtility.IsPersistent(c))
                    {
                        go = c.gameObject;
                        break;
                    }
                }
            }

            if (go == null) return;

            Undo.RecordObject(go, $"Toggle {canvasName}");

            // Use CanvasGroup if available (same as runtime)
            var cg = go.GetComponent<CanvasGroup>();
            if (cg == null)
                cg = go.GetComponentInChildren<CanvasGroup>(true);

            if (cg != null)
            {
                Undo.RecordObject(cg, $"Toggle {canvasName} CanvasGroup");
                cg.alpha = visible ? 1f : 0f;
                cg.interactable = visible;
                cg.blocksRaycasts = visible;
            }

            // Also ensure the GO itself is active so we can see it
            if (visible && !go.activeSelf)
                go.SetActive(true);

            EditorUtility.SetDirty(go);
        }

        private static void SelectByName(string name)
        {
            var go = GameObject.Find(name);
            if (go == null)
            {
                // Search inactive objects
                var allTransforms = Resources.FindObjectsOfTypeAll<Transform>();
                foreach (var t in allTransforms)
                {
                    if (t.name == name && !EditorUtility.IsPersistent(t))
                    {
                        go = t.gameObject;
                        break;
                    }
                }
            }

            if (go != null)
            {
                Selection.activeGameObject = go;
                EditorGUIUtility.PingObject(go);
            }
            else
            {
                Debug.LogWarning($"[HudPreview] '{name}' not found in scene.");
            }
        }

        private static void SelectByComponentType(string typeName)
        {
            var allMB = Resources.FindObjectsOfTypeAll<MonoBehaviour>();
            foreach (var mb in allMB)
            {
                if (mb == null || EditorUtility.IsPersistent(mb)) continue;
                if (mb.GetType().FullName == typeName)
                {
                    Selection.activeGameObject = mb.gameObject;
                    EditorGUIUtility.PingObject(mb.gameObject);
                    return;
                }
            }
            Debug.LogWarning($"[HudPreview] Component '{typeName}' not found in scene.");
        }

        private static void ShowCanvasStatus(string canvasName)
        {
            var go = GameObject.Find(canvasName);
            bool found = go != null;

            if (!found)
            {
                var all = Resources.FindObjectsOfTypeAll<Canvas>();
                foreach (var c in all)
                {
                    if (c.gameObject.name == canvasName && !EditorUtility.IsPersistent(c))
                    {
                        go = c.gameObject;
                        found = true;
                        break;
                    }
                }
            }

            if (!found)
            {
                EditorGUILayout.LabelField($"  {canvasName}", "Not found");
                return;
            }

            var cg = go.GetComponent<CanvasGroup>();
            if (cg == null) cg = go.GetComponentInChildren<CanvasGroup>(true);

            float alpha = cg != null ? cg.alpha : -1f;
            string status = !go.activeSelf ? "Inactive" :
                            alpha <= 0f ? "Hidden (alpha=0)" :
                            "Visible";

            EditorGUILayout.LabelField($"  {canvasName}", status);
        }
    }
}
