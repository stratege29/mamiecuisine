using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.UI;

/// <summary>
/// Editor tool: Creates a BasketIngredientRow prefab asset used by BasketUI._rowPrefab.
/// Output: Assets/_Project/Prefabs/UI/BasketIngredientRow.prefab
///
/// Hierarchy mirrors BasketUI.CreateIngredientRow() exactly:
///
///   BasketIngredientRow
///     LayoutElement (prefH=72, flexW=1)
///     HorizontalLayoutGroup (spacing=8 pad=6,6,4,4 middleCenter childControl=true childForceExpand=false)
///     IconContainer
///       LayoutElement (min=64x64 pref=64x64 flex=0)
///       Image (white 15% alpha background)
///       Icon
///         RectTransform anchors 0.05,0.05 to 0.95,0.95
///         Image (preserveAspect white raycast=false)
///       CappedBadge [INACTIVE]
///         RectTransform anchors 0.55,0.55 to 1.1,1.1
///         Image green (0.15,0.8,0.25,0.95) raycast=false
///         BadgeLabel
///           RectTransform stretch-fill
///           TextMeshProUGUI "✓" center 9pt bold white raycast=false
///     Count
///       LayoutElement (prefH=64 flexW=1)
///       TextMeshProUGUI "0" MidlineLeft 38pt bold white raycast=false
///         overflow=Truncate wordWrap=false
///
/// After saving the prefab, wires BasketUI._rowPrefab in the scene if BasketUI is found.
///
/// Menu: Mamie Cuisine > UI > Create Basket Row Prefab
/// </summary>
public class BasketRowPrefabSetup : EditorWindow
{
    // These defaults match BasketUI's [SerializeField] defaults.
    private const float IconSize   = 64f;
    private const float RowHeight  = 72f;
    private const float CountFont  = 38f;

