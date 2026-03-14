using MamieCuisine.Data;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Factory for creating legendary effect instances from their enum type.
    /// Follows the same pattern as PowerUpFactory and MamieConstraintFactory.
    /// </summary>
    public static class LegendaryEffectFactory
    {
        /// <summary>
        /// Creates a new ILegendaryEffect instance for the given type.
        /// Returns null for LegendaryIngredientType.None or unknown types.
        /// </summary>
        /// <param name="type">The legendary ingredient type to instantiate.</param>
        /// <returns>A fresh ILegendaryEffect instance, or null.</returns>
        public static ILegendaryEffect Create(LegendaryIngredientType type)
        {
            return type switch
            {
                LegendaryIngredientType.Adjovan => new AdjovanEffect(),
                LegendaryIngredientType.Kankankan => new KankankanEffect(),
                LegendaryIngredientType.SelDuVillage => new SelDuVillageEffect(),
                _ => throw new System.ArgumentException($"Unknown LegendaryIngredientType: {type}")
            };
        }
    }
}
