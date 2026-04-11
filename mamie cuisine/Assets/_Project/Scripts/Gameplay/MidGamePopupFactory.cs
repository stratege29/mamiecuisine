using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Builds the MidGamePowerUpPopup UI hierarchy at runtime.
    /// Lives in Gameplay namespace to avoid circular assembly dependency (Gameplay → UI).
    /// The MidGamePowerUpPopupUI component is added by type lookup.
    /// </summary>
    public static class MidGamePopupFactory
    {
        public static GameObject CreateRuntimePopup(Transform canvasTransform)
        {
            // Root
            var root = new GameObject("MidGamePowerUpPopup");
            root.transform.SetParent(canvasTransform, false);
            var rootRect = root.AddComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            // Dark overlay (tap to close)
            var overlay = new GameObject("DarkOverlay");
            overlay.transform.SetParent(root.transform, false);
            var overlayRect = overlay.AddComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;
            var overlayImg = overlay.AddComponent<Image>();
            overlayImg.color = new Color(0f, 0f, 0f, 0.6f);
            overlayImg.raycastTarget = true;
            var overlayBtn = overlay.AddComponent<Button>();
            overlayBtn.transition = Selectable.Transition.None;

            // Panel
            var panel = new GameObject("Panel");
            panel.transform.SetParent(root.transform, false);
            var panelRect = panel.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.08f, 0.15f);
            panelRect.anchorMax = new Vector2(0.92f, 0.85f);
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;
            var panelImg = panel.AddComponent<Image>();
            panelImg.color = new Color(0.15f, 0.10f, 0.05f, 0.95f);

            var panelLayout = panel.AddComponent<VerticalLayoutGroup>();
            panelLayout.padding = new RectOffset(16, 16, 16, 16);
            panelLayout.spacing = 10;
            panelLayout.childAlignment = TextAnchor.UpperCenter;
            panelLayout.childControlHeight = false;
            panelLayout.childControlWidth = true;
            panelLayout.childForceExpandWidth = true;
            panelLayout.childForceExpandHeight = false;

            // Title
            var titleGO = MakeText(panel.transform, "Title", "ACHETER UN POUVOIR",
                UITypography.Size.BodySmall, FontStyles.Bold, new Color(1f, 0.85f, 0f), 40);

            // Cauris balance
            var caurisGO = MakeText(panel.transform, "CaurisBalance", "---c",
                UITypography.Size.Caption, FontStyles.Normal, new Color(1f, 0.9f, 0.5f), 28);

            // Item container
            var container = new GameObject("ItemContainer");
            container.transform.SetParent(panel.transform, false);
            container.AddComponent<RectTransform>().sizeDelta = new Vector2(0, 300);
            container.AddComponent<LayoutElement>().flexibleHeight = 1;
            var containerLayout = container.AddComponent<VerticalLayoutGroup>();
            containerLayout.spacing = 8;
            containerLayout.childAlignment = TextAnchor.UpperCenter;
            containerLayout.childControlHeight = false;
            containerLayout.childControlWidth = true;
            containerLayout.childForceExpandWidth = true;
            containerLayout.childForceExpandHeight = false;

            // Item template (hidden)
            var template = MakeItemTemplate(container.transform);
            template.SetActive(false);

            // Close button
            var closeGO = new GameObject("CloseButton");
            closeGO.transform.SetParent(panel.transform, false);
            closeGO.AddComponent<RectTransform>().sizeDelta = new Vector2(0, 44);
            closeGO.AddComponent<LayoutElement>().preferredHeight = 44;
            var closeImg = closeGO.AddComponent<Image>();
            closeImg.color = new Color(0.6f, 0.2f, 0.2f, 0.9f);
            var closeBtn = closeGO.AddComponent<Button>();
            closeBtn.targetGraphic = closeImg;
            MakeText(closeGO.transform, "Label", "FERMER",
                UITypography.Size.Caption, FontStyles.Bold, Color.white, 0, true);

            // Add MidGamePowerUpPopupUI component via type lookup (avoids assembly ref)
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
                // AddComponent triggers Awake() with null fields — that's OK,
                // we wire fields immediately after via reflection.
                var comp = root.AddComponent(popupType);
                SetField(comp, "_panel", panel);
                SetField(comp, "_itemContainer", container.transform);
                SetField(comp, "_itemTemplate", template);
                SetField(comp, "_closeButton", closeBtn);
                SetField(comp, "_overlayButton", overlayBtn);
                SetField(comp, "_titleText", titleGO.GetComponent<TextMeshProUGUI>());
                SetField(comp, "_caurisBalanceText", caurisGO.GetComponent<TextMeshProUGUI>());

                // Wire close button and overlay (Awake couldn't do it because fields were null)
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

            // Hide ENTIRE root (including overlay) — Show() will activate it
            root.SetActive(false);
            Debug.Log("[MidGamePopupFactory] Runtime popup created.");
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
            float fontSize, FontStyles style, Color color, float height, bool fill = false)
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
            else
            {
                rect.sizeDelta = new Vector2(0, height);
                go.AddComponent<LayoutElement>().preferredHeight = height;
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

        private static GameObject MakeItemTemplate(Transform parent)
        {
            var item = new GameObject("ItemTemplate");
            item.transform.SetParent(parent, false);
            item.AddComponent<RectTransform>().sizeDelta = new Vector2(0, 80);
            item.AddComponent<LayoutElement>().preferredHeight = 80;
            item.AddComponent<Image>().color = new Color(0.25f, 0.18f, 0.10f, 0.85f);

            var layout = item.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 6, 6);
            layout.spacing = 14;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlHeight = false;
            layout.childControlWidth = false;
            layout.childForceExpandWidth = false;

            // Icon (much larger)
            var icon = new GameObject("Icon");
            icon.transform.SetParent(item.transform, false);
            icon.AddComponent<RectTransform>().sizeDelta = new Vector2(64, 64);
            var iconLE = icon.AddComponent<LayoutElement>();
            iconLE.preferredWidth = 64;
            iconLE.preferredHeight = 64;
            icon.AddComponent<Image>().color = Color.white;

            // Name
            var nameGO = new GameObject("Name");
            nameGO.transform.SetParent(item.transform, false);
            nameGO.AddComponent<RectTransform>().sizeDelta = new Vector2(160, 64);
            var nameLE = nameGO.AddComponent<LayoutElement>();
            nameLE.flexibleWidth = 1;
            nameLE.preferredHeight = 64;
            var nameT = nameGO.AddComponent<TextMeshProUGUI>();
            nameT.text = "Power-Up";
            UITypography.ApplyPrimary(nameT, UITypography.Size.Caption);
            nameT.color = Color.white;
            nameT.alignment = TextAlignmentOptions.Left;
            nameT.enableWordWrapping = true;

            // Cost
            var costGO = new GameObject("Cost");
            costGO.transform.SetParent(item.transform, false);
            costGO.AddComponent<RectTransform>().sizeDelta = new Vector2(70, 64);
            var costLE = costGO.AddComponent<LayoutElement>();
            costLE.preferredWidth = 70;
            costLE.preferredHeight = 64;
            var costT = costGO.AddComponent<TextMeshProUGUI>();
            costT.text = "50c";
            UITypography.ApplyImpact(costT, UITypography.Size.Body);
            costT.fontStyle = FontStyles.Bold;
            costT.color = new Color(1f, 0.85f, 0f);
            costT.alignment = TextAlignmentOptions.Right;

            return item;
        }
    }
}
