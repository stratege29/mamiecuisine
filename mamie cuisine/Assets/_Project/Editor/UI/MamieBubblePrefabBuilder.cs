using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.UI;

namespace MamieCuisine.EditorTools.UI
{
    /// <summary>
    /// Editor tool that (re)builds the MamieBubble prefab via the Unity API
    /// (reliable, unlike hand-written YAML) and, optionally, wires it into the
    /// currently opened scene:
    ///
    ///   Tools > Mamie Cuisine > UI > Build MamieBubble Prefab
    ///   Tools > Mamie Cuisine > UI > Install MamieBubble Into Open Scene
    ///
    /// The prefab is saved at Assets/_Project/Prefabs/UI/MamieBubble.prefab.
    /// </summary>
    public static class MamieBubblePrefabBuilder
    {
        private const string PREFAB_PATH = "Assets/_Project/Prefabs/UI/MamieBubble.prefab";
        private const float BUBBLE_WIDTH = 620f;
        private const float BUBBLE_HEIGHT = 150f;
        private const int FONT_SIZE = 38;

        private static readonly Color BubbleColor = new(0.96f, 0.92f, 0.82f, 0.97f);
        private static readonly Color TextColor   = new(0.20f, 0.12f, 0.05f, 1f);

        [MenuItem("Tools/Mamie Cuisine/UI/Build MamieBubble Prefab")]
        public static void BuildPrefab()
        {
            var prefab = BuildPrefabAsset();
            if (prefab != null)
            {
                EditorUtility.DisplayDialog("MamieBubble",
                    $"Prefab written at:\n{PREFAB_PATH}",
                    "OK");
                Selection.activeObject = prefab;
                EditorGUIUtility.PingObject(prefab);
            }
        }

        [MenuItem("Tools/Mamie Cuisine/UI/Install MamieBubble Into Open Scene")]
        public static void InstallIntoScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("MamieBubble",
                    "Exit Play Mode before installing the prefab into the scene.",
                    "OK");
                return;
            }

            var prefab = BuildPrefabAsset();
            if (prefab == null) return;

