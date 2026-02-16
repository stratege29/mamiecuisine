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
        PanierDAvance = 5   // Market: start with 3 pre-collected ingredients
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
                _ => "None"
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
    }
}
