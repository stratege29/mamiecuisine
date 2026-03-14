using UnityEngine;

namespace MamieCuisine.Data
{
    /// <summary>
    /// All purchasable power-up types. Values are stable IDs for serialization.
    /// </summary>
    public enum PowerUpType
    {
        None = 0,
        PoussePousse = 1,   // Market: +5s budget
        AllumeFeu = 2,      // Kitchen: fire starts in green zone
        Melangeur = 3,      // Kitchen: shuffle all tiles once
        OeilDeMamie = 4,    // Both: highlight best move, 2 uses
        PanierDAvance = 5,  // Market: start with 3 pre-collected ingredients
        Pilon = 6,          // Both: destroy 1 tile of choice, 1 use
        MainDeMamie = 7,    // Both: swap any 2 tiles (free swap), 1 use
        Sablier = 8,        // Kitchen: +15 fire at start (passive)
        DerniereChance = 9  // Kitchen: rescue popup on defeat, +20 fire
    }

    /// <summary>
    /// Legendary ingredient types. Rare consumables with powerful effects.
    /// </summary>
    public enum LegendaryIngredientType
    {
        None = 0,
        Adjovan = 1,       // Joker: wildcard ingredient in recipe matches
        Kankankan = 2,     // Fire lock at max for 20s, dishes x3
        SelDuVillage = 3   // Double dish production for 15s
    }

    /// <summary>
    /// Helpers for PowerUpType and LegendaryIngredientType.
    /// </summary>
    public static class PowerUpTypeHelper
    {
        /// <summary>Returns the cost in cauris for a given power-up type.</summary>
        public static int GetCost(PowerUpType type)
        {
            return type switch
            {
                PowerUpType.PoussePousse => MamieCuisine.Utils.GameConstants.COST_POUSSE_POUSSE,
                PowerUpType.AllumeFeu => MamieCuisine.Utils.GameConstants.COST_ALLUME_FEU,
                PowerUpType.Melangeur => MamieCuisine.Utils.GameConstants.COST_MELANGEUR,
                PowerUpType.OeilDeMamie => MamieCuisine.Utils.GameConstants.COST_OEIL_DE_MAMIE,
                PowerUpType.PanierDAvance => MamieCuisine.Utils.GameConstants.COST_PANIER_DAVANCE,
                PowerUpType.Pilon => MamieCuisine.Utils.GameConstants.COST_PILON,
                PowerUpType.MainDeMamie => MamieCuisine.Utils.GameConstants.COST_MAIN_DE_MAMIE,
                PowerUpType.Sablier => MamieCuisine.Utils.GameConstants.COST_SABLIER,
                PowerUpType.DerniereChance => MamieCuisine.Utils.GameConstants.COST_DERNIERE_CHANCE,
                _ => 0
            };
        }

        /// <summary>Returns the display name for a given power-up type.</summary>
        public static string GetDisplayName(PowerUpType type)
        {
            return type switch
            {
                PowerUpType.PoussePousse => "Pousse-pousse",
                PowerUpType.AllumeFeu => "Allume-feu",
                PowerUpType.Melangeur => "Melangeur",
                PowerUpType.OeilDeMamie => "Oeil de Mamie",
                PowerUpType.PanierDAvance => "Panier d'avance",
                PowerUpType.Pilon => "Pilon",
                PowerUpType.MainDeMamie => "Main de Mamie",
                PowerUpType.Sablier => "Sablier",
                PowerUpType.DerniereChance => "Derniere Chance",
                _ => "Aucun"
            };
        }

        /// <summary>Returns the target stage for a given power-up type.</summary>
        public static string GetTargetStage(PowerUpType type)
        {
            return type switch
            {
                PowerUpType.PoussePousse => "Market",
                PowerUpType.AllumeFeu => "Kitchen",
                PowerUpType.Melangeur => "Kitchen",
                PowerUpType.OeilDeMamie => "Both",
                PowerUpType.PanierDAvance => "Market",
                PowerUpType.Pilon => "Both",
                PowerUpType.MainDeMamie => "Both",
                PowerUpType.Sablier => "Kitchen",
                PowerUpType.DerniereChance => "Kitchen",
                _ => "None"
            };
        }

