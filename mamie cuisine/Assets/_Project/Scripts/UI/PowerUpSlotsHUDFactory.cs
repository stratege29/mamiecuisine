using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Runtime factory that creates the PowerUpSlotsHUD hierarchy programmatically.
    /// Used as fallback when the Editor script hasn't been run or the prefab is missing.
    /// Creates 4 slots (64x64) in a HorizontalLayoutGroup anchored at the bottom.
    /// </summary>
    public static class PowerUpSlotsHUDFactory
    {
        private const int SlotCount = 4;
        private const float SlotSize = 80f;
        private const float Spacing = 16f;
        private const float BadgeSize = 26f;
        private const float HudHeight = 100f;

        /// <summary>Default booster colors matching the reference design.</summary>
        private static readonly Color[] BoosterColors = new Color[]
        {
            new Color(0.2f, 0.8f, 0.75f, 1f),  // Turquoise
            new Color(0.6f, 0.2f, 0.8f, 1f),   // Purple
            new Color(0.95f, 0.8f, 0.2f, 1f),   // Gold
            new Color(0.9f, 0.35f, 0.2f, 1f),   // Orange-Red
        };

        public static PowerUpSlotsHUD Create(Transform parent)
        {
            // Root container
            var root = CreateUIObject("PowerUpSlotsHUD", parent);
            var rootRT = root.GetComponent<RectTransform>();
            rootRT.anchorMin = new Vector2(0f, 0f);
            rootRT.anchorMax = new Vector2(1f, 0f);
            rootRT.pivot = new Vector2(0.5f, 0f);
            rootRT.anchoredPosition = Vector2.zero;
            rootRT.sizeDelta = new Vector2(0f, HudHeight);

            var hlg = root.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = Spacing;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;

            var hud = root.AddComponent<PowerUpSlotsHUD>();

            // Create 4 slots
            var slots = new PowerUpSlotView[SlotCount];
            for (int i = 0; i < SlotCount; i++)
            {
                slots[i] = CreateSlot(root.transform, i);
            }

            // Wire slots array via reflection (private SerializedField)
            var slotsField = typeof(PowerUpSlotsHUD).GetField("_slots",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (slotsField != null)
                slotsField.SetValue(hud, slots);

            Debug.Log($"[PowerUpSlotsHUDFactory] Created PowerUpSlotsHUD with {SlotCount} slots at runtime");
            return hud;
        }

        private static PowerUpSlotView CreateSlot(Transform parent, int index)
        {
            // Slot root
            var slotGO = CreateUIObject($"Slot_{index}", parent);
            var slotRT = slotGO.GetComponent<RectTransform>();
            slotRT.sizeDelta = new Vector2(SlotSize, SlotSize);

            // Circular background with booster color
            var bgImage = slotGO.AddComponent<Image>();
            bgImage.color = index < BoosterColors.Length ? BoosterColors[index] : BoosterColors[0];

            // Use a procedural circle sprite for round buttons
            bgImage.sprite = GetCircleSprite();
            bgImage.type = Image.Type.Simple;

            // Button
            var button = slotGO.AddComponent<Button>();
            button.targetGraphic = bgImage;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.9f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.5f);
            button.colors = colors;

            // Icon image (centered, fills most of the slot)
            var iconGO = CreateUIObject("Icon", slotGO.transform);
            var iconRT = iconGO.GetComponent<RectTransform>();
            iconRT.anchorMin = Vector2.zero;
            iconRT.anchorMax = Vector2.one;
            iconRT.offsetMin = new Vector2(4f, 4f);
            iconRT.offsetMax = new Vector2(-4f, -4f);
            var iconImage = iconGO.AddComponent<Image>();
            iconImage.color = Color.white;
            iconImage.raycastTarget = false;

            // Badge root (bottom-right corner — red circle with "+" like reference)
            var badgeGO = CreateUIObject("Badge", slotGO.transform);
            var badgeRT = badgeGO.GetComponent<RectTransform>();
            badgeRT.anchorMin = new Vector2(1f, 0f);
            badgeRT.anchorMax = new Vector2(1f, 0f);
            badgeRT.pivot = new Vector2(0.5f, 0.5f);
            badgeRT.anchoredPosition = new Vector2(2f, -2f);
            badgeRT.sizeDelta = new Vector2(BadgeSize, BadgeSize);
            var badgeBg = badgeGO.AddComponent<Image>();
            badgeBg.sprite = GetCircleSprite();
            badgeBg.color = new Color(0.85f, 0.15f, 0.15f, 1f); // Red circle

            // Badge text
            var badgeTextGO = CreateUIObject("BadgeText", badgeGO.transform);
            var badgeTextRT = badgeTextGO.GetComponent<RectTransform>();
            badgeTextRT.anchorMin = Vector2.zero;
            badgeTextRT.anchorMax = Vector2.one;
            badgeTextRT.offsetMin = Vector2.zero;
            badgeTextRT.offsetMax = Vector2.zero;
            var badgeText = badgeTextGO.AddComponent<TextMeshProUGUI>();
            badgeText.text = "0";
            UITypography.ApplyImpact(badgeText, UITypography.Size.CaptionSmall);
            badgeText.fontStyle = FontStyles.Bold;
            badgeText.alignment = TextAlignmentOptions.Center;
            badgeText.color = Color.white;
            badgeText.raycastTarget = false;

            // Highlight border
            var highlightGO = CreateUIObject("HighlightBorder", slotGO.transform);
            var highlightRT = highlightGO.GetComponent<RectTransform>();
            highlightRT.anchorMin = Vector2.zero;
            highlightRT.anchorMax = Vector2.one;
            highlightRT.offsetMin = new Vector2(-2f, -2f);
            highlightRT.offsetMax = new Vector2(2f, 2f);
            var highlightImage = highlightGO.AddComponent<Image>();
            highlightImage.color = new Color(1f, 0.85f, 0f, 1f); // Gold
            highlightImage.raycastTarget = false;
            highlightGO.SetActive(false);

            // Empty overlay ("+")
            var emptyGO = CreateUIObject("EmptyOverlay", slotGO.transform);
            var emptyRT = emptyGO.GetComponent<RectTransform>();
            emptyRT.anchorMin = Vector2.zero;
            emptyRT.anchorMax = Vector2.one;
            emptyRT.offsetMin = Vector2.zero;
            emptyRT.offsetMax = Vector2.zero;
            var emptyText = emptyGO.AddComponent<TextMeshProUGUI>();
            emptyText.text = "+";
            UITypography.ApplyImpact(emptyText, UITypography.Size.Title);
            emptyText.fontStyle = FontStyles.Bold;
            emptyText.alignment = TextAlignmentOptions.Center;
            emptyText.color = new Color(0.6f, 0.6f, 0.6f, 0.8f);
            emptyText.raycastTarget = false;

            // Add PowerUpSlotView component and wire fields via reflection
            var slotView = slotGO.AddComponent<PowerUpSlotView>();
            WireSlotViewFields(slotView, iconImage, badgeGO, badgeText, highlightGO, button, emptyGO);

            // Initialize after wiring (Awake ran before fields were set)
            slotView.Initialize();

            return slotView;
        }

        private static void WireSlotViewFields(PowerUpSlotView view, Image icon,
            GameObject badgeRoot, TextMeshProUGUI badgeText, GameObject highlight, Button button, GameObject emptyOverlay)
        {
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var type = typeof(PowerUpSlotView);

            SetField(type, view, "_iconImage", icon, flags);
            SetField(type, view, "_badgeRoot", badgeRoot, flags);
            SetField(type, view, "_badgeText", badgeText, flags);
            SetField(type, view, "_highlightBorder", highlight, flags);
            SetField(type, view, "_button", button, flags);
            SetField(type, view, "_emptyOverlay", emptyOverlay, flags);
        }

        private static void SetField(System.Type type, object obj, string fieldName, object value,
            System.Reflection.BindingFlags flags)
        {
            var field = type.GetField(fieldName, flags);
            if (field != null)
                field.SetValue(obj, value);
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static Sprite _circleSprite;

        /// <summary>
        /// Creates a procedural circle sprite for round booster buttons with a white outline ring.
        /// Cached statically.
        /// </summary>
        private static Sprite GetCircleSprite()
        {
            if (_circleSprite != null) return _circleSprite;

            const int size = 128;
            float center = (size - 1) / 2f;
            float radius = center;
            const float outlineWidth = 3.5f; // outline ring thickness in pixels
            float innerRadius = radius - outlineWidth;
            var tex = new Texture2D(size, size);
            var pixels = new Color[size * size];

            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    if (dist <= innerRadius - 1f)
                    {
                        // Inner fill — slight radial gradient for glossy look
                        float t = dist / innerRadius;
                        float brightness = Mathf.Lerp(1.1f, 0.85f, t * t);
                        brightness = Mathf.Clamp01(brightness);
                        pixels[y * size + x] = new Color(brightness, brightness, brightness, 1f);
                    }
                    else if (dist <= innerRadius)
                    {
                        // Anti-aliased edge between fill and outline
                        float alpha = innerRadius - dist;
                        float fillBrightness = 0.85f;
                        // Blend fill -> outline (white)
                        pixels[y * size + x] = Color.Lerp(
                            new Color(1f, 1f, 1f, 1f),
                            new Color(fillBrightness, fillBrightness, fillBrightness, 1f),
                            alpha);
                    }
                    else if (dist <= radius - 1f)
                    {
                        // Outline ring — white with slight brightness
                        pixels[y * size + x] = new Color(1f, 1f, 1f, 1f);
                    }
                    else if (dist <= radius)
                    {
                        // Anti-aliased outer edge
                        float alpha = radius - dist;
                        pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                    }
                    else
                    {
                        pixels[y * size + x] = Color.clear;
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply();

            _circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
            _circleSprite.name = "CircleBoosterSprite";
            return _circleSprite;
        }
    }
}
