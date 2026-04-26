using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Editor tool that rebuilds the IngredientPurchasePopup prefab hierarchy
    /// to match the map popup style (LevelInfoPopup), with themed background,
    /// backdrop overlay, ingredient cards, and animated buttons.
    ///
    /// Menu: Mamie Cuisine / Prefab Setup / Ingredient Purchase Popup
    /// </summary>
    public static class IngredientPurchasePopupWiringEditor
    {
        // ── Reference resolution ─────────────────────────────────────────
        private const float REF_W = 1080f;
        private const float REF_H = 1920f;

        // ── Color palette (matches map popup style) ──────────────────────
        private static readonly Color COL_BACKDROP = new(0f, 0f, 0f, 0.7f);
        private static readonly Color COL_PANEL_BG = new(0.15f, 0.10f, 0.05f, 0.97f);
        private static readonly Color COL_TITLE = new(1f, 0.84f, 0f);        // gold
        private static readonly Color COL_DIVIDER = new(1f, 0.85f, 0.3f, 0.25f);
        private static readonly Color COL_DESC = new(0.88f, 0.82f, 0.72f);
        private static readonly Color COL_BALANCE = new(1f, 0.85f, 0f);
        private static readonly Color COL_ICON_BG = new(0.25f, 0.18f, 0.10f, 0.9f);
        private static readonly Color COL_BORDER_RED = new(0.9f, 0.2f, 0.1f, 0.6f);
        private static readonly Color COL_INGREDIENT_NAME = new(1f, 1f, 1f);
        private static readonly Color COL_BTN_BUY = new(0.18f, 0.62f, 0.12f);
        private static readonly Color COL_BTN_DECLINE = new(0.55f, 0.22f, 0.15f);
        private static readonly Color COL_BTN_AD = new(0.15f, 0.45f, 0.70f);
        private static readonly Color COL_WHITE = Color.white;
        private static readonly Color COL_CAURIS_ICON = new(1f, 0.82f, 0.2f);

        // ── TMP type (reflection) ───────────────────────────────────────
        private static Type _tmpType;
        private static Type TmpType => _tmpType ??= FindType("TextMeshProUGUI");

        // ================================================================
        //  MENU ENTRY
        // ================================================================

        [MenuItem("Mamie Cuisine/Prefab Setup/Ingredient Purchase Popup")]
        public static void BuildIngredientPurchasePopup()
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Erreur",
                    "Quittez le Play Mode avant de lancer cette commande.", "OK");
                return;
            }

            // Find or create the popup in the scene
            var popupGO = FindInScene("IngredientPurchasePopup");
            if (popupGO == null)
            {
                // Find KitchenHud_Canvas or UICanvas as parent
                var parentCanvas = FindInScene("KitchenHud_Canvas")
                    ?? FindInScene("UICanvas");

                if (parentCanvas == null)
                {
                    EditorUtility.DisplayDialog("Erreur",
                        "Aucun canvas trouve (KitchenHud_Canvas ou UICanvas).\n" +
                        "Lancez d'abord 'Mamie Cuisine > HUD > Build All HUD Canvases'.",
                        "OK");
                    return;
                }

                popupGO = new GameObject("IngredientPurchasePopup");
                popupGO.transform.SetParent(parentCanvas.transform, false);

                // Stretch to fill parent
                var rt = popupGO.AddComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }
            else
            {
                // Clear existing children
                for (int i = popupGO.transform.childCount - 1; i >= 0; i--)
                    Undo.DestroyObjectImmediate(popupGO.transform.GetChild(i).gameObject);

                // Remove old component
                RemoveComponentByName(popupGO, "IngredientPurchasePopupUI");
            }

            // Ensure RectTransform stretches
            var popupRT = popupGO.GetComponent<RectTransform>();
            if (popupRT == null) popupRT = popupGO.AddComponent<RectTransform>();
            popupRT.anchorMin = Vector2.zero;
            popupRT.anchorMax = Vector2.one;
            popupRT.offsetMin = Vector2.zero;
            popupRT.offsetMax = Vector2.zero;

            // ── Build hierarchy ──
            BuildPopupHierarchy(popupGO);

            // ── Wire component ──
            WireComponent(popupGO);

            // ── Save as prefab ──
            const string prefabPath = "Assets/_Project/Prefabs/UI/IngredientPurchasePopup.prefab";
            PrefabUtility.SaveAsPrefabAsset(popupGO, prefabPath);

            // Wire the KitchenGameManager reference
            WireKitchenGameManagerReference(popupGO);

            popupGO.SetActive(false);

            EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            EditorUtility.DisplayDialog("Popup Build Complete",
                "IngredientPurchasePopup a ete reconstruit avec le style map.\n\n" +
                $"Prefab sauvegarde: {prefabPath}\n\n" +
                "Sauvegardez la scene (Ctrl+S) puis testez en Play Mode.",
                "OK");
        }

        // ================================================================
        //  HIERARCHY BUILDER
        // ================================================================

        private static void BuildPopupHierarchy(GameObject root)
        {
            // ── 1. Backdrop (full screen dark overlay) ──
            var backdropGO = MakeImageStretched(root.transform, "Backdrop", COL_BACKDROP);
            backdropGO.AddComponent<Button>(); // Prevents clicks through to game

            // ── 2. Panel (centered card) ──
            var panelGO = MakePanel(root.transform, "Panel", COL_PANEL_BG,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(680, 820));

            var panelRT = panelGO.GetComponent<RectTransform>();

            // Content size fitter so panel adapts to content
            var csf = panelGO.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Vertical layout for panel content
            var vlg = panelGO.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(40, 40, 30, 30);
            vlg.spacing = 16;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // ── 2a. Title ──
            var titleGO = MakeTMP(panelGO.transform, "Title",
                "Ingredients manquants !", 36, COL_TITLE,
                new Vector2(0, 1), new Vector2(1, 1),
                Vector2.zero, new Vector2(0, 50));
            SetTMPBold(titleGO);
            var titleLE = titleGO.AddComponent<LayoutElement>();
            titleLE.preferredHeight = 50;

            // ── 2b. Divider ──
            var dividerGO = MakeImage(panelGO.transform, "TitleDivider", COL_DIVIDER,
                new Vector2(0, 0.5f), new Vector2(1, 0.5f),
                Vector2.zero, new Vector2(0, 2));
            var divLE = dividerGO.AddComponent<LayoutElement>();
            divLE.preferredHeight = 2;

            // ── 2c. Description ──
            var descGO = MakeTMP(panelGO.transform, "Description",
                "Achete 3 de chaque\npour continuer a cuisiner !", 24, COL_DESC,
                new Vector2(0, 1), new Vector2(1, 1),
                Vector2.zero, new Vector2(0, 55));
            var descLE = descGO.AddComponent<LayoutElement>();
            descLE.preferredHeight = 55;

            // ── 2d. Ingredient strip (HLG with 3 slots) ──
            var stripGO = new GameObject("IngredientStrip");
            stripGO.transform.SetParent(panelGO.transform, false);
            var stripRT = stripGO.AddComponent<RectTransform>();
            stripRT.sizeDelta = new Vector2(0, 160);
            var stripLE = stripGO.AddComponent<LayoutElement>();
            stripLE.preferredHeight = 160;

            var hlg = stripGO.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 24;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            // Build 3 ingredient card slots
            for (int i = 0; i < 3; i++)
                BuildIngredientSlot(stripGO.transform, i);

            // ── 2e. Balance row ──
            var balanceRowGO = new GameObject("BalanceRow");
            balanceRowGO.transform.SetParent(panelGO.transform, false);
            var balanceRowRT = balanceRowGO.AddComponent<RectTransform>();
            balanceRowRT.sizeDelta = new Vector2(0, 36);
            var balRowLE = balanceRowGO.AddComponent<LayoutElement>();
            balRowLE.preferredHeight = 36;

            var balHLG = balanceRowGO.AddComponent<HorizontalLayoutGroup>();
            balHLG.spacing = 8;
            balHLG.childAlignment = TextAnchor.MiddleCenter;
            balHLG.childControlWidth = false;
            balHLG.childControlHeight = false;
            balHLG.childForceExpandWidth = false;
            balHLG.childForceExpandHeight = false;

            // Cauris icon
            var caurisIconGO = MakeImage(balanceRowGO.transform, "CaurisIcon", COL_CAURIS_ICON,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(28, 28));

            // Balance text
            var balanceGO = MakeTMP(balanceRowGO.transform, "BalanceText",
                "500 cauris", 26, COL_BALANCE,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(200, 36));
            SetTMPBold(balanceGO);

            // ── 2f. Spacer ──
            var spacerGO = new GameObject("Spacer");
            spacerGO.transform.SetParent(panelGO.transform, false);
            spacerGO.AddComponent<RectTransform>();
            var spacerLE = spacerGO.AddComponent<LayoutElement>();
            spacerLE.preferredHeight = 8;

            // ── 2g. Buttons (order: ad → buy → decline) ──
            // Watch Ad button (hidden by default, shown when ad available)
            var adBtnGO = BuildButton(panelGO.transform, "WatchAdButton",
                "Pub gratuite (2)", COL_BTN_AD, 65);
            adBtnGO.SetActive(false);

            // Buy button
            var buyBtnGO = BuildButton(panelGO.transform, "BuyButton",
                "Acheter (80 cauris)", COL_BTN_BUY, 70);

            // Decline button
            var declineBtnGO = BuildButton(panelGO.transform, "DeclineButton",
                "Continuer sans", COL_BTN_DECLINE, 65);
        }

        private static void BuildIngredientSlot(Transform parent, int index)
        {
            var slotGO = new GameObject($"IngredientSlot_{index}");
            slotGO.transform.SetParent(parent, false);
            var slotRT = slotGO.AddComponent<RectTransform>();
            slotRT.sizeDelta = new Vector2(140, 160);

            // Vertical layout inside each slot
            var vlg = slotGO.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;
            vlg.padding = new RectOffset(5, 5, 5, 5);

            // Icon background (circle-ish container)
            var iconBgGO = MakeImage(slotGO.transform, "IconBg", COL_ICON_BG,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(110, 110));

            // Red border (behind the bg, slightly larger)
            var borderGO = MakeImage(iconBgGO.transform, "Border", COL_BORDER_RED,
                new Vector2(0f, 0f), new Vector2(1f, 1f),
                Vector2.zero, Vector2.zero);
            var borderRT = borderGO.GetComponent<RectTransform>();
            borderRT.offsetMin = new Vector2(-4, -4);
            borderRT.offsetMax = new Vector2(4, 4);
            borderGO.transform.SetAsFirstSibling();
            borderGO.GetComponent<Image>().raycastTarget = false;

            // Ingredient icon (inside bg, padded)
            var iconGO = MakeImage(iconBgGO.transform, "Icon", COL_WHITE,
                new Vector2(0.1f, 0.1f), new Vector2(0.9f, 0.9f),
                Vector2.zero, Vector2.zero);
            var iconRT = iconGO.GetComponent<RectTransform>();
            iconRT.offsetMin = Vector2.zero;
            iconRT.offsetMax = Vector2.zero;
            iconGO.GetComponent<Image>().preserveAspect = true;
            iconGO.GetComponent<Image>().raycastTarget = false;

            // Ingredient name
            var nameGO = MakeTMP(slotGO.transform, "Name",
                $"Ingredient {index + 1}", 20, COL_INGREDIENT_NAME,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(130, 30));
            SetTMPBold(nameGO);
        }

        private static GameObject BuildButton(Transform parent, string name,
            string text, Color bgColor, float height)
        {
            var btnGO = new GameObject(name);
            btnGO.transform.SetParent(parent, false);
            var btnRT = btnGO.AddComponent<RectTransform>();
            btnRT.sizeDelta = new Vector2(0, height);
            var btnLE = btnGO.AddComponent<LayoutElement>();
            btnLE.preferredHeight = height;

            var btnImg = btnGO.AddComponent<Image>();
            btnImg.color = bgColor;

            btnGO.AddComponent<Button>();
            btnGO.AddComponent<CanvasGroup>(); // For fade animation

            // Button text
            var txtGO = MakeTMP(btnGO.transform, "Text",
                text, 24, COL_WHITE,
                new Vector2(0, 0), new Vector2(1, 1),
                Vector2.zero, Vector2.zero);
            var txtRT = txtGO.GetComponent<RectTransform>();
            txtRT.offsetMin = new Vector2(10, 5);
            txtRT.offsetMax = new Vector2(-10, -5);
            SetTMPBold(txtGO);

            return btnGO;
        }

        // ================================================================
        //  WIRING
        // ================================================================

        private static void WireComponent(GameObject root)
        {
            var comp = AddComponentByName(root, "IngredientPurchasePopupUI");
            if (comp == null) return;

            var so = new SerializedObject(comp);

            // ── Popup structure ──
            var cg = root.GetComponent<CanvasGroup>();
            if (cg == null) cg = root.AddComponent<CanvasGroup>();
            WireField(so, "_popupCanvasGroup", cg);

            var panel = root.transform.Find("Panel");
            if (panel != null)
            {
                WireField(so, "_panelRT", panel.GetComponent<RectTransform>());
                WireField(so, "_panelBackground", panel.GetComponent<Image>());
            }

            var backdrop = root.transform.Find("Backdrop");
            if (backdrop != null)
                WireField(so, "_backdropImage", backdrop.GetComponent<Image>());

            // ── Title ──
            var title = panel?.Find("Title");
            if (title != null)
                WireField(so, "_titleText", GetTmpComponent(title.gameObject));

            // ── Divider ──
            var divider = panel?.Find("TitleDivider");
            if (divider != null)
                WireField(so, "_titleDivider", divider.GetComponent<Image>());

            // ── Description ──
            var desc = panel?.Find("Description");
            if (desc != null)
                WireField(so, "_descriptionText", GetTmpComponent(desc.gameObject));

            // ── Balance ──
            var balanceRow = panel?.Find("BalanceRow");
            if (balanceRow != null)
            {
                var balText = balanceRow.Find("BalanceText");
                if (balText != null)
                    WireField(so, "_balanceText", GetTmpComponent(balText.gameObject));

                var caurisIcon = balanceRow.Find("CaurisIcon");
                if (caurisIcon != null)
                    WireField(so, "_caurisIcon", caurisIcon.GetComponent<Image>());
            }

            // ── Ingredient slots ──
            var strip = panel?.Find("IngredientStrip");
            if (strip != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    var slot = strip.Find($"IngredientSlot_{i}");
                    if (slot == null) continue;

                    WireArrayField(so, "_ingredientSlots", i, slot.gameObject);

                    var iconBg = slot.Find("IconBg");
                    if (iconBg != null)
                    {
                        WireArrayField(so, "_ingredientBgs", i, iconBg.GetComponent<Image>());

                        var icon = iconBg.Find("Icon");
                        if (icon != null)
                            WireArrayField(so, "_ingredientIcons", i, icon.GetComponent<Image>());

                        var border = iconBg.Find("Border");
                        if (border != null)
                            WireArrayField(so, "_ingredientBorders", i, border.GetComponent<Image>());
                    }

                    var nameText = slot.Find("Name");
                    if (nameText != null)
                        WireArrayField(so, "_ingredientNames", i, GetTmpComponent(nameText.gameObject));
                }
            }

            // ── Buttons ──
            var buyBtn = panel?.Find("BuyButton");
            if (buyBtn != null)
            {
                WireField(so, "_buyButton", buyBtn.GetComponent<Button>());
                WireField(so, "_buyButtonImage", buyBtn.GetComponent<Image>());
                var buyText = buyBtn.Find("Text");
                if (buyText != null)
                    WireField(so, "_buyButtonText", GetTmpComponent(buyText.gameObject));
            }

            var declineBtn = panel?.Find("DeclineButton");
            if (declineBtn != null)
            {
                WireField(so, "_declineButton", declineBtn.GetComponent<Button>());
                WireField(so, "_declineButtonImage", declineBtn.GetComponent<Image>());
                var decText = declineBtn.Find("Text");
                if (decText != null)
                    WireField(so, "_declineButtonText", GetTmpComponent(decText.gameObject));
            }

            var adBtn = panel?.Find("WatchAdButton");
            if (adBtn != null)
            {
                WireField(so, "_watchAdButton", adBtn.GetComponent<Button>());
                WireField(so, "_watchAdButtonImage", adBtn.GetComponent<Image>());
                var adText = adBtn.Find("Text");
                if (adText != null)
                    WireField(so, "_watchAdButtonText", GetTmpComponent(adText.gameObject));
            }

            // ── Theme config ──
            var spriteConfig = FindAsset<UnityEngine.Object>("MapSpriteConfig");
            if (spriteConfig != null)
                WireField(so, "_spriteConfig", spriteConfig);

            // ── Tile sprite config ──
            var tileSpriteConfig = FindTileSpriteConfig();
            if (tileSpriteConfig != null)
                WireField(so, "_tileSpriteConfig", tileSpriteConfig);

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(comp);
        }

        private static void WireKitchenGameManagerReference(GameObject popupGO)
        {
            var kmType = FindType("KitchenGameManager");
            if (kmType == null) return;

            var allKM = Resources.FindObjectsOfTypeAll(kmType);
            foreach (var obj in allKM)
            {
                var comp = obj as Component;
                if (comp == null) continue;
                try { _ = comp.gameObject.name; } catch { continue; }
                if (!comp.gameObject.scene.IsValid()) continue;

                var so = new SerializedObject(comp);
                var prop = so.FindProperty("_ingredientPurchasePopup");
                if (prop != null)
                {
                    prop.objectReferenceValue = popupGO;
                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(comp);
                    Debug.Log($"[IngredientPopupWiring] Wired popup to KitchenGameManager on '{comp.gameObject.name}'");
                }
            }
        }

        // ================================================================
        //  UI BUILDERS
        // ================================================================

        private static GameObject MakeImageStretched(Transform parent, string name, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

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

        private static GameObject MakeImage(Transform parent, string name, Color color,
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

        private static GameObject MakeTMP(Transform parent, string name,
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

            if (TmpType != null)
            {
                var tmp = go.AddComponent(TmpType);
                TmpType.GetProperty("text")?.SetValue(tmp, text);
                TmpType.GetProperty("fontSize")?.SetValue(tmp, (float)fontSize);
                TmpType.GetProperty("color")?.SetValue(tmp, color);
                TmpType.GetProperty("raycastTarget")?.SetValue(tmp, false);
                // TextAlignmentOptions.Center = 514
                var alignProp = TmpType.GetProperty("alignment");
                if (alignProp != null && Enum.IsDefined(alignProp.PropertyType, 514))
                    alignProp.SetValue(tmp, Enum.ToObject(alignProp.PropertyType, 514));
            }
            return go;
        }

        private static void SetTMPBold(GameObject tmpGO)
        {
            if (tmpGO == null || TmpType == null) return;
            var tmp = tmpGO.GetComponent(TmpType);
            if (tmp == null) return;
            // FontStyles.Bold = 1
            var stylesProp = TmpType.GetProperty("fontStyle");
            if (stylesProp != null && Enum.IsDefined(stylesProp.PropertyType, 1))
                stylesProp.SetValue(tmp, Enum.ToObject(stylesProp.PropertyType, 1));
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
                Debug.LogWarning($"[IngredientPopupWiring] Field '{fieldName}' not found on {so.targetObject.GetType().Name}");
        }

        private static void WireArrayField(SerializedObject so, string arrayName, int index, UnityEngine.Object obj)
        {
            if (obj == null) return;
            var prop = so.FindProperty(arrayName);
            if (prop == null || !prop.isArray)
            {
                Debug.LogWarning($"[IngredientPopupWiring] Array field '{arrayName}' not found");
                return;
            }

            // Ensure array is big enough
            if (prop.arraySize <= index)
                prop.arraySize = index + 1;

            var element = prop.GetArrayElementAtIndex(index);
            element.objectReferenceValue = obj;
        }

        private static Component GetTmpComponent(GameObject go)
        {
            if (go == null || TmpType == null) return null;
            return go.GetComponent(TmpType);
        }

        private static Component AddComponentByName(GameObject go, string typeName)
        {
            var type = FindType(typeName);
            if (type == null)
            {
                Debug.LogWarning($"[IngredientPopupWiring] Type '{typeName}' not found.");
                return null;
            }
            var existing = go.GetComponent(type);
            if (existing != null)
                UnityEngine.Object.DestroyImmediate(existing);
            return go.AddComponent(type);
        }

        private static void RemoveComponentByName(GameObject go, string typeName)
        {
            var type = FindType(typeName);
            if (type == null) return;
            var comp = go.GetComponent(type);
            if (comp != null)
                UnityEngine.Object.DestroyImmediate(comp);
        }

        private static GameObject FindInScene(string goName)
        {
            var go = GameObject.Find(goName);
            if (go != null) return go;
            var all = Resources.FindObjectsOfTypeAll<GameObject>();
            return Array.Find(all, g => g.name == goName && g.scene.IsValid());
        }

        private static T FindAsset<T>(string name) where T : UnityEngine.Object
        {
            var guids = AssetDatabase.FindAssets(name);
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset != null) return asset;
            }
            return null;
        }

        private static UnityEngine.Object FindTileSpriteConfig()
        {
            var guids = AssetDatabase.FindAssets("t:SO_TileSpriteConfig");
            if (guids.Length == 0)
                guids = AssetDatabase.FindAssets("TileSpriteConfig");
            if (guids.Length > 0)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[0]);
                return AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path);
            }
            return null;
        }

        private static Type FindType(string typeName) =>
            AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                .FirstOrDefault(t => t.Name == typeName && typeof(Component).IsAssignableFrom(t));
    }
}
