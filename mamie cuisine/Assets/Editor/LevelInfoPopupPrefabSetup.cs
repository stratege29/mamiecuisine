using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.IO;
using MamieCuisine.UI;

/// <summary>
/// Editor tool: Creates the LevelInfoPopup prefab used by CoteIvoireMapUI.
///
/// Hierarchy (matches BuildLevelInfoPopup() exactly):
///
///   LevelInfoPopup (Image bg cream, anchors 8%-92% x 25%-75%, inactive)
///     LevelText   (Text 28px, y 82-95%)
///     DishName    (Text 40px bold, y 62-82%)
///     CityName    (Text 24px, y 52-62%)
///     Score       (Text 20px, y 40-52%)
///     Star0       (Image gold, y 28-40%)
///     Star1       (Image gold, y 28-40%)
///     Star2       (Image gold, y 28-40%)
///     PlayBtn     (Image green + Button, y 5-22%)
///       Text      (Text "JOUER !" bold 32px)
///     CloseBtn    (Image red + Button, anchored top-right corner)
///       X         (Text "X" 22px)
///     LevelInfoPopupUI component
///
/// Wires LevelInfoPopupUI serialized fields via SerializedObject.
/// Saves to Assets/_Project/Prefabs/UI/LevelInfoPopup.prefab.
///
/// Menu: Mamie Cuisine > UI > Create Level Info Popup Prefab
/// </summary>
public class LevelInfoPopupPrefabSetup : EditorWindow
{
    private const string PREFAB_PATH = "Assets/_Project/Prefabs/UI/LevelInfoPopup.prefab";

    [MenuItem("Mamie Cuisine/Prefab Setup/12. Level Info Popup Prefab")]
    public static void CreatePrefab()
    {
        // Ensure output directory exists
        string dir = Path.GetDirectoryName(PREFAB_PATH);
        if (!AssetDatabase.IsValidFolder(dir))
        {
            Directory.CreateDirectory(dir);
            AssetDatabase.Refresh();
        }

        // ----------------------------------------------------------------
        // Root — LevelInfoPopup panel
        // Anchors match BuildLevelInfoPopup(): 8-92% x 25-75% of parent
        // Starts inactive (popup hidden by default)
        // ----------------------------------------------------------------
        var root = new GameObject("LevelInfoPopup", typeof(RectTransform));
        var rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0.08f, 0.25f);
        rootRect.anchorMax = new Vector2(0.92f, 0.75f);
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;
        rootRect.pivot = new Vector2(0.5f, 0.5f);

        var bg = root.AddComponent<Image>();
        bg.color = new Color(1f, 0.97f, 0.90f, 0.98f);
        bg.raycastTarget = true; // Blocks input behind popup

        root.SetActive(false); // Hidden by default

        // ----------------------------------------------------------------
        // LevelText — "Niveau X", top band
        // SetAnchors(0.1, 0.82, 0.9, 0.95)
        // ----------------------------------------------------------------
        var ltGO = CreateChild(root.transform, "LevelText");
        SetAnchors(ltGO, 0.1f, 0.82f, 0.9f, 0.95f);
        var levelText = ltGO.AddComponent<Text>();
        levelText.text = "Niveau 1";
        levelText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        levelText.fontSize = 28;
        levelText.alignment = TextAnchor.MiddleCenter;
        levelText.color = new Color(0.3f, 0.2f, 0.1f);
        levelText.raycastTarget = false;

        // ----------------------------------------------------------------
        // DishName — large bold dish name
        // SetAnchors(0.1, 0.62, 0.9, 0.82)
        // ----------------------------------------------------------------
        var dnGO = CreateChild(root.transform, "DishName");
        SetAnchors(dnGO, 0.1f, 0.62f, 0.9f, 0.82f);
        var dishText = dnGO.AddComponent<Text>();
        dishText.text = "Attiéké Poisson";
        dishText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        dishText.fontSize = 40;
        dishText.fontStyle = FontStyle.Bold;
        dishText.alignment = TextAnchor.MiddleCenter;
        dishText.color = new Color(0.2f, 0.15f, 0.05f);
        dishText.raycastTarget = false;

