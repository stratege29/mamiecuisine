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
        private static Vector2Int[] _lastHighlightPositions;

        /// <summary>
        /// Returns the two tile positions from the last successful activation.
        /// Used by game managers to trigger visual highlight on the grid.
        /// </summary>
        public static Vector2Int[] GetLastHighlightPositions() => _lastHighlightPositions;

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

            _lastHighlightPositions = new Vector2Int[] { posA, posB };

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
        /// Maximum evaluations before stopping search (budget phone perf guard).
        /// 7x8 grid = max ~98 swaps, 6x7 = ~71 swaps. 50 is enough for most grids.
        /// </summary>
        private const int MAX_EVALUATIONS = 50;

        /// <summary>
        /// Scans adjacent pairs on the grid and returns the best swap.
        /// Prefers recipe matches over filler matches.
        /// Early exits when an optimal recipe match is found.
        /// Caps evaluations at MAX_EVALUATIONS for budget phone performance.
        /// Returns Vector4Int(-1,-1,-1,-1) if no valid move exists.
        /// </summary>
        private static Vector4Int FindBestMove(GridData grid, TileType[] recipeIngredients)
        {
            var bestMove = new Vector4Int(-1, -1, -1, -1);
            bool foundRecipeMatch = false;
            int bestScore = 0;
            int evalCount = 0;

            for (int col = 0; col < grid.Cols; col++)
            {
                for (int row = 0; row < grid.Rows; row++)
                {
                    // Skip empty cells — no valid swap possible
                    if (grid.GetCell(new Vector2Int(col, row)).IsEmpty) continue;

                    var pos = new Vector2Int(col, row);

                    // Check swap right
                    if (col < grid.Cols - 1 && !grid.GetCell(new Vector2Int(col + 1, row)).IsEmpty)
                    {
                        var right = new Vector2Int(col + 1, row);
                        bool isRecipe = EvaluateSwap(grid, pos, right, recipeIngredients,
                            ref bestMove, ref foundRecipeMatch, ref bestScore);

                        if (++evalCount >= MAX_EVALUATIONS && foundRecipeMatch)
                            return bestMove;

                        // Early exit: recipe match with multiple matches is optimal
                        if (isRecipe && bestScore >= 200) return bestMove;
                    }

                    // Check swap down
                    if (row < grid.Rows - 1 && !grid.GetCell(new Vector2Int(col, row + 1)).IsEmpty)
                    {
                        var down = new Vector2Int(col, row + 1);
                        bool isRecipe = EvaluateSwap(grid, pos, down, recipeIngredients,
                            ref bestMove, ref foundRecipeMatch, ref bestScore);

                        if (++evalCount >= MAX_EVALUATIONS && foundRecipeMatch)
                            return bestMove;

                        if (isRecipe && bestScore >= 200) return bestMove;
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
        /// Evaluates a single swap. Returns true if this swap produces a high-priority match.
        /// In kitchen mode (recipeIngredients != null): checks recipe matches then filler matches.
        /// In market mode (recipeIngredients == null): checks standard same-type matches via MatchDetector.
        /// Uses scoring to find the BEST match across all swaps.
        /// </summary>
        private static bool EvaluateSwap(GridData grid, Vector2Int posA, Vector2Int posB,
            TileType[] recipeIngredients, ref Vector4Int bestMove, ref bool foundRecipeMatch, ref int bestScore)
        {
            bool isKitchenMode = recipeIngredients != null && recipeIngredients.Length >= 3;

            // Market mode: use standard MatchDetector (same-type match-3)
            if (!isKitchenMode)
            {
                bool wouldMatch = MatchDetector.WouldCreateMatch(grid, posA, posB);
                if (wouldMatch)
                {
                    // Temporarily swap to count matches for scoring
                    grid.SwapTiles(posA, posB);
                    int matchScore;
                    try
                    {
                        var matches = MatchDetector.FindAllMatches(grid);
                        matchScore = matches.Count;
                    }
                    finally
                    {
                        grid.SwapTiles(posA, posB);
                    }

                    if (matchScore > bestScore)
                    {
                        bestMove = new Vector4Int(posA.x, posA.y, posB.x, posB.y);
                        foundRecipeMatch = true;
                        bestScore = matchScore;
                    }
                    return true;
                }
                return false;
            }

            // Kitchen mode: check recipe matches then filler matches
            grid.SwapTiles(posA, posB);

            bool isRecipeMatch = false;
            bool isFillerMatch = false;
            int score = 0;

            try
            {
                var recipeMatches = RecipeMatchDetector.FindRecipeMatches(grid, recipeIngredients);
                if (recipeMatches.Count > 0)
                {
                    isRecipeMatch = true;
                    score = 100 * recipeMatches.Count;
                }

                if (!isRecipeMatch)
                {
                    var fillerMatches = RecipeMatchDetector.FindFillerMatches(grid);
                    if (fillerMatches.Count > 0)
                    {
                        isFillerMatch = true;
                        score = fillerMatches.Count;
                    }
                }
            }
            finally
            {
                grid.SwapTiles(posA, posB);
            }

            if (isRecipeMatch)
            {
                if (!foundRecipeMatch || score > bestScore)
                {
                    bestMove = new Vector4Int(posA.x, posA.y, posB.x, posB.y);
                    foundRecipeMatch = true;
                    bestScore = score;
                }
                return true;
            }

            if (isFillerMatch && !foundRecipeMatch)
            {
                if (score > bestScore)
                {
                    bestMove = new Vector4Int(posA.x, posA.y, posB.x, posB.y);
                    bestScore = score;
                }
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
