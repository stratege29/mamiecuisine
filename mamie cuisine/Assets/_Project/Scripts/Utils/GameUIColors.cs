using UnityEngine;

namespace MamieCuisine.Utils
{
    /// <summary>
    /// Single source of truth for all UI/VFX text colors.
    /// Used by floating text, score popups, combo displays, overlays, etc.
    /// </summary>
    public static class GameUIColors
    {
        // -----------------------------------------------------------------
        // Match quality / floating text
        // -----------------------------------------------------------------

        public static readonly Color White      = Color.white;
        public static readonly Color Yellow     = new Color(1f, 0.9f, 0.2f);
        public static readonly Color Orange     = new Color(1f, 0.6f, 0.1f);
        public static readonly Color Gold       = new Color(1f, 0.85f, 0.2f);
        public static readonly Color Red        = new Color(1f, 0.15f, 0.1f);
        public static readonly Color Purple     = new Color(0.8f, 0.3f, 1f);
        public static readonly Color Green      = new Color(0.3f, 1f, 0.4f);
        public static readonly Color Cyan       = new Color(0.3f, 0.9f, 1f);
        public static readonly Color OrangeRed  = new Color(1f, 0.4f, 0.1f);

        // -----------------------------------------------------------------
        // Combo multiplier tiers
        // -----------------------------------------------------------------

        public static readonly Color ComboX2     = new Color(0.5f, 0.8f, 1f);
        public static readonly Color ComboX3     = new Color(0.8f, 0.3f, 1f);
        public static readonly Color ComboX4     = new Color(1f, 0.6f, 0.1f);
        public static readonly Color ComboX5Plus = new Color(1f, 0.15f, 0.1f);

        // -----------------------------------------------------------------
        // Combo display (centered text)
        // -----------------------------------------------------------------

        public static readonly Color ComboNormal = new Color(1f, 0.6f, 0.1f);
        public static readonly Color ComboMega   = new Color(1f, 0.2f, 0.1f);

        // -----------------------------------------------------------------
        // Score popup tiers
        // -----------------------------------------------------------------

        public static readonly Color ScoreTier0      = Color.white;
        public static readonly Color ScoreTier1      = new Color(1f, 1f, 0.7f);
        public static readonly Color ScoreTier2      = new Color(1f, 0.9f, 0.2f);
        public static readonly Color ScoreTier3      = new Color(1f, 0.75f, 0.1f);
        public static readonly Color ScoreRecipe     = new Color(1f, 0.85f, 0.2f);

        // -----------------------------------------------------------------
        // Star progress
        // -----------------------------------------------------------------

        public static readonly Color StarActive   = new Color(1.00f, 0.85f, 0.00f, 1.0f);
        public static readonly Color StarNear     = new Color(1.00f, 0.85f, 0.00f, 0.4f);
        public static readonly Color StarInactive = new Color(0.40f, 0.40f, 0.40f, 0.5f);

        // -----------------------------------------------------------------
        // Fire grid overlay zones
        // -----------------------------------------------------------------

        public static readonly Color FireCold  = new Color(1f, 0.10f, 0.10f, 0.60f);
        public static readonly Color FireTepid = new Color(1f, 0.30f, 0.10f, 0.30f);
        public static readonly Color FireOk    = new Color(1f, 1.00f, 1.00f, 0.00f);
        public static readonly Color FireGood  = new Color(1f, 0.70f, 0.20f, 0.20f);
        public static readonly Color FireHot   = new Color(1f, 0.85f, 0.00f, 0.50f);

        // -----------------------------------------------------------------
        // Outline defaults (Color32)
        // -----------------------------------------------------------------

        public static readonly Color32 OutlineComboMultiplier = new Color32(40, 0, 60, 255);
        public static readonly Color32 OutlineComboDisplay    = new Color32(40, 0, 0, 255);
        public static readonly Color32 OutlineScorePopup      = new Color32(60, 30, 0, 255);

        // -----------------------------------------------------------------
        // Helpers
        // -----------------------------------------------------------------

        /// <summary>
        /// Returns a darkened Color32 suitable for text outlines.
        /// Used by FloatingTextManager for per-text dynamic outlines.
        /// </summary>
        public static Color32 DarkenForOutline(Color color, byte factor = 80)
        {
            return new Color32(
                (byte)(color.r * factor),
                (byte)(color.g * factor),
                (byte)(color.b * factor),
                255);
        }
    }
}
