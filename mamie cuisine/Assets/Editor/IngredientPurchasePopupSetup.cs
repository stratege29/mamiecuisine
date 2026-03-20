using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Gameplay;
using MamieCuisine.UI;

/// <summary>
/// Editor tool: Creates the IngredientPurchasePopup prefab and wires it to KitchenGameManager.
///
/// Hierarchy:
///   IngredientPurchasePopup [Canvas sortOrder=210, CanvasScaler, GraphicRaycaster]
///     Overlay [Image black 70%, stretch-fill]
///       Panel [Image dark brown, centered card]
///         Title       [Text 28pt bold gold "Ingredients manquants !"]
///         Description [Text 20pt white, multi-line]
///         BalanceText [Text 18pt yellow "Solde : X cauris"]
///         BuyButton   [Image green + Button]
///           BuyBtnText [Text 22pt bold white "Acheter (80 cauris)"]
///         DeclineButton [Image dark red + Button]
///           DecBtnText  [Text 20pt white "Continuer sans"]
///
/// The popup starts INACTIVE. KitchenGameManager activates it via SetActive + BroadcastMessage
/// when a recipe deadlock is detected (no recipe match possible, ingredients missing).
///
/// Menu: Mamie Cuisine > Prefab Setup > Ingredient Purchase Popup
/// </summary>
public class IngredientPurchasePopupSetup : EditorWindow
{
    [MenuItem("Mamie Cuisine/Prefab Setup/Ingredient Purchase Popup")]
    public static void Setup()
    {
        EnsureFolder("Assets/_Project/Prefabs");
        EnsureFolder("Assets/_Project/Prefabs/UI");

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // ── Root Canvas ──────────────────────────────────────
        var rootGO = new GameObject("IngredientPurchasePopup", typeof(RectTransform));
        var canvas = rootGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 210; // Above KitchenHud (100) and DerniereChance (200)

        var scaler = rootGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;

        rootGO.AddComponent<GraphicRaycaster>();

        // ── Dark Overlay (blocks input behind popup) ─────────
        var overlayGO = CreateUI("Overlay", rootGO.transform);
        StretchFill(overlayGO);
        var overlayImg = overlayGO.AddComponent<Image>();
        overlayImg.color = new Color(0f, 0f, 0f, 0.70f);

        // ── Panel (centered card) ────────────────────────────
        var panelGO = CreateUI("Panel", overlayGO.transform);
        var panelRT = panelGO.GetComponent<RectTransform>();
        panelRT.anchorMin = new Vector2(0.08f, 0.30f);
        panelRT.anchorMax = new Vector2(0.92f, 0.70f);
        panelRT.offsetMin = Vector2.zero;
        panelRT.offsetMax = Vector2.zero;
        var panelImg = panelGO.AddComponent<Image>();
        panelImg.color = new Color(0.18f, 0.12f, 0.06f, 0.96f); // Dark brown

        // ── Title ────────────────────────────────────────────
        var titleGO = CreateUI("Title", panelGO.transform);
        var titleRT = titleGO.GetComponent<RectTransform>();
        titleRT.anchorMin = new Vector2(0.05f, 0.80f);
        titleRT.anchorMax = new Vector2(0.95f, 0.95f);
        titleRT.offsetMin = Vector2.zero;
        titleRT.offsetMax = Vector2.zero;
        var titleText = titleGO.AddComponent<Text>();
        titleText.text = "Ingredients manquants !";
        titleText.font = font;
        titleText.fontSize = 28;
        titleText.fontStyle = FontStyle.Bold;
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.color = new Color(1f, 0.85f, 0.2f); // Gold
        titleText.raycastTarget = false;

        // ── Description ──────────────────────────────────────
        var descGO = CreateUI("Description", panelGO.transform);
        var descRT = descGO.GetComponent<RectTransform>();
        descRT.anchorMin = new Vector2(0.08f, 0.45f);
        descRT.anchorMax = new Vector2(0.92f, 0.78f);
        descRT.offsetMin = Vector2.zero;
        descRT.offsetMax = Vector2.zero;
        var descText = descGO.AddComponent<Text>();
        descText.text = "Il te manque : ...\nAchete 3 de chaque pour continuer a cuisiner !";
        descText.font = font;
        descText.fontSize = 20;
        descText.alignment = TextAnchor.MiddleCenter;
        descText.color = Color.white;
        descText.raycastTarget = false;
        descText.horizontalOverflow = HorizontalWrapMode.Wrap;
        descText.verticalOverflow = VerticalWrapMode.Overflow;

        // ── Balance Text ─────────────────────────────────────
        var balanceGO = CreateUI("BalanceText", panelGO.transform);
        var balanceRT = balanceGO.GetComponent<RectTransform>();
        balanceRT.anchorMin = new Vector2(0.1f, 0.36f);
        balanceRT.anchorMax = new Vector2(0.9f, 0.45f);
        balanceRT.offsetMin = Vector2.zero;
        balanceRT.offsetMax = Vector2.zero;
        var balanceText = balanceGO.AddComponent<Text>();
        balanceText.text = "Solde : 500 cauris";
        balanceText.font = font;
        balanceText.fontSize = 18;
        balanceText.alignment = TextAnchor.MiddleCenter;
        balanceText.color = new Color(1f, 0.82f, 0.2f); // Cauris gold
        balanceText.raycastTarget = false;

        // ── Buy Button ───────────────────────────────────────
        var buyBtnGO = CreateUI("BuyButton", panelGO.transform);
        var buyBtnRT = buyBtnGO.GetComponent<RectTransform>();
        buyBtnRT.anchorMin = new Vector2(0.12f, 0.12f);
        buyBtnRT.anchorMax = new Vector2(0.55f, 0.30f);
        buyBtnRT.offsetMin = Vector2.zero;
        buyBtnRT.offsetMax = Vector2.zero;
        var buyBtnImg = buyBtnGO.AddComponent<Image>();
        buyBtnImg.color = new Color(0.15f, 0.55f, 0.15f); // Green
        var buyBtn = buyBtnGO.AddComponent<Button>();
        buyBtn.targetGraphic = buyBtnImg;

        var buyTextGO = CreateUI("BuyBtnText", buyBtnGO.transform);
        StretchFill(buyTextGO);
        var buyBtnText = buyTextGO.AddComponent<Text>();
        buyBtnText.text = "Acheter (80 cauris)";
        buyBtnText.font = font;
        buyBtnText.fontSize = 22;
        buyBtnText.fontStyle = FontStyle.Bold;
        buyBtnText.alignment = TextAnchor.MiddleCenter;
        buyBtnText.color = Color.white;
        buyBtnText.raycastTarget = false;

        // ── Decline Button ───────────────────────────────────
        var decBtnGO = CreateUI("DeclineButton", panelGO.transform);
        var decBtnRT = decBtnGO.GetComponent<RectTransform>();
        decBtnRT.anchorMin = new Vector2(0.58f, 0.12f);
        decBtnRT.anchorMax = new Vector2(0.88f, 0.30f);
        decBtnRT.offsetMin = Vector2.zero;
        decBtnRT.offsetMax = Vector2.zero;
        var decBtnImg = decBtnGO.AddComponent<Image>();
        decBtnImg.color = new Color(0.55f, 0.15f, 0.12f); // Dark red
        var decBtn = decBtnGO.AddComponent<Button>();
        decBtn.targetGraphic = decBtnImg;

        var decTextGO = CreateUI("DecBtnText", decBtnGO.transform);
        StretchFill(decTextGO);
        var decBtnText = decTextGO.AddComponent<Text>();
        decBtnText.text = "Continuer sans";
        decBtnText.font = font;
        decBtnText.fontSize = 20;
        decBtnText.alignment = TextAnchor.MiddleCenter;
        decBtnText.color = Color.white;
        decBtnText.raycastTarget = false;

        // ── Attach IngredientPurchasePopupUI and wire fields ─
        var popupUI = rootGO.AddComponent<IngredientPurchasePopupUI>();

        var so = new SerializedObject(popupUI);
        so.FindProperty("_titleText").objectReferenceValue = titleText;
        so.FindProperty("_descriptionText").objectReferenceValue = descText;
        so.FindProperty("_balanceText").objectReferenceValue = balanceText;
        so.FindProperty("_buyButton").objectReferenceValue = buyBtn;
        so.FindProperty("_buyButtonText").objectReferenceValue = buyBtnText;
        so.FindProperty("_declineButton").objectReferenceValue = decBtn;
        so.ApplyModifiedPropertiesWithoutUndo();

        // ── Save prefab ─────────────────────────────────────
        string prefabPath = "Assets/_Project/Prefabs/UI/IngredientPurchasePopup.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(rootGO, prefabPath);
        Debug.Log($"[IngredientPurchasePopupSetup] Prefab saved to {prefabPath}");

        // ── Place inactive instance in scene ─────────────────
        Object.DestroyImmediate(rootGO);

        if (prefab != null)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.SetActive(false);
            Undo.RegisterCreatedObjectUndo(instance, "Create IngredientPurchasePopup");

            // Wire to KitchenGameManager._ingredientPurchasePopup
            // Use FindObjectsByType with FindObjectsInactive.Include since KitchenSection is inactive
            var kitchenManager = Object.FindFirstObjectByType<KitchenGameManager>(FindObjectsInactive.Include);
            if (kitchenManager != null)
            {
                var managerSO = new SerializedObject(kitchenManager);
                var prop = managerSO.FindProperty("_ingredientPurchasePopup");
                if (prop != null)
                {
                    prop.objectReferenceValue = instance;
                    managerSO.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(kitchenManager);
                    Debug.Log("[IngredientPurchasePopupSetup] Wired to KitchenGameManager._ingredientPurchasePopup");
                }
            }
            else
            {
                Debug.LogWarning("[IngredientPurchasePopupSetup] KitchenGameManager not found in scene. " +
                    "Wire _ingredientPurchasePopup manually in Inspector.");
            }

            EditorUtility.SetDirty(instance);
        }

        EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        EditorUtility.DisplayDialog("Ingredient Purchase Popup",
            $"Prefab cree : {prefabPath}\n\n" +
            "Instance inactive placee dans la scene.\n" +
            "Wire au KitchenGameManager effectue.\n\n" +
            "Sauvegardez la scene (Ctrl+S).",
            "OK");
    }

    // ── Helpers ──────────────────────────────────────────────

    private static GameObject CreateUI(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void StretchFill(GameObject go)
    {
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void EnsureFolder(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
        {
            int lastSlash = path.LastIndexOf('/');
            string parent = path.Substring(0, lastSlash);
            string child = path.Substring(lastSlash + 1);
            AssetDatabase.CreateFolder(parent, child);
        }
    }
}
