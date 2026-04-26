using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Data;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Wires the new Map Theme sprites into the existing CoteIvoireMap_Canvas hierarchy.
    /// Adds missing child GameObjects (stamp overlay, badge bg, photo frame, path dots, etc.)
    /// and assigns all SerializeField references on MapNodeUI, CoteIvoireMapUI, LevelInfoPopupUI.
    ///
    /// Prerequisite: Run "Mamie Cuisine > Map Theme > Create and Populate Sprite Config" first.
    /// Then run "Mamie Cuisine > Map Theme > Wire Theme to Map" to apply.
    /// </summary>
    public static class MapThemeWiringEditor
    {
        private const string ConfigPath = "Assets/_Project/Data/MapSpriteConfig.asset";

        [MenuItem("Mamie Cuisine/Map Theme/Wire Theme to Map")]
        public static void WireThemeToMap()
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Erreur", "Quittez le Play Mode.", "OK");
                return;
            }

            // Load sprite config
            var config = AssetDatabase.LoadAssetAtPath<MapSpriteConfig>(ConfigPath);
            if (config == null)
            {
                EditorUtility.DisplayDialog("Erreur",
                    "MapSpriteConfig introuvable.\n\n" +
                    "Lancez d'abord:\nMamie Cuisine > Map Theme > Create and Populate Sprite Config",
                    "OK");
                return;
            }

            // Find the map canvas
            var mapCanvas = FindInScene("CoteIvoireMap_Canvas");
            if (mapCanvas == null)
            {
                EditorUtility.DisplayDialog("Erreur",
                    "CoteIvoireMap_Canvas introuvable dans la scene.\n\n" +
                    "Lancez d'abord:\nMamie Cuisine > Map > Build Map UI",
                    "OK");
                return;
            }

            // Auto-repopulate config to ensure all sprites are loaded
            MapThemeInstaller.CreateAndPopulateSpriteConfig();
            // Reload config after repopulate
            config = AssetDatabase.LoadAssetAtPath<MapSpriteConfig>(ConfigPath);

            // Debug: check nav icon sprites
            Debug.Log($"[MapThemeWiring] Nav sprites check: " +
                $"recettes={config.iconRecettes != null}, " +
                $"boutique={config.iconBoutique != null}, " +
                $"bonus={config.iconBonus != null}, " +
                $"events={config.iconEvents != null}");

            Undo.RegisterCompleteObjectUndo(mapCanvas, "Wire Map Theme");

            int nodesWired = 0;
            int elementsCreated = 0;

            // === Wire CoteIvoireMapUI ===
            var mapUIType = FindType("CoteIvoireMapUI");
            var mapUI = mapCanvas.GetComponent(mapUIType);
            if (mapUI != null)
            {
                var so = new SerializedObject(mapUI);
                WireField(so, "_spriteConfig", config);

                // Find existing child objects and wire new theme fields
                var mapPanel = FindChild(mapCanvas.transform, "MapPanel");
                if (mapPanel == null)
                    mapPanel = FindDeep(mapCanvas.transform, "MapPanel");

                Debug.Log($"[MapThemeWiring] MapPanel={mapPanel != null}");
                if (mapPanel != null)
                {
                    // Use FindDeep to search deeper than direct children
                    var topBar = FindDeep(mapPanel.transform, "TopBar");
                    var bottomBar = FindDeep(mapPanel.transform, "BottomBar");
                    var scrollView = FindDeep(mapPanel.transform, "ScrollView");
                    Debug.Log($"[MapThemeWiring] TopBar={topBar != null}, BottomBar={bottomBar != null}, ScrollView={scrollView != null}");

                    // Adjust scroll view to match new bottom bar height (100px)
                    if (scrollView != null)
                    {
                        var svRT = scrollView.GetComponent<RectTransform>();
                        if (svRT != null)
                            svRT.offsetMin = new Vector2(svRT.offsetMin.x, 100f);
                    }

                    // -- Header background + size fixes --
                    if (topBar != null)
                    {
                        WireField(so, "_headerBackground", topBar.GetComponent<Image>());

                        // === SIZE FIXES ===

                        // Title "Le Cahier de Mamie" : 22 → 28, bold italic
                        var titleGO = FindChild(topBar.transform, "CahierTitle");
                        if (titleGO != null)
                        {
                            var tmp = titleGO.GetComponent<TextMeshProUGUI>();
                            if (tmp != null)
                            {
                                tmp.fontSize = 28;
                                tmp.fontStyle = FontStyles.Bold | FontStyles.Italic;
                            }
                        }

                        // Zone name : 16 → 18
                        var zoneFixGO = FindChild(topBar.transform, "ZoneName");
                        if (zoneFixGO != null)
                        {
                            var tmp = zoneFixGO.GetComponent<TextMeshProUGUI>();
                            if (tmp != null)
                                tmp.fontSize = 18;
                        }

                        // Cauris display : wider (130 → 160), amount text bigger (20 → 24)
                        var caurisFixGO = FindDeep(topBar.transform, "CaurisDisplay");
                        if (caurisFixGO != null)
                        {
                            var caurisFixRect = caurisFixGO.GetComponent<RectTransform>();
                            if (caurisFixRect != null)
                                caurisFixRect.sizeDelta = new Vector2(160f, caurisFixRect.sizeDelta.y);

                            var amountGO = FindChild(caurisFixGO.transform, "Amount");
                            if (amountGO != null)
                            {
                                var tmp = amountGO.GetComponent<TextMeshProUGUI>();
                                if (tmp != null)
                                    tmp.fontSize = 24;
                            }

                            // Cauris icon image bigger
                            var caurisIconImg = FindChild(caurisFixGO.transform, "CaurisIconImg");
                            if (caurisIconImg != null)
                            {
                                var rt = caurisIconImg.GetComponent<RectTransform>();
                                if (rt != null)
                                {
                                    rt.anchorMin = new Vector2(-0.05f, 0.05f);
                                    rt.anchorMax = new Vector2(0.30f, 0.95f);
                                }
                            }
                        }

                        // Lives display : amount text bigger (18 → 22)
                        var livesFixGO = FindDeep(topBar.transform, "LivesDisplay");
                        if (livesFixGO != null)
                        {
                            var countGO = FindChild(livesFixGO.transform, "Count");
                            if (countGO != null)
                            {
                                var tmp = countGO.GetComponent<TextMeshProUGUI>();
                                if (tmp != null)
                                    tmp.fontSize = 22;
                            }
                        }

                        // Cauris display children
                        var caurisDisplay = FindChild(topBar.transform, "CaurisDisplay");
                        if (caurisDisplay != null)
                        {
                            var caurisBg = FindChild(caurisDisplay.transform, "Bg");
                            var caurisIcon = FindChild(caurisDisplay.transform, "Icon");
                            if (caurisBg != null)
                                WireField(so, "_caurisCounterBg", caurisBg.GetComponent<Image>());
                            if (caurisIcon != null)
                            {
                                var iconImg = EnsureImage(caurisIcon, ref elementsCreated);
                                WireField(so, "_caurisIcon", iconImg);
                            }
                        }

                        // Lives display children
                        var livesDisplay = FindChild(topBar.transform, "LivesDisplay");
                        if (livesDisplay != null)
                        {
                            var livesBg = FindChild(livesDisplay.transform, "Bg");
                            var heartIcon = FindChild(livesDisplay.transform, "HeartIcon");
                            if (livesBg != null)
                                WireField(so, "_livesCounterBg", livesBg.GetComponent<Image>());
                            if (heartIcon != null)
                            {
                                var iconImg = EnsureImage(heartIcon, ref elementsCreated);
                                WireField(so, "_livesIcon", iconImg);
                            }
                        }

                        // Settings button icon
                        var settingsBtn = FindChild(topBar.transform, "SettingsBtn");
                        if (settingsBtn != null)
                        {
                            var settingsIconGO = FindChild(settingsBtn.transform, "Icon");
                            if (settingsIconGO != null)
                            {
                                var iconImg = EnsureImage(settingsIconGO, ref elementsCreated);
                                WireField(so, "_settingsIcon", iconImg);
                            }
                        }

                        // Mamie avatar
                        var avatar = FindChild(topBar.transform, "ProfileAvatar");
                        if (avatar != null)
                            WireField(so, "_mamieAvatar", avatar.GetComponent<Image>());

                        // Corner fold (create if missing, anchored to viewport)
                        var cornerFold = FindChild(mapPanel.transform, "CornerFold");
                        if (cornerFold == null)
                        {
                            cornerFold = CreateImageChild(mapPanel.transform, "CornerFold",
                                new Vector2(1f, 1f), new Vector2(1f, 1f),
                                new Vector2(-10f, -120f), new Vector2(80f, 80f));
                            cornerFold.GetComponent<RectTransform>().pivot = new Vector2(1f, 1f);
                            cornerFold.GetComponent<Image>().raycastTarget = false;
                            elementsCreated++;
                        }
                        WireField(so, "_cornerFold", cornerFold.GetComponent<Image>());
                    }

                    // -- Map background --
                    if (scrollView != null)
                    {
                        var viewport = FindChild(scrollView.transform, "Viewport");
                        var content = viewport != null ? FindChild(viewport.transform, "Content") : null;

                        // Gradient top overlay (create at top of scroll content)
                        if (mapPanel != null)
                        {
                            var gradientTop = FindChild(mapPanel.transform, "GradientTop");
                            if (gradientTop == null)
                            {
                                gradientTop = CreateImageChild(mapPanel.transform, "GradientTop",
                                    new Vector2(0f, 1f), new Vector2(1f, 1f),
                                    Vector2.zero, new Vector2(0f, 200f));
                                var gradRect = gradientTop.GetComponent<RectTransform>();
                                gradRect.pivot = new Vector2(0.5f, 1f);
                                gradRect.anchoredPosition = new Vector2(0f, -110f); // below top bar
                                gradientTop.GetComponent<Image>().raycastTarget = false;
                                // Place behind scroll content
                                gradientTop.transform.SetSiblingIndex(0);
                                elementsCreated++;
                            }
                            WireField(so, "_gradientTop", gradientTop.GetComponent<Image>());
                        }

                        // Map background image on the viewport or content
                        if (viewport != null)
                        {
                            var bgImg = viewport.GetComponent<Image>();
                            if (bgImg != null)
                                WireField(so, "_mapBackground", bgImg);
                        }
                    }

                    // -- Bottom bar --
                    if (bottomBar != null)
                    {
                        // Increase bottom bar height for better visibility (80 → 100)
                        var barRT = bottomBar.GetComponent<RectTransform>();
                        if (barRT != null)
                        {
                            barRT.offsetMax = new Vector2(barRT.offsetMax.x, 100f);
                        }

                        WireField(so, "_navBarBackground", bottomBar.GetComponent<Image>());

                        // Nav indicator (create if missing)
                        var navIndicator = FindChild(bottomBar.transform, "NavIndicator");
                        if (navIndicator == null)
                        {
                            navIndicator = CreateImageChild(bottomBar.transform, "NavIndicator",
                                new Vector2(0f, 0f), new Vector2(0.25f, 0f),
                                Vector2.zero, new Vector2(0f, 4f));
                            var indRect = navIndicator.GetComponent<RectTransform>();
                            indRect.pivot = new Vector2(0.5f, 0f);
                            indRect.anchoredPosition = new Vector2(0f, 2f);
                            navIndicator.GetComponent<Image>().raycastTarget = false;
                            elementsCreated++;
                        }
                        WireField(so, "_navIndicator", navIndicator.GetComponent<Image>());

                        // Nav bar icons (4 tabs) — create TabIcon images + assign sprites immediately
                        string[] tabNames = { "RecipesBtn", "ShopBtn", "DailyBtn", "EventsBtn" };
                        Sprite[] tabSpritesArr = { config.iconRecettes, config.iconBoutique, config.iconBonus, config.iconEvents };
                        // Re-get SO since we may have applied
                        so = new SerializedObject(mapUI);
                        var navIcons = so.FindProperty("_navBarIcons");
                        if (navIcons != null)
                        {
                            navIcons.arraySize = 4;
                            for (int i = 0; i < 4; i++)
                            {
                                var tab = FindChild(bottomBar.transform, tabNames[i]);
                                if (tab != null)
                                {
                                    // Destroy old emoji "Icon" TMP child completely
                                    var oldEmojiIcon = FindChild(tab.transform, "Icon");
                                    if (oldEmojiIcon != null)
                                    {
                                        var tmpComp = oldEmojiIcon.GetComponent<TextMeshProUGUI>();
                                        if (tmpComp != null) // only destroy if it's the emoji TMP, not our Image
                                        {
                                            UnityEngine.Object.DestroyImmediate(oldEmojiIcon);
                                            Debug.Log($"[MapThemeWiring] Destroyed old emoji Icon on {tabNames[i]}");
                                        }
                                    }

                                    // Find or create TabIcon Image — bigger anchors for visibility
                                    var tabIcon = FindChild(tab.transform, "TabIcon");
                                    if (tabIcon == null)
                                    {
                                        tabIcon = CreateImageChild(tab.transform, "TabIcon",
                                            new Vector2(0.15f, 0.30f), new Vector2(0.85f, 0.92f),
                                            Vector2.zero, Vector2.zero);
                                        tabIcon.GetComponent<Image>().raycastTarget = false;
                                        tabIcon.GetComponent<Image>().preserveAspect = true;
                                        elementsCreated++;
                                    }
                                    else
                                    {
                                        // Fix existing TabIcon size
                                        var tiRT = tabIcon.GetComponent<RectTransform>();
                                        if (tiRT != null)
                                        {
                                            tiRT.anchorMin = new Vector2(0.15f, 0.30f);
                                            tiRT.anchorMax = new Vector2(0.85f, 0.92f);
                                            tiRT.offsetMin = Vector2.zero;
                                            tiRT.offsetMax = Vector2.zero;
                                        }
                                    }

                                    // Enlarge label text (12 → 16, bold)
                                    var labelGO = FindChild(tab.transform, "Label");
                                    if (labelGO != null)
                                    {
                                        var labelTMP = labelGO.GetComponent<TextMeshProUGUI>();
                                        if (labelTMP != null)
                                        {
                                            labelTMP.fontSize = 16;
                                            labelTMP.fontStyle = FontStyles.Bold;
                                        }
                                        // Give label more vertical room
                                        var labelRT = labelGO.GetComponent<RectTransform>();
                                        if (labelRT != null)
                                        {
                                            labelRT.anchorMin = new Vector2(0f, -0.05f);
                                            labelRT.anchorMax = new Vector2(1f, 0.42f);
                                            labelRT.offsetMin = Vector2.zero;
                                            labelRT.offsetMax = Vector2.zero;
                                        }
                                    }

                                    // Assign sprite immediately
                                    var tabImg = tabIcon.GetComponent<Image>();
                                    if (tabImg != null && tabSpritesArr[i] != null)
                                    {
                                        tabImg.sprite = tabSpritesArr[i];
                                        tabImg.color = Color.white;
                                        Debug.Log($"[MapThemeWiring] Assigned {tabSpritesArr[i].name} to {tabNames[i]}/TabIcon");
                                    }
                                    else
                                    {
                                        Debug.LogWarning($"[MapThemeWiring] Nav sprite NULL for {tabNames[i]}: img={tabImg != null}, sprite={tabSpritesArr[i] != null}");
                                        // If no sprite, hide the Image to avoid white square
                                        if (tabImg != null)
                                            tabImg.color = new Color(1f, 1f, 1f, 0f);
                                    }

                                    navIcons.GetArrayElementAtIndex(i).objectReferenceValue = tabImg;
                                }
                            }
                        }

                        // Apply navbar bg sprite + glassmorphism style
                        {
                            var barImg = bottomBar.GetComponent<Image>();
                            if (barImg != null)
                            {
                                if (config.navbarBg != null)
                                {
                                    barImg.sprite = config.navbarBg;
                                    barImg.type = Image.Type.Sliced;
                                }
                                // Light semi-transparent background
                                barImg.color = new Color(1f, 1f, 1f, 0.92f);
                            }

                            // Make tab buttons transparent (glassmorphism: no opaque brown tabs)
                            foreach (var tabName in tabNames)
                            {
                                var tab = FindChild(bottomBar.transform, tabName);
                                if (tab != null)
                                {
                                    var tabImg = tab.GetComponent<Image>();
                                    if (tabImg != null)
                                        tabImg.color = new Color(1f, 1f, 1f, 0f); // fully transparent

                                    // Update label text color to dark brown for contrast
                                    var label = FindChild(tab.transform, "Label");
                                    if (label != null)
                                    {
                                        var tmp = label.GetComponent<TextMeshProUGUI>();
                                        if (tmp != null)
                                            tmp.color = new Color(0.36f, 0.23f, 0.10f, 0.85f); // #5D3A1A
                                    }
                                }
                            }

                            // Update top accent line to subtle warm gray
                            var topAccent = FindChild(bottomBar.transform, "TopAccent");
                            if (topAccent != null)
                            {
                                var accentImg = topAccent.GetComponent<Image>();
                                if (accentImg != null)
                                    accentImg.color = new Color(0.91f, 0.89f, 0.85f, 1f); // #E8E2D8
                            }
                        }

                        // Zone divider template - find first chapter divider
                        if (scrollView != null)
                        {
                            var viewport2 = FindChild(scrollView.transform, "Viewport");
                            var content2 = viewport2 != null ? FindChild(viewport2.transform, "Content") : null;
                            if (content2 != null)
                            {
                                // Find first chapter divider
                                foreach (Transform child in content2.transform)
                                {
                                    if (child.name.StartsWith("Chapter_"))
                                    {
                                        var divImg = child.GetComponent<Image>();
                                        if (divImg != null)
                                        {
                                            WireField(so, "_zoneDividerTemplate", divImg);
                                            break;
                                        }
                                    }
                                }
                            }
                        }
                    }
                }

                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(mapUI);
                Debug.Log("[MapThemeWiring] CoteIvoireMapUI wired.");
            }

            // === Wire all MapNodeUI instances ===
            var mapNodeType = FindType("MapNodeUI");
            if (mapNodeType != null)
            {
                var allNodes = mapCanvas.GetComponentsInChildren(mapNodeType, true);
                foreach (var node in allNodes)
                {
                    var nodeGO = (node as Component).gameObject;
                    var so = new SerializedObject(node);

                    WireField(so, "_spriteConfig", config);

                    // -- Card background (the main Image on the node GO) --
                    var cardBg = nodeGO.GetComponent<Image>();
                    WireField(so, "_cardBackground", cardBg);

                    // -- Badge background (small circle behind level number) --
                    var badgeBg = FindChild(nodeGO.transform, "BadgeBg");
                    if (badgeBg == null)
                    {
                        // Fixed size 32x32, anchored top-left corner inside the card
                        badgeBg = CreateFixedChild(nodeGO.transform, "BadgeBg",
                            new Vector2(0f, 1f), new Vector2(0f, 1f),
                            new Vector2(14f, -10f), new Vector2(32f, 32f));
                        badgeBg.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);
                        badgeBg.GetComponent<Image>().raycastTarget = false;
                        badgeBg.GetComponent<Image>().preserveAspect = true;
                        // Place behind level number text
                        var numGO = FindChild(nodeGO.transform, "Num");
                        if (numGO != null)
                            badgeBg.transform.SetSiblingIndex(numGO.transform.GetSiblingIndex());
                        elementsCreated++;
                    }
                    else
                    {
                        // Fix existing badge if too big
                        var rt = badgeBg.GetComponent<RectTransform>();
                        rt.anchorMin = new Vector2(0f, 1f);
                        rt.anchorMax = new Vector2(0f, 1f);
                        rt.pivot = new Vector2(0f, 1f);
                        rt.anchoredPosition = new Vector2(14f, -10f);
                        rt.sizeDelta = new Vector2(32f, 32f);
                    }
                    WireField(so, "_badgeBackground", badgeBg.GetComponent<Image>());

                    // -- Photo frame & Dish photo (children of DishArea) --
                    var dishArea = FindChild(nodeGO.transform, "DishArea");
                    if (dishArea != null)
                    {
                        // Clean up duplicate children from previous wiring runs
                        CleanDuplicateChildren(dishArea.transform, "PhotoFrame");
                        CleanDuplicateChildren(dishArea.transform, "DishPhoto");

                        // Search inside dishArea (not nodeGO) for existing children
                        var photoFrame = FindChild(dishArea.transform, "PhotoFrame");
                        if (photoFrame == null)
                        {
                            photoFrame = CreateImageChild(dishArea.transform, "PhotoFrame",
                                Vector2.zero, Vector2.one,
                                Vector2.zero, Vector2.zero);
                            photoFrame.GetComponent<Image>().raycastTarget = false;
                            photoFrame.GetComponent<Image>().preserveAspect = false;
                            elementsCreated++;
                        }
                        // Make PhotoFrame transparent so it doesn't cover DishPhoto
                        photoFrame.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0f);
                        WireField(so, "_photoFrame", photoFrame.GetComponent<Image>());

                        var dishPhoto = FindChild(dishArea.transform, "DishPhoto");
                        if (dishPhoto == null)
                        {
                            dishPhoto = CreateImageChild(dishArea.transform, "DishPhoto",
                                new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f),
                                Vector2.zero, Vector2.zero);
                            dishPhoto.GetComponent<Image>().raycastTarget = false;
                            dishPhoto.GetComponent<Image>().preserveAspect = true;
                            elementsCreated++;
                        }
                        // Ensure DishPhoto is visible and renders behind PhotoFrame
                        var dpImg = dishPhoto.GetComponent<Image>();
                        if (dpImg != null) dpImg.color = Color.white;
                        dishPhoto.transform.SetAsFirstSibling();
                        photoFrame.transform.SetAsLastSibling();

                        WireField(so, "_dishPhoto", dpImg);
                    }

                    // -- Stamp overlay (small badge, bottom-right of card) --
                    var stampOverlay = FindChild(nodeGO.transform, "StampOverlay");
                    if (stampOverlay == null)
                    {
                        // Fixed 36x36, bottom-right corner
                        stampOverlay = CreateFixedChild(nodeGO.transform, "StampOverlay",
                            new Vector2(1f, 0f), new Vector2(1f, 0f),
                            new Vector2(-8f, 22f), new Vector2(36f, 36f));
                        stampOverlay.GetComponent<RectTransform>().pivot = new Vector2(1f, 0f);
                        stampOverlay.GetComponent<Image>().raycastTarget = false;
                        stampOverlay.GetComponent<Image>().preserveAspect = true;
                        stampOverlay.GetComponent<Image>().color = Color.white;
                        stampOverlay.SetActive(false);
                        stampOverlay.GetComponent<RectTransform>().localEulerAngles = new Vector3(0f, 0f, -8f);
                        elementsCreated++;
                    }
                    else
                    {
                        // Fix existing stamp if too big
                        var rt = stampOverlay.GetComponent<RectTransform>();
                        rt.anchorMin = new Vector2(1f, 0f);
                        rt.anchorMax = new Vector2(1f, 0f);
                        rt.pivot = new Vector2(1f, 0f);
                        rt.anchoredPosition = new Vector2(-8f, 22f);
                        rt.sizeDelta = new Vector2(36f, 36f);
                    }
                    WireField(so, "_stampOverlay", stampOverlay.GetComponent<Image>());

                    // -- Path dot below (connector to next level) --
                    var pathDot = FindChild(nodeGO.transform, "PathDot");
                    if (pathDot == null)
                    {
                        pathDot = CreateImageChild(nodeGO.transform, "PathDot",
                            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                            new Vector2(0f, -20f), new Vector2(10f, 10f));
                        pathDot.GetComponent<Image>().raycastTarget = false;
                        pathDot.GetComponent<Image>().preserveAspect = true;
                        elementsCreated++;
                    }
                    WireField(so, "_pathDotBelow", pathDot.GetComponent<Image>());

                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(node);
                    nodesWired++;
                }
                Debug.Log($"[MapThemeWiring] {nodesWired} MapNodeUI wired.");
            }

            // === Wire + Redesign LevelInfoPopupUI ===
            var popupType = FindType("LevelInfoPopupUI");
            if (popupType != null)
            {
                var popups = mapCanvas.GetComponentsInChildren(popupType, true);
                foreach (var popup in popups)
                {
                    var so = new SerializedObject(popup);
                    WireField(so, "_spriteConfig", config);

                    var popupGO = (popup as Component).gameObject;
                    var popupPanel = FindChild(popupGO.transform, "LevelInfoPopup");
                    if (popupPanel == null) continue;

                    // -- Wire existing fields --
                    WireField(so, "_popupBackground", popupPanel.GetComponent<Image>());

                    var playBtn = FindChild(popupPanel.transform, "PlayBtn");
                    if (playBtn != null)
                        WireField(so, "_playButtonImage", playBtn.GetComponent<Image>());

                    var closeBtn = FindChild(popupPanel.transform, "CloseBtn");
                    if (closeBtn != null)
                        WireField(so, "_closeButtonImage", closeBtn.GetComponent<Image>());

                    // =============================================
                    // LAYOUT REDESIGN v3 — clean, tight, stylish
                    // =============================================
                    var panelRT = popupPanel.GetComponent<RectTransform>();
                    panelRT.anchorMin = new Vector2(0.06f, 0.12f);
                    panelRT.anchorMax = new Vector2(0.94f, 0.88f);
                    panelRT.offsetMin = Vector2.zero;
                    panelRT.offsetMax = Vector2.zero;

                    // -- Close button: small circle, overlapping top-right corner --
                    if (closeBtn != null)
                    {
                        var closeRT = closeBtn.GetComponent<RectTransform>();
                        closeRT.anchorMin = new Vector2(1f, 1f);
                        closeRT.anchorMax = new Vector2(1f, 1f);
                        closeRT.pivot = new Vector2(0.5f, 0.5f);
                        closeRT.anchoredPosition = new Vector2(8f, 8f);
                        closeRT.sizeDelta = new Vector2(44f, 44f);
                        var oldX = FindChild(closeBtn.transform, "X");
                        if (oldX != null) UnityEngine.Object.DestroyImmediate(oldX);
                    }

                    // -- Level badge "Niveau X" --
                    var levelBadge = FindChild(popupPanel.transform, "LevelBadge");
                    if (levelBadge == null)
                    {
                        levelBadge = new GameObject("LevelBadge");
                        levelBadge.transform.SetParent(popupPanel.transform, false);
                        var badgeRT = levelBadge.AddComponent<RectTransform>();
                        badgeRT.anchorMin = new Vector2(0.03f, 0.94f);
                        badgeRT.anchorMax = new Vector2(0.40f, 0.99f);
                        badgeRT.offsetMin = Vector2.zero;
                        badgeRT.offsetMax = Vector2.zero;
                        var badgeTMP = levelBadge.AddComponent<TextMeshProUGUI>();
                        badgeTMP.text = "Niveau 1";
                        badgeTMP.fontSize = 25;
                        badgeTMP.color = new Color(0.88f, 0.48f, 0.23f, 0.9f); // warm orange
                        badgeTMP.fontStyle = FontStyles.Bold;
                        badgeTMP.alignment = TextAlignmentOptions.TopLeft;
                        badgeTMP.raycastTarget = false;
                        elementsCreated++;
                    }
                    else
                    {
                        var tmp = levelBadge.GetComponent<TextMeshProUGUI>();
                        if (tmp != null) { tmp.fontSize = 25; tmp.fontStyle = FontStyles.Bold; tmp.color = new Color(0.88f, 0.48f, 0.23f, 0.9f); }
                    }
                    WireField(so, "_levelBadgeText", levelBadge.GetComponent<TextMeshProUGUI>());

                    // -- Dish name banner: stylish font --
                    var dishBanner = FindChild(popupPanel.transform, "DishBanner");
                    if (dishBanner != null)
                    {
                        var bannerRT = dishBanner.GetComponent<RectTransform>();
                        bannerRT.anchorMin = new Vector2(0.05f, 0.84f);
                        bannerRT.anchorMax = new Vector2(0.95f, 0.95f);
                        bannerRT.offsetMin = Vector2.zero;
                        bannerRT.offsetMax = Vector2.zero;
                        var bannerImg = dishBanner.GetComponent<Image>();
                        if (bannerImg != null && config.zoneDividerModern != null)
                        {
                            bannerImg.sprite = config.zoneDividerModern;
                            bannerImg.type = Image.Type.Sliced;
                            bannerImg.color = new Color(0.36f, 0.23f, 0.10f, 1f);
                        }
                        var dishNameTMP = FindDeep(dishBanner.transform, "DishName");
                        if (dishNameTMP != null)
                        {
                            var tmp = dishNameTMP.GetComponent<TextMeshProUGUI>();
                            if (tmp != null)
                            {
                                tmp.fontSize = 50;
                                tmp.fontStyle = FontStyles.Bold;
                                // Use FredokaOne for a stylish rounded look
                                var fredoka = Resources.Load<TMP_FontAsset>("Fonts/FredokaOne-Regular SDF");
                                if (fredoka != null) tmp.font = fredoka;
                            }
                        }
                    }

                    // -- Remove city pill to simplify --
                    var cityBg = FindChild(popupPanel.transform, "CityBg");
                    if (cityBg != null)
                        UnityEngine.Object.DestroyImmediate(cityBg);

                    // -- Dish image: centered, square, rounded placeholder --
                    var dishImg = FindChild(popupPanel.transform, "DishImage");
                    if (dishImg != null)
                    {
                        // Use fixed size anchored center for perfect square
                        var dishRT = dishImg.GetComponent<RectTransform>();
                        dishRT.anchorMin = new Vector2(0.5f, 0.69f);
                        dishRT.anchorMax = new Vector2(0.5f, 0.69f);
                        dishRT.pivot = new Vector2(0.5f, 0.5f);
                        dishRT.sizeDelta = new Vector2(380f, 380f);
                        dishRT.anchoredPosition = Vector2.zero;

                        var dImg = dishImg.GetComponent<Image>();
                        if (dImg != null)
                        {
                            dImg.preserveAspect = true;
                            dImg.color = new Color(0.96f, 0.93f, 0.87f, 1f); // warm cream
                            dImg.sprite = null; // clear any dark sprite
                            dImg.type = Image.Type.Simple;
                        }
                        // Remove mask if was added previously
                        var oldMask = dishImg.GetComponent<Mask>();
                        if (oldMask != null) UnityEngine.Object.DestroyImmediate(oldMask);
                    }

                    // -- Ingredients label --
                    var ingredLabel = FindChild(popupPanel.transform, "IngredientsLabel");
                    if (ingredLabel != null)
                    {
                        var rt = ingredLabel.GetComponent<RectTransform>();
                        rt.anchorMin = new Vector2(0.05f, 0.51f);
                        rt.anchorMax = new Vector2(0.95f, 0.57f);
                        rt.offsetMin = Vector2.zero;
                        rt.offsetMax = Vector2.zero;
                        var tmp = ingredLabel.GetComponent<TextMeshProUGUI>();
                        if (tmp != null)
                        {
                            tmp.fontSize = 16;
                            tmp.fontStyle = FontStyles.Bold;
                            tmp.color = new Color(0.36f, 0.23f, 0.10f, 0.5f);
                            tmp.characterSpacing = 3f; // spaced-out tracking
                        }
                    }

                    // -- Ingredients container: transparent bg, individual colored circles --
                    var ingredContainer = FindChild(popupPanel.transform, "IngredientsContainer");
                    if (ingredContainer != null)
                    {
                        var rt = ingredContainer.GetComponent<RectTransform>();
                        rt.anchorMin = new Vector2(0.03f, 0.33f);
                        rt.anchorMax = new Vector2(0.97f, 0.52f);
                        rt.offsetMin = Vector2.zero;
                        rt.offsetMax = Vector2.zero;

                        // Remove bg color — fully transparent
                        var containerImg = ingredContainer.GetComponent<Image>();
                        if (containerImg != null)
                            containerImg.color = new Color(1f, 1f, 1f, 0f);

                        // Style each ingredient: pastel circle bg behind icon, bold label
                        Color[] ingredColors = {
                            new Color(0.96f, 0.91f, 0.82f, 1f), // warm cream
                            new Color(0.89f, 0.95f, 0.87f, 1f), // soft green
                            new Color(0.95f, 0.89f, 0.87f, 1f), // soft peach
                        };

                        for (int ig = 0; ig < 3; ig++)
                        {
                            float xStart = 0.02f + ig * 0.33f;
                            float xEnd = xStart + 0.30f;

                            var iconGO = FindChild(ingredContainer.transform, $"IngredientIcon{ig}");
                            if (iconGO != null)
                            {
                                // Fixed square icon centered on column, inside the circle bg
                                var iconRT = iconGO.GetComponent<RectTransform>();
                                float centerX = (xStart + xEnd) * 0.5f;
                                iconRT.anchorMin = new Vector2(centerX, 0.5f);
                                iconRT.anchorMax = new Vector2(centerX, 0.5f);
                                iconRT.pivot = new Vector2(0.5f, 0.5f);
                                iconRT.sizeDelta = new Vector2(90f, 90f);
                                iconRT.anchoredPosition = new Vector2(0f, 10f);

                                // Remove any old CircleBg child
                                var oldCircle = FindChild(iconGO.transform, "CircleBg");
                                if (oldCircle != null)
                                    UnityEngine.Object.DestroyImmediate(oldCircle);
                            }

                            // Create a sibling circle bg BEHIND the icon — fixed square for true circle
                            var circleBgName = $"IngredCircle{ig}";
                            var circleBg = FindChild(ingredContainer.transform, circleBgName);
                            if (circleBg == null)
                            {
                                circleBg = new GameObject(circleBgName);
                                circleBg.transform.SetParent(ingredContainer.transform, false);
                                var cbRT = circleBg.AddComponent<RectTransform>();
                                circleBg.AddComponent<Image>();
                                circleBg.GetComponent<Image>().raycastTarget = false;
                                // Place behind icons
                                circleBg.transform.SetSiblingIndex(ig);
                                elementsCreated++;
                            }
                            // Position as fixed square centered on each column
                            {
                                var cbRT = circleBg.GetComponent<RectTransform>();
                                float centerX = (xStart + xEnd) * 0.5f;
                                cbRT.anchorMin = new Vector2(centerX, 0.5f);
                                cbRT.anchorMax = new Vector2(centerX, 0.5f);
                                cbRT.pivot = new Vector2(0.5f, 0.5f);
                                cbRT.sizeDelta = new Vector2(130f, 130f);
                                cbRT.anchoredPosition = new Vector2(0f, 10f);
                            }
                            var cbImg = circleBg.GetComponent<Image>();
                            if (cbImg != null)
                            {
                                cbImg.color = ingredColors[ig];
                                // Use badge_level_number (clean circle shape) tinted with pastel
                                if (config.badgeLevelNumber != null)
                                    cbImg.sprite = config.badgeLevelNumber;
                            }

                            // Bold label below — bigger, clearly visible
                            var labelGO = FindChild(ingredContainer.transform, $"IngredientLabel{ig}");
                            if (labelGO != null)
                            {
                                var labelRT = labelGO.GetComponent<RectTransform>();
                                labelRT.anchorMin = new Vector2(xStart - 0.02f, -0.20f);
                                labelRT.anchorMax = new Vector2(xEnd + 0.02f, 0.30f);
                                labelRT.offsetMin = Vector2.zero;
                                labelRT.offsetMax = Vector2.zero;

                                var labelTMP = labelGO.GetComponent<TextMeshProUGUI>();
                                if (labelTMP != null)
                                {
                                    labelTMP.fontSize = 35;
                                    labelTMP.fontStyle = FontStyles.Bold;
                                    labelTMP.color = new Color(0.30f, 0.18f, 0.08f, 1f);
                                    labelTMP.alignment = TextAlignmentOptions.Center;
                                    labelTMP.enableAutoSizing = false;
                                    labelTMP.overflowMode = TextOverflowModes.Ellipsis;
                                }
                            }
                        }
                    }

                    // -- Stars: big, centered --
                    for (int s = 0; s < 3; s++)
                    {
                        var star = FindChild(popupPanel.transform, $"Star{s}");
                        if (star != null)
                        {
                            var starRT = star.GetComponent<RectTransform>();
                            starRT.anchorMin = new Vector2(0.22f + s * 0.16f, 0.21f);
                            starRT.anchorMax = new Vector2(0.38f + s * 0.16f, 0.33f);
                            starRT.offsetMin = Vector2.zero;
                            starRT.offsetMax = Vector2.zero;
                        }
                    }

                    // -- Best score --
                    var bestScoreGO = FindChild(popupPanel.transform, "BestScore");
                    if (bestScoreGO == null)
                    {
                        bestScoreGO = new GameObject("BestScore");
                        bestScoreGO.transform.SetParent(popupPanel.transform, false);
                        var bsRT = bestScoreGO.AddComponent<RectTransform>();
                        bsRT.anchorMin = new Vector2(0.10f, 0.16f);
                        bsRT.anchorMax = new Vector2(0.90f, 0.22f);
                        bsRT.offsetMin = Vector2.zero;
                        bsRT.offsetMax = Vector2.zero;
                        var bsTMP = bestScoreGO.AddComponent<TextMeshProUGUI>();
                        bsTMP.text = "";
                        bsTMP.fontSize = 16;
                        bsTMP.color = new Color(0.88f, 0.48f, 0.23f, 0.9f); // orange accent
                        bsTMP.alignment = TextAlignmentOptions.Center;
                        bsTMP.fontStyle = FontStyles.Bold;
                        bsTMP.raycastTarget = false;
                        elementsCreated++;
                    }
                    else
                    {
                        var bsTMP = bestScoreGO.GetComponent<TextMeshProUGUI>();
                        if (bsTMP != null) { bsTMP.fontSize = 16; bsTMP.fontStyle = FontStyles.Bold; bsTMP.color = new Color(0.88f, 0.48f, 0.23f, 0.9f); }
                    }
                    WireField(so, "_bestScoreText", bestScoreGO.GetComponent<TextMeshProUGUI>());

                    // -- Remove Mamie section if it exists --
                    var mamieSection = FindChild(popupPanel.transform, "MamieSection");
                    if (mamieSection != null)
                        UnityEngine.Object.DestroyImmediate(mamieSection);

                    // -- Play button: full width, bottom --
                    if (playBtn != null)
                    {
                        var playRT = playBtn.GetComponent<RectTransform>();
                        playRT.anchorMin = new Vector2(0.08f, 0.02f);
                        playRT.anchorMax = new Vector2(0.92f, 0.12f);
                        playRT.offsetMin = Vector2.zero;
                        playRT.offsetMax = Vector2.zero;

                        var oldText = FindChild(playBtn.transform, "Text");
                        if (oldText != null)
                        {
                            var legacyText = oldText.GetComponent<UnityEngine.UI.Text>();
                            if (legacyText != null)
                            {
                                legacyText.fontSize = 30;
                                legacyText.fontStyle = FontStyle.Bold;
                            }
                        }
                    }

                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(popup);
                }
                Debug.Log("[MapThemeWiring] LevelInfoPopupUI redesigned & wired.");
            }

            // === Apply sprite images to created elements ===
            ApplySpritesToCreatedElements(mapCanvas, config);

            // Mark scene dirty
            EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            Debug.Log($"[MapThemeWiring] Theme applique: {nodesWired} nodes, {elementsCreated} elements crees. Sauvegardez la scene (Ctrl+S).");
        }

        /// <summary>
        /// Applies actual sprite images to the newly created child elements
        /// and updates existing elements with theme sprites.
        /// </summary>
        private static void ApplySpritesToCreatedElements(GameObject root, MapSpriteConfig config)
        {
            // Header bg
            var topBar = FindDeep(root.transform, "TopBar");
            if (topBar != null && config.headerBg != null)
            {
                var img = topBar.GetComponent<Image>();
                if (img != null) img.sprite = config.headerBg;
            }

            // Navbar bg
            var bottomBar = FindDeep(root.transform, "BottomBar");
            if (bottomBar != null && config.navbarBg != null)
            {
                var img = bottomBar.GetComponent<Image>();
                if (img != null) img.sprite = config.navbarBg;
            }

            // Corner fold
            var cornerFold = FindDeep(root.transform, "CornerFold");
            if (cornerFold != null && config.cornerFoldSubtle != null)
            {
                var img = cornerFold.GetComponent<Image>();
                if (img != null) { img.sprite = config.cornerFoldSubtle; img.color = Color.white; }
            }

            // Gradient top
            var gradientTop = FindDeep(root.transform, "GradientTop");
            if (gradientTop != null && config.bgGradientTop != null)
            {
                var img = gradientTop.GetComponent<Image>();
                if (img != null) { img.sprite = config.bgGradientTop; img.color = Color.white; }
            }

            // Nav indicator
            var navIndicator = FindDeep(root.transform, "NavIndicator");
            if (navIndicator != null && config.navIndicator != null)
            {
                var img = navIndicator.GetComponent<Image>();
                if (img != null) { img.sprite = config.navIndicator; img.color = Color.white; }
            }

            // Tab icons
            string[] tabNames = { "RecipesBtn", "ShopBtn", "DailyBtn", "EventsBtn" };
            Sprite[] tabSprites = { config.iconRecettes, config.iconBoutique, config.iconBonus, config.iconEvents };
            for (int i = 0; i < tabNames.Length; i++)
            {
                var tab = FindDeep(root.transform, tabNames[i]);
                if (tab != null && tabSprites[i] != null)
                {
                    var tabIcon = FindChild(tab.transform, "TabIcon");
                    if (tabIcon != null)
                    {
                        var img = tabIcon.GetComponent<Image>();
                        if (img != null) { img.sprite = tabSprites[i]; img.color = Color.white; }
                    }
                }
            }

            // Profile avatar — fix size and apply sprite
            var avatar = FindDeep(root.transform, "ProfileAvatar");
            if (avatar != null)
            {
                var avatarRect = avatar.GetComponent<RectTransform>();
                if (avatarRect != null)
                {
                    // Constrain avatar inside the header bar (not stretching full height)
                    avatarRect.anchorMin = new Vector2(0f, 0.5f);
                    avatarRect.anchorMax = new Vector2(0f, 0.5f);
                    avatarRect.pivot = new Vector2(0f, 0.5f);
                    avatarRect.anchoredPosition = new Vector2(8f, 0f);
                    avatarRect.sizeDelta = new Vector2(60f, 60f);
                }
                if (config.mamieMiniHappy != null)
                {
                    var img = avatar.GetComponent<Image>();
                    if (img != null)
                    {
                        img.sprite = config.mamieMiniHappy;
                        img.color = Color.white;
                        img.preserveAspect = true;
                    }
                }
                // Hide the old border ring (doesn't look good with the sprite)
                var border = FindChild(avatar.transform, "AvatarBorder");
                if (border != null) border.SetActive(false);
            }

            // Cauris icon & bg — destroy old emoji, add sprite Image
            var caurisDisplayApply = FindDeep(root.transform, "CaurisDisplay");
            if (caurisDisplayApply != null)
            {
                if (config.iconCauris != null)
                {
                    DestroyOldTMPChild(caurisDisplayApply.transform, "Icon");

                    var caurisIconImg = FindChild(caurisDisplayApply.transform, "CaurisIconImg");
                    if (caurisIconImg == null)
                    {
                        caurisIconImg = CreateImageChild(caurisDisplayApply.transform, "CaurisIconImg",
                            new Vector2(0.0f, 0.15f), new Vector2(0.25f, 0.85f),
                            Vector2.zero, Vector2.zero);
                        caurisIconImg.GetComponent<Image>().raycastTarget = false;
                        caurisIconImg.GetComponent<Image>().preserveAspect = true;
                    }
                    var cImg = caurisIconImg.GetComponent<Image>();
                    if (cImg != null) { cImg.sprite = config.iconCauris; cImg.color = Color.white; }
                }
                var bgGO = FindChild(caurisDisplayApply.transform, "Bg");
                if (bgGO != null && config.counterPillBg != null)
                {
                    var img = bgGO.GetComponent<Image>();
                    if (img != null) { img.sprite = config.counterPillBg; img.color = Color.white; }
                }
            }

            // Heart icon & lives bg — destroy old emoji, add sprite Image
            var livesDisplayApply = FindDeep(root.transform, "LivesDisplay");
            if (livesDisplayApply != null)
            {
                if (config.iconHeart != null)
                {
                    DestroyOldTMPChild(livesDisplayApply.transform, "HeartIcon");

                    var heartIconImg = FindChild(livesDisplayApply.transform, "HeartIconImg");
                    if (heartIconImg == null)
                    {
                        heartIconImg = CreateImageChild(livesDisplayApply.transform, "HeartIconImg",
                            new Vector2(0.0f, 0.15f), new Vector2(0.25f, 0.85f),
                            Vector2.zero, Vector2.zero);
                        heartIconImg.GetComponent<Image>().raycastTarget = false;
                        heartIconImg.GetComponent<Image>().preserveAspect = true;
                    }
                    var hImg = heartIconImg.GetComponent<Image>();
                    if (hImg != null) { hImg.sprite = config.iconHeart; hImg.color = Color.white; }
                }
                var bgGO = FindChild(livesDisplayApply.transform, "Bg");
                if (bgGO != null && config.counterPillBg != null)
                {
                    var img = bgGO.GetComponent<Image>();
                    if (img != null) { img.sprite = config.counterPillBg; img.color = Color.white; }
                }
            }

            // Settings icon — replace emoji with sprite
            var settingsBtn = FindDeep(root.transform, "SettingsBtn");
            if (settingsBtn != null && config.iconSettings != null)
            {
                // Destroy old emoji
                DestroyOldTMPChild(settingsBtn.transform, "Icon");

                var settingsIconImg = FindChild(settingsBtn.transform, "SettingsIcon");
                if (settingsIconImg == null)
                {
                    settingsIconImg = CreateImageChild(settingsBtn.transform, "SettingsIcon",
                        new Vector2(0.15f, 0.15f), new Vector2(0.85f, 0.85f),
                        Vector2.zero, Vector2.zero);
                    settingsIconImg.GetComponent<Image>().raycastTarget = false;
                    settingsIconImg.GetComponent<Image>().preserveAspect = true;
                }
                var sImg = settingsIconImg.GetComponent<Image>();
                if (sImg != null) { sImg.sprite = config.iconSettings; sImg.color = Color.white; }
            }

            // Chapter dividers
            foreach (Transform child in FindAllDeep(root.transform, "Chapter_"))
            {
                if (config.zoneDividerModern != null)
                {
                    var img = child.GetComponent<Image>();
                    if (img != null) { img.sprite = config.zoneDividerModern; img.color = Color.white; }
                }
            }

            // Node-level elements (badge, path dot, stamp sprites are applied at runtime via ApplyThemeSprites)
            // But we can set the badge sprite on all BadgeBg elements now
            var mapNodeType = FindType("MapNodeUI");
            if (mapNodeType != null)
            {
                foreach (var node in root.GetComponentsInChildren(mapNodeType, true))
                {
                    var nodeGO = (node as Component).gameObject;

                    var badgeBg = FindChild(nodeGO.transform, "BadgeBg");
                    if (badgeBg != null && config.badgeLevelNumber != null)
                    {
                        var img = badgeBg.GetComponent<Image>();
                        if (img != null) { img.sprite = config.badgeLevelNumber; img.color = Color.white; }
                    }

                    var pathDot = FindChild(nodeGO.transform, "PathDot");
                    if (pathDot != null && config.pathDot != null)
                    {
                        var img = pathDot.GetComponent<Image>();
                        if (img != null) { img.sprite = config.pathDot; img.color = Color.white; }
                    }

                    // PhotoFrame: hide it so it doesn't cover the DishPhoto
                    // (the node_photo_mask sprite is opaque white and blocks the dish image)
                    var photoFrame = FindDeep(nodeGO.transform, "PhotoFrame");
                    if (photoFrame != null)
                    {
                        var img = photoFrame.GetComponent<Image>();
                        if (img != null) img.color = new Color(1f, 1f, 1f, 0f);
                    }

                    // Apply card sprites
                    var cardBg = nodeGO.GetComponent<Image>();
                    if (cardBg != null && config.nodeCardUnlocked != null)
                    {
                        cardBg.sprite = config.nodeCardUnlocked;
                        cardBg.type = Image.Type.Sliced;
                    }

                    // Glow sprite
                    var glow = FindChild(nodeGO.transform, "Glow");
                    if (glow != null && config.nodeCardCurrentGlow != null)
                    {
                        var img = glow.GetComponent<Image>();
                        if (img != null) img.sprite = config.nodeCardCurrentGlow;
                    }

                    // Stars
                    for (int s = 0; s < 3; s++)
                    {
                        var star = FindChild(nodeGO.transform, $"Star{s}");
                        if (star != null && config.starEmpty != null)
                        {
                            var img = star.GetComponent<Image>();
                            if (img != null) { img.sprite = config.starEmpty; img.color = Color.white; }
                        }
                    }
                }
            }

            // Popup elements
            var popupOverlay = FindDeep(root.transform, "PopupOverlay");
            if (popupOverlay != null)
            {
                // Backdrop
                var overlayImg = popupOverlay.GetComponent<Image>();
                if (overlayImg != null && config.backdrop != null)
                    overlayImg.sprite = config.backdrop;

                var popupPanel = FindChild(popupOverlay.transform, "LevelInfoPopup");
                if (popupPanel != null)
                {
                    if (config.popupBg != null)
                    {
                        var img = popupPanel.GetComponent<Image>();
                        if (img != null) { img.sprite = config.popupBg; img.type = Image.Type.Sliced; img.color = Color.white; }
                    }

                    var playBtn = FindChild(popupPanel.transform, "PlayBtn");
                    if (playBtn != null && config.btnPlay != null)
                    {
                        var img = playBtn.GetComponent<Image>();
                        if (img != null) { img.sprite = config.btnPlay; img.type = Image.Type.Sliced; img.color = Color.white; }
                    }

                    var closeBtn = FindChild(popupPanel.transform, "CloseBtn");
                    if (closeBtn != null && config.btnClose != null)
                    {
                        var img = closeBtn.GetComponent<Image>();
                        if (img != null) { img.sprite = config.btnClose; img.color = Color.white; }
                    }

                    // Popup stars
                    for (int s = 0; s < 3; s++)
                    {
                        var star = FindChild(popupPanel.transform, $"Star{s}");
                        if (star != null && config.starEmpty != null)
                        {
                            var img = star.GetComponent<Image>();
                            if (img != null) { img.sprite = config.starEmpty; img.color = Color.white; }
                        }
                    }
                }
            }
        }

        // ================================================================
        //  HELPERS
        // ================================================================

        /// <summary>
        /// Removes duplicate children with the given name, keeping only the first one found.
        /// Fixes accumulation from multiple wiring runs.
        /// </summary>
        private static void CleanDuplicateChildren(Transform parent, string childName)
        {
            if (parent == null) return;
            bool foundFirst = false;
            // Collect duplicates first, then destroy (can't modify during iteration)
            var toDestroy = new System.Collections.Generic.List<GameObject>();
            for (int i = 0; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i);
                if (child.name == childName)
                {
                    if (foundFirst)
                        toDestroy.Add(child.gameObject);
                    else
                        foundFirst = true;
                }
            }
            foreach (var go in toDestroy)
                UnityEngine.Object.DestroyImmediate(go);
        }

        private static int _dummy = 0;

        private static GameObject FindInScene(string goName)
        {
            var go = GameObject.Find(goName);
            if (go != null) return go;
            var all = Resources.FindObjectsOfTypeAll<GameObject>();
            return Array.Find(all, g => g.name == goName && g.scene.IsValid());
        }

        private static GameObject FindChild(Transform parent, string name)
        {
            if (parent == null) return null;
            var t = parent.Find(name);
            return t != null ? t.gameObject : null;
        }

        private static GameObject FindDeep(Transform parent, string name)
        {
            if (parent == null) return null;
            // First pass: exact match
            foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name)
                    return child.gameObject;
            }
            // Second pass: StartsWith (for Chapter_ etc.)
            foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
            {
                if (child.name.StartsWith(name))
                    return child.gameObject;
            }
            return null;
        }

        private static Transform[] FindAllDeep(Transform parent, string prefix)
        {
            return parent.GetComponentsInChildren<Transform>(true)
                .Where(t => t.name.StartsWith(prefix))
                .ToArray();
        }

        /// <summary>
        /// Creates a fixed-size Image child (anchors are same point, size via sizeDelta).
        /// </summary>
        private static GameObject CreateFixedChild(Transform parent, string name,
            Vector2 anchor, Vector2 anchorSame,
            Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchorSame;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;
            go.AddComponent<Image>();
            return go;
        }

        private static GameObject CreateImageChild(Transform parent, string name,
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
            rect.offsetMin = (anchorMin != anchorMax) ? Vector2.zero : rect.offsetMin;
            rect.offsetMax = (anchorMin != anchorMax) ? Vector2.zero : rect.offsetMax;
            go.AddComponent<Image>();
            return go;
        }

        private static Image EnsureImage(GameObject go, ref int count)
        {
            var img = go.GetComponent<Image>();
            if (img == null)
            {
                img = go.AddComponent<Image>();
                count++;
            }
            return img;
        }

        /// <summary>
        /// Destroys a child GameObject if it has a TMP component (old emoji placeholder).
        /// </summary>
        private static void DestroyOldTMPChild(Transform parent, string childName)
        {
            var child = FindChild(parent, childName);
            if (child == null) return;
            if (child.GetComponent<TextMeshProUGUI>() != null)
            {
                UnityEngine.Object.DestroyImmediate(child);
                Debug.Log($"[MapThemeWiring] Destroyed old TMP '{childName}' on {parent.name}");
            }
        }

        private static void WireField(SerializedObject so, string fieldName, UnityEngine.Object obj)
        {
            if (obj == null) return;
            var prop = so.FindProperty(fieldName);
            if (prop != null)
                prop.objectReferenceValue = obj;
            else
                Debug.LogWarning($"[MapThemeWiring] Field '{fieldName}' not found on {so.targetObject.GetType().Name}");
        }

        private static Type FindType(string typeName) =>
            AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                .FirstOrDefault(t => t.Name == typeName && typeof(Component).IsAssignableFrom(t));
    }
}
