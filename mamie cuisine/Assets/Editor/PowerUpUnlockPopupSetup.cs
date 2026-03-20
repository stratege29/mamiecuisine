using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.UI;

/// <summary>
/// Editor tool: Creates a prefab asset for PowerUpUnlockPopupUI.
/// Output: Assets/_Project/Prefabs/UI/PowerUpUnlockPopup.prefab
///
/// Hierarchy mirrors PowerUpUnlockPopupUI.CreateRuntime() exactly:
///
///   PowerUpUnlockPopup_Canvas [Canvas sortOrder=200, CanvasScaler, GraphicRaycaster, PowerUpUnlockPopupUI]
///     Overlay [Image black 60% alpha, stretch-fill, starts INACTIVE]
///       Panel [Image brown (0.15,0.1,0.05,0.95), anchors 0.1,0.25 to 0.9,0.75]
///         Title    [Text 28pt bold gold, anchors 0.05,0.75 to 0.95,0.95]
///         Description [Text 20pt white center, anchors 0.1,0.35 to 0.9,0.72]
///         InventoryNote [Text 16pt italic green, anchors 0.1,0.2 to 0.9,0.35]
///         ConfirmButton [Image green + Button, anchors 0.25,0.05 to 0.75,0.18]
///           ButtonText [Text 22pt bold white, stretch-fill]
///
/// NOTE: All Text components are legacy UnityEngine.UI.Text (not TextMeshPro).
/// The _panel field on PowerUpUnlockPopupUI is wired to the Overlay GO (not Panel),
/// which matches CreateRuntime() line 235.
///
/// Menu: Mamie Cuisine > UI > Setup PowerUp Unlock Popup
/// </summary>
public class PowerUpUnlockPopupSetup : EditorWindow
{
    [MenuItem("Mamie Cuisine/Prefab Setup/8. PowerUp Unlock Popup")]
    public static void Setup()
    {
        // Ensure prefab output directory exists
        EnsureFolder("Assets/_Project/Prefabs");
        EnsureFolder("Assets/_Project/Prefabs/UI");

        // Build temporary root GO
        var canvasGO = new GameObject("PowerUpUnlockPopup_Canvas", typeof(RectTransform));
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Overlay (stretch-fill, INACTIVE — this is what _panel points to)
        var overlayGO = CreateUI("Overlay", canvasGO.transform);
        var overlayRT = overlayGO.GetComponent<RectTransform>();
        overlayRT.anchorMin = Vector2.zero;
        overlayRT.anchorMax = Vector2.one;
        overlayRT.offsetMin = Vector2.zero;
        overlayRT.offsetMax = Vector2.zero;
        var overlayImg = overlayGO.AddComponent<Image>();
        overlayImg.color = new Color(0f, 0f, 0f, 0.6f);
        overlayGO.SetActive(false);

        // Panel (centred card)
        var panelGO = CreateUI("Panel", overlayGO.transform);
        var panelRT = panelGO.GetComponent<RectTransform>();
        panelRT.anchorMin = new Vector2(0.1f, 0.25f);
        panelRT.anchorMax = new Vector2(0.9f, 0.75f);
        panelRT.offsetMin = Vector2.zero;
        panelRT.offsetMax = Vector2.zero;
        var panelImg = panelGO.AddComponent<Image>();
        panelImg.color = new Color(0.15f, 0.1f, 0.05f, 0.95f);

        // Title
        var titleGO = CreateUI("Title", panelGO.transform);
        var titleRT = titleGO.GetComponent<RectTransform>();
        titleRT.anchorMin = new Vector2(0.05f, 0.75f);
        titleRT.anchorMax = new Vector2(0.95f, 0.95f);
        titleRT.offsetMin = Vector2.zero;
        titleRT.offsetMax = Vector2.zero;
        var titleText = titleGO.AddComponent<Text>();
        titleText.text = "NOUVEAU POWER-UP !";
        titleText.font = font;
        titleText.fontSize = 28;
        titleText.fontStyle = FontStyle.Bold;
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.color = new Color(1f, 0.85f, 0.2f);
        titleText.raycastTarget = false;

        // Description
        var descGO = CreateUI("Description", panelGO.transform);
        var descRT = descGO.GetComponent<RectTransform>();
        descRT.anchorMin = new Vector2(0.1f, 0.35f);
        descRT.anchorMax = new Vector2(0.9f, 0.72f);
        descRT.offsetMin = Vector2.zero;
        descRT.offsetMax = Vector2.zero;
        var descText = descGO.AddComponent<Text>();
        descText.text = "";
        descText.font = font;
        descText.fontSize = 20;
        descText.alignment = TextAnchor.MiddleCenter;
        descText.color = Color.white;
        descText.raycastTarget = false;

        // Inventory note
        var invGO = CreateUI("InventoryNote", panelGO.transform);
        var invRT = invGO.GetComponent<RectTransform>();
        invRT.anchorMin = new Vector2(0.1f, 0.2f);
        invRT.anchorMax = new Vector2(0.9f, 0.35f);
        invRT.offsetMin = Vector2.zero;
        invRT.offsetMax = Vector2.zero;
        var invText = invGO.AddComponent<Text>();
        invText.text = "1x ajoute a ton inventaire";
        invText.font = font;
        invText.fontSize = 16;
        invText.fontStyle = FontStyle.Italic;
        invText.alignment = TextAnchor.MiddleCenter;
        invText.color = new Color(0.7f, 0.9f, 0.7f);
        invText.raycastTarget = false;

        // Confirm button
        var btnGO = CreateUI("ConfirmButton", panelGO.transform);
        var btnRT = btnGO.GetComponent<RectTransform>();
        btnRT.anchorMin = new Vector2(0.25f, 0.05f);
        btnRT.anchorMax = new Vector2(0.75f, 0.18f);
        btnRT.offsetMin = Vector2.zero;
        btnRT.offsetMax = Vector2.zero;
        var btnImg = btnGO.AddComponent<Image>();
        btnImg.color = new Color(0.2f, 0.6f, 0.2f);
        var btn = btnGO.AddComponent<Button>();
        btn.targetGraphic = btnImg;

        var btnTextGO = CreateUI("ButtonText", btnGO.transform);
        var btnTextRT = btnTextGO.GetComponent<RectTransform>();
        btnTextRT.anchorMin = Vector2.zero;
        btnTextRT.anchorMax = Vector2.one;
        btnTextRT.offsetMin = Vector2.zero;
        btnTextRT.offsetMax = Vector2.zero;
        var btnText = btnTextGO.AddComponent<Text>();
        btnText.text = "Compris !";
        btnText.font = font;
        btnText.fontSize = 22;
        btnText.fontStyle = FontStyle.Bold;
        btnText.alignment = TextAnchor.MiddleCenter;
        btnText.color = Color.white;
        btnText.raycastTarget = false;

        // Attach the MonoBehaviour and wire serialised fields via SerializedObject
        var popup = canvasGO.AddComponent<PowerUpUnlockPopupUI>();
        WirePopupFields(popup, titleText, descText, invText, btn, overlayGO);

        // Save as prefab
        string prefabPath = "Assets/_Project/Prefabs/UI/PowerUpUnlockPopup.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(canvasGO, prefabPath);
        Undo.RegisterCreatedObjectUndo(canvasGO, "Create PowerUpUnlockPopup Prefab");

        Debug.Log($"[PowerUpUnlockPopupSetup] Prefab saved to {prefabPath}");

        // Optionally place an inactive instance in the current scene
        bool placeInScene = EditorUtility.DisplayDialog(
            "PowerUpUnlockPopup Created",
            $"Prefab saved to:\n{prefabPath}\n\nPlace an inactive instance in the current scene?",
            "Yes", "No");

        if (placeInScene && prefab != null)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.SetActive(false);
            Undo.RegisterCreatedObjectUndo(instance, "Instantiate PowerUpUnlockPopup");
            EditorUtility.SetDirty(instance);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Debug.Log("[PowerUpUnlockPopupSetup] Inactive instance placed in scene.");
        }

