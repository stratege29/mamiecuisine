using UnityEngine;

namespace MamieCuisine.UI
{
    /// <summary>
    /// ScriptableObject holding all visual theme configuration for the Market phase.
    /// Assign sprites, colors, and sizing here — the MarketThemeInstaller reads
    /// this at runtime to skin the HUD without touching prefab hierarchies.
    /// </summary>
    [CreateAssetMenu(fileName = "MarketVisualTheme", menuName = "MamieCuisine/Market Visual Theme")]
    public class MarketVisualTheme : ScriptableObject
    {
        [Header("Background")]
        [Tooltip("Full-screen market background (African market scene).")]
        public Sprite backgroundSprite;
        [Tooltip("Fallback solid color when no background sprite is assigned.")]
        public Color backgroundFallbackColor = new Color(0.28f, 0.18f, 0.10f, 1f);

        [Tooltip("Intensity of the dark vignette overlay (0 = none, 1 = full black edges).")]
        [Range(0f, 1f)]
        public float vignetteIntensity = 0.45f;

        [Header("Awning (Pagne Auvent)")]
        [Tooltip("Horizontal fabric strip displayed above the header.")]
        public Sprite awningSprite;
        [Tooltip("Height of the awning in pixels.")]
        public float awningHeight = 120f;

        [Header("Header Bar")]
        [Tooltip("9-slice pill-shaped dark panel for the header.")]
        public Sprite headerPillSprite;
        public Color headerPillColor = new Color(0.12f, 0.12f, 0.15f, 0.9f);
        [Tooltip("Gold cauris coin icon.")]
        public Sprite caurisIconSprite;
        [Tooltip("Gold pause button icon.")]
        public Sprite pauseIconSprite;
        public Color movesTextColor = Color.white;
        public Color movesLabelColor = new Color(0.75f, 0.75f, 0.8f, 1f);
        public string movesLabelText = "MOVES";
        public float movesNumberSize = 48f;
        public float movesLabelSize = 14f;

        [Header("Basket Bar (PANIER)")]
        [Tooltip("9-slice wooden panel for the basket bar.")]
        public Sprite basketPanelSprite;
        public Color basketPanelColor = new Color(0.45f, 0.30f, 0.15f, 0.95f);
        [Tooltip("Rope/border decoration for the basket panel.")]
        public Sprite basketBorderSprite;
        public string basketLabelText = "PANIER";
        public Color basketLabelColor = new Color(1f, 0.95f, 0.85f, 1f);
        public float basketLabelSize = 22f;
        public Color ingredientCountColor = Color.white;
        public Color ingredientCappedColor = new Color(0.4f, 1f, 0.4f);

        [Header("Grid Frame")]
        [Tooltip("9-slice thick wooden frame around the grid.")]
        public Sprite gridFrameSprite;
        public Color gridFrameColor = new Color(0.35f, 0.22f, 0.10f, 1f);
        [Tooltip("Extra padding around the grid for the frame (pixels).")]
        public float gridFramePadding = 40f;

        [Header("Tile Card")]
        [Tooltip("Rounded rectangle background for each tile.")]
        public Sprite tileCardSprite;
        public Color tileCardColor = new Color(0.05f, 0.05f, 0.05f, 1f);
        public float tileCardAlpha = 1f;

        [Header("Grid Board Background")]
        [Tooltip("Background fill inside the grid frame.")]
        public Color gridBoardColor = new Color(0.95f, 0.90f, 0.82f, 0f);

        [Header("Booster Buttons")]
        public Color[] boosterColors = new Color[]
        {
            new Color(0.2f, 0.8f, 0.75f, 1f),  // Turquoise
            new Color(0.6f, 0.2f, 0.8f, 1f),   // Purple
            new Color(0.95f, 0.8f, 0.2f, 1f),   // Gold
            new Color(0.9f, 0.35f, 0.2f, 1f),   // Orange-Red
            new Color(1f, 0.85f, 0.3f, 1f),      // Yellow
        };
        public Sprite boosterBgSprite;
        [Tooltip("Red circle badge sprite with '+' sign.")]
        public Sprite boosterBadgeSprite;
        public Color boosterBadgeColor = new Color(0.9f, 0.15f, 0.15f, 1f);
        public float boosterSize = 80f;
        [Tooltip("Width of the outline ring around booster circles.")]
        public float boosterOutlineWidth = 3f;
        public Color boosterOutlineColor = new Color(1f, 1f, 1f, 0.85f);
        public float boosterBadgeSize = 26f;

        [Header("Animations")]
        public float awningSwayAmplitude = 2f;
        public float awningSwaySpeed = 1.5f;
        public float tileSpawnBounce = 1.15f;
        public float movesLowPulseThreshold = 5;
    }
}
