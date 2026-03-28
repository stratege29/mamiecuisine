using UnityEngine;
using UnityEngine.UI;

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
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Root
            var root = new GameObject("MidGamePowerUpPopup");
            root.transform.SetParent(canvasTransform, false);
            var rootRect = root.AddComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            // Dark overlay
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
            var titleGO = MakeText(panel.transform, "Title", "ACHETER UN POUVOIR", 24,
                FontStyle.Bold, new Color(1f, 0.85f, 0f), 40, font);

            // Cauris balance
            var caurisGO = MakeText(panel.transform, "CaurisBalance", "---c", 20,
                FontStyle.Normal, new Color(1f, 0.9f, 0.5f), 28, font);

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
            var template = MakeItemTemplate(container.transform, font);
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
            MakeText(closeGO.transform, "Label", "FERMER", 20, FontStyle.Bold, Color.white, 0, font, true);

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
                SetField(comp, "_titleText", titleGO.GetComponent<Text>());
                SetField(comp, "_caurisBalanceText", caurisGO.GetComponent<Text>());

                // Wire close button (Awake couldn't do it because _closeButton was null)
                closeBtn.onClick.AddListener(() =>
                {
                    var method = popupType.GetMethod("Close",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
                    method?.Invoke(comp, null);
                });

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
            int fontSize, FontStyle style, Color color, float height, Font font, bool fill = false)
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
            var t = go.AddComponent<Text>();
            t.text = text;
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.font = font;
            t.raycastTarget = false;
            return go;
        }

        private static GameObject MakeItemTemplate(Transform parent, Font font)
        {
            var item = new GameObject("ItemTemplate");
            item.transform.SetParent(parent, false);
            item.AddComponent<RectTransform>().sizeDelta = new Vector2(0, 56);
            item.AddComponent<LayoutElement>().preferredHeight = 56;
            item.AddComponent<Image>().color = new Color(0.25f, 0.18f, 0.10f, 0.85f);

            var layout = item.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 6, 6);
            layout.spacing = 10;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlHeight = false;
            layout.childControlWidth = false;
            layout.childForceExpandWidth = false;

            // Icon
            var icon = new GameObject("Icon");
            icon.transform.SetParent(item.transform, false);
            icon.AddComponent<RectTransform>().sizeDelta = new Vector2(40, 40);
            var iconLE = icon.AddComponent<LayoutElement>();
            iconLE.preferredWidth = 40;
            iconLE.preferredHeight = 40;
            icon.AddComponent<Image>().color = Color.white;

            // Name
            var nameGO = new GameObject("Name");
            nameGO.transform.SetParent(item.transform, false);
            nameGO.AddComponent<RectTransform>().sizeDelta = new Vector2(140, 40);
            var nameLE = nameGO.AddComponent<LayoutElement>();
            nameLE.preferredWidth = 140;
            nameLE.preferredHeight = 40;
            var nameT = nameGO.AddComponent<Text>();
            nameT.text = "Power-Up";
            nameT.fontSize = 18;
            nameT.color = Color.white;
            nameT.alignment = TextAnchor.MiddleLeft;
            nameT.font = font;

            // Cost
            var costGO = new GameObject("Cost");
            costGO.transform.SetParent(item.transform, false);
            costGO.AddComponent<RectTransform>().sizeDelta = new Vector2(60, 40);
            var costLE = costGO.AddComponent<LayoutElement>();
            costLE.preferredWidth = 60;
            costLE.preferredHeight = 40;
            var costT = costGO.AddComponent<Text>();
            costT.text = "50c";
            costT.fontSize = 20;
            costT.fontStyle = FontStyle.Bold;
            costT.color = new Color(1f, 0.85f, 0f);
            costT.alignment = TextAnchor.MiddleRight;
            costT.font = font;

            return item;
        }
    }
}
