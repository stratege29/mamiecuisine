using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Core;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Generates the animated LoadingOverlay prefab used by SceneLoader.
    /// Run via "Mamie Cuisine/UI/Build LoadingOverlay Prefab".
    /// Re-running overwrites the existing prefab.
    ///
    /// Resulting hierarchy (everything visible lives inside WipePanel so the
    /// whole content can slide across the screen as a culinary wipe):
    ///
    ///   [LoadingOverlay]                 (Canvas + CanvasScaler + GraphicRaycaster + CanvasGroup + LoadingOverlay)
    ///   |- WipePanel                     (RectTransform — anchoredPosition driven by LoadingOverlay)
    ///       |- Background                (Image — dark fullscreen base)
    ///       |- LeadingEdge               (Image — gold strip on the right edge, leading the wipe-in)
    ///       |- TrailingEdge              (Image — gold strip on the left edge, trailing the wipe-out)
    ///       |- IngredientDeco            (decorative scattered ingredient circles)
    ///       |- Center
    ///           |- Mamie                 (Image placeholder, bobs)
    ///           |- TipLabel              (TMP_Text — random tip)
    ///           |- ProgressBar
    ///           |   |- Background        (Image)
    ///           |   |- Fill              (Image, type=Filled, Horizontal)
    ///           |- Dots                  (HorizontalLayoutGroup, 3 small Image dots)
    /// </summary>
    public static class LoadingOverlayPrefabBuilder
    {
        private const string PREFAB_DIR = "Assets/_Project/Resources/Prefabs";
        private const string PREFAB_PATH = "Assets/_Project/Resources/Prefabs/LoadingOverlay.prefab";

        private const string MAMIE_SPRITE_PATH = "Assets/_Project/Sprites/UI/MamieCharacter.png";
        private const string INGREDIENT_DIR    = "Assets/_Project/Sprites/Tiles/Ingredients/Raw/";

        // Curated, visually distinct ingredient sprites for the overlay deco.
        private static readonly string[] INGREDIENT_SPRITES =
        {
            "Ingredient_Tomate_Raw.png",
            "Ingredient_Carotte_Raw.png",
            "Ingredient_Piment_Raw.png",
            "Ingredient_Aubergine_Raw.png",
            "Ingredient_BananePlantain_Raw.png",
            "Ingredient_Crabe_Raw.png",
            "Ingredient_Chou_Raw.png",
            "Ingredient_Oignon_Raw.png",
        };

        private const float EDGE_STRIP_WIDTH = 14f;

        // Ivorian palette
        private static readonly Color BG_COLOR         = new Color(0.08f, 0.06f, 0.04f, 1f);     // deep dark brown
        private static readonly Color ACCENT_GOLD      = new Color(0.95f, 0.65f, 0.15f, 1f);     // ivorian gold
        private static readonly Color ACCENT_DIM       = new Color(0.35f, 0.25f, 0.10f, 1f);     // dark gold (bar bg)
        private static readonly Color MAMIE_PLACEHOLDER = new Color(0.85f, 0.55f, 0.30f, 1f);    // terracotta
        private static readonly Color TIP_COLOR        = new Color(0.96f, 0.92f, 0.85f, 1f);     // warm cream

        // Decorative ingredient palette (placeholder circles)
        private static readonly Color[] INGREDIENT_COLORS =
        {
            new Color(0.85f, 0.30f, 0.20f, 0.85f), // tomato / piment
            new Color(0.95f, 0.85f, 0.30f, 0.85f), // maggi
            new Color(0.45f, 0.65f, 0.30f, 0.85f), // herb green
            new Color(0.75f, 0.50f, 0.25f, 0.85f), // ginger brown
        };

        [MenuItem("Mamie Cuisine/UI/Build LoadingOverlay Prefab")]
        public static void Build()
        {
            if (!Directory.Exists(PREFAB_DIR))
                Directory.CreateDirectory(PREFAB_DIR);

            GameObject root = new GameObject("[LoadingOverlay]");

            // Canvas
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 9999;

            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            root.AddComponent<GraphicRaycaster>();
            root.AddComponent<CanvasGroup>();

            // --- WipePanel: fullscreen container that slides across ---------
            // Use a fixed size slightly larger than the reference resolution
            // with a centered anchor — anchoredPosition.x = ±sizeDelta.x then
            // puts the panel fully off-screen unambiguously. (Anchored stretch
            // makes the anchoredPosition semantics fuzzy.)
            var wipePanel = NewUI("WipePanel", root.transform);
            wipePanel.anchorMin = new Vector2(0.5f, 0.5f);
            wipePanel.anchorMax = new Vector2(0.5f, 0.5f);
            wipePanel.pivot = new Vector2(0.5f, 0.5f);
            wipePanel.anchoredPosition = Vector2.zero;
            wipePanel.sizeDelta = new Vector2(1300f, 2500f);

            // Background fills the wipe panel entirely.
            var bg = NewUI("Background", wipePanel);
            StretchToParent(bg);
            var bgImg = bg.gameObject.AddComponent<Image>();
            bgImg.color = BG_COLOR;
            bgImg.raycastTarget = true;

            // Leading edge strip (right side) — first thing the player sees as
            // the wipe slides in from the left.
            var leadingEdge = NewUI("LeadingEdge", wipePanel);
            leadingEdge.anchorMin = new Vector2(1f, 0f);
            leadingEdge.anchorMax = new Vector2(1f, 1f);
            leadingEdge.pivot = new Vector2(1f, 0.5f);
            leadingEdge.anchoredPosition = Vector2.zero;
            leadingEdge.sizeDelta = new Vector2(EDGE_STRIP_WIDTH, 0f);
            var leadingImg = leadingEdge.gameObject.AddComponent<Image>();
            leadingImg.color = ACCENT_GOLD;
            leadingImg.raycastTarget = false;

            // Trailing edge strip (left side) — visible as the wipe slides out
            // to the right.
            var trailingEdge = NewUI("TrailingEdge", wipePanel);
            trailingEdge.anchorMin = new Vector2(0f, 0f);
            trailingEdge.anchorMax = new Vector2(0f, 1f);
            trailingEdge.pivot = new Vector2(0f, 0.5f);
            trailingEdge.anchoredPosition = Vector2.zero;
            trailingEdge.sizeDelta = new Vector2(EDGE_STRIP_WIDTH, 0f);
            var trailingImg = trailingEdge.gameObject.AddComponent<Image>();
            trailingImg.color = ACCENT_GOLD;
            trailingImg.raycastTarget = false;

            // Decorative ingredient circles scattered on the panel.
            // Captured so we can wire it into _contentRoots (hidden during boot).
            var ingredientDecoRoot = CreateIngredientDeco(wipePanel);

            // --- Center: holds the visible content (Mamie, tip, bar, dots) --
            var center = NewUI("Center", wipePanel);
            center.anchorMin = new Vector2(0.5f, 0.5f);
            center.anchorMax = new Vector2(0.5f, 0.5f);
            center.pivot = new Vector2(0.5f, 0.5f);
            center.anchoredPosition = Vector2.zero;
            center.sizeDelta = new Vector2(900f, 1100f);

            // Mamie character — real sprite if available, falls back to a
            // colored placeholder if the asset can't be found.
            var mamie = NewUI("Mamie", center);
            mamie.anchorMin = new Vector2(0.5f, 0.5f);
            mamie.anchorMax = new Vector2(0.5f, 0.5f);
            mamie.pivot = new Vector2(0.5f, 0.5f);
            mamie.anchoredPosition = new Vector2(0f, 220f);
            // Aspect of MamieCharacter.png is 208×554 (≈0.376). Box 230×600 fits cleanly.
            mamie.sizeDelta = new Vector2(230f, 600f);
            var mamieImg = mamie.gameObject.AddComponent<Image>();
            mamieImg.raycastTarget = false;
            mamieImg.preserveAspect = true;

            var mamieSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MAMIE_SPRITE_PATH);
            if (mamieSprite != null)
            {
                mamieImg.sprite = mamieSprite;
                mamieImg.color = Color.white;
            }
            else
            {
                Debug.LogWarning($"[LoadingOverlayPrefabBuilder] Mamie sprite not found at {MAMIE_SPRITE_PATH}. Falling back to placeholder color.");
                mamieImg.color = MAMIE_PLACEHOLDER;
            }

            // Tip label
            var tip = NewUI("TipLabel", center);
            tip.anchorMin = new Vector2(0.5f, 0.5f);
            tip.anchorMax = new Vector2(0.5f, 0.5f);
            tip.pivot = new Vector2(0.5f, 0.5f);
            tip.anchoredPosition = new Vector2(0f, -260f);
            tip.sizeDelta = new Vector2(900f, 140f);
            var tipText = tip.gameObject.AddComponent<TextMeshProUGUI>();
            tipText.text = "Astuce : combine 3 ingrédients différents.";
            tipText.alignment = TextAlignmentOptions.Center;
            tipText.color = TIP_COLOR;
            tipText.fontSize = 36;
            tipText.enableWordWrapping = true;
            TryAssignFont(tipText);

            // Progress bar
            var bar = NewUI("ProgressBar", center);
            bar.anchorMin = new Vector2(0.5f, 0.5f);
            bar.anchorMax = new Vector2(0.5f, 0.5f);
            bar.pivot = new Vector2(0.5f, 0.5f);
            bar.anchoredPosition = new Vector2(0f, -380f);
            bar.sizeDelta = new Vector2(620f, 28f);

            var barBg = NewUI("Background", bar);
            StretchToParent(barBg);
            var barBgImg = barBg.gameObject.AddComponent<Image>();
            barBgImg.color = ACCENT_DIM;
            barBgImg.raycastTarget = false;

            var barFill = NewUI("Fill", bar);
            barFill.anchorMin = Vector2.zero;
            barFill.anchorMax = Vector2.one;
            barFill.offsetMin = new Vector2(4, 4);
            barFill.offsetMax = new Vector2(-4, -4);
            var fillImg = barFill.gameObject.AddComponent<Image>();
            fillImg.color = ACCENT_GOLD;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillAmount = 0f;
            fillImg.raycastTarget = false;

            // Activity dots row
            var dotsRow = NewUI("Dots", center);
            dotsRow.anchorMin = new Vector2(0.5f, 0.5f);
            dotsRow.anchorMax = new Vector2(0.5f, 0.5f);
            dotsRow.pivot = new Vector2(0.5f, 0.5f);
            dotsRow.anchoredPosition = new Vector2(0f, -440f);
            dotsRow.sizeDelta = new Vector2(120f, 30f);

            var dotLayout = dotsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            dotLayout.childAlignment = TextAnchor.MiddleCenter;
            dotLayout.spacing = 16;
            dotLayout.childControlWidth = false;
            dotLayout.childControlHeight = false;
            dotLayout.childForceExpandWidth = false;
            dotLayout.childForceExpandHeight = false;

            var dot1 = CreateDot("Dot1", dotsRow);
            var dot2 = CreateDot("Dot2", dotsRow);
            var dot3 = CreateDot("Dot3", dotsRow);

            // --- LoadingOverlay component + wire serialized references -----
            var overlay = root.AddComponent<LoadingOverlay>();
            var so = new SerializedObject(overlay);
            so.FindProperty("_wipePanel").objectReferenceValue = wipePanel;
            so.FindProperty("_progressFillImage").objectReferenceValue = fillImg;
            so.FindProperty("_mamieRect").objectReferenceValue = mamie;
            so.FindProperty("_tipLabel").objectReferenceValue = tipText;

            var dotsProp = so.FindProperty("_activityDots");
            dotsProp.arraySize = 3;
            dotsProp.GetArrayElementAtIndex(0).objectReferenceValue = dot1;
            dotsProp.GetArrayElementAtIndex(1).objectReferenceValue = dot2;
            dotsProp.GetArrayElementAtIndex(2).objectReferenceValue = dot3;

            // Content roots — these GameObjects get toggled off during Boot
            // so the very first cover is just a flat dark rectangle matching
            // the Boot camera's clear color (no decorations, no motion).
            var rootsProp = so.FindProperty("_contentRoots");
            rootsProp.arraySize = 4;
            rootsProp.GetArrayElementAtIndex(0).objectReferenceValue = center.gameObject;
            rootsProp.GetArrayElementAtIndex(1).objectReferenceValue = ingredientDecoRoot.gameObject;
            rootsProp.GetArrayElementAtIndex(2).objectReferenceValue = leadingEdge.gameObject;
            rootsProp.GetArrayElementAtIndex(3).objectReferenceValue = trailingEdge.gameObject;

            so.ApplyModifiedPropertiesWithoutUndo();

            // Save as prefab
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH, out bool success);
            Object.DestroyImmediate(root);

            if (success)
            {
                Debug.Log($"[LoadingOverlayPrefabBuilder] Prefab created at {PREFAB_PATH}");
                EditorGUIUtility.PingObject(prefab);
                Selection.activeObject = prefab;
            }
            else
            {
                Debug.LogError($"[LoadingOverlayPrefabBuilder] Failed to save prefab at {PREFAB_PATH}");
            }
        }

        private static RectTransform CreateIngredientDeco(RectTransform parent)
        {
            var deco = NewUI("IngredientDeco", parent);
            StretchToParent(deco);

            // Scattered ingredients placed around the edges so the center
            // (Mamie + tip + bar) stays readable.
            var positions = new[]
            {
                new Vector2(-450f,  900f),
                new Vector2( 430f,  980f),
                new Vector2(-500f,  500f),
                new Vector2( 500f,  380f),
                new Vector2(-530f, -480f),
                new Vector2( 490f, -580f),
                new Vector2(-340f, -940f),
                new Vector2( 380f, -860f),
            };

            // Each ingredient gets a slightly different size + a small
            // rotation so the layout feels hand-placed, not gridded.
            var rotations = new[] { -8f, 12f, -5f, 18f, -15f, 7f, -20f, 10f };

            for (int i = 0; i < positions.Length; i++)
            {
                string spriteFile = INGREDIENT_SPRITES[i % INGREDIENT_SPRITES.Length];
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(INGREDIENT_DIR + spriteFile);

                string nameSuffix = System.IO.Path.GetFileNameWithoutExtension(spriteFile);
                var rt = NewUI($"Ingredient_{nameSuffix}", deco);
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = positions[i];

                float size = 130f + (i % 3) * 20f;
                rt.sizeDelta = new Vector2(size, size);
                rt.localEulerAngles = new Vector3(0f, 0f, rotations[i % rotations.Length]);

                var img = rt.gameObject.AddComponent<Image>();
                img.raycastTarget = false;
                img.preserveAspect = true;

                if (sprite != null)
                {
                    img.sprite = sprite;
                    img.color = new Color(1f, 1f, 1f, 0.85f);
                }
                else
                {
                    Debug.LogWarning($"[LoadingOverlayPrefabBuilder] Ingredient sprite missing: {INGREDIENT_DIR}{spriteFile}. Falling back to placeholder color.");
                    img.color = INGREDIENT_COLORS[i % INGREDIENT_COLORS.Length];
                }
            }

            return deco;
        }

        private static RectTransform NewUI(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void StretchToParent(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static Image CreateDot(string name, Transform parent)
        {
            var rt = NewUI(name, parent);
            rt.sizeDelta = new Vector2(20, 20);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = ACCENT_GOLD;
            img.raycastTarget = false;
            return img;
        }

        private static void TryAssignFont(TextMeshProUGUI label)
        {
            var font = Resources.Load<TMP_FontAsset>("Fonts/FredokaOne-Regular SDF");
            if (font != null) label.font = font;
        }
    }
}
