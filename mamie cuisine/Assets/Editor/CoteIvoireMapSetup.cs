using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.UI;

/// <summary>
/// Editor tool: Creates the static shell hierarchy for the Cote d'Ivoire map screen.
///
/// Builds all non-dynamic parts of CoteIvoireMapUI.BuildUI():
///   - Canvas / CanvasScaler / GraphicRaycaster  (only if missing)
///   - MapPanel (sandy cream fullscreen background)
///   - Header (top 8%, brown band with ZoneName text)
///   - ScrollView (remaining area, vertical scroll)
///     - Viewport (Mask container)
///       - Content (top-anchored, pivot top — nodes spawned here at runtime)
///
/// Wires serialized fields on the CoteIvoireMapUI component.
///
/// Menu: Mamie Cuisine > UI > Setup Cote d'Ivoire Map
/// </summary>
public class CoteIvoireMapSetup : EditorWindow
{
    [MenuItem("Mamie Cuisine/Prefab Setup/10. Carte Cote d'Ivoire (Shell)")]
    public static void Setup()
    {
        // Find CoteIvoireMapUI in scene (includes inactive GameObjects)
        var mapUI = Object.FindFirstObjectByType<CoteIvoireMapUI>(FindObjectsInactive.Include);
        if (mapUI == null)
        {
            EditorUtility.DisplayDialog(
                "Setup Cote d'Ivoire Map",
                "CoteIvoireMapUI not found in the scene.\nOpen the scene that contains this component and run again.",
                "OK");
            return;
        }

        Undo.RegisterFullObjectHierarchyUndo(mapUI.gameObject, "Setup Cote d'Ivoire Map Shell");

        // ----------------------------------------------------------------
        // 1. Ensure Canvas / CanvasScaler / GraphicRaycaster
        // ----------------------------------------------------------------
        var canvas = mapUI.GetComponent<Canvas>();
        if (canvas == null)
        {
            canvas = mapUI.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 15;
            Undo.RegisterCreatedObjectUndo(canvas, "Add Canvas");

            var scaler = mapUI.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            Undo.RegisterCreatedObjectUndo(scaler, "Add CanvasScaler");

            var raycaster = mapUI.gameObject.AddComponent<GraphicRaycaster>();
            Undo.RegisterCreatedObjectUndo(raycaster, "Add GraphicRaycaster");

            Debug.Log("[CoteIvoireMapSetup] Canvas components added to mapUI GameObject.");
        }
        else
        {
            Debug.Log("[CoteIvoireMapSetup] Canvas already present, skipping canvas creation.");
        }

        // ----------------------------------------------------------------
        // 2. MapPanel — stretch-fill, sandy cream background
        //    Color matches BuildUI(): new Color(0.85f, 0.78f, 0.65f, 1f)
        // ----------------------------------------------------------------
        var mapPanelGO = FindOrCreateUI("MapPanel", mapUI.transform);
        StretchFill(mapPanelGO);
        var mapImg = EnsureComponent<Image>(mapPanelGO);
        mapImg.color = new Color(0.85f, 0.78f, 0.65f, 1f);
        mapImg.raycastTarget = false;

        // ----------------------------------------------------------------
        // 3. Header — top 8% of MapPanel
        //    anchorMin=(0, 0.92), anchorMax=(1, 1), brown background
        // ----------------------------------------------------------------
        var headerGO = FindOrCreateUI("Header", mapPanelGO.transform);
        var headerRect = headerGO.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0f, 0.92f);
        headerRect.anchorMax = Vector2.one;
        headerRect.offsetMin = Vector2.zero;
        headerRect.offsetMax = Vector2.zero;
        var headerImg = EnsureComponent<Image>(headerGO);
        headerImg.color = new Color(0.75f, 0.60f, 0.40f, 0.9f);
        headerImg.raycastTarget = false;

        // 3a. ZoneName text inside Header — stretch-fill
        var zoneGO = FindOrCreateUI("ZoneName", headerGO.transform);
        StretchFill(zoneGO);
        var zoneText = EnsureComponent<Text>(zoneGO);
        zoneText.text = "Abidjan";
        zoneText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        zoneText.fontSize = 36;
        zoneText.alignment = TextAnchor.MiddleCenter;
        zoneText.color = Color.white;
        zoneText.raycastTarget = false;