        // ----------------------------------------------------------------
        // CityName
        // SetAnchors(0.1, 0.52, 0.9, 0.62)
        // ----------------------------------------------------------------
        var cnGO = CreateChild(root.transform, "CityName");
        SetAnchors(cnGO, 0.1f, 0.52f, 0.9f, 0.62f);
        var cityText = cnGO.AddComponent<Text>();
        cityText.text = "Cocody";
        cityText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        cityText.fontSize = 24;
        cityText.alignment = TextAnchor.MiddleCenter;
        cityText.color = new Color(0.4f, 0.3f, 0.2f);
        cityText.raycastTarget = false;

        // ----------------------------------------------------------------
        // Score (maps to _bestScoreText in LevelInfoPopupUI)
        // SetAnchors(0.1, 0.40, 0.9, 0.52)
        // ----------------------------------------------------------------
        var scGO = CreateChild(root.transform, "Score");
        SetAnchors(scGO, 0.1f, 0.40f, 0.9f, 0.52f);
        var scoreText = scGO.AddComponent<Text>();
        scoreText.text = "Pas encore joue";
        scoreText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        scoreText.fontSize = 20;
        scoreText.alignment = TextAnchor.MiddleCenter;
        scoreText.color = new Color(0.4f, 0.4f, 0.4f);
        scoreText.raycastTarget = false;

