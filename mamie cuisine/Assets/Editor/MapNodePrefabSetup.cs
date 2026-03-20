using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using System.IO;
using MamieCuisine.UI;

/// <summary>
/// Editor tool: Creates the MapNode prefab used by CoteIvoireMapUI to spawn level nodes.
///
/// Hierarchy created (matches BuildUI() node loop exactly):
///
///   MapNode (140x140, Image + Button + MapNodeUI)
///     Glow  (Image gold 110% size, inactive, first sibling — current level indicator)
///     Num   (Text bold 36px, stretch with bottom offset +20)
///     Lock  (Image dark overlay, stretch-fill)
///     Star0 (Image gold, anchored bottom-left third)
///     Star1 (Image gold, anchored bottom-center third)
///     Star2 (Image gold, anchored bottom-right third)
///     City  (Text 18px, anchored below node)
///
/// Wires MapNodeUI serialized fields via SerializedObject.
/// Saves to Assets/_Project/Prefabs/UI/MapNode.prefab.
///
/// Menu: Mamie Cuisine > UI > Create Map Node Prefab
/// </summary>
public class MapNodePrefabSetup : EditorWindow
{
    private const string PREFAB_PATH = "Assets/_Project/Prefabs/UI/MapNode.prefab";

    [MenuItem("Mamie Cuisine/Prefab Setup/11. Map Node Prefab")]
    public static void CreatePrefab()
    {
        // Ensure output directory exists
        string dir = Path.GetDirectoryName(PREFAB_PATH);
        if (!AssetDatabase.IsValidFolder(dir))
        {
            Directory.CreateDirectory(dir);
            AssetDatabase.Refresh();
        }

        // Build hierarchy on a temporary root GO
        var root = new GameObject("MapNode", typeof(RectTransform));
        var rootRect = root.GetComponent<RectTransform>();
        rootRect.sizeDelta = new Vector2(140f, 140f);
        rootRect.anchorMin = new Vector2(0.5f, 1f);
        rootRect.anchorMax = new Vector2(0.5f, 1f);
        rootRect.pivot = new Vector2(0.5f, 0.5f);

        // Node background Image (color set per-instance at runtime by zone)
        var nodeImg = root.AddComponent<Image>();
        nodeImg.color = new Color(0.95f, 0.85f, 0.55f); // Zone 1 gold — will be overridden at runtime

        // Button — target graphic is the root Image
        var btn = root.AddComponent<Button>();
        btn.targetGraphic = nodeImg;
        var colors = btn.colors;
        colors.highlightedColor = new Color(1f, 0.95f, 0.7f);
        colors.pressedColor = new Color(0.9f, 0.75f, 0.4f);
        btn.colors = colors;

        // ----------------------------------------------------------------
        // Glow — first sibling, slightly oversized, inactive by default
        // anchorMin=(-0.1, -0.1)  anchorMax=(1.1, 1.1) — ~10% bleed on each side
        // ----------------------------------------------------------------
        var glowGO = CreateChild(root.transform, "Glow");
        var glowRect = glowGO.GetComponent<RectTransform>();
        glowRect.anchorMin = new Vector2(-0.1f, -0.1f);
        glowRect.anchorMax = new Vector2(1.1f, 1.1f);
        glowRect.offsetMin = Vector2.zero;
        glowRect.offsetMax = Vector2.zero;
        var glowImg = glowGO.AddComponent<Image>();
        glowImg.color = new Color(1f, 0.9f, 0.3f, 0.4f);
        glowImg.raycastTarget = false;
        glowGO.transform.SetAsFirstSibling(); // Renders behind Num/Lock/Stars
        glowGO.SetActive(false);

        // ----------------------------------------------------------------
        // Num — level number text, bold, stretch with bottom offset 20
        // offsetMin=(0,20) so it doesn't overlap the star strip
        // ----------------------------------------------------------------
        var numGO = CreateChild(root.transform, "Num");
        StretchFill(numGO);
        var numRect = numGO.GetComponent<RectTransform>();
        numRect.offsetMin = new Vector2(0f, 20f); // Leave bottom 20px for stars
        numRect.offsetMax = Vector2.zero;
        var numText = numGO.AddComponent<Text>();
        numText.text = "1";
        numText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        numText.fontSize = 36;
        numText.fontStyle = FontStyle.Bold;
        numText.alignment = TextAnchor.MiddleCenter;
        numText.color = new Color(0.3f, 0.2f, 0.1f);
        numText.raycastTarget = false;

        // ----------------------------------------------------------------
        // Lock — dark overlay, stretch-fill, hidden for unlocked nodes
        // ----------------------------------------------------------------
        var lockGO = CreateChild(root.transform, "Lock");
        StretchFill(lockGO);
        var lockImg = lockGO.AddComponent<Image>();
        lockImg.color = new Color(0.3f, 0.3f, 0.3f, 0.7f);
        lockImg.raycastTarget = false;

        // ----------------------------------------------------------------
        // Stars 0-2 — bottom strip, three zones across the node width
        // anchorMin/Max match BuildUI() exactly:
        //   Star0: xMin=0.15, xMax=0.35, yMin=0, yMax=0.22
        //   Star1: xMin=0.40, xMax=0.60, yMin=0, yMax=0.22
        //   Star2: xMin=0.65, xMax=0.85, yMin=0, yMax=0.22
        // ----------------------------------------------------------------
        var stars = new Image[3];
        for (int s = 0; s < 3; s++)
        {
            var starGO = CreateChild(root.transform, $"Star{s}");
            var starRect = starGO.GetComponent<RectTransform>();
            starRect.anchorMin = new Vector2(0.15f + s * 0.25f, 0f);
            starRect.anchorMax = new Vector2(0.35f + s * 0.25f, 0.22f);
            starRect.offsetMin = Vector2.zero;
            starRect.offsetMax = Vector2.zero;
            stars[s] = starGO.AddComponent<Image>();
            stars[s].color = new Color(1f, 0.84f, 0f);
            stars[s].raycastTarget = false;
        }

        // ----------------------------------------------------------------
        // City — text label anchored just below the node
        // anchorMin=(-0.5, -0.35)  anchorMax=(1.5, -0.05)  pivot=(0.5, 1)
        // (wider than node so city names aren't clipped)
        // ----------------------------------------------------------------
        var cityGO = CreateChild(root.transform, "City");
        var cityRect = cityGO.GetComponent<RectTransform>();
        cityRect.anchorMin = new Vector2(-0.5f, -0.35f);
        cityRect.anchorMax = new Vector2(1.5f, -0.05f);
        cityRect.pivot = new Vector2(0.5f, 1f);
        cityRect.offsetMin = Vector2.zero;
        cityRect.offsetMax = Vector2.zero;
        var cityText = cityGO.AddComponent<Text>();
        cityText.text = "";
        cityText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        cityText.fontSize = 18;
        cityText.alignment = TextAnchor.MiddleCenter;
        cityText.color = new Color(0.4f, 0.25f, 0.1f);
        cityText.raycastTarget = false;

        // ----------------------------------------------------------------
        // MapNodeUI component — wire all fields via SerializedObject
        // ----------------------------------------------------------------
        var mapNodeUI = root.AddComponent<MapNodeUI>();

        var so = new SerializedObject(mapNodeUI);
        so.FindProperty("_nodeButton").objectReferenceValue = btn;
        so.FindProperty("_levelNumberText").objectReferenceValue = numText;
        so.FindProperty("_nodeIcon").objectReferenceValue = nodeImg;
        so.FindProperty("_lockIcon").objectReferenceValue = lockImg;
        so.FindProperty("_glowEffect").objectReferenceValue = glowGO;

        // Wire _starImages array (size 3)
        var starsProp = so.FindProperty("_starImages");
        starsProp.arraySize = 3;
        for (int s = 0; s < 3; s++)
            starsProp.GetArrayElementAtIndex(s).objectReferenceValue = stars[s];

        so.ApplyModifiedProperties();

        // ----------------------------------------------------------------
        // Save as prefab asset
        // ----------------------------------------------------------------
        bool savedOk;
        var prefabAsset = PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH, out savedOk);
        Object.DestroyImmediate(root);

        if (savedOk && prefabAsset != null)
        {
            AssetDatabase.Refresh();
            Debug.Log($"[MapNodePrefabSetup] MapNode prefab saved at: {PREFAB_PATH}");

            EditorUtility.DisplayDialog(
                "Create Map Node Prefab",
                $"MapNode.prefab created successfully!\n\nPath: {PREFAB_PATH}\n\n" +
                "Assign this prefab to CoteIvoireMapUI._mapNodePrefab in the Inspector.",
                "OK");
        }
        else
        {
            Debug.LogError($"[MapNodePrefabSetup] Failed to save prefab at: {PREFAB_PATH}");
            EditorUtility.DisplayDialog(
                "Create Map Node Prefab",
                $"Failed to save prefab!\nCheck that the path exists:\n{PREFAB_PATH}",
                "OK");
        }
    }

    // -----------------------------------------------------------------------
    // UTILITY HELPERS
    // -----------------------------------------------------------------------

    private static GameObject CreateChild(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void StretchFill(GameObject go)
    {
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
