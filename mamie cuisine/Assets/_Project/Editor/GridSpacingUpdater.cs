using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using MamieCuisine.Utils;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// One-shot editor tool to update all GridController instances in the current scene
    /// to use the centralized grid spacing constants from GameConstants.
    ///
    /// Serialized values on existing scene objects override code defaults,
    /// so this tool forces them to match GameConstants.
    ///
    /// Menu: Mamie Cuisine / Grid / Update Grid Spacing (All Instances)
    /// </summary>
    public static class GridSpacingUpdater
    {
        [MenuItem("Mamie Cuisine/Grid/Update Grid Spacing (All Instances)")]
        public static void UpdateAllGridSpacing()
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Erreur", "Quittez le Play Mode.", "OK");
                return;
            }

            var type = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                .FirstOrDefault(t => t.Name == "GridController" && typeof(Component).IsAssignableFrom(t));

            if (type == null)
            {
                Debug.LogError("[GridSpacingUpdater] GridController type not found.");
                return;
            }

            var allControllers = Resources.FindObjectsOfTypeAll(type);
            int updated = 0;

            foreach (var obj in allControllers)
            {
                var comp = obj as Component;
                if (comp == null) continue;
                try { if (!comp.gameObject.scene.IsValid()) continue; } catch { continue; }

                var so = new SerializedObject(comp);

                var cellSizeProp = so.FindProperty("_cellSize");
                var cellSpacingProp = so.FindProperty("_cellSpacing");

                if (cellSizeProp == null || cellSpacingProp == null)
                {
                    Debug.LogWarning($"[GridSpacingUpdater] Fields not found on {comp.gameObject.name}");
                    continue;
                }

                float oldSize = cellSizeProp.floatValue;
                float oldSpacing = cellSpacingProp.floatValue;

                cellSizeProp.floatValue = GameConstants.GRID_CELL_SIZE;
                cellSpacingProp.floatValue = GameConstants.GRID_CELL_SPACING;

                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(comp);
                updated++;

                Debug.Log($"[GridSpacingUpdater] {comp.gameObject.name}: " +
                    $"size {oldSize}->{GameConstants.GRID_CELL_SIZE}, " +
                    $"spacing {oldSpacing}->{GameConstants.GRID_CELL_SPACING}");
            }

            EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            EditorUtility.DisplayDialog("Grid Spacing Updated",
                $"{updated} GridController(s) mis a jour.\n\n" +
                $"Cell size: {GameConstants.GRID_CELL_SIZE}\n" +
                $"Cell spacing: {GameConstants.GRID_CELL_SPACING}\n" +
                $"Camera min size: {GameConstants.GRID_CAMERA_MIN_SIZE}\n\n" +
                "Sauvegardez la scene (Ctrl+S) puis testez.",
                "OK");
        }
    }
}
