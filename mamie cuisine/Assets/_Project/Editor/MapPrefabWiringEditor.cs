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
    /// Editor tool that builds the Cote d'Ivoire map UI hierarchy in the scene
    /// and wires all SerializeField references on CoteIvoireMapUI, MapNodeUI,
    /// and LevelInfoPopupUI.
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

        // ── Palette ─────────────────────────────────────────────────────
        private static readonly Color COL_MAP_BG       = new(0.85f, 0.78f, 0.65f, 1f);
        private static readonly Color COL_HEADER_BG    = new(0.75f, 0.60f, 0.40f, 0.9f);
        private static readonly Color COL_WHITE        = Color.white;
        private static readonly Color COL_DARK_BROWN   = new(0.3f, 0.2f, 0.1f);
        private static readonly Color COL_LIGHT_BROWN  = new(0.4f, 0.25f, 0.1f);
        private static readonly Color COL_LOCK         = new(0.3f, 0.3f, 0.3f, 0.7f);
        private static readonly Color COL_GLOW         = new(1f, 0.9f, 0.3f, 0.4f);
        private static readonly Color COL_STAR         = new(1f, 0.84f, 0f);
        private static readonly Color COL_POPUP_BG     = new(1f, 0.97f, 0.90f, 0.98f);
        private static readonly Color COL_PLAY_BTN     = new(0.2f, 0.75f, 0.3f);
        private static readonly Color COL_CLOSE_BTN    = new(0.8f, 0.3f, 0.2f);
        private static readonly Color COL_VIEWPORT_MASK = new(0f, 0f, 0f, 0.01f);

        // Zone node colors
        private static readonly Color COL_ZONE_1 = new(0.95f, 0.85f, 0.55f); // Gold
        private static readonly Color COL_ZONE_2 = new(0.55f, 0.85f, 0.65f); // Green
        private static readonly Color COL_ZONE_3 = new(0.65f, 0.75f, 0.95f); // Blue
        private static readonly Color COL_ZONE_4 = new(0.95f, 0.70f, 0.55f); // Orange
        private static readonly Color COL_ZONE_5 = new(0.85f, 0.60f, 0.95f); // Purple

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

            // Map panel (root container)
            var mapPanel = MakePanel(safeArea.transform, "MapPanel", COL_MAP_BG,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Add CanvasGroup for DOTween fade animations
            if (mapPanel.GetComponent<CanvasGroup>() == null)
                mapPanel.AddComponent<CanvasGroup>();

            // Header bar
            var header = BuildHeader(mapPanel.transform);

            // Back button
            var backButton = BuildBackButton(mapPanel.transform);

            // Scroll area with nodes
            var (scrollRect, mapContent, levelNodes) = BuildScrollArea(mapPanel.transform);

            // Level info popup
            var popup = BuildLevelInfoPopup(mapPanel.transform);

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
                // Zone name is now TMPro (for DOTween animations)
                var zoneNameTMP = header.transform.Find("ZoneName");
                if (zoneNameTMP != null && TmpType != null)
                    WireField(so, "_zoneNameText", zoneNameTMP.GetComponent(TmpType));
                else
                    WireField(so, "_zoneNameText", zoneNameTMP?.GetComponent<Text>());
                WireField(so, "_backButton", backButton.GetComponent<Button>());
                WireField(so, "_levelInfoPopup", popup.GetComponent(FindType("LevelInfoPopupUI")));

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

            EditorUtility.DisplayDialog("Map Build Complete",
                $"CoteIvoireMap_Canvas construit et wire:\n\n" +
                $"- {TOTAL_LEVELS} nodes de niveau\n" +
                $"- LevelInfoPopup\n" +
                $"- Header avec nom de zone\n" +
                $"- Bouton retour\n" +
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

        private static GameObject BuildHeader(Transform parent)
        {
            var header = MakePanel(parent, "Header", COL_HEADER_BG,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                Vector2.zero, new Vector2(0f, 90f));
            var headerRect = header.GetComponent<RectTransform>();
            headerRect.pivot = new Vector2(0.5f, 1f);
            headerRect.anchoredPosition = Vector2.zero;
            headerRect.offsetMin = new Vector2(0f, headerRect.offsetMin.y);
            headerRect.offsetMax = new Vector2(0f, 0f);

            // Zone name text (TMPro for DOTween color/alpha animations)
            var zoneGO = MakeTMPText(header.transform, "ZoneName",
                "Abidjan", 36, COL_WHITE,
                Vector2.zero, Vector2.one);
            // Stretch fill
            var zoneRect = zoneGO.GetComponent<RectTransform>();
            zoneRect.anchorMin = Vector2.zero;
            zoneRect.anchorMax = Vector2.one;
            zoneRect.offsetMin = Vector2.zero;
            zoneRect.offsetMax = Vector2.zero;

            return header;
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

        private static (ScrollRect scrollRect, RectTransform mapContent, GameObject[] nodes)
            BuildScrollArea(Transform parent)
        {
            // Scroll area
            var scrollGO = new GameObject("ScrollView");
            scrollGO.transform.SetParent(parent, false);
            var scrollRectComp = scrollGO.AddComponent<RectTransform>();
            scrollRectComp.anchorMin = new Vector2(0, 0);
            scrollRectComp.anchorMax = new Vector2(1, 0.92f);
            scrollRectComp.offsetMin = Vector2.zero;
            scrollRectComp.offsetMax = Vector2.zero;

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

            float contentHeight = 150f + TOTAL_LEVELS * 140f;
            mapContent.sizeDelta = new Vector2(0, contentHeight);
            scrollRect.content = mapContent;

            // Create level nodes
            var nodes = new GameObject[TOTAL_LEVELS];
            for (int i = 0; i < TOTAL_LEVELS; i++)
            {
                nodes[i] = BuildLevelNode(mapContent, i);
            }

            return (scrollRect, mapContent, nodes);
        }

        private static GameObject BuildLevelNode(RectTransform parent, int index)
        {
            int levelNum = index + 1;
            var nodeGO = new GameObject($"Node_{levelNum:D2}");
            nodeGO.transform.SetParent(parent, false);
            var nodeRect = nodeGO.AddComponent<RectTransform>();
            nodeRect.anchorMin = new Vector2(0.5f, 1f);
            nodeRect.anchorMax = new Vector2(0.5f, 1f);
            nodeRect.pivot = new Vector2(0.5f, 0.5f);

            float xPos = (index % 2 == 0) ? -120f : 120f;
            float yPos = -100f - (index * 140f);
            nodeRect.anchoredPosition = new Vector2(xPos, yPos);
            nodeRect.sizeDelta = new Vector2(140, 140);

            // Node background - color per zone
            Color nodeColor = levelNum <= ZONE_1_END ? COL_ZONE_1
                : levelNum <= ZONE_2_END ? COL_ZONE_2
                : levelNum <= ZONE_3_END ? COL_ZONE_3
                : levelNum <= ZONE_4_END ? COL_ZONE_4
                : COL_ZONE_5;

            var nodeImg = nodeGO.AddComponent<Image>();
            nodeImg.color = nodeColor;

            var btn = nodeGO.AddComponent<Button>();
            btn.targetGraphic = nodeImg;
            var colors = btn.colors;
            colors.highlightedColor = new Color(1f, 0.95f, 0.7f);
            colors.pressedColor = new Color(0.9f, 0.75f, 0.4f);
            btn.colors = colors;

            // Level number text (TMPro for DOTween compatibility)
            var numGO = MakeTMPText(nodeGO.transform, "Num",
                levelNum.ToString(), 36, COL_DARK_BROWN,
                Vector2.zero, Vector2.one);
            var numRect = numGO.GetComponent<RectTransform>();
            numRect.anchorMin = Vector2.zero;
            numRect.anchorMax = Vector2.one;
            numRect.offsetMin = new Vector2(0, 20);
            numRect.offsetMax = Vector2.zero;

            // Attention arrow (bouncing indicator above current level node)
            var arrowGO = new GameObject("AttentionArrow");
            arrowGO.transform.SetParent(nodeGO.transform, false);
            var arrowRect = arrowGO.AddComponent<RectTransform>();
            arrowRect.anchorMin = new Vector2(0.35f, 1.05f);
            arrowRect.anchorMax = new Vector2(0.65f, 1.30f);
            arrowRect.offsetMin = Vector2.zero;
            arrowRect.offsetMax = Vector2.zero;
            var arrowImg = arrowGO.AddComponent<Image>();
            arrowImg.color = new Color(1f, 0.9f, 0.3f, 0.9f);
            arrowGO.SetActive(false);

            // Lock icon
            var lockGO = MakePanel(nodeGO.transform, "Lock", COL_LOCK,
                Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);

            // Glow effect
            var glowGO = new GameObject("Glow");
            glowGO.transform.SetParent(nodeGO.transform, false);
            var glowRect = glowGO.AddComponent<RectTransform>();
            glowRect.anchorMin = new Vector2(-0.1f, -0.1f);
            glowRect.anchorMax = new Vector2(1.1f, 1.1f);
            glowRect.offsetMin = Vector2.zero;
            glowRect.offsetMax = Vector2.zero;
            var glowImg = glowGO.AddComponent<Image>();
            glowImg.color = COL_GLOW;
            glowGO.transform.SetAsFirstSibling();
            glowGO.SetActive(false);

            // Stars row (3 stars)
            Image[] stars = new Image[3];
            for (int s = 0; s < 3; s++)
            {
                var starGO = new GameObject($"Star{s}");
                starGO.transform.SetParent(nodeGO.transform, false);
                var starRect = starGO.AddComponent<RectTransform>();
                starRect.anchorMin = new Vector2(0.15f + s * 0.25f, 0);
                starRect.anchorMax = new Vector2(0.35f + s * 0.25f, 0.22f);
                starRect.offsetMin = Vector2.zero;
                starRect.offsetMax = Vector2.zero;
                stars[s] = starGO.AddComponent<Image>();
                stars[s].color = COL_STAR;
            }

            // City label below node
            var cityGO = MakeLegacyText(nodeGO.transform, "City",
                (index < CityNames.Length) ? CityNames[index] : "", 18, COL_LIGHT_BROWN,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(280f, 30f));
            var cityRect = cityGO.GetComponent<RectTransform>();
            cityRect.anchorMin = new Vector2(-0.5f, -0.05f);
            cityRect.anchorMax = new Vector2(1.5f, -0.35f);
            cityRect.pivot = new Vector2(0.5f, 1f);
            cityRect.offsetMin = Vector2.zero;
            cityRect.offsetMax = Vector2.zero;

            // Add MapNodeUI component and wire
            var mapNodeType = FindType("MapNodeUI");
            if (mapNodeType != null)
            {
                var mapNode = nodeGO.AddComponent(mapNodeType);
                var so = new SerializedObject(mapNode);
                WireField(so, "_nodeButton", btn);
                // Level number is now TMPro
                if (TmpType != null)
                    WireField(so, "_levelNumberText", numGO.GetComponent(TmpType));
                WireField(so, "_nodeIcon", nodeImg);
                WireField(so, "_lockIcon", lockGO.GetComponent<Image>());
                WireField(so, "_glowEffect", glowGO);
                WireField(so, "_attentionArrow", arrowRect);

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

            // ── "INGREDIENTS PRINCIPAUX" label ──
            var ingredLabelGO = MakeTMPText(popupGO.transform, "IngredientsLabel",
                "INGREDIENTS PRINCIPAUX", 18, COL_DARK_BROWN,
                new Vector2(0.05f, 0.78f), new Vector2(0.95f, 0.85f));

            // ── 3 Ingredient slots (icon + label each) ──
            var ingredContainerGO = MakePanel(popupGO.transform, "IngredientsContainer",
                new Color(0.92f, 0.90f, 0.85f, 0.8f),
                new Vector2(0.10f, 0.64f), new Vector2(0.90f, 0.79f),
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

                // Ingredient label
                ingredLabelGOs[i] = MakeTMPText(ingredContainerGO.transform, $"IngredientLabel{i}",
                    $"Ingredient {i + 1}", 14, COL_DARK_BROWN,
                    new Vector2(xStart, 0.0f), new Vector2(xEnd, 0.30f));
            }

            // ── Dish image (center) ──
            var dishImgGO = new GameObject("DishImage");
            dishImgGO.transform.SetParent(popupGO.transform, false);
            var dishImgRect = dishImgGO.AddComponent<RectTransform>();
            dishImgRect.anchorMin = new Vector2(0.25f, 0.38f);
            dishImgRect.anchorMax = new Vector2(0.75f, 0.64f);
            dishImgRect.offsetMin = Vector2.zero;
            dishImgRect.offsetMax = Vector2.zero;
            var dishImg = dishImgGO.AddComponent<Image>();
            dishImg.color = new Color(0.9f, 0.8f, 0.6f, 1f); // placeholder

            // ── Mamie portrait + speech (bottom-left) ──
            var mamieContainerGO = new GameObject("MamieContainer");
            mamieContainerGO.transform.SetParent(popupGO.transform, false);
            var mamieContRect = mamieContainerGO.AddComponent<RectTransform>();
            mamieContRect.anchorMin = new Vector2(0.03f, 0.22f);
            mamieContRect.anchorMax = new Vector2(0.50f, 0.40f);
            mamieContRect.offsetMin = Vector2.zero;
            mamieContRect.offsetMax = Vector2.zero;

            // Portrait
            var portraitGO = new GameObject("MamiePortrait");
            portraitGO.transform.SetParent(mamieContainerGO.transform, false);
            var portraitRect = portraitGO.AddComponent<RectTransform>();
            portraitRect.anchorMin = new Vector2(0f, 0f);
            portraitRect.anchorMax = new Vector2(0.30f, 1f);
            portraitRect.offsetMin = Vector2.zero;
            portraitRect.offsetMax = Vector2.zero;
            var portraitImg = portraitGO.AddComponent<Image>();
            portraitImg.color = new Color(0.8f, 0.7f, 0.5f, 1f); // placeholder

            // Speech text
            var speechGO = MakeTMPText(mamieContainerGO.transform, "MamieSpeech",
                "Mamie Cuisine:\n\"Collecte tout pour\nle chef-d'oeuvre!\"", 13, COL_DARK_BROWN,
                new Vector2(0.32f, 0f), new Vector2(1f, 1f));

            // ── Budget marche (bottom-right) ──
            var budgetContGO = MakePanel(popupGO.transform, "BudgetContainer",
                new Color(1f, 0.92f, 0.65f, 1f),
                new Vector2(0.55f, 0.25f), new Vector2(0.95f, 0.38f),
                Vector2.zero, Vector2.zero);
            SetAnchorsStretched(budgetContGO);

            var budgetLabelGO = MakeTMPText(budgetContGO.transform, "BudgetLabel",
                "BUDGET MARCHE", 14, COL_DARK_BROWN,
                new Vector2(0.05f, 0.50f), new Vector2(0.95f, 0.95f));

            var budgetValueGO = MakeTMPText(budgetContGO.transform, "BudgetValue",
                "500 Cauris", 18, COL_DARK_BROWN,
                new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.55f));

            // ── Stars (3, centered) ──
            Image[] popupStars = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var starGO = new GameObject($"Star{i}");
                starGO.transform.SetParent(popupGO.transform, false);
                var starRect = starGO.AddComponent<RectTransform>();
                starRect.anchorMin = new Vector2(0.28f + i * 0.14f, 0.13f);
                starRect.anchorMax = new Vector2(0.40f + i * 0.14f, 0.24f);
                starRect.offsetMin = Vector2.zero;
                starRect.offsetMax = Vector2.zero;
                popupStars[i] = starGO.AddComponent<Image>();
                popupStars[i].color = COL_STAR;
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
                WireTMPField(so, "_budgetText", budgetValueGO);
                WireTMPField(so, "_mamieSpeechText", speechGO);

                // Images
                WireField(so, "_dishImage", dishImg);
                WireField(so, "_mamiePortrait", portraitImg);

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
                "Backdrop", "Decoration", "Prop", "Line"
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