        // Clean up temp GO (prefab is now saved; scene instance was created from prefab)
        Object.DestroyImmediate(canvasGO);

        EditorUtility.SetDirty(prefab);
    }

    // -------------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------------

    /// <summary>
    /// Wires the private serialised fields on PowerUpUnlockPopupUI using SerializedObject
    /// so the Inspector shows them correctly and the prefab serialises them.
    /// NOTE: _panel is wired to overlayGO (not panelGO) — matches CreateRuntime() line 235.
    /// </summary>
    private static void WirePopupFields(PowerUpUnlockPopupUI popup,
        Text titleText, Text descText, Text invText, Button btn, GameObject overlayGO)
    {
        var so = new SerializedObject(popup);
        so.FindProperty("_titleText").objectReferenceValue       = titleText;
        so.FindProperty("_descriptionText").objectReferenceValue = descText;
        so.FindProperty("_inventoryText").objectReferenceValue   = invText;
        so.FindProperty("_confirmButton").objectReferenceValue   = btn;
        so.FindProperty("_panel").objectReferenceValue           = overlayGO;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject CreateUI(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void EnsureFolder(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
        {
            int lastSlash = path.LastIndexOf('/');
            string parent = path.Substring(0, lastSlash);
            string child  = path.Substring(lastSlash + 1);
            AssetDatabase.CreateFolder(parent, child);
        }
    }
}