            // Remove any existing MamieBubbleUI (and any stray MamieBubble_Canvas)
            // in the scene to avoid duplicates.
            var existing = Object.FindObjectsByType<MamieBubbleUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var e in existing)
            {
                Undo.DestroyObjectImmediate(e.gameObject);
            }
            var allCanvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var c in allCanvases)
            {
                if (c != null && c.gameObject.name == "MamieBubble_Canvas")
                    Undo.DestroyObjectImmediate(c.gameObject);
            }

            // Install at SCENE ROOT — NOT under an existing HUD canvas. The bubble
            // must be independent so HUD alpha toggling (KitchenHud/MarketHud) and
            // menu screens disabling canvases cannot hide it.
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(instance, "Install MamieBubble");
            instance.name = "MamieBubble_Canvas";
            instance.transform.SetAsLastSibling();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Selection.activeObject = instance;
            EditorGUIUtility.PingObject(instance);

            EditorUtility.DisplayDialog("MamieBubble",
                "Prefab installed under root canvas. Save the scene to persist.",
                "OK");
        }

        /// <summary>
        /// Builds (or rebuilds) the prefab asset and returns it. Idempotent.
        /// </summary>
        private static GameObject BuildPrefabAsset()
        {
            // Ensure target directory exists.
            const string dir = "Assets/_Project/Prefabs/UI";
            if (!AssetDatabase.IsValidFolder(dir))
            {
                if (!AssetDatabase.IsValidFolder("Assets/_Project/Prefabs"))
                    AssetDatabase.CreateFolder("Assets/_Project", "Prefabs");
                AssetDatabase.CreateFolder("Assets/_Project/Prefabs", "UI");
            }

            // --- Build the dedicated MamieBubble_Canvas root ----------------
            // This root is a self-contained ScreenSpaceOverlay Canvas so the
            // bubble never inherits alpha/enabled state from the HUD canvases.
            // NOTE: MamieBubbleUI is added LAST so its Awake() runs after
            // children exist and serialized fields are wired.
            var root = new GameObject("MamieBubble_Canvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(UnityEngine.UI.CanvasScaler),
                typeof(UnityEngine.UI.GraphicRaycaster),
                typeof(CanvasGroup));
            root.SetActive(false);

            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500; // Above HUDs (typical 10-100), below results/popups (1000+).
            canvas.overrideSorting = true;

            var scaler = root.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var rootCg = root.GetComponent<CanvasGroup>();
            rootCg.alpha = 1f;
            rootCg.interactable = false;
            rootCg.blocksRaycasts = false;

            // --- Bubble visuals child (this is _bubbleGroup) ----------------
            var bubbleGO = new GameObject("Bubble",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(CanvasGroup),
                typeof(LayoutElement));
            bubbleGO.transform.SetParent(root.transform, false);

            // Anchor bottom-left, matching Mamie's portrait (KitchenHudUI.SetupMamieDisplay:
            // portrait is at anchoredPosition (12,12), size 160x220). Place bubble
            // just to the right of Mamie's head, between the grid above and the
            // power-ups row, with pivot bottom-left so the visual "tail" sits near her mouth.
            var rootRect = bubbleGO.GetComponent<RectTransform>();
            rootRect.anchorMin        = new Vector2(0f, 0f);
            rootRect.anchorMax        = new Vector2(0f, 0f);
            rootRect.pivot            = new Vector2(0f, 0f);
            rootRect.anchoredPosition = new Vector2(180f, 200f);
            rootRect.sizeDelta        = new Vector2(BUBBLE_WIDTH, BUBBLE_HEIGHT);

            var bg = bubbleGO.GetComponent<Image>();
            bg.color = BubbleColor;
            bg.raycastTarget = false;

            var cg = bubbleGO.GetComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.interactable = false;
            cg.blocksRaycasts = false;

            var le = bubbleGO.GetComponent<LayoutElement>();
            le.ignoreLayout = true;

            // --- Bubble text child ------------------------------------------
            var textGO = new GameObject("BubbleText",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            textGO.transform.SetParent(bubbleGO.transform, false);

            var textRect = textGO.GetComponent<RectTransform>();
            textRect.anchorMin = new Vector2(0f, 0f);
            textRect.anchorMax = new Vector2(1f, 1f);
            textRect.pivot     = new Vector2(0.5f, 0.5f);
            textRect.offsetMin = new Vector2(24f, 16f);
            textRect.offsetMax = new Vector2(-24f, -16f);

            var tmp = textGO.GetComponent<TextMeshProUGUI>();
            tmp.text               = "";
            tmp.fontSize           = FONT_SIZE;
            tmp.fontStyle          = FontStyles.Bold;
            tmp.alignment          = TextAlignmentOptions.Left;
            tmp.color              = TextColor;
            tmp.raycastTarget      = false;
            tmp.textWrappingMode   = TextWrappingModes.Normal;
            tmp.overflowMode       = TextOverflowModes.Overflow;

            // Try to assign the project's primary font (Fredoka) if available.
            var font = Resources.Load<TMP_FontAsset>("Fonts/FredokaOne-Regular SDF");
            if (font != null) tmp.font = font;

            // --- Add MamieBubbleUI now that children exist and wire it ------
            var ui = root.AddComponent<MamieBubbleUI>();
            var so = new SerializedObject(ui);
            SetIfExists(so, "_bubbleGroup", cg);
            SetIfExists(so, "_bubbleBackground", bg);
            SetIfExists(so, "_bubbleTail", null);
            SetIfExists(so, "_bubbleText", tmp);
            SetIfExists(so, "_mamieNameText", null);
            SetColorIfExists(so, "_bubbleColor", BubbleColor);
            SetColorIfExists(so, "_textColor",   TextColor);
            so.ApplyModifiedPropertiesWithoutUndo();

            // Re-enable so the instantiated prefab is active by default.
            root.SetActive(true);

            // --- Save as prefab asset (overwrites if exists) ----------------
            var saved = PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH, out bool success);
            Object.DestroyImmediate(root);

            if (!success || saved == null)
            {
                Debug.LogError($"[MamieBubblePrefabBuilder] Failed to save prefab at {PREFAB_PATH}");
                return null;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[MamieBubblePrefabBuilder] Prefab built: {PREFAB_PATH}");
            return saved;
        }

        // ----- SerializedObject helpers (quietly skip missing fields) --------

        private static void SetIfExists(SerializedObject so, string field, Object value)
        {
            var p = so.FindProperty(field);
            if (p != null) p.objectReferenceValue = value;
        }

        private static void SetColorIfExists(SerializedObject so, string field, Color value)
        {
            var p = so.FindProperty(field);
            if (p != null) p.colorValue = value;
        }

        private static void SetFloatIfExists(SerializedObject so, string field, float value)
        {
            var p = so.FindProperty(field);
            if (p != null) p.floatValue = value;
        }

        private static void SetIntIfExists(SerializedObject so, string field, int value)
        {
            var p = so.FindProperty(field);
            if (p != null) p.intValue = value;
        }
    }
}
