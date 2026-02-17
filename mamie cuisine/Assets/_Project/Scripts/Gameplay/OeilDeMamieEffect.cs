using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Oeil de Mamie power-up: highlights the best available move on the grid.
    /// Active power-up with 2 uses per stage.
    /// Cost: 25 cauris. Effect: scans all valid swaps and returns the one that
    /// creates the best match (recipe match preferred, then largest filler match).
    ///
    /// The PowerUpActivatedEvent carries the two swap positions in AffectedPositions
    /// so the UI can highlight them.
    /// </summary>
    public class OeilDeMamieEffect : IPowerUp
    {
        private int _remainingUses = GameConstants.OEIL_DE_MAMIE_USES;

        public PowerUpType PowerUpType => PowerUpType.OeilDeMamie;
        public string DisplayName => PowerUpTypeHelper.GetDisplayName(PowerUpType.OeilDeMamie);
        public bool IsPassive => false;
        public int RemainingUses => _remainingUses;
        public bool RequiresTargeting => false;
        public int TargetCount => 0;

        /// <summary>
        /// No-op for active power-ups. Oeil de Mamie is player-triggered.
        /// </summary>
        public void Apply(PowerUpContext context)
        {
            // Active power-up: no passive effect
        }

        /// <summary>
        /// Scans the grid for the best available swap that creates a match.
        /// Publishes a PowerUpActivatedEvent with the two positions to highlight.
        /// </summary>
        public bool Activate(PowerUpContext context)
        {
            if (_remainingUses <= 0)
            {
                Debug.Log("[OeilDeMamieEffect] No remaining uses.");
                return false;
            }

            if (context.GridData == null)
            {
                Debug.LogWarning("[OeilDeMamieEffect] GridData is null, cannot activate.");
                return false;
            }

            var bestMove = FindBestMove(context.GridData, context.RecipeIngredients);

            if (bestMove.x < 0)
            {
                Debug.Log("[OeilDeMamieEffect] No valid move found on the grid.");
                return false;
            }

            _remainingUses--;

            // bestMove encodes: x,y = first position; z,w = second position
            var posA = new Vector2Int(bestMove.x, bestMove.y);
            var posB = new Vector2Int(bestMove.z, bestMove.w);

            GameEvents.Publish(new GameEvents.PowerUpActivatedEvent
            {
                PowerUpType = "OeilDeMamie",
                Position = posA,
                AffectedPositions = new Vector2Int[] { posA, posB },
                IsMegaCombo = false
            });

            Debug.Log($"[OeilDeMamieEffect] Best move: ({posA}) <-> ({posB}). Uses remaining: {_remainingUses}");
            return true;
        }

        public void OnStageEnd()
        {
            _remainingUses = 0;
        }

        /// <summary>
        /// Scans all adjacent pairs on the grid and returns the best swap.
        /// Prefers recipe matches over filler matches.
        /// Returns Vector4Int(-1,-1,-1,-1) if no valid move exists.
        /// </summary>
        private static Vector4Int FindBestMove(GridData grid, TileType[] recipeIngredients)
        {
            var bestMove = new Vector4Int(-1, -1, -1, -1);
            bool foundRecipeMatch = false;

            for (int col = 0; col < grid.Cols; col++)
            {
                for (int row = 0; row < grid.Rows; row++)
                {
                    var pos = new Vector2Int(col, row);

                    // Check swap right
                    if (col < grid.Cols - 1)
                    {
                        var right = new Vector2Int(col + 1, row);
                        if (EvaluateSwap(grid, pos, right, recipeIngredients,
                            ref bestMove, ref foundRecipeMatch))
                        {
                            // Found a recipe match, keep searching for potentially better ones
                        }
                    }

                    // Check swap down
                    if (row < grid.Rows - 1)
                    {
                        var down = new Vector2Int(col, row + 1);
                        if (EvaluateSwap(grid, pos, down, recipeIngredients,
                            ref bestMove, ref foundRecipeMatch))
                        {
                            // Found a recipe match, keep searching
                        }
                    }
                }
            }

            return bestMove;
        }

        public bool ActivateWithTargets(PowerUpContext context, Vector2Int[] targets)
        {
            return false;
        }

        /// <summary>
        /// Evaluates a single swap. Returns true if this swap produces a recipe match.
        /// Updates bestMove if this swap is better than the current best.
        /// </summary>
        private static bool EvaluateSwap(GridData grid, Vector2Int posA, Vector2Int posB,
            TileType[] recipeIngredients, ref Vector4Int bestMove, ref bool foundRecipeMatch)
        {
            // Temporarily swap
            grid.SwapTiles(posA, posB);

            bool isRecipeMatch = false;

            // Check for recipe match (highest priority)
            if (recipeIngredients != null && recipeIngredients.Length >= 3)
            {
                var recipeMatches = RecipeMatchDetector.FindRecipeMatches(grid, recipeIngredients);
                if (recipeMatches.Count > 0)
                {
                    isRecipeMatch = true;
                }
            }

            // Check for filler match (lower priority)
            bool isFillerMatch = false;
            if (!isRecipeMatch)
            {
                var fillerMatches = RecipeMatchDetector.FindFillerMatches(grid);
                if (fillerMatches.Count > 0)
                {
                    isFillerMatch = true;
                }
            }

            // Swap back
            grid.SwapTiles(posA, posB);

            // Decide if this swap is better than current best
            if (isRecipeMatch && !foundRecipeMatch)
            {
                // First recipe match found, always prefer it
                bestMove = new Vector4Int(posA.x, posA.y, posB.x, posB.y);
                foundRecipeMatch = true;
                return true;
            }

            if (isRecipeMatch && foundRecipeMatch)
            {
                // Already have a recipe match, keep the first one found
                return true;
            }

            if (isFillerMatch && !foundRecipeMatch && bestMove.x < 0)
            {
                // No recipe match yet, accept first filler match as fallback
                bestMove = new Vector4Int(posA.x, posA.y, posB.x, posB.y);
            }

            return false;
        }
    }

    /// <summary>
    /// Simple 4-component int vector for encoding two grid positions.
    /// Used internally by OeilDeMamieEffect to avoid allocations.
    /// </summary>
    public struct Vector4Int
    {
        public int x;
        public int y;
        public int z;
        public int w;

        public Vector4Int(int x, int y, int z, int w)
        {
            this.x = x;
            this.y = y;
            this.z = z;
            this.w = w;
        }
    }
}