        // ----------------------------------------------------------------
        // Stars 0-2 — moved up to make room for ingredients
        // ----------------------------------------------------------------
        var popupStars = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            var sGO = CreateChild(root.transform, $"Star{i}");
            SetAnchors(sGO, 0.30f + i * 0.12f, 0.42f, 0.42f + i * 0.12f, 0.52f);
            popupStars[i] = sGO.AddComponent<Image>();
            popupStars[i].color = new Color(1f, 0.84f, 0f);
            popupStars[i].raycastTarget = false;
        }

        // ----------------------------------------------------------------
        // Ingredient Icons 0-2 + Labels — three columns below stars
        //   Icon:  y 0.30-0.42
        //   Label: y 0.23-0.30
        // ----------------------------------------------------------------
        var ingredientIcons = new Image[3];
        var ingredientLabels = new TextMeshProUGUI[3];
        for (int i = 0; i < 3; i++)
        {
            float xMin = 0.10f + i * 0.28f;
            float xMax = xMin + 0.24f;

            // Icon
            var iconGO = CreateChild(root.transform, $"IngredientIcon{i}");
            SetAnchors(iconGO, xMin + 0.04f, 0.30f, xMax - 0.04f, 0.42f);
            ingredientIcons[i] = iconGO.AddComponent<Image>();
            ingredientIcons[i].color = new Color(0.8f, 0.6f, 0.3f);
            ingredientIcons[i].raycastTarget = false;

            // Label (TMP)
            var labelGO = CreateChild(root.transform, $"IngredientLabel{i}");
            SetAnchors(labelGO, xMin, 0.23f, xMax, 0.30f);
            ingredientLabels[i] = labelGO.AddComponent<TextMeshProUGUI>();
            ingredientLabels[i].text = "Ingredient";
            ingredientLabels[i].fontSize = 14;
            ingredientLabels[i].alignment = TextAlignmentOptions.Center;
            ingredientLabels[i].color = new Color(0.3f, 0.2f, 0.1f);
            ingredientLabels[i].raycastTarget = false;
        }

        // ----------------------------------------------------------------
        // PlayBtn — green button, bottom band
        // SetAnchors(0.2, 0.05, 0.8, 0.22)
        // ----------------------------------------------------------------
        var playGO = CreateChild(root.transform, "PlayBtn");
        SetAnchors(playGO, 0.2f, 0.05f, 0.8f, 0.22f);
        var playImg = playGO.AddComponent<Image>();
        playImg.color = new Color(0.2f, 0.75f, 0.3f);
        var playBtn = playGO.AddComponent<Button>();
        playBtn.targetGraphic = playImg;

        var playTextGO = CreateChild(playGO.transform, "Text");
        StretchFill(playTextGO);
        var playText = playTextGO.AddComponent<Text>();
        playText.text = "JOUER !";
        playText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        playText.fontSize = 32;
        playText.fontStyle = FontStyle.Bold;
        playText.alignment = TextAnchor.MiddleCenter;
        playText.color = Color.white;
        playText.raycastTarget = false;

        // ----------------------------------------------------------------
        // CloseBtn — small red X, top-right corner
        // anchorMin=(0.88, 0.88)  anchorMax=(0.98, 0.98)
        // ----------------------------------------------------------------
        var closeGO = CreateChild(root.transform, "CloseBtn");
        var closeRect = closeGO.GetComponent<RectTransform>();
        closeRect.anchorMin = new Vector2(0.88f, 0.88f);
        closeRect.anchorMax = new Vector2(0.98f, 0.98f);
        closeRect.offsetMin = Vector2.zero;
        closeRect.offsetMax = Vector2.zero;
        var closeImg = closeGO.AddComponent<Image>();
        closeImg.color = new Color(0.8f, 0.3f, 0.2f);
        var closeBtn = closeGO.AddComponent<Button>();
        closeBtn.targetGraphic = closeImg;

        var closeTextGO = CreateChild(closeGO.transform, "X");
        StretchFill(closeTextGO);
        var closeText = closeTextGO.AddComponent<Text>();
        closeText.text = "X";
        closeText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        closeText.fontSize = 22;
        closeText.alignment = TextAnchor.MiddleCenter;
        closeText.color = Color.white;
        closeText.raycastTarget = false;

        // ----------------------------------------------------------------
        // LevelInfoPopupUI component — wire all fields via SerializedObject
        // _popupPanel points to the root GameObject itself (panel self-reference)
        // ----------------------------------------------------------------
        var popupUI = root.AddComponent<LevelInfoPopupUI>();

        var so = new SerializedObject(popupUI);
        so.FindProperty("_popupPanel").objectReferenceValue = root;
        so.FindProperty("_levelNumberText").objectReferenceValue = levelText;
        so.FindProperty("_dishNameText").objectReferenceValue = dishText;
        so.FindProperty("_cityNameText").objectReferenceValue = cityText;
        so.FindProperty("_bestScoreText").objectReferenceValue = scoreText;
        // _costText is optional — not present in BuildLevelInfoPopup(), leave null
        so.FindProperty("_playButton").objectReferenceValue = playBtn;
        so.FindProperty("_closeButton").objectReferenceValue = closeBtn;

        var starsProp = so.FindProperty("_starImages");
        starsProp.arraySize = 3;
        for (int i = 0; i < 3; i++)
            starsProp.GetArrayElementAtIndex(i).objectReferenceValue = popupStars[i];

        var iconsProp = so.FindProperty("_ingredientIcons");
        iconsProp.arraySize = 3;
        for (int i = 0; i < 3; i++)
            iconsProp.GetArrayElementAtIndex(i).objectReferenceValue = ingredientIcons[i];

        var labelsProp = so.FindProperty("_ingredientLabels");
        labelsProp.arraySize = 3;
        for (int i = 0; i < 3; i++)
            labelsProp.GetArrayElementAtIndex(i).objectReferenceValue = ingredientLabels[i];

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
            Debug.Log($"[LevelInfoPopupPrefabSetup] LevelInfoPopup prefab saved at: {PREFAB_PATH}");

            EditorUtility.DisplayDialog(
                "Create Level Info Popup Prefab",
                $"LevelInfoPopup.prefab created successfully!\n\nPath: {PREFAB_PATH}\n\n" +
                "Assign this prefab to CoteIvoireMapUI._levelInfoPopupPrefab in the Inspector.\n\n" +
                "Note: _costText is not wired (not in original BuildLevelInfoPopup). " +
                "Add a Cost Text child manually if needed.",
                "OK");
        }
        else
        {
            Debug.LogError($"[LevelInfoPopupPrefabSetup] Failed to save prefab at: {PREFAB_PATH}");
            EditorUtility.DisplayDialog(
                "Create Level Info Popup Prefab",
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

    private static void SetAnchors(GameObject go, float xMin, float yMin, float xMax, float yMax)
    {
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(xMin, yMin);
        rect.anchorMax = new Vector2(xMax, yMax);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
