using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Builds the premium MidGamePowerUpPopup UI hierarchy at runtime.
    /// Lives in Gameplay namespace to avoid circular assembly dependency (Gameplay -> UI).
    /// The MidGamePowerUpPopupUI component is added by type lookup.
    ///
    /// Layout: bottom-sheet style panel with card-based power-up rows.
    /// Each card: [RarityBar] [IconCircle] [Name+Description] [BuyButton]
    /// </summary>
    public static class MidGamePopupFactory
    {
        public static GameObject CreateRuntimePopup(Transform canvasTransform)
        {
            // ── Root ──
            var root = new GameObject("MidGamePowerUpPopup");
            root.transform.SetParent(canvasTransform, false);
            var rootRect = root.AddComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            // ── Dark overlay (tap to close) ──
            var overlay = new GameObject("DarkOverlay");
            overlay.transform.SetParent(root.transform, false);
            var overlayRect = overlay.AddComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;
            var overlayImg = overlay.AddComponent<Image>();
            overlayImg.color = new Color(0f, 0f, 0f, 0.7f);
            overlayImg.raycastTarget = true;
            var overlayBtn = overlay.AddComponent<Button>();
            overlayBtn.transition = Selectable.Transition.None;

            // ── Panel (bottom-sheet style) ──
            var panel = new GameObject("Panel");
            panel.transform.SetParent(root.transform, false);
            var panelRect = panel.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.04f, 0.08f);
            panelRect.anchorMax = new Vector2(0.96f, 0.92f);
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;
            var panelImg = panel.AddComponent<Image>();
            panelImg.color = new Color(0.12f, 0.08f, 0.04f, 0.97f);

            var panelLayout = panel.AddComponent<VerticalLayoutGroup>();
            panelLayout.padding = new RectOffset(20, 20, 16, 20);
            panelLayout.spacing = 10;
            panelLayout.childAlignment = TextAnchor.UpperCenter;
            panelLayout.childControlHeight = false;
            panelLayout.childControlWidth = true;
            panelLayout.childForceExpandWidth = true;
            panelLayout.childForceExpandHeight = false;

            // ── Header ──
            var header = new GameObject("Header");
            header.transform.SetParent(panel.transform, false);
            header.AddComponent<RectTransform>().sizeDelta = new Vector2(0, 70);
            header.AddComponent<LayoutElement>().preferredHeight = 70;

            // Title
            var titleGO = MakeText(header.transform, "Title", "ACHETER UN POUVOIR",
                32, FontStyles.Bold, new Color(1f, 0.88f, 0.4f));
            var titleRect = titleGO.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.1f, 0.45f);
            titleRect.anchorMax = new Vector2(0.9f, 1f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;

            // Cauris balance
            var caurisGO = MakeText(header.transform, "CaurisBalance", "---c",
                22, FontStyles.Normal, new Color(1f, 0.9f, 0.5f));
            var caurisRect = caurisGO.GetComponent<RectTransform>();
            caurisRect.anchorMin = new Vector2(0.2f, 0f);
            caurisRect.anchorMax = new Vector2(0.8f, 0.45f);
            caurisRect.offsetMin = Vector2.zero;
            caurisRect.offsetMax = Vector2.zero;

            // Close X button (top-right)
            var closeGO = new GameObject("CloseButton");
            closeGO.transform.SetParent(header.transform, false);
            var closeRect = closeGO.AddComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(1f, 1f);
            closeRect.anchorMax = new Vector2(1f, 1f);
            closeRect.pivot = new Vector2(1f, 1f);
            closeRect.sizeDelta = new Vector2(48, 48);
            closeRect.anchoredPosition = new Vector2(8, 8);
            var closeImg = closeGO.AddComponent<Image>();
            closeImg.color = new Color(0.5f, 0.15f, 0.12f, 0.95f);
            var closeBtn = closeGO.AddComponent<Button>();
            closeBtn.targetGraphic = closeImg;
            var closeLabelGO = MakeText(closeGO.transform, "Label", "X",
                28, FontStyles.Bold, Color.white, true);

            // ── Divider ──
            var divider = new GameObject("Divider");
            divider.transform.SetParent(panel.transform, false);
            divider.AddComponent<RectTransform>().sizeDelta = new Vector2(0, 2);
            divider.AddComponent<LayoutElement>().preferredHeight = 2;
            var dividerImg = divider.AddComponent<Image>();
            dividerImg.color = new Color(1f, 0.85f, 0.3f, 0.15f);
            dividerImg.raycastTarget = false;

            // ── ScrollView ──
            var scrollGO = new GameObject("ScrollView");
            scrollGO.transform.SetParent(panel.transform, false);
            scrollGO.AddComponent<RectTransform>().sizeDelta = new Vector2(0, 300);
            var scrollLE = scrollGO.AddComponent<LayoutElement>();
            scrollLE.flexibleHeight = 1;
            var scrollView = scrollGO.AddComponent<ScrollRect>();
            scrollView.horizontal = false;
            scrollView.vertical = true;
            scrollView.movementType = ScrollRect.MovementType.Elastic;
            scrollView.elasticity = 0.1f;
            scrollView.scrollSensitivity = 20f;
            var scrollImg = scrollGO.AddComponent<Image>();
            scrollImg.color = new Color(0, 0, 0, 0);
            scrollGO.AddComponent<Mask>().showMaskGraphic = false;

            // Viewport
            var viewport = new GameObject("Viewport");
            viewport.transform.SetParent(scrollGO.transform, false);
            var viewportRect = viewport.AddComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;
            viewport.AddComponent<Image>().color = Color.white;
            viewport.AddComponent<Mask>().showMaskGraphic = false;

            // Content (item container)
            var container = new GameObject("ItemContainer");
            container.transform.SetParent(viewport.transform, false);
            var containerRect = container.AddComponent<RectTransform>();
            containerRect.anchorMin = new Vector2(0, 1);
            containerRect.anchorMax = new Vector2(1, 1);
            containerRect.pivot = new Vector2(0.5f, 1f);
            containerRect.sizeDelta = new Vector2(0, 0);
            var containerLayout = container.AddComponent<VerticalLayoutGroup>();
            containerLayout.spacing = 12;
            containerLayout.padding = new RectOffset(0, 0, 4, 4);
            containerLayout.childAlignment = TextAnchor.UpperCenter;
            containerLayout.childControlHeight = false;
            containerLayout.childControlWidth = true;
            containerLayout.childForceExpandWidth = true;
            containerLayout.childForceExpandHeight = false;
            var fitter = container.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollView.content = containerRect;
            scrollView.viewport = viewportRect;

            // Item template (hidden)
            var template = MakeItemTemplate(container.transform);
            template.SetActive(false);

            // ── Wire MidGamePowerUpPopupUI component ──
            System.Type popupType = null;
            foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                try
                {
                    foreach (var t in asm.GetTypes())
                    {
                        if (t.Name == "MidGamePowerUpPopupUI")
                        {
                            popupType = t;
                            break;
                        }
                    }
                }
                catch { }
                if (popupType != null) break;
            }

            if (popupType != null)
            {
                var comp = root.AddComponent(popupType);
                SetField(comp, "_panel", panel);
                SetField(comp, "_itemContainer", container.transform);
                SetField(comp, "_itemTemplate", template);
                SetField(comp, "_closeButton", closeBtn);
                SetField(comp, "_overlayButton", overlayBtn);
                SetField(comp, "_titleText", titleGO.GetComponent<TextMeshProUGUI>());
                SetField(comp, "_caurisBalanceText", caurisGO.GetComponent<TextMeshProUGUI>());

                System.Action closeAction = () =>
                {
                    var method = popupType.GetMethod("Close",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
                    method?.Invoke(comp, null);
                };
                closeBtn.onClick.AddListener(() => closeAction());
                overlayBtn.onClick.AddListener(() => closeAction());

                Debug.Log($"[MidGamePopupFactory] Component {popupType.FullName} added successfully.");
            }
            else
            {
                Debug.LogError("[MidGamePopupFactory] MidGamePowerUpPopupUI type not found in any assembly!");
            }

            root.SetActive(false);
            Debug.Log("[MidGamePopupFactory] Premium runtime popup created.");
            return root;
        }

        private static void SetField(Component comp, string fieldName, object value)
        {
            var field = comp.GetType().GetField(fieldName,
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Public);
            if (field != null) field.SetValue(comp, value);
        }

        private static GameObject MakeText(Transform parent, string name, string text,
            float fontSize, FontStyles style, Color color, bool fill = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            if (fill)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = text;
            UITypography.ApplyPrimary(t, fontSize);
            t.fontStyle = style;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            return go;
        }

        /// <summary>
        /// Premium card template: [RarityBar] [IconCircle] [Name+Desc] [BuyButton]
        /// </summary>
        private static GameObject MakeItemTemplate(Transform parent)
        {
            // Card root
            var item = new GameObject("ItemTemplate");
            item.transform.SetParent(parent, false);
            item.AddComponent<RectTransform>().sizeDelta = new Vector2(0, 100);
            item.AddComponent<LayoutElement>().preferredHeight = 100;
            item.AddComponent<Image>().color = new Color(0.20f, 0.14f, 0.08f, 0.95f);

            var layout = item.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(8, 12, 8, 8);
            layout.spacing = 10;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlHeight = false;
            layout.childControlWidth = false;
            layout.childForceExpandWidth = false;

            // Rarity accent bar
            var bar = new GameObject("RarityBar");
            bar.transform.SetParent(item.transform, false);
            bar.AddComponent<RectTransform>().sizeDelta = new Vector2(5, 84);
            var barLE = bar.AddComponent<LayoutElement>();
            barLE.preferredWidth = 5;
            barLE.preferredHeight = 84;
            bar.AddComponent<Image>().color = Color.gray;

            // Icon background circle
            var iconBg = new GameObject("IconBg");
            iconBg.transform.SetParent(item.transform, false);
            iconBg.AddComponent<RectTransform>().sizeDelta = new Vector2(76, 76);
            var iconBgLE = iconBg.AddComponent<LayoutElement>();
            iconBgLE.preferredWidth = 76;
            iconBgLE.preferredHeight = 76;
            iconBg.AddComponent<Image>().color = new Color(0.30f, 0.22f, 0.12f, 1f);

            // Icon (inside circle)
            var icon = new GameObject("Icon");
            icon.transform.SetParent(iconBg.transform, false);
            var iconRect = icon.AddComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.08f, 0.08f);
            iconRect.anchorMax = new Vector2(0.92f, 0.92f);
            iconRect.offsetMin = Vector2.zero;
            iconRect.offsetMax = Vector2.zero;
            icon.AddComponent<Image>().color = Color.white;

            // Text column
            var textCol = new GameObject("TextColumn");
            textCol.transform.SetParent(item.transform, false);
            textCol.AddComponent<RectTransform>().sizeDelta = new Vector2(120, 84);
            var textColLE = textCol.AddComponent<LayoutElement>();
            textColLE.flexibleWidth = 1;
            textColLE.preferredHeight = 84;

            // Name
            var nameGO = new GameObject("Name");
            nameGO.transform.SetParent(textCol.transform, false);
            var nameRect = nameGO.AddComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0, 0.5f);
            nameRect.anchorMax = new Vector2(1, 1f);
            nameRect.offsetMin = Vector2.zero;
            nameRect.offsetMax = Vector2.zero;
            var nameT = nameGO.AddComponent<TextMeshProUGUI>();
            nameT.text = "Power-Up";
            UITypography.ApplyPrimary(nameT, UITypography.Size.BodySmall);
            nameT.fontStyle = FontStyles.Bold;
            nameT.color = Color.white;
            nameT.alignment = TextAlignmentOptions.Left;
            nameT.enableWordWrapping = true;
            nameT.overflowMode = TextOverflowModes.Ellipsis;

            // Description
            var descGO = new GameObject("Description");
            descGO.transform.SetParent(textCol.transform, false);
            var descRect = descGO.AddComponent<RectTransform>();
            descRect.anchorMin = new Vector2(0, 0f);
            descRect.anchorMax = new Vector2(1, 0.5f);
            descRect.offsetMin = Vector2.zero;
            descRect.offsetMax = Vector2.zero;
            var descT = descGO.AddComponent<TextMeshProUGUI>();
            descT.text = "Description";
            UITypography.ApplyPrimary(descT, UITypography.Size.CaptionSmall);
            descT.fontStyle = FontStyles.Italic;
            descT.color = new Color(0.75f, 0.70f, 0.60f);
            descT.alignment = TextAlignmentOptions.Left;
            descT.enableWordWrapping = true;
            descT.overflowMode = TextOverflowModes.Ellipsis;
            descT.maxVisibleLines = 2;

            // Buy button
            var buyGO = new GameObject("BuyButton");
            buyGO.transform.SetParent(item.transform, false);
            buyGO.AddComponent<RectTransform>().sizeDelta = new Vector2(90, 50);
            var buyLE = buyGO.AddComponent<LayoutElement>();
            buyLE.preferredWidth = 90;
            buyLE.preferredHeight = 50;
            var buyImg = buyGO.AddComponent<Image>();
            buyImg.color = new Color(0.2f, 0.65f, 0.15f, 1f);
            buyGO.AddComponent<Button>().targetGraphic = buyImg;

            var buyLabel = new GameObject("Label");
            buyLabel.transform.SetParent(buyGO.transform, false);
            var buyLabelRect = buyLabel.AddComponent<RectTransform>();
            buyLabelRect.anchorMin = Vector2.zero;
            buyLabelRect.anchorMax = Vector2.one;
            buyLabelRect.offsetMin = Vector2.zero;
            buyLabelRect.offsetMax = Vector2.zero;
            var buyLabelT = buyLabel.AddComponent<TextMeshProUGUI>();
            buyLabelT.text = "50c";
            UITypography.ApplyImpact(buyLabelT, UITypography.Size.Caption);
            buyLabelT.fontStyle = FontStyles.Bold;
            buyLabelT.color = Color.white;
            buyLabelT.alignment = TextAlignmentOptions.Center;

            return item;
        }
    }
}