        /// <summary>Returns the cost in cauris for a given legendary ingredient type.</summary>
        public static int GetCost(LegendaryIngredientType type)
        {
            return type switch
            {
                LegendaryIngredientType.Adjovan => MamieCuisine.Utils.GameConstants.COST_LEGENDARY_ADJOVAN,
                LegendaryIngredientType.Kankankan => MamieCuisine.Utils.GameConstants.COST_LEGENDARY_KANKANKAN,
                LegendaryIngredientType.SelDuVillage => MamieCuisine.Utils.GameConstants.COST_LEGENDARY_SEL_DU_VILLAGE,
                _ => 0
            };
        }

        /// <summary>Returns the display name for a legendary ingredient.</summary>
        public static string GetDisplayName(LegendaryIngredientType type)
        {
            return type switch
            {
                LegendaryIngredientType.Adjovan => "Adjovan",
                LegendaryIngredientType.Kankankan => "Kankankan",
                LegendaryIngredientType.SelDuVillage => "Sel du Village",
                _ => "Aucun"
            };
        }

        /// <summary>
        /// Loads the icon sprite for a power-up from Resources/PowerUpIcons/{type}.
        /// Falls back to a colored placeholder if no sprite asset found.
        /// </summary>
        public static Sprite GetIcon(PowerUpType type)
        {
            if (type == PowerUpType.None) return null;
            var sprite = Resources.Load<Sprite>($"PowerUpIcons/{type}");
            return sprite != null ? sprite : CreatePlaceholder(GetPlaceholderColor(type));
        }

        /// <summary>
        /// Loads the icon sprite for a legendary from Resources/LegendaryIcons/{type}.
        /// Falls back to a colored placeholder if no sprite asset found.
        /// </summary>
        public static Sprite GetIcon(LegendaryIngredientType type)
        {
            if (type == LegendaryIngredientType.None) return null;
            var sprite = Resources.Load<Sprite>($"LegendaryIcons/{type}");
            return sprite != null ? sprite : CreatePlaceholder(GetPlaceholderColor(type));
        }

        /// <summary>Returns a distinct placeholder color per power-up type.</summary>
        private static Color GetPlaceholderColor(PowerUpType type)
        {
            return type switch
            {
                PowerUpType.PoussePousse => new Color(0.2f, 0.8f, 0.2f),   // green
                PowerUpType.AllumeFeu => new Color(1f, 0.4f, 0.1f),        // orange
                PowerUpType.Melangeur => new Color(0.3f, 0.6f, 1f),        // blue
                PowerUpType.OeilDeMamie => new Color(1f, 0.85f, 0f),       // yellow
                PowerUpType.PanierDAvance => new Color(0.6f, 0.3f, 0.1f),  // brown
                PowerUpType.Pilon => new Color(0.8f, 0.2f, 0.2f),          // red
                PowerUpType.MainDeMamie => new Color(0.9f, 0.5f, 0.8f),    // pink
                PowerUpType.Sablier => new Color(0.5f, 0.8f, 0.9f),        // cyan
                PowerUpType.DerniereChance => new Color(0.6f, 0.2f, 0.8f), // purple
                _ => Color.gray
            };
        }

        /// <summary>Returns a distinct placeholder color per legendary type.</summary>
        private static Color GetPlaceholderColor(LegendaryIngredientType type)
        {
            return type switch
            {
                LegendaryIngredientType.Adjovan => new Color(1f, 0.84f, 0f),     // gold
                LegendaryIngredientType.Kankankan => new Color(0.85f, 0.1f, 0f),  // crimson
                LegendaryIngredientType.SelDuVillage => new Color(0.9f, 0.9f, 1f), // white-blue
                _ => Color.gray
            };
        }

        /// <summary>
        /// Creates a 32x32 colored sprite at runtime for placeholder display.
        /// </summary>
        private static Sprite CreatePlaceholder(Color color)
        {
            var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            var pixels = new Color[32 * 32];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = color;
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 100);
        }
    }
}
