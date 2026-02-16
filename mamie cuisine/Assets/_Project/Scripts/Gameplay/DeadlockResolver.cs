using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Detects and resolves deadlocks on the kitchen grid (Sprint 10).
    ///
    /// A deadlock occurs when no valid swap can produce a match (recipe or filler).
    /// Resolution:
    ///   1. Shuffle all non-obstacle, non-null tiles randomly
    ///   2. Re-check for valid moves
    ///   3. If still deadlocked after DEADLOCK_MAX_SHUFFLES (3), declare stage failure
    ///
    /// The shuffle preserves:
    ///   - Obstacle tiles (immovable)
    ///   - Empty cells (null tiles)
    ///   - Grid dimensions
    /// </summary>
    public class DeadlockResolver
    {
        private int _shuffleCount;

        /// <summary>Number of shuffles performed in the current stage.</summary>
        public int ShuffleCount => _shuffleCount;

        /// <summary>Whether the maximum shuffle limit has been exceeded.</summary>
        public bool IsExhausted => _shuffleCount >= GameConstants.DEADLOCK_MAX_SHUFFLES;

        public DeadlockResolver()
        {
            _shuffleCount = 0;
        }

        /// <summary>
        /// Checks if the grid is in a deadlock state (no valid moves exist).
        /// </summary>
        /// <param name="grid">The kitchen grid data.</param>
        /// <param name="recipeIngredients">Current recipe ingredients.</param>
        /// <returns>True if deadlocked (no valid moves).</returns>
        public bool IsDeadlocked(GridData grid, TileType[] recipeIngredients)
        {
            return !RecipeMatchDetector.HasAnyValidMove(grid, recipeIngredients);
        }

        /// <summary>
        /// Attempts to resolve a deadlock by shuffling tiles.
        /// Returns true if the deadlock was resolved (valid moves exist after shuffle).
        /// Returns false if max shuffles exceeded or still deadlocked.
        /// </summary>
        /// <param name="grid">The kitchen grid data to shuffle.</param>
        /// <param name="recipeIngredients">Current recipe ingredients.</param>
        /// <returns>True if resolved, false if still deadlocked or exhausted.</returns>
        public bool TryResolve(GridData grid, TileType[] recipeIngredients)
        {
            if (IsExhausted)
            {
                Debug.LogWarning("[DeadlockResolver] Max shuffles exhausted. Cannot resolve.");
                return false;
            }

            _shuffleCount++;

            ShuffleGrid(grid, recipeIngredients);

            GameEvents.Publish(new GameEvents.DeadlockShuffleEvent
            {
                ShuffleCount = _shuffleCount,
                MaxShuffles = GameConstants.DEADLOCK_MAX_SHUFFLES
            });

            Debug.Log($"[DeadlockResolver] Shuffle {_shuffleCount}/{GameConstants.DEADLOCK_MAX_SHUFFLES}");

            bool hasValidMoves = RecipeMatchDetector.HasAnyValidMove(grid, recipeIngredients);

            if (!hasValidMoves)
            {
                Debug.LogWarning("[DeadlockResolver] Still deadlocked after shuffle.");
            }

            return hasValidMoves;
        }

        /// <summary>
        /// Shuffles all movable tiles on the grid using a smart strategy:
        /// 1. First ensures all recipe ingredient types are present on the grid
        /// 2. Spreads recipe ingredients to maximize swap opportunities
        /// 3. Then shuffles remaining tiles randomly
        /// Preserves obstacles and empty cells.
        /// </summary>
        private void ShuffleGrid(GridData grid, TileType[] recipeIngredients = null)
        {
            // Collect all movable tiles and their positions
            var movableTiles = new List<IMatchable>();
            var movablePositions = new List<Vector2Int>();

            var ingredientTiles = new List<int>();  // indices into movableTiles
            var fillerTiles = new List<int>();       // indices into movableTiles

            for (int col = 0; col < grid.Cols; col++)
            {
                for (int row = 0; row < grid.Rows; row++)
                {
                    var tile = grid.GetTile(col, row);
                    if (tile == null) continue;

                    var tileObj = tile as Tile;
                    if (tileObj != null && tileObj.Type == TileType.Obstacle) continue;

                    int index = movableTiles.Count;
                    movableTiles.Add(tile);
                    movablePositions.Add(new Vector2Int(col, row));

                    if (tileObj != null)
                    {
                        if (TileTypeHelper.IsIngredient(tileObj.Type))
                            ingredientTiles.Add(index);
                        else
                            fillerTiles.Add(index);
                    }
                }
            }

            if (movableTiles.Count <= 1) return;

            // Smart step: ensure all recipe ingredient types exist on the grid
            if (recipeIngredients != null && recipeIngredients.Length >= 3 && fillerTiles.Count > 0)
            {
                var presentTypes = new HashSet<TileType>();
                foreach (int idx in ingredientTiles)
                {
                    var tileObj = movableTiles[idx] as Tile;
                    if (tileObj != null) presentTypes.Add(tileObj.Type);
                }

                // Replace fillers with missing recipe ingredients
                int fillerReplaceIdx = 0;
                foreach (var recipeType in recipeIngredients)
                {
                    if (!presentTypes.Contains(recipeType) && fillerReplaceIdx < fillerTiles.Count)
                    {
                        int targetIdx = fillerTiles[fillerReplaceIdx];
                        var pos = movablePositions[targetIdx];
                        var newTile = new Tile(recipeType, pos);
                        movableTiles[targetIdx] = newTile;
                        ingredientTiles.Add(targetIdx);
                        fillerReplaceIdx++;
                        Debug.Log($"[DeadlockResolver] Injected missing {TileTypeHelper.ToDisplayName(recipeType)} at ({pos.x},{pos.y})");
                    }
                }
            }

            // Fisher-Yates shuffle
            for (int i = movableTiles.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                var temp = movableTiles[i];
                movableTiles[i] = movableTiles[j];
                movableTiles[j] = temp;
            }

            // Place shuffled tiles back into their positions
            for (int i = 0; i < movablePositions.Count; i++)
            {
                var pos = movablePositions[i];
                grid.SetTile(pos.x, pos.y, movableTiles[i]);

                // Update tile's internal grid position
                var tileObj = movableTiles[i] as Tile;
                if (tileObj != null)
                {
                    tileObj.GridPosition = pos;
                }
            }

            Debug.Log($"[DeadlockResolver] Shuffled {movableTiles.Count} tiles.");
        }

        /// <summary>
        /// Resets the shuffle counter for a new stage.
        /// </summary>
        public void Reset()
        {
            _shuffleCount = 0;
        }
    }
}
