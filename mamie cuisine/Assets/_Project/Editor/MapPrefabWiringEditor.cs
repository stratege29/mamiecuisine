using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Editor tool that builds the "Cahier de Mamie" (cookbook-style) map UI hierarchy
    /// in the scene and wires all SerializeField references on CoteIvoireMapUI,
    /// MapNodeUI, and LevelInfoPopupUI.
    ///
    /// The map is styled as a grandmother's recipe notebook — level nodes are recipe
    /// cards pinned with tape, arranged in a 2-column grid on ruled paper, with
    /// chapter dividers between zones. Each card has a slight organic rotation.
    ///
    /// Menu: Mamie Cuisine / Map / ...
    /// </summary>
    public static class MapPrefabWiringEditor
    {
        // ── Reference resolution ────────────────────────────────────────
        private const float REF_W = 1080f;
        private const float REF_H = 1920f;
        private const int TOTAL_LEVELS = 50;

        // ── Zone boundaries ─────────────────────────────────────────────
        private const int ZONE_1_END = 10;
        private const int ZONE_2_END = 15;
        private const int ZONE_3_END = 25;
        private const int ZONE_4_END = 35;

        // ── Cahier de Mamie Palette ────────────────────────────────────
        private static readonly Color COL_PAGE_BG       = new(0.96f, 0.93f, 0.87f, 1f); // Old paper
        private static readonly Color COL_HEADER_BG     = new(0.55f, 0.35f, 0.18f, 0.95f); // Leather brown
        private static readonly Color COL_WHITE          = Color.white;
        private static readonly Color COL_INK            = new(0.25f, 0.15f, 0.08f); // Dark ink
        private static readonly Color COL_INK_LIGHT      = new(0.45f, 0.32f, 0.18f); // Faded ink
        private static readonly Color COL_DARK_BROWN     = new(0.3f, 0.2f, 0.1f); // Legacy popup text
        private static readonly Color COL_CARD_BG        = new(1f, 0.98f, 0.94f, 1f); // Recipe card paper
        private static readonly Color COL_CARD_SHADOW    = new(0.35f, 0.25f, 0.15f, 0.15f); // Soft drop shadow
        private static readonly Color COL_LOCK           = new(0.75f, 0.70f, 0.62f, 0.85f); // Parchment lock
        private static readonly Color COL_GLOW           = new(0.95f, 0.75f, 0.15f, 0.45f); // Golden glow
        private static readonly Color COL_STAR           = new(0.95f, 0.75f, 0.15f); // Gold star
        private static readonly Color COL_TAPE           = new(0.85f, 0.78f, 0.55f, 0.7f); // Scotch tape
        private static readonly Color COL_RULED_LINE     = new(0.75f, 0.82f, 0.90f, 0.25f); // Faint blue lines
        private static readonly Color COL_DIVIDER_BG     = new(0.55f, 0.35f, 0.18f, 0.9f); // Chapter divider
        private static readonly Color COL_DIVIDER_LINE   = new(0.8f, 0.55f, 0.25f, 0.6f); // Divider accent
        private static readonly Color COL_RIBBON         = new(0.8f, 0.25f, 0.15f, 0.9f); // Red ribbon marker
        private static readonly Color COL_POPUP_BG       = new(1f, 0.97f, 0.90f, 0.98f);
        private static readonly Color COL_PLAY_BTN       = new(0.2f, 0.75f, 0.3f);
        private static readonly Color COL_CLOSE_BTN      = new(0.8f, 0.3f, 0.2f);
        private static readonly Color COL_VIEWPORT_MASK  = new(0f, 0f, 0f, 0.01f);
        private static readonly Color COL_GO_BTN         = new(0.55f, 0.35f, 0.18f, 0.92f); // GoTo button

        // Zone accent colors (tint on cards per chapter)
        private static readonly Color COL_ZONE_1 = new(0.95f, 0.85f, 0.55f); // Gold/Abidjan
        private static readonly Color COL_ZONE_2 = new(0.65f, 0.82f, 0.55f); // Green/Intérieur
        private static readonly Color COL_ZONE_3 = new(0.55f, 0.72f, 0.88f); // Blue/Centre-Ouest
        private static readonly Color COL_ZONE_4 = new(0.92f, 0.65f, 0.45f); // Orange/Nord-Est
        private static readonly Color COL_ZONE_5 = new(0.82f, 0.55f, 0.78f); // Purple/Avancé

        // Card dimensions
        private const float CARD_W = 210f;
        private const float CARD_H = 260f;
        private const float ROW_SPACING = 290f;
        private const float COL_OFFSET = 140f;
        private const float CHAPTER_H = 100f;

        // Deterministic rotations per card (seeded from level number for consistency)
        private static float CardRotation(int levelNum)
        {
            // Simple deterministic pseudo-random from level number
            float t = Mathf.Sin(levelNum * 127.1f + 311.7f);
            return t * 3.5f; // -3.5° to +3.5°
        }

        // ── TMP type (reflection to avoid assembly dep) ─────────────────
        private static Type _tmpType;
        private static Type TmpType => _tmpType ??= FindType("TextMeshProUGUI");

        // ── City names ──────────────────────────────────────────────────
        private static readonly string[] CityNames =
        {
            // Zone 1 - Abidjan (1-10)
            "Cocody", "Treichville", "Adjame", "Yopougon", "Marcory",
            "Abobo", "Port-Bouet", "Plateau", "Koumassi", "Vridi",
            // Zone 2 - Interieur (11-15)
            "Bouake", "Korhogo", "Man", "Daloa", "Bondoukou",
            // Zone 3 - Centre-Ouest (16-25)
            "San-Pedro", "Gagnoa", "Divo", "Soubre", "San-Pedro",
            "Gagnoa", "Divo", "Soubre", "San-Pedro", "Gagnoa",
            // Zone 4 - Nord-Est (26-35)
            "Odienne", "Boundiali", "Ferkessedougou", "Korhogo", "Odienne",
            "Bondoukou", "Ferkessedougou", "Korhogo", "Boundiali", "Bondoukou",
            // Zone 5 - Avance (36-50)
            "Yamoussoukro", "Bouake", "Abidjan", "Adjame", "Treichville",
            "Yamoussoukro", "Bouake", "Sassandra", "Cocody", "Bouake",
            "Plateau", "Grand-Bassam", "Marcory", "Yamoussoukro", "Abidjan"
        };

        // ================================================================
        //  MENU ENTRIES
        // ================================================================

        private static bool PlayModeGuard()
        {
            if (!Application.isPlaying) return false;
            EditorUtility.DisplayDialog("Erreur", "Quittez le Play Mode avant de lancer cette commande.", "OK");
            return true;
        }

        [MenuItem("Mamie Cuisine/Map/Build Map UI")]
        public static void BuildMapUI()
        {
            if (PlayModeGuard()) return;

            // Clean existing map canvas
            var existingMap = FindInScene("CoteIvoireMap_Canvas");
            if (existingMap != null)
            {
                Undo.DestroyObjectImmediate(existingMap);
                Debug.Log("[MapPrefabWiring] Destroyed existing CoteIvoireMap_Canvas.");
            }

            // Build everything
            var canvas = CreateMapCanvas();
            var safeArea = BuildSafeArea(canvas.transform);

            // Map panel (root container — old paper background)
            var mapPanel = MakePanel(safeArea.transform, "MapPanel", COL_PAGE_BG,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Add CanvasGroup for DOTween fade animations
            if (mapPanel.GetComponent<CanvasGroup>() == null)
                mapPanel.AddComponent<CanvasGroup>();

            // Top bar (avatar, cauris, lives, settings)
            var (topBar, caurisDisplay, livesDisplay, settingsBtn, profileAvatar)
                = BuildTopBar(mapPanel.transform);

            // Back button
            var backButton = BuildBackButton(mapPanel.transform);

            // Scroll area with nodes
            var (scrollRect, mapContent, levelNodes) = BuildScrollArea(mapPanel.transform);

            // Level info popup
            var popup = BuildLevelInfoPopup(mapPanel.transform);

            // "Go to current level" floating button (bottom-right)
            var goToBtn = BuildGoToCurrentButton(mapPanel.transform);

            // Bottom bar (recettes, boutique, bonus, events)
            var (bottomBar, recipeBtn, shopBtn, dailyBtn, eventsBtn)
                = BuildBottomBar(mapPanel.transform);

            // Add CoteIvoireMapUI component and wire
            var mapUIType = FindType("CoteIvoireMapUI");
            if (mapUIType != null)
            {
                // Remove old component if exists on canvas
                var oldComp = canvas.GetComponent(mapUIType);
                if (oldComp != null)
                    UnityEngine.Object.DestroyImmediate(oldComp);

                var mapUI = canvas.AddComponent(mapUIType);
                var so = new SerializedObject(mapUI);

                WireField(so, "_mapPanel", mapPanel);
                WireField(so, "_mapContent", mapContent);
                WireField(so, "_scrollRect", scrollRect);
                WireField(so, "_mapCanvasGroup", mapPanel.GetComponent<CanvasGroup>());
                WireField(so, "_backButton", backButton.GetComponent<Button>());
                WireField(so, "_levelInfoPopup", popup.GetComponent(FindType("LevelInfoPopupUI")));
                WireField(so, "_goToCurrentButton", goToBtn.GetComponent<Button>());

                // Top bar
                WireField(so, "_topBar", topBar);
                WireField(so, "_caurisDisplay", caurisDisplay);
                WireField(so, "_livesDisplay", livesDisplay);
                WireField(so, "_settingsButton", settingsBtn.GetComponent<Button>());
                WireField(so, "_profileAvatar", profileAvatar.GetComponent<Image>());

                // Bottom bar
                WireField(so, "_bottomBar", bottomBar);
                WireField(so, "_recipeBookButton", recipeBtn.GetComponent<Button>());
                WireField(so, "_shopButton", shopBtn.GetComponent<Button>());
                WireField(so, "_dailyRewardButton", dailyBtn.GetComponent<Button>());
                WireField(so, "_eventsButton", eventsBtn.GetComponent<Button>());

                // Zone name — find in TopBar now (moved from old Header)
                var zoneNameTF = topBar.transform.Find("ZoneName");
                if (zoneNameTF != null && TmpType != null)
                    WireField(so, "_zoneNameText", zoneNameTF.GetComponent(TmpType));

                // Wire _levelNodes array
                var nodesProp = so.FindProperty("_levelNodes");
                if (nodesProp != null)
                {
                    var mapNodeType = FindType("MapNodeUI");
                    nodesProp.arraySize = levelNodes.Length;
                    for (int i = 0; i < levelNodes.Length; i++)
                    {
                        nodesProp.GetArrayElementAtIndex(i).objectReferenceValue =
                            mapNodeType != null ? levelNodes[i].GetComponent(mapNodeType) : null;
                    }
                }

                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(mapUI);
            }

            // Performance: disable RaycastTarget on non-interactive elements
            int raycastsDisabled = DisableUnnecessaryRaycastTargets(canvas.transform);
            Debug.Log($"[MapPrefabWiring] Disabled RaycastTarget on {raycastsDisabled} non-interactive elements.");

            // Mark scene dirty
            MarkDirty(canvas);

            EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            EditorUtility.DisplayDialog("Cahier de Mamie - Build Complete",
                $"Le Cahier de Mamie construit et wire:\n\n" +
                $"- {TOTAL_LEVELS} fiches recettes (recipe cards)\n" +
                $"- 5 separateurs de chapitre\n" +
                $"- Lignes de cahier (notebook ruled lines)\n" +
                $"- TopBar (avatar, cauris, vies, reglages)\n" +
                $"- BottomBar (recettes, boutique, bonus, events)\n" +
                $"- LevelInfoPopup\n" +
                $"- Bouton 'Ma recette' (go to current)\n" +
                $"- {raycastsDisabled} RaycastTargets desactives (perf)\n\n" +
                "Sauvegardez la scene (Ctrl+S) puis testez en Play Mode.",
                "OK");
        }

        [MenuItem("Mamie Cuisine/Map/Clean Old Map Objects")]
        public static void CleanOldMapObjects()
        {
            if (PlayModeGuard()) return;

            int count = 0;
            string[] oldNames = { "CoteIvoireMap_Canvas", "Canvas_Map" };
            foreach (var name in oldNames)
            {
                var go = FindInScene(name);
                if (go != null)
                {
                    Undo.DestroyObjectImmediate(go);
                    count++;
                }
            }

            // Also clean any CoteIvoireMapUI component on other objects
            var mapUIType = FindType("CoteIvoireMapUI");
            if (mapUIType != null)
            {
                var all = UnityEngine.Object.FindObjectsByType(mapUIType, FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var comp in all)
                {
                    var mb = comp as MonoBehaviour;
                    if (mb != null && mb.gameObject.name != "CoteIvoireMap_Canvas")
                    {
                        Debug.Log($"[MapCleanup] Removing stale CoteIvoireMapUI on '{mb.gameObject.name}'");
                        Undo.DestroyObjectImmediate(comp);
                        count++;
                    }
                }
            }

            EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            EditorUtility.DisplayDialog("Map Cleanup",
                $"{count} ancien(s) objet(s) Map supprime(s).", "OK");
        }

        // ================================================================
        //  BUILDERS
        // ================================================================

        private static GameObject CreateMapCanvas()
        {
            var go = new GameObject("CoteIvoireMap_Canvas");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 15;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(REF_W, REF_H);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();

            return go;
        }

        private static RectTransform BuildSafeArea(Transform parent)
        {
            var safeArea = MakeRect(parent, "SafeArea",
                Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);

            var safeAreaType = FindType("SafeAreaHandler");
            if (safeAreaType != null)
                safeArea.gameObject.AddComponent(safeAreaType);

            return safeArea;
        }

        /// <summary>
        /// Builds the top bar — leather-brown strip styled as the notebook cover edge.
        ///
        /// Layout (left to right):
        ///   [Avatar]  [Zone name / Cahier title]  [Cauris] [Lives] [Settings]
        /// </summary>
        private static (GameObject topBar, GameObject caurisDisplay, GameObject livesDisplay,
                         GameObject settingsBtn, GameObject profileAvatar)
            BuildTopBar(Transform parent)
        {
            // ── Container ──
            var topBar = MakePanel(parent, "TopBar", COL_HEADER_BG,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                Vector2.zero, new Vector2(0f, 110f));
            var topBarRect = topBar.GetComponent<RectTransform>();
            topBarRect.pivot = new Vector2(0.5f, 1f);
            topBarRect.anchoredPosition = Vector2.zero;
            topBarRect.offsetMin = new Vector2(0f, topBarRect.offsetMin.y);
            topBarRect.offsetMax = new Vector2(0f, 0f);

            // ── Profile avatar (left) ──
            var avatarGO = new GameObject("ProfileAvatar");
            avatarGO.transform.SetParent(topBar.transform, false);
            var avatarRect = avatarGO.AddComponent<RectTransform>();
            avatarRect.anchorMin = new Vector2(0f, 0f);
            avatarRect.anchorMax = new Vector2(0f, 1f);
            avatarRect.pivot = new Vector2(0f, 0.5f);
            avatarRect.anchoredPosition = new Vector2(12f, 0f);
            avatarRect.sizeDelta = new Vector2(70f, 70f);
            var avatarImg = avatarGO.AddComponent<Image>();
            avatarImg.color = new Color(0.85f, 0.70f, 0.50f, 1f); // Placeholder tan circle
            // Avatar border ring
            var avatarBorderGO = new GameObject("AvatarBorder");
            avatarBorderGO.transform.SetParent(avatarGO.transform, false);
            var borderRect = avatarBorderGO.AddComponent<RectTransform>();
            borderRect.anchorMin = new Vector2(-0.06f, -0.06f);
            borderRect.anchorMax = new Vector2(1.06f, 1.06f);
            borderRect.offsetMin = Vector2.zero;
            borderRect.offsetMax = Vector2.zero;
            var borderImg = avatarBorderGO.AddComponent<Image>();
            borderImg.color = new Color(1f, 0.9f, 0.7f, 0.6f);
            borderImg.raycastTarget = false;
            avatarBorderGO.transform.SetAsFirstSibling();

            // ── Title / Zone name (center-left) ──
            var titleGO = MakeTMPText(topBar.transform, "CahierTitle",
                "Le Cahier de Mamie", 22, COL_WHITE,
                new Vector2(0f, 0.50f), new Vector2(1f, 0.95f));
            var titleTMP = titleGO.GetComponent<TextMeshProUGUI>();
            titleTMP.fontStyle = FontStyles.Italic;
            var titleRect = titleGO.GetComponent<RectTransform>();
            titleRect.offsetMin = new Vector2(90f, 0f);
            titleRect.offsetMax = new Vector2(-200f, 0f);
            titleTMP.alignment = TextAlignmentOptions.Left;

            var zoneGO = MakeTMPText(topBar.transform, "ZoneName",
                "Abidjan", 16, new Color(1f, 0.9f, 0.7f, 0.8f),
                new Vector2(0f, 0.10f), new Vector2(1f, 0.50f));
            var zoneRect = zoneGO.GetComponent<RectTransform>();
            zoneRect.offsetMin = new Vector2(90f, 0f);
            zoneRect.offsetMax = new Vector2(-200f, 0f);
            var zoneTMP = zoneGO.GetComponent<TextMeshProUGUI>();
            zoneTMP.fontStyle = FontStyles.Italic;
            zoneTMP.alignment = TextAlignmentOptions.Left;

            // ── Settings button (far right) ──
            var settingsBtnGO = MakePanel(topBar.transform, "SettingsBtn",
                new Color(0.45f, 0.28f, 0.12f, 0.85f),
                new Vector2(1f, 0f), new Vector2(1f, 1f),
                Vector2.zero, new Vector2(55f, 0f));
            var settingsRect = settingsBtnGO.GetComponent<RectTransform>();
            settingsRect.pivot = new Vector2(1f, 0.5f);
            settingsRect.anchoredPosition = new Vector2(-10f, 0f);
            settingsRect.sizeDelta = new Vector2(55f, 55f);
            settingsBtnGO.AddComponent<Button>().targetGraphic = settingsBtnGO.GetComponent<Image>();
            var settingsIconGO = MakeTMPText(settingsBtnGO.transform, "Icon",
                "\u2699", 30, COL_WHITE);

            // ── Lives display (right side, before settings) ──
            var livesGO = new GameObject("LivesDisplay");
            livesGO.transform.SetParent(topBar.transform, false);
            var livesRect = livesGO.AddComponent<RectTransform>();
            livesRect.anchorMin = new Vector2(1f, 0.15f);
            livesRect.anchorMax = new Vector2(1f, 0.85f);
            livesRect.pivot = new Vector2(1f, 0.5f);
            livesRect.anchoredPosition = new Vector2(-75f, 0f);
            livesRect.sizeDelta = new Vector2(130f, 0f);

            // Lives container bg
            var livesBgGO = MakePanel(livesGO.transform, "Bg",
                new Color(0.40f, 0.22f, 0.10f, 0.7f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            SetAnchorsStretched(livesBgGO);

            // Heart icon
            var heartGO = MakeTMPText(livesGO.transform, "HeartIcon",
                "\u2764", 20, new Color(0.95f, 0.30f, 0.25f),
                new Vector2(0.02f, 0f), new Vector2(0.30f, 1f));

            // Lives count text
            var livesTextGO = MakeTMPText(livesGO.transform, "Count",
                "5/5", 18, COL_WHITE,
                new Vector2(0.30f, 0.15f), new Vector2(0.98f, 0.85f));
            var livesTMP = livesTextGO.GetComponent<TextMeshProUGUI>();
            livesTMP.alignment = TextAlignmentOptions.Left;

            // Wire LivesDisplayUI component
            var livesUIType = FindType("LivesDisplayUI");
            if (livesUIType != null)
            {
                var livesUI = livesGO.AddComponent(livesUIType);
                var lso = new SerializedObject(livesUI);
                // Timer text — reuse the count text for now
                WireTMPField(lso, "_timerText", livesTextGO);
                lso.ApplyModifiedProperties();
                EditorUtility.SetDirty(livesUI);
            }

            // ── Cauris display (right side, before lives) ──
            var caurisGO = new GameObject("CaurisDisplay");
            caurisGO.transform.SetParent(topBar.transform, false);
            var caurisRect = caurisGO.AddComponent<RectTransform>();
            caurisRect.anchorMin = new Vector2(1f, 0.15f);
            caurisRect.anchorMax = new Vector2(1f, 0.85f);
            caurisRect.pivot = new Vector2(1f, 0.5f);
            caurisRect.anchoredPosition = new Vector2(-210f, 0f);
            caurisRect.sizeDelta = new Vector2(130f, 0f);

            // Cauris container bg
            var caurisBgGO = MakePanel(caurisGO.transform, "Bg",
                new Color(0.40f, 0.22f, 0.10f, 0.7f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            SetAnchorsStretched(caurisBgGO);

            // Cauris icon (shell symbol)
            var caurisIconGO = MakeTMPText(caurisGO.transform, "Icon",
                "\uD83D\uDC1A", 18, new Color(0.95f, 0.80f, 0.30f),
                new Vector2(0.02f, 0f), new Vector2(0.25f, 1f));

            // Cauris amount text
            var caurisTextGO = MakeTMPText(caurisGO.transform, "Amount",
                "500", 20, COL_WHITE,
                new Vector2(0.25f, 0.15f), new Vector2(0.98f, 0.85f));
            var caurisTMP = caurisTextGO.GetComponent<TextMeshProUGUI>();
            caurisTMP.alignment = TextAlignmentOptions.Left;
            caurisTMP.fontStyle = FontStyles.Bold;

            // Wire CaurisDisplayUI component
            var caurisUIType = FindType("CaurisDisplayUI");
            if (caurisUIType != null)
            {
                var caurisUI = caurisGO.AddComponent(caurisUIType);
                var cso = new SerializedObject(caurisUI);
                WireTMPField(cso, "_balanceText", caurisTextGO);
                cso.ApplyModifiedProperties();
                EditorUtility.SetDirty(caurisUI);
            }

            return (topBar, caurisGO, livesGO, settingsBtnGO, avatarGO);
        }

        private static GameObject BuildBackButton(Transform parent)
        {
            var btnGO = MakePanel(parent, "BackButton", new Color(0.5f, 0.35f, 0.2f, 0.9f),
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(50f, -45f), new Vector2(80f, 40f));
            btnGO.AddComponent<Button>();

            var textGO = MakeLegacyText(btnGO.transform, "Text",
                "< Retour", 20, COL_WHITE,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(80f, 40f));

            return btnGO;
        }

        /// <summary>
        /// Floating "Go to current level" button — appears at bottom-right when
        /// the player scrolls away from their current level.
        /// </summary>
        private static GameObject BuildGoToCurrentButton(Transform parent)
        {
            var btnGO = MakePanel(parent, "GoToCurrentBtn", COL_GO_BTN,
                new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-15f, 95f), new Vector2(140f, 44f));
            var btnRect = btnGO.GetComponent<RectTransform>();
            btnRect.pivot = new Vector2(1f, 0f);

            btnGO.AddComponent<Button>();

            // Add rounded-ish CanvasGroup for fade
            var cg = btnGO.AddComponent<CanvasGroup>();
            cg.alpha = 0f; // Hidden by default — shown via script

            // Arrow + text
            var textGO = MakeTMPText(btnGO.transform, "Text",
                "\u25BC Ma recette", 14, COL_WHITE,
                Vector2.zero, Vector2.one);

            return btnGO;
        }

        /// <summary>
        /// Builds the bottom navigation bar — 4 tabs styled as notebook page tabs.
        ///
        /// Layout (left to right):
        ///   [Recettes]  [Boutique]  [Bonus]  [Events]
        /// </summary>
        private static (GameObject bottomBar, GameObject recipeBtn, GameObject shopBtn,
                         GameObject dailyBtn, GameObject eventsBtn)
            BuildBottomBar(Transform parent)
        {
            // ── Container ──
            var bottomBar = MakePanel(parent, "BottomBar",
                new Color(0.55f, 0.35f, 0.18f, 0.95f),
                new Vector2(0f, 0f), new Vector2(1f, 0f),
                Vector2.zero, new Vector2(0f, 80f));
            var barRect = bottomBar.GetComponent<RectTransform>();
            barRect.pivot = new Vector2(0.5f, 0f);
            barRect.anchoredPosition = Vector2.zero;
            barRect.offsetMin = new Vector2(0f, 0f);
            barRect.offsetMax = new Vector2(0f, 80f);

            // Accent line on top of the bar
            var topAccent = new GameObject("TopAccent");
            topAccent.transform.SetParent(bottomBar.transform, false);
            var accentRect = topAccent.AddComponent<RectTransform>();
            accentRect.anchorMin = new Vector2(0f, 1f);
            accentRect.anchorMax = new Vector2(1f, 1f);
            accentRect.pivot = new Vector2(0.5f, 1f);
            accentRect.anchoredPosition = Vector2.zero;
            accentRect.sizeDelta = new Vector2(0f, 3f);
            var accentImg = topAccent.AddComponent<Image>();
            accentImg.color = new Color(0.8f, 0.55f, 0.25f, 0.7f);
            accentImg.raycastTarget = false;

            // Tab data: name, icon, label
            var tabs = new[]
            {
                (name: "RecipesBtn",  icon: "\uD83D\uDCD6", label: "Recettes"),
                (name: "ShopBtn",     icon: "\uD83D\uDED2", label: "Boutique"),
                (name: "DailyBtn",    icon: "\uD83C\uDF81", label: "Bonus"),
                (name: "EventsBtn",   icon: "\uD83C\uDFC6", label: "Events"),
            };

            var tabButtons = new GameObject[4];

            for (int i = 0; i < tabs.Length; i++)
            {
                float xMin = i * 0.25f;
                float xMax = (i + 1) * 0.25f;

                // Tab button container
                var tabGO = MakePanel(bottomBar.transform, tabs[i].name,
                    new Color(0.50f, 0.30f, 0.14f, 0.5f),
                    new Vector2(xMin + 0.005f, 0.08f),
                    new Vector2(xMax - 0.005f, 0.92f),
                    Vector2.zero, Vector2.zero);
                SetAnchorsStretched(tabGO);

                var tabBtn = tabGO.AddComponent<Button>();
                tabBtn.targetGraphic = tabGO.GetComponent<Image>();
                var btnColors = tabBtn.colors;
                btnColors.highlightedColor = new Color(0.60f, 0.40f, 0.20f, 0.8f);
                btnColors.pressedColor = new Color(0.70f, 0.50f, 0.25f, 0.9f);
                tabBtn.colors = btnColors;

                // Icon (emoji/symbol)
                var iconGO = MakeTMPText(tabGO.transform, "Icon",
                    tabs[i].icon, 24, COL_WHITE,
                    new Vector2(0f, 0.35f), new Vector2(1f, 0.95f));

                // Label
                var labelGO = MakeTMPText(tabGO.transform, "Label",
                    tabs[i].label, 12, new Color(1f, 0.9f, 0.75f, 0.9f),
                    new Vector2(0f, 0.0f), new Vector2(1f, 0.38f));
                var labelTMP = labelGO.GetComponent<TextMeshProUGUI>();
                labelTMP.fontStyle = FontStyles.Bold;

                tabButtons[i] = tabGO;
            }

            return (bottomBar, tabButtons[0], tabButtons[1], tabButtons[2], tabButtons[3]);
        }

        private static (ScrollRect scrollRect, RectTransform mapContent, GameObject[] nodes)
            BuildScrollArea(Transform parent)
        {
            // Scroll area
            var scrollGO = new GameObject("ScrollView");
            scrollGO.transform.SetParent(parent, false);
            var scrollRectComp = scrollGO.AddComponent<RectTransform>();
            // Stretch between bottom bar (80px) and top bar (110px)
            scrollRectComp.anchorMin = Vector2.zero;
            scrollRectComp.anchorMax = Vector2.one;
            scrollRectComp.offsetMin = new Vector2(0f, 80f);   // above bottom bar
            scrollRectComp.offsetMax = new Vector2(0f, -110f); // below top bar

            var scrollRect = scrollGO.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;

            // Viewport
            var viewportGO = new GameObject("Viewport");
            viewportGO.transform.SetParent(scrollGO.transform, false);
            var vpRect = viewportGO.AddComponent<RectTransform>();
            vpRect.anchorMin = Vector2.zero;
            vpRect.anchorMax = Vector2.one;
            vpRect.offsetMin = Vector2.zero;
            vpRect.offsetMax = Vector2.zero;
            var vpImg = viewportGO.AddComponent<Image>();
            vpImg.color = COL_VIEWPORT_MASK;
            viewportGO.AddComponent<Mask>().showMaskGraphic = false;
            scrollRect.viewport = vpRect;

            // Content
            var contentGO = new GameObject("Content");
            contentGO.transform.SetParent(viewportGO.transform, false);
            var mapContent = contentGO.AddComponent<RectTransform>();
            mapContent.anchorMin = new Vector2(0, 1);
            mapContent.anchorMax = new Vector2(1, 1);
            mapContent.pivot = new Vector2(0.5f, 1);

            // Calculate content height: rows of 2 cards + chapter dividers between zones
            int totalRows = Mathf.CeilToInt(TOTAL_LEVELS / 2f);
            int numDividers = 4; // between 5 zones
            float contentHeight = 180f + (totalRows * ROW_SPACING) + (numDividers * CHAPTER_H);
            mapContent.sizeDelta = new Vector2(0, contentHeight);
            scrollRect.content = mapContent;

            // ── Notebook ruled lines (background decoration) ──
            BuildNotebookLines(mapContent, contentHeight);

            // ── Create level nodes with chapter dividers ──
            var nodes = new GameObject[TOTAL_LEVELS];
            int[] zoneEnds = { ZONE_1_END, ZONE_2_END, ZONE_3_END, ZONE_4_END, TOTAL_LEVELS };
            string[] chapterNames = {
                "Chapitre 1 \u2014 Abidjan",
                "Chapitre 2 \u2014 L'Interieur",
                "Chapitre 3 \u2014 Centre-Ouest",
                "Chapitre 4 \u2014 Nord-Est",
                "Chapitre 5 \u2014 Recettes Avancees"
            };

            float currentY = -120f; // Starting Y offset from top
            int currentZone = 0;
            int levelInZone = 0;

            // First chapter divider
            BuildChapterDivider(mapContent, chapterNames[0], currentY);
            currentY -= CHAPTER_H;

            for (int i = 0; i < TOTAL_LEVELS; i++)
            {
                int levelNum = i + 1;

                // Check if we crossed into a new zone — insert chapter divider
                if (currentZone < zoneEnds.Length - 1 && levelNum > zoneEnds[currentZone])
                {
                    currentZone++;
                    levelInZone = 0;
                    currentY -= 30f; // Extra gap before divider
                    BuildChapterDivider(mapContent, chapterNames[currentZone], currentY);
                    currentY -= CHAPTER_H;
                }

                // Two-column grid: even index = left, odd = right
                bool isLeftColumn = (levelInZone % 2 == 0);
                if (isLeftColumn)
                {
                    // New row
                    currentY -= ROW_SPACING * 0.5f;
                }

                float xPos = isLeftColumn ? -COL_OFFSET : COL_OFFSET;
                // Add slight organic offset
                float xJitter = Mathf.Sin(levelNum * 73.7f) * 12f;
                xPos += xJitter;

                nodes[i] = BuildRecipeCard(mapContent, i, new Vector2(xPos, currentY));
                levelInZone++;

                if (!isLeftColumn)
                {
                    currentY -= ROW_SPACING * 0.5f;
                }
            }

            // Handle odd last level (give it extra space)
            if (TOTAL_LEVELS % 2 != 0)
                currentY -= ROW_SPACING * 0.5f;

            // Adjust content height to actual used space
            mapContent.sizeDelta = new Vector2(0, Mathf.Abs(currentY) + 200f);

            return (scrollRect, mapContent, nodes);
        }

        /// <summary>
        /// Draws faint ruled lines across the notebook page for texture.
        /// </summary>
        private static void BuildNotebookLines(RectTransform parent, float contentHeight)
        {
            float lineSpacing = 45f;
            int lineCount = Mathf.CeilToInt(contentHeight / lineSpacing);

            // Limit lines to avoid editor overhead
            lineCount = Mathf.Min(lineCount, 200);

            for (int i = 0; i < lineCount; i++)
            {
                var lineGO = new GameObject($"RuledLine_{i}");
                lineGO.transform.SetParent(parent, false);
                var lineRect = lineGO.AddComponent<RectTransform>();
                lineRect.anchorMin = new Vector2(0.05f, 1f);
                lineRect.anchorMax = new Vector2(0.95f, 1f);
                lineRect.pivot = new Vector2(0.5f, 0.5f);
                lineRect.anchoredPosition = new Vector2(0f, -(i * lineSpacing) - 60f);
                lineRect.sizeDelta = new Vector2(0f, 1f);

                var lineImg = lineGO.AddComponent<Image>();
                lineImg.color = COL_RULED_LINE;
                lineImg.raycastTarget = false;

                // Send behind everything
                lineGO.transform.SetAsFirstSibling();
            }

            // Red margin line (left side, like a real notebook)
            var marginGO = new GameObject("MarginLine");
            marginGO.transform.SetParent(parent, false);
            var marginRect = marginGO.AddComponent<RectTransform>();
            marginRect.anchorMin = new Vector2(0f, 0f);
            marginRect.anchorMax = new Vector2(0f, 1f);
            marginRect.pivot = new Vector2(0f, 0.5f);
            marginRect.anchoredPosition = new Vector2(55f, 0f);
            marginRect.sizeDelta = new Vector2(2f, 0f);
            var marginImg = marginGO.AddComponent<Image>();
            marginImg.color = new Color(0.85f, 0.35f, 0.30f, 0.20f); // Faint red margin
            marginImg.raycastTarget = false;
            marginGO.transform.SetAsFirstSibling();
        }

        /// <summary>
        /// Builds a chapter divider — a horizontal bar with the chapter name,
        /// styled like a notebook tab/separator.
        /// </summary>
        private static void BuildChapterDivider(RectTransform parent, string chapterName, float yPos)
        {
            var dividerGO = new GameObject($"Chapter_{chapterName.Replace(" ", "_")}");
            dividerGO.transform.SetParent(parent, false);
            var dividerRect = dividerGO.AddComponent<RectTransform>();
            dividerRect.anchorMin = new Vector2(0.5f, 1f);
            dividerRect.anchorMax = new Vector2(0.5f, 1f);
            dividerRect.pivot = new Vector2(0.5f, 0.5f);
            dividerRect.anchoredPosition = new Vector2(0f, yPos - CHAPTER_H * 0.5f);
            dividerRect.sizeDelta = new Vector2(900f, CHAPTER_H);

            // Background bar
            var bgImg = dividerGO.AddComponent<Image>();
            bgImg.color = COL_DIVIDER_BG;
            bgImg.raycastTarget = false;

            // Top accent line
            var topLineGO = new GameObject("TopLine");
            topLineGO.transform.SetParent(dividerGO.transform, false);
            var topLineRect = topLineGO.AddComponent<RectTransform>();
            topLineRect.anchorMin = new Vector2(0.05f, 0.88f);
            topLineRect.anchorMax = new Vector2(0.95f, 0.92f);
            topLineRect.offsetMin = Vector2.zero;
            topLineRect.offsetMax = Vector2.zero;
            var topLineImg = topLineGO.AddComponent<Image>();
            topLineImg.color = COL_DIVIDER_LINE;
            topLineImg.raycastTarget = false;

            // Bottom accent line
            var botLineGO = new GameObject("BotLine");
            botLineGO.transform.SetParent(dividerGO.transform, false);
            var botLineRect = botLineGO.AddComponent<RectTransform>();
            botLineRect.anchorMin = new Vector2(0.05f, 0.08f);
            botLineRect.anchorMax = new Vector2(0.95f, 0.12f);
            botLineRect.offsetMin = Vector2.zero;
            botLineRect.offsetMax = Vector2.zero;
            var botLineImg = botLineGO.AddComponent<Image>();
            botLineImg.color = COL_DIVIDER_LINE;
            botLineImg.raycastTarget = false;

            // Chapter name text
            var textGO = MakeTMPText(dividerGO.transform, "ChapterName",
                chapterName, 28, COL_WHITE,
                new Vector2(0.05f, 0.15f), new Vector2(0.95f, 0.85f));
            var tmpComp = textGO.GetComponent<TextMeshProUGUI>();
            tmpComp.fontStyle = FontStyles.Italic | FontStyles.Bold;
        }

        /// <summary>
        /// Builds a single recipe card node — the Cahier de Mamie style level node.
        ///
        /// Layout:
        ///   ┌─────────────────────┐
        ///   │   [tape decoration]  │
        ///   │ ┌─────────────────┐ │
        ///   │ │  Dish Image     │ │
        ///   │ │  (placeholder)  │ │
        ///   │ └─────────────────┘ │
        ///   │  #5   Sauce Graine  │
        ///   │  ★ ★ ☆   Cocody     │
        ///   └─────────────────────┘
        /// </summary>
        private static GameObject BuildRecipeCard(RectTransform parent, int index, Vector2 position)
        {
            int levelNum = index + 1;
            var nodeGO = new GameObject($"Node_{levelNum:D2}");
            nodeGO.transform.SetParent(parent, false);
            var nodeRect = nodeGO.AddComponent<RectTransform>();
            nodeRect.anchorMin = new Vector2(0.5f, 1f);
            nodeRect.anchorMax = new Vector2(0.5f, 1f);
            nodeRect.pivot = new Vector2(0.5f, 0.5f);
            nodeRect.anchoredPosition = position;
            nodeRect.sizeDelta = new Vector2(CARD_W, CARD_H);

            // Apply slight rotation for organic notebook feel
            float rotation = CardRotation(levelNum);
            nodeRect.localEulerAngles = new Vector3(0f, 0f, rotation);

            // Zone accent color (subtle tint on card edge)
            Color zoneColor = levelNum <= ZONE_1_END ? COL_ZONE_1
                : levelNum <= ZONE_2_END ? COL_ZONE_2
                : levelNum <= ZONE_3_END ? COL_ZONE_3
                : levelNum <= ZONE_4_END ? COL_ZONE_4
                : COL_ZONE_5;

            // ── Drop shadow (behind card) ──
            var shadowGO = new GameObject("Shadow");
            shadowGO.transform.SetParent(nodeGO.transform, false);
            var shadowRect = shadowGO.AddComponent<RectTransform>();
            shadowRect.anchorMin = new Vector2(-0.02f, -0.02f);
            shadowRect.anchorMax = new Vector2(1.03f, 1.01f);
            shadowRect.offsetMin = Vector2.zero;
            shadowRect.offsetMax = Vector2.zero;
            var shadowImg = shadowGO.AddComponent<Image>();
            shadowImg.color = COL_CARD_SHADOW;
            shadowImg.raycastTarget = false;
            shadowGO.transform.SetAsFirstSibling();

            // ── Card background ──
            var nodeImg = nodeGO.AddComponent<Image>();
            nodeImg.color = COL_CARD_BG;

            var btn = nodeGO.AddComponent<Button>();
            btn.targetGraphic = nodeImg;
            var colors = btn.colors;
            colors.highlightedColor = new Color(1f, 0.97f, 0.90f);
            colors.pressedColor = new Color(0.95f, 0.90f, 0.80f);
            btn.colors = colors;

            // ── Zone accent strip (left edge of card) ──
            var accentGO = new GameObject("ZoneAccent");
            accentGO.transform.SetParent(nodeGO.transform, false);
            var accentRect = accentGO.AddComponent<RectTransform>();
            accentRect.anchorMin = new Vector2(0f, 0f);
            accentRect.anchorMax = new Vector2(0.035f, 1f);
            accentRect.offsetMin = Vector2.zero;
            accentRect.offsetMax = Vector2.zero;
            var accentImg = accentGO.AddComponent<Image>();
            accentImg.color = zoneColor;
            accentImg.raycastTarget = false;

            // ── Tape decoration (top center, like scotch tape pinning the card) ──
            var tapeGO = new GameObject("Tape");
            tapeGO.transform.SetParent(nodeGO.transform, false);
            var tapeRect = tapeGO.AddComponent<RectTransform>();
            tapeRect.anchorMin = new Vector2(0.25f, 0.92f);
            tapeRect.anchorMax = new Vector2(0.75f, 1.06f);
            tapeRect.offsetMin = Vector2.zero;
            tapeRect.offsetMax = Vector2.zero;
            var tapeImg = tapeGO.AddComponent<Image>();
            tapeImg.color = COL_TAPE;
            tapeImg.raycastTarget = false;
            // Slight tape rotation for realism
            tapeRect.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(levelNum * 41.3f) * 5f);

            // ── Dish image placeholder (top portion of card) ──
            var dishAreaGO = new GameObject("DishArea");
            dishAreaGO.transform.SetParent(nodeGO.transform, false);
            var dishAreaRect = dishAreaGO.AddComponent<RectTransform>();
            dishAreaRect.anchorMin = new Vector2(0.08f, 0.38f);
            dishAreaRect.anchorMax = new Vector2(0.92f, 0.88f);
            dishAreaRect.offsetMin = Vector2.zero;
            dishAreaRect.offsetMax = Vector2.zero;
            var dishAreaImg = dishAreaGO.AddComponent<Image>();
            dishAreaImg.color = new Color(0.92f, 0.87f, 0.78f, 1f); // Warm placeholder
            dishAreaImg.raycastTarget = false;

            // ── Level number (top-left corner, small, like a page number) ──
            var numGO = MakeTMPText(nodeGO.transform, "Num",
                $"#{levelNum}", 18, COL_INK_LIGHT,
                new Vector2(0.06f, 0.88f), new Vector2(0.35f, 0.98f));
            var numTMP = numGO.GetComponent<TextMeshProUGUI>();
            numTMP.alignment = TextAlignmentOptions.TopLeft;
            numTMP.fontStyle = FontStyles.Italic;

            // ── Dish name (below image, main text) ──
            string dishName = (index < CityNames.Length) ? CityNames[index] : $"Plat {levelNum}";
            var dishNameGO = MakeTMPText(nodeGO.transform, "DishName",
                dishName, 16, COL_INK,
                new Vector2(0.06f, 0.18f), new Vector2(0.94f, 0.38f));
            var dishNameTMP = dishNameGO.GetComponent<TextMeshProUGUI>();
            dishNameTMP.alignment = TextAlignmentOptions.Left;
            dishNameTMP.fontStyle = FontStyles.Bold;

            // ── Glow effect (behind card, for current level) ──
            var glowGO = new GameObject("Glow");
            glowGO.transform.SetParent(nodeGO.transform, false);
            var glowRect = glowGO.AddComponent<RectTransform>();
            glowRect.anchorMin = new Vector2(-0.08f, -0.06f);
            glowRect.anchorMax = new Vector2(1.08f, 1.06f);
            glowRect.offsetMin = Vector2.zero;
            glowRect.offsetMax = Vector2.zero;
            var glowImg = glowGO.AddComponent<Image>();
            glowImg.color = COL_GLOW;
            glowGO.transform.SetAsFirstSibling(); // Behind shadow
            glowGO.SetActive(false);

            // ── Ribbon bookmark (for current level, right side) ──
            var ribbonGO = new GameObject("AttentionArrow"); // Keep name for MapNodeUI wiring
            ribbonGO.transform.SetParent(nodeGO.transform, false);
            var ribbonRect = ribbonGO.AddComponent<RectTransform>();
            ribbonRect.anchorMin = new Vector2(0.85f, 0.75f);
            ribbonRect.anchorMax = new Vector2(1.05f, 1.15f);
            ribbonRect.offsetMin = Vector2.zero;
            ribbonRect.offsetMax = Vector2.zero;
            var ribbonImg = ribbonGO.AddComponent<Image>();
            ribbonImg.color = COL_RIBBON;
            ribbonImg.raycastTarget = false;
            ribbonGO.SetActive(false);

            // ── Lock overlay (faded parchment cover) ──
            var lockGO = MakePanel(nodeGO.transform, "Lock", COL_LOCK,
                Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);

            // Lock "?" text
            var lockTextGO = MakeTMPText(lockGO.transform, "LockText",
                "?", 48, new Color(0.55f, 0.48f, 0.38f, 0.7f),
                Vector2.zero, Vector2.one);
            var lockTextTMP = lockTextGO.GetComponent<TextMeshProUGUI>();
            lockTextTMP.fontStyle = FontStyles.Bold;

            // ── Stars row (3 stars, bottom-left area) ──
            Image[] stars = new Image[3];
            for (int s = 0; s < 3; s++)
            {
                var starGO = new GameObject($"Star{s}");
                starGO.transform.SetParent(nodeGO.transform, false);
                var starRect = starGO.AddComponent<RectTransform>();
                starRect.anchorMin = new Vector2(0.06f + s * 0.12f, 0.03f);
                starRect.anchorMax = new Vector2(0.16f + s * 0.12f, 0.17f);
                starRect.offsetMin = Vector2.zero;
                starRect.offsetMax = Vector2.zero;
                stars[s] = starGO.AddComponent<Image>();
                stars[s].color = COL_STAR;
            }

            // ── City label (bottom-right, small italic) ──
            var cityGO = MakeTMPText(nodeGO.transform, "City",
                (index < CityNames.Length) ? CityNames[index] : "", 12, COL_INK_LIGHT,
                new Vector2(0.45f, 0.03f), new Vector2(0.94f, 0.17f));
            var cityTMP = cityGO.GetComponent<TextMeshProUGUI>();
            cityTMP.alignment = TextAlignmentOptions.BottomRight;
            cityTMP.fontStyle = FontStyles.Italic;

            // ── Stamp overlay (completion badge, hidden by default) ──
            var stampGO = new GameObject("StampOverlay");
            stampGO.transform.SetParent(nodeGO.transform, false);
            var stampRect = stampGO.AddComponent<RectTransform>();
            stampRect.anchorMin = new Vector2(0.60f, 0.50f);
            stampRect.anchorMax = new Vector2(0.95f, 0.85f);
            stampRect.offsetMin = Vector2.zero;
            stampRect.offsetMax = Vector2.zero;
            var stampImg = stampGO.AddComponent<Image>();
            stampImg.color = Color.white;
            stampImg.raycastTarget = false;
            stampGO.SetActive(false);

            // ── Add MapNodeUI component and wire ──
            var mapNodeType = FindType("MapNodeUI");
            if (mapNodeType != null)
            {
                var mapNode = nodeGO.AddComponent(mapNodeType);
                var so = new SerializedObject(mapNode);
                WireField(so, "_nodeButton", btn);
                if (TmpType != null)
                    WireField(so, "_levelNumberText", numGO.GetComponent(TmpType));
                WireField(so, "_nodeIcon", nodeImg);
                WireField(so, "_lockIcon", lockGO.GetComponent<Image>());
                WireField(so, "_glowEffect", glowGO);
                WireField(so, "_attentionArrow", ribbonRect);
                WireField(so, "_dishPhoto", dishAreaImg);
                WireField(so, "_cardBackground", nodeImg);
                WireField(so, "_stampOverlay", stampImg);

                // Wire star images array
                var starsProp = so.FindProperty("_starImages");
                if (starsProp != null)
                {
                    starsProp.arraySize = 3;
                    for (int s = 0; s < 3; s++)
                        starsProp.GetArrayElementAtIndex(s).objectReferenceValue = stars[s];
                }

                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(mapNode);
            }

            return nodeGO;
        }

        private static GameObject BuildLevelInfoPopup(Transform parent)
        {
            // ── Dimmed overlay behind popup ──
            var overlayGO = new GameObject("PopupOverlay");
            overlayGO.transform.SetParent(parent, false);
            var overlayRect = overlayGO.AddComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;
            var overlayImg = overlayGO.AddComponent<Image>();
            overlayImg.color = new Color(0f, 0f, 0f, 0.5f);
            overlayImg.raycastTarget = true;

            // ── Popup container (taller to fit all content) ──
            var popupGO = new GameObject("LevelInfoPopup");
            popupGO.transform.SetParent(overlayGO.transform, false);
            var popupRect = popupGO.AddComponent<RectTransform>();
            popupRect.anchorMin = new Vector2(0.05f, 0.10f);
            popupRect.anchorMax = new Vector2(0.95f, 0.90f);
            popupRect.offsetMin = Vector2.zero;
            popupRect.offsetMax = Vector2.zero;
            var bg = popupGO.AddComponent<Image>();
            bg.color = COL_POPUP_BG;

            // ── Close button (top-right) ──
            var closeGO = MakePanel(popupGO.transform, "CloseBtn", COL_CLOSE_BTN,
                new Vector2(0.90f, 0.93f), new Vector2(0.98f, 0.99f),
                Vector2.zero, Vector2.zero);
            SetAnchorsStretched(closeGO);
            var closeBtn = closeGO.AddComponent<Button>();
            closeBtn.targetGraphic = closeGO.GetComponent<Image>();
            var closeTextGO = MakeLegacyText(closeGO.transform, "X", "X", 22, COL_WHITE,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            StretchFill(closeTextGO);

            // ── Dish name banner (top, brown background) ──
            var dishBannerGO = MakePanel(popupGO.transform, "DishBanner",
                new Color(0.45f, 0.30f, 0.15f, 1f),
                new Vector2(0.15f, 0.90f), new Vector2(0.85f, 0.98f),
                Vector2.zero, Vector2.zero);
            SetAnchorsStretched(dishBannerGO);
            var dishNameGO = MakeTMPText(dishBannerGO.transform, "DishName",
                "Sauce Graine", 32, COL_WHITE);

            // ── City name (below banner) ──
            var cityBgGO = MakePanel(popupGO.transform, "CityBg",
                new Color(0.95f, 0.93f, 0.88f, 1f),
                new Vector2(0.25f, 0.85f), new Vector2(0.75f, 0.91f),
                Vector2.zero, Vector2.zero);
            SetAnchorsStretched(cityBgGO);
            var cityNameGO = MakeTMPText(cityBgGO.transform, "CityName",
                "Divo", 22, COL_DARK_BROWN);

            // ── Dish image (below city) ──
            var dishImgGO = new GameObject("DishImage");
            dishImgGO.transform.SetParent(popupGO.transform, false);
            var dishImgRect = dishImgGO.AddComponent<RectTransform>();
            dishImgRect.anchorMin = new Vector2(0.20f, 0.55f);
            dishImgRect.anchorMax = new Vector2(0.80f, 0.82f);
            dishImgRect.offsetMin = Vector2.zero;
            dishImgRect.offsetMax = Vector2.zero;
            var dishImg = dishImgGO.AddComponent<Image>();
            dishImg.color = new Color(0.9f, 0.8f, 0.6f, 1f); // placeholder
            dishImg.preserveAspect = true;

            // ── "INGREDIENTS PRINCIPAUX" label ──
            var ingredLabelGO = MakeTMPText(popupGO.transform, "IngredientsLabel",
                "INGREDIENTS PRINCIPAUX", 18, COL_DARK_BROWN,
                new Vector2(0.05f, 0.38f), new Vector2(0.95f, 0.44f));

            // ── 3 Ingredient slots (icon + label each) ──
            var ingredContainerGO = MakePanel(popupGO.transform, "IngredientsContainer",
                new Color(0.92f, 0.90f, 0.85f, 0.8f),
                new Vector2(0.05f, 0.22f), new Vector2(0.95f, 0.38f),
                Vector2.zero, Vector2.zero);
            SetAnchorsStretched(ingredContainerGO);

            Image[] ingredIcons = new Image[3];
            GameObject[] ingredLabelGOs = new GameObject[3];
            for (int i = 0; i < 3; i++)
            {
                float xStart = 0.02f + i * 0.33f;
                float xEnd = xStart + 0.30f;

                // Ingredient icon (square)
                var iconGO = new GameObject($"IngredientIcon{i}");
                iconGO.transform.SetParent(ingredContainerGO.transform, false);
                var iconRect = iconGO.AddComponent<RectTransform>();
                iconRect.anchorMin = new Vector2(xStart + 0.05f, 0.30f);
                iconRect.anchorMax = new Vector2(xEnd - 0.05f, 0.95f);
                iconRect.offsetMin = Vector2.zero;
                iconRect.offsetMax = Vector2.zero;
                ingredIcons[i] = iconGO.AddComponent<Image>();
                ingredIcons[i].color = new Color(0.85f, 0.75f, 0.60f, 1f); // placeholder tan
                ingredIcons[i].preserveAspect = true;

                // Ingredient label
                ingredLabelGOs[i] = MakeTMPText(ingredContainerGO.transform, $"IngredientLabel{i}",
                    $"Ingredient {i + 1}", 14, COL_DARK_BROWN,
                    new Vector2(xStart, 0.0f), new Vector2(xEnd, 0.30f));
            }

            // ── Stars (3, between ingredients and play button) ──
            Image[] popupStars = new Image[3];
            var starSprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/_Project/Art/UI/GameplayOverlay/star_placeholder.png");
            for (int i = 0; i < 3; i++)
            {
                var starGO = new GameObject($"Star{i}");
                starGO.transform.SetParent(popupGO.transform, false);
                var starRect = starGO.AddComponent<RectTransform>();
                starRect.anchorMin = new Vector2(0.28f + i * 0.16f, 0.13f);
                starRect.anchorMax = new Vector2(0.40f + i * 0.16f, 0.21f);
                starRect.offsetMin = Vector2.zero;
                starRect.offsetMax = Vector2.zero;
                popupStars[i] = starGO.AddComponent<Image>();
                popupStars[i].color = COL_STAR;
                popupStars[i].preserveAspect = true;
                if (starSprite != null)
                    popupStars[i].sprite = starSprite;
            }

            // ── "Commencer" button (bottom) ──
            var playGO = MakePanel(popupGO.transform, "PlayBtn", COL_PLAY_BTN,
                new Vector2(0.20f, 0.02f), new Vector2(0.80f, 0.12f),
                Vector2.zero, Vector2.zero);
            SetAnchorsStretched(playGO);
            var playBtn = playGO.AddComponent<Button>();
            playBtn.targetGraphic = playGO.GetComponent<Image>();
            var playTextGO = MakeLegacyText(playGO.transform, "Text",
                "Commencer", 32, COL_WHITE,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            StretchFill(playTextGO);
            playTextGO.GetComponent<Text>().fontStyle = FontStyle.Bold;

            // ── Add CanvasGroup to popup for DOTween fade ──
            var popupCG = popupGO.GetComponent<CanvasGroup>();
            if (popupCG == null) popupCG = popupGO.AddComponent<CanvasGroup>();

            // ── Wire LevelInfoPopupUI component ──
            var popupUIType = FindType("LevelInfoPopupUI");
            if (popupUIType != null)
            {
                var popupUI = overlayGO.AddComponent(popupUIType);
                var so = new SerializedObject(popupUI);

                WireField(so, "_popupPanel", overlayGO);

                // DOTween animation fields
                WireField(so, "_popupCanvasGroup", popupCG);
                WireField(so, "_popupPanelRT", popupRect);
                WireField(so, "_backdropImage", overlayImg);

                // TMP texts
                WireTMPField(so, "_dishNameText", dishNameGO);
                WireTMPField(so, "_cityNameText", cityNameGO);

                // Images
                WireField(so, "_dishImage", dishImg);

                // Buttons
                WireField(so, "_playButton", playBtn);
                WireField(so, "_closeButton", closeBtn);

                // Ingredient icons array
                var iconsProp = so.FindProperty("_ingredientIcons");
                if (iconsProp != null)
                {
                    iconsProp.arraySize = 3;
                    for (int i = 0; i < 3; i++)
                        iconsProp.GetArrayElementAtIndex(i).objectReferenceValue = ingredIcons[i];
                }

                // Ingredient labels array (TMP)
                var labelsProp = so.FindProperty("_ingredientLabels");
                if (labelsProp != null)
                {
                    labelsProp.arraySize = 3;
                    for (int i = 0; i < 3; i++)
                        labelsProp.GetArrayElementAtIndex(i).objectReferenceValue =
                            ingredLabelGOs[i].GetComponent<TextMeshProUGUI>();
                }

                // Star images array
                var starsProp = so.FindProperty("_starImages");
                if (starsProp != null)
                {
                    starsProp.arraySize = 3;
                    for (int i = 0; i < 3; i++)
                        starsProp.GetArrayElementAtIndex(i).objectReferenceValue = popupStars[i];
                }

                // Wire TileSpriteConfig for ingredient sprites
                var spriteConfigAsset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(
                    "Assets/_Project/ScriptableObjects/TileSpriteConfig.asset");
                if (spriteConfigAsset != null)
                    WireField(so, "_tileSpriteConfig", spriteConfigAsset);
                else
                    Debug.LogWarning("[MapPrefabWiring] TileSpriteConfig.asset not found at Assets/_Project/ScriptableObjects/");

                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(popupUI);
            }

            overlayGO.SetActive(false);

            return overlayGO;
        }

        // ================================================================
        //  UI PRIMITIVE HELPERS
        // ================================================================

        private static GameObject MakePanel(Transform parent, string name, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;
            go.AddComponent<Image>().color = color;
            return go;
        }

        private static RectTransform MakeRect(Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;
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
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;

            var t = go.AddComponent<Text>();
            t.text = text;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;

            return go;
        }

        private static void SetAnchorsStretched(GameObject go)
        {
            var rect = go.GetComponent<RectTransform>();
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void StretchFill(GameObject go)
        {
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>
        /// Creates a TextMeshProUGUI text element.
        /// </summary>
        private static GameObject MakeTMPText(Transform parent, string name, string text,
            int fontSize, Color color,
            Vector2? anchorMin = null, Vector2? anchorMax = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();

            if (anchorMin.HasValue && anchorMax.HasValue)
            {
                rect.anchorMin = anchorMin.Value;
                rect.anchorMax = anchorMax.Value;
            }
            else
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
            }
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.raycastTarget = false;
            tmp.alignment = TextAlignmentOptions.Center;

            return go;
        }

        private static void WireTMPField(SerializedObject so, string fieldName, GameObject tmpGO)
        {
            if (tmpGO == null) return;
            var comp = tmpGO.GetComponent<TextMeshProUGUI>();
            if (comp != null)
                WireField(so, fieldName, comp);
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
                Debug.LogWarning($"[MapPrefabWiring] Field '{fieldName}' not found on {so.targetObject.GetType().Name}");
        }

        private static void MarkDirty(GameObject go)
        {
            EditorUtility.SetDirty(go);
            var scene = go.scene;
            if (scene.IsValid())
                EditorSceneManager.MarkSceneDirty(scene);
        }

        private static GameObject FindInScene(string goName)
        {
            var go = GameObject.Find(goName);
            if (go != null) return go;

            // Search inactive
            var all = Resources.FindObjectsOfTypeAll<GameObject>();
            return Array.Find(all, g => g.name == goName && g.scene.IsValid());
        }

        private static Type FindType(string typeName) =>
            AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                .FirstOrDefault(t => t.Name == typeName && typeof(Component).IsAssignableFrom(t));

        /// <summary>
        /// Disables raycastTarget on non-interactive UI elements to reduce
        /// GraphicRaycaster overhead. Buttons and their direct children keep raycast.
        /// </summary>
        private static int DisableUnnecessaryRaycastTargets(Transform root)
        {
            int count = 0;
            string[] nonInteractive = {
                "Background", "Path", "Star", "ZoneName", "GlowEffect",
                "LockIcon", "LevelNumber", "DishName", "CityName",
                "Backdrop", "Decoration", "Prop", "Line",
                "Shadow", "ZoneAccent", "Tape", "DishArea", "Ribbon",
                "RuledLine", "MarginLine", "Chapter", "TopLine", "BotLine"
            };

            foreach (var img in root.GetComponentsInChildren<Image>(true))
            {
                // Skip buttons and their immediate Image (the button visual)
                if (img.GetComponent<Button>() != null) continue;
                var parentButton = img.transform.parent?.GetComponent<Button>();
                if (parentButton != null && img.transform.parent == img.transform.parent) continue;

                bool shouldDisable = false;
                foreach (var pattern in nonInteractive)
                {
                    if (img.gameObject.name.Contains(pattern))
                    {
                        shouldDisable = true;
                        break;
                    }
                }

                // Also disable on star images (small, not tappable)
                if (img.gameObject.name.StartsWith("Star"))
                    shouldDisable = true;

                if (shouldDisable && img.raycastTarget)
                {
                    img.raycastTarget = false;
                    count++;
                }
            }

            // Disable raycast on all TMP texts (none are interactive)
            if (TmpType != null)
            {
                foreach (var comp in root.GetComponentsInChildren(TmpType, true))
                {
                    var graphic = comp as UnityEngine.UI.Graphic;
                    if (graphic != null && graphic.raycastTarget)
                    {
                        graphic.raycastTarget = false;
                        count++;
                    }
                }
            }

            // Legacy Text components too
            foreach (var txt in root.GetComponentsInChildren<Text>(true))
            {
                if (txt.raycastTarget)
                {
                    txt.raycastTarget = false;
                    count++;
                }
            }

            return count;
        }
    }
}
