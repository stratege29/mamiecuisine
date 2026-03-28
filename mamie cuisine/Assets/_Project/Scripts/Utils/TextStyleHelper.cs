using UnityEngine;
using TMPro;

namespace MamieCuisine.Utils
{
    /// <summary>
    /// Reusable TextMeshProUGUI setup methods.
    /// Eliminates duplicated TMP configuration across VFX and UI scripts.
    /// </summary>
    public static class TextStyleHelper
    {
        /// <summary>
        /// Configures a TextMeshProUGUI for overlay floating text (score popups, combo, etc.).
        /// Sets: bold, center-aligned, no raycast, no word wrap, overflow mode.
        /// </summary>
        public static void SetupOverlayText(TextMeshProUGUI tmp, float fontSize, TMP_FontAsset font = null)
        {
            if (font != null) tmp.font = font;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            tmp.fontStyle = FontStyles.Bold;
            tmp.enableWordWrapping = false;
            tmp.overflowMode = TextOverflowModes.Overflow;
        }

        /// <summary>
        /// Applies a solid outline to a TextMeshProUGUI.
        /// </summary>
        public static void SetOutline(TextMeshProUGUI tmp, float width, Color32 color)
        {
            tmp.outlineWidth = width;
            tmp.outlineColor = color;
        }

        /// <summary>
        /// Applies a dynamic outline darkened from the text color.
        /// Used by FloatingTextManager where outline depends on per-text color.
        /// </summary>
        public static void SetOutlineDarkened(TextMeshProUGUI tmp, float width, Color textColor)
        {
            tmp.outlineWidth = width;
            tmp.outlineColor = GameUIColors.DarkenForOutline(textColor);
        }
    }
}