    [MenuItem("Mamie Cuisine/Prefab Setup/9. Basket Row Prefab")]
    public static void Create()
    {
        // Ensure output directory exists
        EnsureFolder("Assets/_Project/Prefabs");
        EnsureFolder("Assets/_Project/Prefabs/UI");

        // ── Row root ──────────────────────────────────────────────────────────
        var rowGO = new GameObject("BasketIngredientRow", typeof(RectTransform));

        var rowLE = rowGO.AddComponent<LayoutElement>();
        rowLE.preferredHeight = RowHeight;
        rowLE.flexibleWidth   = 1f;

        var hlg = rowGO.AddComponent<HorizontalLayoutGroup>();
        hlg.childAlignment         = TextAnchor.MiddleCenter;
        hlg.spacing                = 8f;
        hlg.padding                = new RectOffset(6, 6, 4, 4);
        hlg.childControlWidth      = true;
        hlg.childControlHeight     = true;
        hlg.childForceExpandWidth  = false;
        hlg.childForceExpandHeight = false;

        // ── IconContainer ─────────────────────────────────────────────────────
        var iconContGO = new GameObject("IconContainer", typeof(RectTransform));
        iconContGO.transform.SetParent(rowGO.transform, false);

        var icLE = iconContGO.AddComponent<LayoutElement>();
        icLE.preferredWidth  = IconSize;
        icLE.preferredHeight = IconSize;
        icLE.minWidth        = IconSize;
        icLE.minHeight       = IconSize;
        icLE.flexibleWidth   = 0f;
        icLE.flexibleHeight  = 0f;

        // Subtle white background square (sprite-present state default)
        var bgImage = iconContGO.AddComponent<Image>();
        bgImage.color         = new Color(1f, 1f, 1f, 0.15f);
        bgImage.raycastTarget = false;

        // ── Icon (sprite layer, stretched inside container) ───────────────────
        var iconGO   = new GameObject("Icon", typeof(RectTransform));
        iconGO.transform.SetParent(iconContGO.transform, false);
        var iconRT   = iconGO.GetComponent<RectTransform>();
        iconRT.anchorMin = new Vector2(0.05f, 0.05f);
        iconRT.anchorMax = new Vector2(0.95f, 0.95f);
        iconRT.offsetMin = Vector2.zero;
        iconRT.offsetMax = Vector2.zero;
        var iconImg = iconGO.AddComponent<Image>();
        iconImg.preserveAspect = true;
        iconImg.raycastTarget  = false;

        // ── CappedBadge (hidden by default — shown when ingredient hits cap) ──
        var badgeGO   = new GameObject("CappedBadge", typeof(RectTransform));
        badgeGO.transform.SetParent(iconContGO.transform, false);
        var badgeRT   = badgeGO.GetComponent<RectTransform>();
        badgeRT.anchorMin = new Vector2(0.55f, 0.55f);
        badgeRT.anchorMax = new Vector2(1.1f,  1.1f);
        badgeRT.offsetMin = Vector2.zero;
        badgeRT.offsetMax = Vector2.zero;
        var badgeImg = badgeGO.AddComponent<Image>();
        badgeImg.color         = new Color(0.15f, 0.8f, 0.25f, 0.95f);
        badgeImg.raycastTarget = false;
        badgeGO.SetActive(false);

        // BadgeLabel
        var badgeLbl = new GameObject("BadgeLabel", typeof(RectTransform));
        badgeLbl.transform.SetParent(badgeGO.transform, false);
        var badgeLblRT = badgeLbl.GetComponent<RectTransform>();
        badgeLblRT.anchorMin = Vector2.zero;
        badgeLblRT.anchorMax = Vector2.one;
        badgeLblRT.offsetMin = Vector2.zero;
        badgeLblRT.offsetMax = Vector2.zero;
        var badgeTMP = badgeLbl.AddComponent<TextMeshProUGUI>();
        badgeTMP.text          = "\u2713"; // ✓
        badgeTMP.alignment     = TextAlignmentOptions.Center;
        badgeTMP.fontSize      = 9f;
        badgeTMP.fontStyle     = FontStyles.Bold;
        badgeTMP.color         = Color.white;
        badgeTMP.raycastTarget = false;

        // ── Count text ────────────────────────────────────────────────────────
        var countGO = new GameObject("Count", typeof(RectTransform));
        countGO.transform.SetParent(rowGO.transform, false);

        var countLE = countGO.AddComponent<LayoutElement>();
        countLE.preferredHeight = IconSize; // matches runtime (uses _iconSize)
        countLE.flexibleWidth   = 1f;

        var countTMP = countGO.AddComponent<TextMeshProUGUI>();
        countTMP.text             = "0";
        countTMP.alignment        = TextAlignmentOptions.MidlineLeft;
        countTMP.fontSize         = CountFont;
        countTMP.fontStyle        = FontStyles.Bold;
        countTMP.color            = Color.white;
        countTMP.raycastTarget    = false;
        countTMP.overflowMode     = TextOverflowModes.Truncate;
        countTMP.enableWordWrapping = false;

        // ── Save as prefab ────────────────────────────────────────────────────
        string prefabPath = "Assets/_Project/Prefabs/UI/BasketIngredientRow.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(rowGO, prefabPath);
        Undo.RegisterCreatedObjectUndo(rowGO, "Create BasketIngredientRow Prefab");
        Object.DestroyImmediate(rowGO);

        if (prefab == null)
        {
            Debug.LogError("[BasketRowPrefabSetup] Failed to save prefab.");
            return;
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[BasketRowPrefabSetup] Prefab saved to {prefabPath}");

        // ── Wire BasketUI in scene ────────────────────────────────────────────
        var basketUI = Object.FindFirstObjectByType<BasketUI>(FindObjectsInactive.Include);
        if (basketUI != null)
        {
            Undo.RegisterFullObjectHierarchyUndo(basketUI.gameObject, "Wire BasketUI._rowPrefab");
            var so = new SerializedObject(basketUI);
            var prop = so.FindProperty("_rowPrefab");
            if (prop != null)
            {
                prop.objectReferenceValue = prefab;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(basketUI);
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                    UnityEngine.SceneManagement.SceneManager.GetActiveScene());
                Debug.Log("[BasketRowPrefabSetup] Wired _rowPrefab on BasketUI in scene.");
            }
            else
            {
                Debug.LogWarning("[BasketRowPrefabSetup] BasketUI._rowPrefab field not found — " +
                                 "add [SerializeField] private GameObject _rowPrefab; to BasketUI first.");
            }
        }
        else
        {
            Debug.Log("[BasketRowPrefabSetup] No BasketUI found in scene — assign _rowPrefab manually.");
        }

        EditorUtility.DisplayDialog("Done",
            $"BasketIngredientRow prefab saved to:\n{prefabPath}" +
            (basketUI != null ? "\n\nWired into BasketUI in scene." : "\n\nNo BasketUI found — assign manually."),
            "OK");
    }

    // -------------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------------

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