        // ----------------------------------------------------------------
        // 4. ScrollView — fills from y=0 up to y=0.92 of MapPanel
        //    anchorMin=(0,0), anchorMax=(1, 0.92)
        // ----------------------------------------------------------------
        var scrollGO = FindOrCreateUI("ScrollView", mapPanelGO.transform);
        var scrollRT = scrollGO.GetComponent<RectTransform>();
        scrollRT.anchorMin = new Vector2(0f, 0f);
        scrollRT.anchorMax = new Vector2(1f, 0.92f);
        scrollRT.offsetMin = Vector2.zero;
        scrollRT.offsetMax = Vector2.zero;

        var scrollRect = EnsureComponent<ScrollRect>(scrollGO);
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Elastic;

        // ----------------------------------------------------------------
        // 5. Viewport inside ScrollView — Mask + nearly-invisible Image
        // ----------------------------------------------------------------
        var viewportGO = FindOrCreateUI("Viewport", scrollGO.transform);
        StretchFill(viewportGO);
        var vpImg = EnsureComponent<Image>(viewportGO);
        vpImg.color = new Color(0f, 0f, 0f, 0.01f); // Nearly invisible but needed for Mask
        vpImg.raycastTarget = false;
        var mask = EnsureComponent<Mask>(viewportGO);
        mask.showMaskGraphic = false;
        scrollRect.viewport = viewportGO.GetComponent<RectTransform>();

        // ----------------------------------------------------------------
        // 6. Content inside Viewport — top-anchored, pivot=(0.5, 1)
        //    Runtime will set sizeDelta.y based on node count.
        //    We set a placeholder height here.
        // ----------------------------------------------------------------
        var contentGO = FindOrCreateUI("Content", viewportGO.transform);
        var contentRect = contentGO.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.offsetMin = Vector2.zero;
        contentRect.offsetMax = Vector2.zero;
        // Placeholder height: 50 levels * 140px + 150px padding = 7150
        contentRect.sizeDelta = new Vector2(0f, 7150f);
        scrollRect.content = contentRect;

        // ----------------------------------------------------------------
        // 7. Wire serialized fields on CoteIvoireMapUI
        // ----------------------------------------------------------------
        WireField(mapUI, "_mapPanel", mapPanelGO);
        WireField(mapUI, "_mapContent", contentRect);
        WireField(mapUI, "_scrollRect", scrollRect);
        WireField(mapUI, "_zoneNameText", zoneText);

        EditorUtility.SetDirty(mapUI);
        if (mapUI.gameObject.scene.IsValid())
        {
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(mapUI.gameObject.scene);
        }

        Debug.Log("[CoteIvoireMapSetup] Static shell created. Fields wired on CoteIvoireMapUI. " +
                  "Assign _mapNodePrefab and _levelInfoPopupPrefab in the Inspector.");

        EditorUtility.DisplayDialog(
            "Setup Cote d'Ivoire Map",
            "Static shell created successfully!\n\n" +
            "Fields wired:\n" +
            "  _mapPanel -> MapPanel\n" +
            "  _mapContent -> Content\n" +
            "  _scrollRect -> ScrollRect\n" +
            "  _zoneNameText -> ZoneName\n\n" +
            "Next steps:\n" +
            "  1. Run 'Create Map Node Prefab'\n" +
            "  2. Run 'Create Level Info Popup Prefab'\n" +
            "  3. Assign prefabs to _mapNodePrefab and _levelInfoPopupPrefab",
            "OK");
    }

    // -----------------------------------------------------------------------
    // UTILITY HELPERS  (mirrors KitchenFinalLayoutSetup pattern)
    // -----------------------------------------------------------------------

    private static Transform FindChild(Transform parent, string name)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            if (parent.GetChild(i).name == name)
                return parent.GetChild(i);
        }
        for (int i = 0; i < parent.childCount; i++)
        {
            var result = FindChild(parent.GetChild(i), name);
            if (result != null) return result;
        }
        return null;
    }

    private static GameObject FindOrCreateUI(string name, Transform parent)
    {
        var existing = FindChild(parent, name);
        if (existing != null) return existing.gameObject;

        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
        return go;
    }

    private static T EnsureComponent<T>(GameObject go) where T : Component
    {
        var comp = go.GetComponent<T>();
        if (comp == null)
            comp = go.AddComponent<T>();
        return comp;
    }

    private static void StretchFill(GameObject go)
    {
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void WireField(Object target, string fieldName, Object value)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(fieldName);
        if (prop != null)
        {
            prop.objectReferenceValue = value;
            so.ApplyModifiedProperties();
        }
        else
        {
            Debug.LogWarning($"[CoteIvoireMapSetup] Field '{fieldName}' not found on {target.GetType().Name}");
        }
    }
}
