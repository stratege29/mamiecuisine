namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Shared context object passed to all Mamie constraints.
    /// Holds references to the game systems that constraints need to read or modify.
    /// Created by MamieChallengeManager and populated before constraints are applied.
    /// </summary>
    public class MamieChallengeContext
    {
        /// <summary>The kitchen grid data (6x7).</summary>
        public GridData GridData;

        /// <summary>The fire gauge manager for reading/modifying fire state.</summary>
        public FireGaugeManager FireGauge;

        /// <summary>The TileTypes required by the current recipe (normally 3).</summary>
        public TileType[] RecipeIngredients;

        /// <summary>Number of dishes the player must produce to win.</summary>
        public int TargetDishes;

        /// <summary>Number of obstacle tiles to place (used by SansMaggi).</summary>
        public int ObstacleCount;

        /// <summary>Maximum moves allowed (used by CommandeSpeciale). 0 = unlimited.</summary>
        public int MoveLimit;

        /// <summary>Number of moves the player has used so far.</summary>
        public int MovesUsed;

        /// <summary>Total time elapsed since the challenge started (seconds).</summary>
        public float ChallengeElapsedTime;

        /// <summary>
        /// Cumulative time the fire gauge spent in "Good" or "Hot" zones (seconds).
        /// Tracked by GoutParfaitConstraint for quality ratio calculation.
        /// </summary>
        public float GreenZoneTime;

        /// <summary>
        /// Ingredient spawn ratio override for the kitchen grid generator.
        /// When set to a non-zero value, overrides the default spawn ratio.
        /// Used by AvecLesRestesConstraint to reduce ingredient frequency.
        /// </summary>
        public float IngredientSpawnRatioOverride;
    }
}
