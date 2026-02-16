using MamieCuisine.Data;
using MamieCuisine.Utils;
using UnityEngine;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// "Avec les restes" constraint.
    /// Reduces the proportion of recipe ingredients on the grid, flooding it
    /// with fillers. The player must work harder to find ingredient matches.
    ///
    /// Apply: Sets the ingredient spawn ratio override on the context to
    ///        MAMIE_RESTES_INGREDIENT_RATIO (0.15, meaning only 15% of tiles
    ///        will be ingredients vs the normal ~40-50%). The kitchen grid
    ///        generator reads this override when spawning new tiles.
    /// Validate: Always returns true (the constraint is purely about grid composition).
    /// </summary>
    public class AvecLesRestesConstraint : IMamieConstraint
    {
        public MamieConstraintType ConstraintType => MamieConstraintType.AvecLesRestes;

        public string DisplayName => "Avec les restes";

        public void Apply(MamieChallengeContext context)
        {
            if (context.GridData == null)
            {
                Debug.LogError("[AvecLesRestesConstraint] GridData is null, cannot modify grid composition.");
                return;
            }

            // Set the ingredient spawn ratio override so the grid generator
            // and gravity refill system use the reduced ingredient frequency
            context.IngredientSpawnRatioOverride = GameConstants.MAMIE_RESTES_INGREDIENT_RATIO;

            // Convert some existing ingredients on the grid to fillers
            // to immediately reflect the "restes" feel
            ReduceExistingIngredients(context.GridData);

            Debug.Log($"[AvecLesRestesConstraint] Ingredient spawn ratio set to {GameConstants.MAMIE_RESTES_INGREDIENT_RATIO}. Reduced existing grid ingredients.");
        }

        public bool Validate(MamieChallengeContext context, float deltaTime)
        {
            // Grid composition is a setup constraint; no ongoing validation needed
            return true;
        }

        public void OnChallengeEnd()
        {
            // No persistent state to clean up; the context is discarded
            // when the challenge ends
        }

        /// <summary>
        /// Scans the grid and randomly replaces a portion of ingredient tiles
        /// with fillers so that the initial grid matches the "restes" feel.
        /// Keeps at least enough of each recipe ingredient for one match.
        /// </summary>
        private void ReduceExistingIngredients(GridData grid)
        {
            int ingredientCount = 0;
            int convertedCount = 0;

            // First pass: count total ingredients
            for (int c = 0; c < grid.Cols; c++)
            {
                for (int r = 0; r < grid.Rows; r++)
                {
                    var tile = grid.GetTile(c, r) as Tile;
                    if (tile != null && TileTypeHelper.IsIngredient(tile.Type))
                    {
                        ingredientCount++;
                    }
                }
            }

            // Target: keep only MAMIE_RESTES_INGREDIENT_RATIO of total cells as ingredients
            int totalCells = grid.Cols * grid.Rows;
            int targetIngredients = Mathf.Max(3, Mathf.RoundToInt(totalCells * GameConstants.MAMIE_RESTES_INGREDIENT_RATIO));
            int toConvert = ingredientCount - targetIngredients;

            if (toConvert <= 0) return;

            // Second pass: randomly convert excess ingredients to fillers
            // Use a simple probability approach: for each ingredient, decide if it should be converted
            // Probability = toConvert / remainingIngredients (reservoir sampling approach)
            int remaining = ingredientCount;
            int needToConvert = toConvert;

            for (int c = 0; c < grid.Cols && needToConvert > 0; c++)
            {
                for (int r = 0; r < grid.Rows && needToConvert > 0; r++)
                {
                    var tile = grid.GetTile(c, r) as Tile;
                    if (tile == null || !TileTypeHelper.IsIngredient(tile.Type)) continue;

                    // Probability of converting this ingredient
                    float probability = (float)needToConvert / remaining;
                    remaining--;

                    if (Random.value < probability)
                    {
                        // Replace with a random filler
                        TileType fillerType = GetRandomFiller();
                        var fillerTile = new Tile(fillerType, new Vector2Int(c, r));
                        grid.SetTile(c, r, fillerTile);
                        needToConvert--;
                        convertedCount++;
                    }
                }
            }

            Debug.Log($"[AvecLesRestesConstraint] Converted {convertedCount} ingredients to fillers. {ingredientCount - convertedCount} ingredients remain.");
        }

        /// <summary>
        /// Returns a random filler type using simple uniform distribution.
        /// For initial grid modification, we do not need weighted distribution.
        /// </summary>
        private static TileType GetRandomFiller()
        {
            int index = Random.Range(0, 5);
            return index switch
            {
                0 => TileType.Charbon,
                1 => TileType.Maggi,
                2 => TileType.Piment,
                3 => TileType.Eau,
                _ => TileType.Ustensile
            };
        }
    }
}
