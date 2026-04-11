using UnityEngine;
using TMPro;

namespace MamieCuisine.Utils
{
    /// <summary>
    /// Centralized typography tokens for all UI text.
    ///
    /// Goal: a single source of truth for fonts, sizes, and outlines so the
    /// game has a coherent visual hierarchy and can be retuned in one place.
    ///
    /// Hierarchy (mobile reference 1080x1920):
    ///   Caption  - small labels, badges, helper text
    ///   Body     - default running text, descriptions
    ///   Title    - popup titles, section headers
    ///   Display  - HUD numbers (cauris, score, moves)
    ///   Hero     - combo / victory / mega impact
    ///
    /// Use Primary (Fredoka) for everything readable, Impact (Bangers) only
    /// for hero/combo/victory beats.
    /// </summary>
    public static class UITypography
    {
        // ----- Sizes -----------------------------------------------------------
        public static class Size
        {
            public const float Caption = 22f;
            public const float Body    = 28f;
            public const float Title   = 38f;
            public const float Display = 56f;
            public const float Hero    = 84f;

            // Compact variants for dense HUD elements (header bar, badges).
            public const float CaptionSmall = 18f;
            public const float BodySmall    = 24f;
            public const float DisplaySmall = 44f;
        }

        // ----- Fonts -----------------------------------------------------------
        public static TMP_FontAsset Primary => FontManager.Get(FontManager.Fredoka);
        public static TMP_FontAsset Impact  => FontManager.Get(FontManager.Bangers);

        // ----- Outline ---------------------------------------------------------
        public static readonly Color OutlineDark   = new(0.15f, 0.08f, 0.05f, 1f);
        public const float OutlinePrimaryWidth = 0.20f;
        public const float OutlineImpactWidth  = 0.25f;

        // ----- One-shot configurators -----------------------------------------

        /// <summary>
        /// Apply primary (Fredoka) font + a size token + outline to a TMP element.
        /// </summary>
        public static void ApplyPrimary(TMP_Text tmp, float size)
        {
            if (tmp == null) return;
            var font = Primary;
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            // outlineWidth touches the font material — only safe if a font asset is bound.
            TrySetOutline(tmp, OutlinePrimaryWidth);
        }

        /// <summary>
        /// Apply impact (Bangers) font + a size token + outline. Reserve for hero beats.
        /// </summary>
        public static void ApplyImpact(TMP_Text tmp, float size)
        {
            if (tmp == null) return;
            var font = Impact;
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            TrySetOutline(tmp, OutlineImpactWidth);
        }

        /// <summary>
        /// TMP's SetOutlineThickness touches the font material and can NRE when
        /// the TMP is freshly added via AddComponent (material instance not yet
        /// ready). Outline is cosmetic — swallow and move on.
        /// </summary>
        private static void TrySetOutline(TMP_Text tmp, float width)
        {
            if (tmp == null || tmp.font == null) return;
            try
            {
                // Force material instance creation before touching outlineWidth.
                var _ = tmp.fontMaterial;
                tmp.outlineWidth = width;
                tmp.outlineColor = OutlineDark;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[UITypography] Outline skipped on '{tmp.name}': {e.GetType().Name}");
            }
        }
    }
}
