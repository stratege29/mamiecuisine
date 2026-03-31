using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Editor tool that builds the Top Bar and Bottom Bar navigation for the
    /// CoteIvoireMap hub screen, then wires all SerializeField references on
    /// CoteIvoireMapUI.
    ///
    /// The bars are siblings of the scroll content inside MapPanel (or SafeArea),
    /// so they do NOT scroll with the map.
    ///
    /// Menu: Mamie Cuisine / Map / Setup Hub Navigation
    /// </summary>
    public static class MapHubSetupEditor
    {
        // ── Reference resolution ─────────────────────────────────────────
        private const float REF_W = 1080f;
        private const float REF_H = 1920f;

        // ── Palette ──────────────────────────────────────────────────────
        private static readonly Color COL_BAR_BG   = new Color(0.29f, 0.18f, 0.04f, 0.80f);
        private static readonly Color COL_GOLD     = new Color(1f, 0.82f, 0.20f, 1f);
        private static readonly Color COL_WHITE    = new Color(1f, 1f, 1f, 1f);
        private static readonly Color COL_FLAME    = new Color(1f, 0.3f, 0.1f, 1f);
        private static readonly Color COL_GREY     = new Color(0.6f, 0.6f, 0.6f, 1f);
        private static readonly Color COL_GREEN    = new Color(0.18f, 0.42f, 0.25f, 1f);

        // ================================================================
        //  MENU ENTRIES
        // ================================================================

        private static bool PlayModeGuard()
        {
            if (!Application.isPlaying) return false;
            EditorUtility.DisplayDialog("Erreur",
                "Quittez le Play Mode avant de lancer cette commande.", "OK");
            return true;
        }

        [MenuItem("Mamie Cuisine/Map/Setup Hub Navigation")]
        public static void SetupHubNavigation()
        {
            if (PlayModeGuard()) return;

            // ── 1. Find the canvas ────────────────────────────────────────
            var canvas = FindInScene("CoteIvoireMap_Canvas");
            if (canvas == null)
            {
                EditorUtility.DisplayDialog("Erreur",
                    "CoteIvoireMap_Canvas introuvable dans la scene.\n\n" +
                    "Executez d'abord:\n  Mamie Cuisine > Map > Build Map UI",
                    "OK");
                return;
            }

            // ── 2. Find the bars' parent (MapPanel or SafeArea) ──────────
            Transform barsParent = FindBarParent(canvas.transform);
            if (barsParent == null)
            {
                EditorUtility.DisplayDialog("Erreur",
                    "Impossible de trouver MapPanel ou SafeArea dans CoteIvoireMap_Canvas.",
                    "OK");
                return;
            }

            // ── 3. Build bars (idempotent) ────────────────────────────────
            bool topCreated    = false;
            bool bottomCreated = false;

            var topBar    = BuildTopBar(barsParent, ref topCreated);
            var bottomBar = BuildBottomBar(barsParent, ref bottomCreated);

            // ── 4. Wire CoteIvoireMapUI ───────────────────────────────────
            WireMapUI(canvas, topBar, bottomBar);

            // ── 5. Mark scene dirty ───────────────────────────────────────
            EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            EditorUtility.DisplayDialog("Hub Navigation Setup",
                $"Navigation hub construite et wiree sur CoteIvoireMapUI:\n\n" +
                $"  TopBar    : {(topCreated    ? "creee" : "existante — mise a jour")}\n" +
                $"  BottomBar : {(bottomCreated ? "creee" : "existante — mise a jour")}\n\n" +
                "Sauvegardez la scene (Ctrl+S) puis testez en Play Mode.",
                "OK");
        }

        // ================================================================
        //  TOP BAR
        // ================================================================

        /// <summary>
        /// Builds: TopBar > SettingsButton, CaurisDisplay, LivesSection, ProfileAvatar.
        /// Anchored to top, 80px height, full width.
        /// </summary>
        private static GameObject BuildTopBar(Transform parent, ref bool created)
        {
            var existing = parent.Find("TopBar");
            if (existing != null)
            {
                Debug.Log("[MapHubSetup] TopBar already exists — skipping creation.");
                return existing.gameObject;
            }

            created = true;
            Undo.SetCurrentGroupName("Build TopBar");
            int undoGroup = Undo.GetCurrentGroup();

            // ── Root bar panel ─────────────────────────────────────────────
            var topBar = MakePanel(parent, "TopBar", COL_BAR_BG,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                Vector2.zero, Vector2.zero);
            Undo.RegisterCreatedObjectUndo(topBar, "Create TopBar");

            var barRect = topBar.GetComponent<RectTransform>();
            barRect.pivot           = new Vector2(0.5f, 1f);
            barRect.anchoredPosition = Vector2.zero;
            barRect.sizeDelta       = new Vector2(0f, 80f);

            // Disable raycast on the bar background itself (only children handle input)
            topBar.GetComponent<Image>().raycastTarget = false;

            // ── SettingsButton (left, 50x50) ────────────────────────────────
            var settingsBtnGO = MakeIconButton(topBar.transform, "SettingsButton",
                COL_GREY, "S",
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(50f, 0f), new Vector2(50f, 50f));

            // ── CaurisDisplay (center-left: icon + amount) ─────────────────
            var caurisDisplay = MakeRect(topBar.transform, "CaurisDisplay",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-120f, 0f), new Vector2(160f, 50f));

            // Gold coin icon placeholder
            var coinIconGO = new GameObject("CoinIcon");
            coinIconGO.transform.SetParent(caurisDisplay, false);
            var coinIconRect = coinIconGO.AddComponent<RectTransform>();
            coinIconRect.anchorMin       = new Vector2(0f, 0.5f);
            coinIconRect.anchorMax       = new Vector2(0f, 0.5f);
            coinIconRect.anchoredPosition = new Vector2(16f, 0f);
            coinIconRect.sizeDelta        = new Vector2(30f, 30f);
            var coinImg = coinIconGO.AddComponent<Image>();
            coinImg.color        = COL_GOLD;
            coinImg.raycastTarget = false;

            var caurisTextGO = MakeLegacyText(caurisDisplay, "AmountText",
                "500", 22, COL_GOLD,
                new Vector2(0.4f, 0f), new Vector2(1f, 1f),
                Vector2.zero, Vector2.zero);

            // ── LivesSection (center-right: flame + count + timer) ──────────
            var livesSection = MakeRect(topBar.transform, "LivesSection",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(80f, 0f), new Vector2(180f, 50f));

            // Flame icon placeholder
            var flameIconGO = new GameObject("FlameIcon");
            flameIconGO.transform.SetParent(livesSection, false);
            var flameIconRect = flameIconGO.AddComponent<RectTransform>();
            flameIconRect.anchorMin       = new Vector2(0f, 0.5f);
            flameIconRect.anchorMax       = new Vector2(0f, 0.5f);
            flameIconRect.anchoredPosition = new Vector2(16f, 0f);
            flameIconRect.sizeDelta        = new Vector2(28f, 28f);
            var flameImg = flameIconGO.AddComponent<Image>();
            flameImg.color        = COL_FLAME;
            flameImg.raycastTarget = false;

            var livesCountGO = MakeLegacyText(livesSection, "LivesCountText",
                "5/5", 18, COL_WHITE,
                new Vector2(0.25f, 0.5f), new Vector2(0.65f, 1f),
                Vector2.zero, Vector2.zero);

            var livesTimerGO = MakeLegacyText(livesSection, "TimerText",
                "PLEIN", 14, COL_GOLD,
                new Vector2(0.25f, 0f), new Vector2(0.65f, 0.5f),
                Vector2.zero, Vector2.zero);

            // ── ProfileAvatar (right, 50x50 circle placeholder) ────────────
            var avatarGO = new GameObject("ProfileAvatar");
            avatarGO.transform.SetParent(topBar.transform, false);
            var avatarRect = avatarGO.AddComponent<RectTransform>();
            avatarRect.anchorMin       = new Vector2(1f, 0.5f);
            avatarRect.anchorMax       = new Vector2(1f, 0.5f);
            avatarRect.pivot           = new Vector2(1f, 0.5f);
            avatarRect.anchoredPosition = new Vector2(-15f, 0f);
            avatarRect.sizeDelta        = new Vector2(50f, 50f);
            var avatarImg = avatarGO.AddComponent<Image>();
            avatarImg.color        = COL_GREY;
            avatarImg.raycastTarget = false;

            Undo.CollapseUndoOperations(undoGroup);

            Debug.Log("[MapHubSetup] TopBar built.");
            return topBar;
        }

        // ================================================================
        //  BOTTOM BAR
        // ================================================================

        /// <summary>
        /// Builds: BottomBar > RecipeBookButton, ShopButton, DailyRewardButton, EventsButton.
        /// Anchored to bottom, 90px height, full width.
        /// Uses HorizontalLayoutGroup for even spacing.
        /// </summary>
        private static GameObject BuildBottomBar(Transform parent, ref bool created)
        {
            var existing = parent.Find("BottomBar");
            if (existing != null)
            {
                Debug.Log("[MapHubSetup] BottomBar already exists — skipping creation.");
                return existing.gameObject;
            }

            created = true;
            Undo.SetCurrentGroupName("Build BottomBar");
            int undoGroup = Undo.GetCurrentGroup();

            // ── Root bar panel ─────────────────────────────────────────────
            var bottomBar = MakePanel(parent, "BottomBar", COL_BAR_BG,
                new Vector2(0f, 0f), new Vector2(1f, 0f),
                Vector2.zero, Vector2.zero);
            Undo.RegisterCreatedObjectUndo(bottomBar, "Create BottomBar");

            var barRect = bottomBar.GetComponent<RectTransform>();
            barRect.pivot           = new Vector2(0.5f, 0f);
            barRect.anchoredPosition = Vector2.zero;
            barRect.sizeDelta       = new Vector2(0f, 90f);

            bottomBar.GetComponent<Image>().raycastTarget = false;

            // ── HorizontalLayoutGroup for even spacing ──────────────────────
            var hlg = bottomBar.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing              = 0f;
            hlg.padding              = new RectOffset(8, 8, 0, 0);
            hlg.childAlignment       = TextAnchor.MiddleCenter;
            hlg.childControlWidth    = true;
            hlg.childControlHeight   = true;
            hlg.childForceExpandWidth  = true;
            hlg.childForceExpandHeight = true;

            // ── Nav buttons (icon + label, stacked vertically) ───────────────
            BuildNavButton(bottomBar.transform, "RecipeBookButton", "R", COL_GOLD,    "Recettes");
            BuildNavButton(bottomBar.transform, "ShopButton",        "B", COL_GOLD,    "Boutique");
            BuildNavButton(bottomBar.transform, "DailyRewardButton", "D", COL_FLAME,   "Bonus");
            BuildNavButton(bottomBar.transform, "EventsButton",      "E", COL_GREEN,   "Events");

            Undo.CollapseUndoOperations(undoGroup);

            Debug.Log("[MapHubSetup] BottomBar built.");
            return bottomBar;
        }

        /// <summary>
        /// Builds a single vertical nav button: container > icon (40x40) + label (Text size 12).
        /// </summary>
        private static GameObject BuildNavButton(Transform parent, string name,
            string iconLetter, Color iconColor, string labelText)
        {
            var container = new GameObject(name);
            container.transform.SetParent(parent, false);
            var containerRect = container.AddComponent<RectTransform>();

            // LayoutElement so HLG respects flex sizing
            var le = container.AddComponent<LayoutElement>();
            le.flexibleWidth = 1f;

            // Transparent background (receives raycast for the Button)
            var bgImg = container.AddComponent<Image>();
            bgImg.color = new Color(0f, 0f, 0f, 0f);

            var btn = container.AddComponent<Button>();
            btn.targetGraphic = bgImg;
            var colors = btn.colors;
            colors.highlightedColor = new Color(1f, 0.9f, 0.6f, 0.25f);
            colors.pressedColor     = new Color(1f, 0.8f, 0.2f, 0.40f);
            btn.colors = colors;

            // VerticalLayoutGroup inside button for icon + label stack
            var vlg = container.AddComponent<VerticalLayoutGroup>();
            vlg.spacing              = 4f;
            vlg.padding              = new RectOffset(0, 0, 8, 8);
            vlg.childAlignment       = TextAnchor.MiddleCenter;
            vlg.childControlWidth    = false;
            vlg.childControlHeight   = false;
            vlg.childForceExpandWidth  = false;
            vlg.childForceExpandHeight = false;

            // Icon (40x40 placeholder)
            var iconGO = new GameObject("Icon");
            iconGO.transform.SetParent(container.transform, false);
            var iconRect = iconGO.AddComponent<RectTransform>();
            iconRect.sizeDelta = new Vector2(40f, 40f);
            var iconImg = iconGO.AddComponent<Image>();
            iconImg.color        = iconColor;
            iconImg.raycastTarget = false;

            var iconTextGO = new GameObject("IconLabel");
            iconTextGO.transform.SetParent(iconGO.transform, false);
            var iconTextRect = iconTextGO.AddComponent<RectTransform>();
            iconTextRect.anchorMin       = Vector2.zero;
            iconTextRect.anchorMax       = Vector2.one;
            iconTextRect.offsetMin       = Vector2.zero;
            iconTextRect.offsetMax       = Vector2.zero;
            var iconText = iconTextGO.AddComponent<Text>();
            iconText.text             = iconLetter;
            iconText.fontSize         = 20;
            iconText.color            = COL_WHITE;
            iconText.alignment        = TextAnchor.MiddleCenter;
            iconText.fontStyle        = FontStyle.Bold;
            iconText.raycastTarget    = false;
            iconText.horizontalOverflow = HorizontalWrapMode.Overflow;
            iconText.verticalOverflow   = VerticalWrapMode.Overflow;

            // Label (Text size 12, white)
            var labelGO = new GameObject("Label");
            labelGO.transform.SetParent(container.transform, false);
            var labelRect = labelGO.AddComponent<RectTransform>();
            labelRect.sizeDelta = new Vector2(90f, 20f);
            var labelText_ = labelGO.AddComponent<Text>();
            labelText_.text             = labelText;
            labelText_.fontSize         = 12;
            labelText_.color            = COL_WHITE;
            labelText_.alignment        = TextAnchor.MiddleCenter;
            labelText_.horizontalOverflow = HorizontalWrapMode.Overflow;
            labelText_.verticalOverflow   = VerticalWrapMode.Overflow;
            labelText_.raycastTarget      = false;

            return container;
        }

        // ================================================================
        //  WIRING
        // ================================================================

        private static void WireMapUI(GameObject canvas, GameObject topBar, GameObject bottomBar)
        {
            var mapUIType = FindType("CoteIvoireMapUI");
            if (mapUIType == null)
            {
                Debug.LogWarning("[MapHubSetup] CoteIvoireMapUI type not found — skipping wiring.");
                return;
            }

            var mapUI = canvas.GetComponent(mapUIType);
            if (mapUI == null)
            {
                Debug.LogWarning("[MapHubSetup] CoteIvoireMapUI component not found on canvas — skipping wiring.");
                return;
            }

            var so = new SerializedObject(mapUI);

            // ── Top bar fields ──────────────────────────────────────────────
            WireField(so, "_topBar", topBar);

            var caurisDisplay = topBar.transform.Find("CaurisDisplay");
            if (caurisDisplay != null)
                WireField(so, "_caurisDisplay", caurisDisplay.gameObject);

            var livesSection = topBar.transform.Find("LivesSection");
            if (livesSection != null)
                WireField(so, "_livesDisplay", livesSection.gameObject);

            var settingsBtn = topBar.transform.Find("SettingsButton");
            if (settingsBtn != null)
                WireField(so, "_settingsButton", settingsBtn.GetComponent<Button>());

            var avatar = topBar.transform.Find("ProfileAvatar");
            if (avatar != null)
                WireField(so, "_profileAvatar", avatar.GetComponent<Image>());

            // ── Bottom bar fields ───────────────────────────────────────────
            WireField(so, "_bottomBar", bottomBar);

            var recipeBtn = bottomBar.transform.Find("RecipeBookButton");
            if (recipeBtn != null)
                WireField(so, "_recipeBookButton", recipeBtn.GetComponent<Button>());

            var shopBtn = bottomBar.transform.Find("ShopButton");
            if (shopBtn != null)
                WireField(so, "_shopButton", shopBtn.GetComponent<Button>());

            var dailyBtn = bottomBar.transform.Find("DailyRewardButton");
            if (dailyBtn != null)
                WireField(so, "_dailyRewardButton", dailyBtn.GetComponent<Button>());

            var eventsBtn = bottomBar.transform.Find("EventsButton");
            if (eventsBtn != null)
                WireField(so, "_eventsButton", eventsBtn.GetComponent<Button>());

            // ── Sub-screen references (scene search) ────────────────────────
            WireSubScreen(so, "_settingsScreen",    "SettingsScreenUI");
            WireSubScreen(so, "_recipeBookScreen",  "CahierRecettesUI");
            WireSubScreen(so, "_shopScreen",        "ShopScreenUI");

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(mapUI);

            Debug.Log("[MapHubSetup] CoteIvoireMapUI wired.");
        }

        /// <summary>
        /// Finds a MonoBehaviour by type name in the scene (including inactive objects)
        /// and wires its GameObject into the given SerializedObject field.
        /// </summary>
        private static void WireSubScreen(SerializedObject so, string fieldName, string typeName)
        {
            var type = FindType(typeName);
            if (type == null)
            {
                Debug.LogWarning($"[MapHubSetup] Type '{typeName}' not found — '{fieldName}' not wired.");
                return;
            }

            var all = UnityEngine.Object.FindObjectsByType(type,
                FindObjectsInactive.Include, FindObjectsSortMode.None);

            if (all == null || all.Length == 0)
            {
                Debug.LogWarning($"[MapHubSetup] No '{typeName}' found in scene — '{fieldName}' not wired.");
                return;
            }

            var comp = all[0] as Component;
            if (comp != null)
                WireField(so, fieldName, comp.gameObject);
        }

        // ================================================================
        //  UI PRIMITIVE HELPERS
        // ================================================================

        private static GameObject MakePanel(Transform parent, string name, Color color,
            Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin       = anchorMin;
            rect.anchorMax       = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta        = sizeDelta;
            go.AddComponent<Image>().color = color;
            return go;
        }

        private static RectTransform MakeRect(Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin       = anchorMin;
            rect.anchorMax       = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta        = sizeDelta;
            return rect;
        }

        private static GameObject MakeLegacyText(Transform parent, string name,
            string text, int fontSize, Color color,
            Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin       = anchorMin;
            rect.anchorMax       = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta        = sizeDelta;

            var t = go.AddComponent<Text>();
            t.text              = text;
            t.fontSize          = fontSize;
            t.color             = color;
            t.alignment         = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow   = VerticalWrapMode.Overflow;
            t.raycastTarget      = false;
            return go;
        }

        /// <summary>
        /// Creates a 50x50 circular-ish button with a single-letter placeholder label.
        /// Pivot and anchor set to the given anchor values.
        /// </summary>
        private static GameObject MakeIconButton(Transform parent, string name,
            Color bgColor, string letter,
            Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin       = anchorMin;
            rect.anchorMax       = anchorMax;
            rect.pivot           = new Vector2(0f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta        = sizeDelta;

            var img = go.AddComponent<Image>();
            img.color = bgColor;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.highlightedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.pressedColor     = new Color(0.5f, 0.5f, 0.5f);
            btn.colors = colors;

            // Label inside
            MakeLegacyText(go.transform, "Label",
                letter, 20, COL_WHITE,
                Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);

            return go;
        }

        // ================================================================
        //  UTILITY HELPERS
        // ================================================================

        private static void WireField(SerializedObject so, string fieldName, UnityEngine.Object obj)
        {
            if (obj == null) return;
            var prop = so.FindProperty(fieldName);
            if (prop != null)
                prop.objectReferenceValue = obj;
            else
                Debug.LogWarning($"[MapHubSetup] Field '{fieldName}' not found on " +
                                 $"{so.targetObject.GetType().Name}");
        }

        private static GameObject FindInScene(string goName)
        {
            var go = GameObject.Find(goName);
            if (go != null) return go;

            var all = Resources.FindObjectsOfTypeAll<GameObject>();
            return Array.Find(all, g => g.name == goName && g.scene.IsValid());
        }

        private static Type FindType(string typeName) =>
            AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a =>
                {
                    try { return a.GetTypes(); }
                    catch { return Type.EmptyTypes; }
                })
                .FirstOrDefault(t => t.Name == typeName &&
                                     typeof(Component).IsAssignableFrom(t));

        /// <summary>
        /// Walks up from SafeArea or MapPanel to find the best parent for the bars.
        /// Priority: MapPanel (direct child of SafeArea) > SafeArea.
        /// The bars must be siblings of ScrollView so they do not scroll.
        /// </summary>
        private static Transform FindBarParent(Transform canvasRoot)
        {
            // Check SafeArea > MapPanel (the layout built by MapPrefabWiringEditor)
            var safeArea = canvasRoot.Find("SafeArea");
            if (safeArea != null)
            {
                var mapPanel = safeArea.Find("MapPanel");
                if (mapPanel != null) return mapPanel;
                return safeArea;
            }

            // Fallback: look for MapPanel anywhere one level deep
            for (int i = 0; i < canvasRoot.childCount; i++)
            {
                var child = canvasRoot.GetChild(i);
                if (child.name == "MapPanel") return child;
            }

            // Last resort: canvas root itself
            return canvasRoot;
        }
    }
}
