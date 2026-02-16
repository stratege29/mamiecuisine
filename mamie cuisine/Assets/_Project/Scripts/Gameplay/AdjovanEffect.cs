using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Adjovan legendary effect: places a wildcard tile on the grid.
    /// Instant effect (Duration=0). The Adjovan tile acts as a joker that matches
    /// with any recipe ingredient, making it easier to complete recipe matches.
    ///
    /// RecipeMatchDetector treats TileType.Adjovan as a wildcard when checking triplets.
    /// Placement strategy: prefer a filler position, then an empty position,
    /// then a random non-ingredient position.
    /// </summary>
    public class AdjovanEffect : ILegendaryEffect
    {
        public LegendaryIngredientType LegendaryType => LegendaryIngredientType.Adjovan;
        public string DisplayName => PowerUpTypeHelper.GetDisplayName(LegendaryIngredientType.Adjovan);
        public float Duration => 0f;
        public bool IsActive => false;

        /// <summary>
        /// Places one Adjovan wildcard tile on the grid.
        /// Prefers replacing a filler tile to maximize value.
        /// </summary>
        public void Activate(PowerUpContext context)
        {
            if (context.GridData == null)
            {
                Debug.LogWarning("[AdjovanEffect] GridData is null, cannot activate.");
                return;
            }

            var gridData = context.GridData;
            Vector2Int placementPos = FindPlacementPosition(gridData);

            if (placementPos.x < 0)
            {
                Debug.LogWarning("[AdjovanEffect] No valid position found for Adjovan tile.");
                return;
            }

            // Place the Adjovan tile at the chosen position
            var tile = gridData.GetTile(placementPos.x, placementPos.y) as Tile;
            if (tile != null)
            {
                tile.SetType(TileType.Adjovan);
            }

            GameEvents.Publish(new GameEvents.LegendaryActivatedEvent
            {
                LegendaryType = "Adjovan",
                Duration = 0f
            });

            Debug.Log($"[AdjovanEffect] Placed Adjovan wildcard at ({placementPos.x}, {placementPos.y})");
        }

        /// <summary>
        /// No-op: Adjovan is an instant effect.
        /// </summary>
        public void Update(float deltaTime)
        {
            // Instant effect, no update needed
        }

        /// <summary>
        /// No-op: Adjovan is an instant effect.
        /// </summary>
        public void Deactivate()
        {
            // Instant effect, no deactivation needed
        }

        /// <summary>
        /// Finds the best position to place the Adjovan tile.
        /// Priority: filler tile > empty cell > any non-ingredient cell.
        /// Returns (-1, -1) if no valid position exists.
        /// </summary>
        private static Vector2Int FindPlacementPosition(GridData gridData)
        {
            Vector2Int fillerPos = new Vector2Int(-1, -1);
            Vector2Int emptyPos = new Vector2Int(-1, -1);

            for (int col = 0; col < gridData.Cols; col++)
            {
                for (int row = 0; row < gridData.Rows; row++)
                {
                    var matchable = gridData.GetTile(col, row);

                    // Check for empty cell
                    if (matchable == null)
                    {
                        if (emptyPos.x < 0)
                        {
                            emptyPos = new Vector2Int(col, row);
                        }
                        continue;
                    }

                    // Check for filler tile (preferred replacement)
                    var tile = matchable as Tile;
                    if (tile != null && TileTypeHelper.IsFiller(tile.Type))
                    {
                        if (fillerPos.x < 0)
                        {
                            fillerPos = new Vector2Int(col, row);
                        }
                    }
                }
            }

            // Return best option: filler > empty > none
            if (fillerPos.x >= 0) return fillerPos;
            if (emptyPos.x >= 0) return emptyPos;
            return new Vector2Int(-1, -1);
        }
    }
}
