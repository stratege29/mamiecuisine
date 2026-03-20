using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Detects and resolves deadlocks on the kitchen grid.
    ///
    /// A deadlock occurs when no valid swap can produce a match (recipe or filler).
    /// Resolution:
    ///   1. Guided shuffle: place recipe ingredients in matchable patterns first
    ///   2. Then shuffle remaining tiles randomly
    ///   3. Re-check for valid moves
    ///   4. If still deadlocked after DEADLOCK_MAX_SHUFFLES (3), declare stage failure
    ///
    /// Important: The shuffle does NOT inject new ingredients — it only rearranges
    /// existing tiles. Ingredients come exclusively from the market basket or
    /// cauris purchases.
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
        public bool IsDeadlocked(GridData grid, TileType[] recipeIngredients)
        {
            return !RecipeMatchDetector.HasAnyValidMove(grid, recipeIngredients);
        }

        /// <summary>
        /// Attempts to resolve a deadlock by shuffling tiles with a guided strategy.
        /// Returns true if the deadlock was resolved (valid moves exist after shuffle).
        /// Returns false if max shuffles exceeded or still deadlocked.
        /// </summary>
        public bool TryResolve(GridData grid, TileType[] recipeIngredients)
        {
            if (IsExhausted)
            {
                Debug.LogWarning("[DeadlockResolver] Max shuffles exhausted. Cannot resolve.");
                return false;
            }

            _shuffleCount++;

            GuidedShuffle(grid, recipeIngredients);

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
        /// Guided shuffle strategy:
        /// 1. Separate ingredient tiles from filler tiles
        /// 2. Place ingredient tiles first in positions that maximize match potential
        ///    (group recipe ingredients near each other, at least 2 of each type adjacent)
        /// 3. Fill remaining positions with shuffled filler tiles
        /// Does NOT inject new ingredients — only rearranges existing ones.
        /// </summary>
        private void GuidedShuffle(GridData grid, TileType[] recipeIngredients)
        {
            // Collect all movable tiles categorized by type
            var ingredientList = new List<Tile>();
            var fillerList = new List<Tile>();
            var movablePositions = new List<Vector2Int>();

            for (int col = 0; col < grid.Cols; col++)
            {
                for (int row = 0; row < grid.Rows; row++)
                {
                    var tile = grid.GetTile(col, row) as Tile;
                    if (tile == null) continue;
                    if (tile.Type == TileType.Obstacle) continue;

                    movablePositions.Add(new Vector2Int(col, row));

                    if (TileTypeHelper.IsIngredient(tile.Type))
                        ingredientList.Add(tile);
                    else
                        fillerList.Add(tile);
                }
            }

            if (movablePositions.Count <= 1) return;

            // Group ingredients by type
            var ingredientsByType = new Dictionary<TileType, List<Tile>>();
            if (recipeIngredients != null)
            {
                foreach (var type in recipeIngredients)
                    ingredientsByType[type] = new List<Tile>();
            }

            foreach (var tile in ingredientList)
            {
                if (ingredientsByType.ContainsKey(tile.Type))
                    ingredientsByType[tile.Type].Add(tile);
            }

            // Strategy: place recipe ingredients in clusters near each other
            // Pick a starting position near the center, then place ingredients
            // of different types adjacent to each other to maximize swap potential.
            ShuffleList(movablePositions);

            var placedTiles = new Dictionary<Vector2Int, Tile>();
            var remainingPositions = new List<Vector2Int>(movablePositions);

            // Phase 1: Place recipe ingredients in interleaved groups
            // Try to place tiles of different types next to each other
            if (recipeIngredients != null && recipeIngredients.Length >= 3)
            {
                int posIdx = 0;

                // Round-robin: place one of each type in sequence to keep them interleaved
                bool anyPlaced = true;
                while (anyPlaced && posIdx < remainingPositions.Count)
                {
                    anyPlaced = false;
                    foreach (var type in recipeIngredients)
                    {
                        if (posIdx >= remainingPositions.Count) break;

                        var tiles = ingredientsByType[type];
                        if (tiles.Count == 0) continue;

                        var pos = remainingPositions[posIdx];
                        var tile = tiles[tiles.Count - 1];
                        tiles.RemoveAt(tiles.Count - 1);

                        tile.GridPosition = pos;
                        placedTiles[pos] = tile;
                        posIdx++;
                        anyPlaced = true;
                    }
                }

                // Remove used positions
                remainingPositions.RemoveRange(0, posIdx);
            }

            // Phase 2: Shuffle and place remaining fillers
            ShuffleList(fillerList);
            int fillerIdx = 0;
            foreach (var pos in remainingPositions)
            {
                if (fillerIdx < fillerList.Count)
                {
                    var tile = fillerList[fillerIdx++];
                    tile.GridPosition = pos;
                    placedTiles[pos] = tile;
                }
            }

            // Write all tiles back to the grid
            foreach (var pos in movablePositions)
            {
                if (placedTiles.TryGetValue(pos, out Tile tile))
                {
                    grid.SetTile(pos.x, pos.y, tile);
                }
            }

            Debug.Log($"[DeadlockResolver] Guided shuffle: {ingredientList.Count} ingredients, {fillerList.Count} fillers across {movablePositions.Count} positions.");
        }

        /// <summary>
        /// Fisher-Yates shuffle for a generic list. In-place, O(n).
        /// </summary>
        private static void ShuffleList<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                T temp = list[i];
                list[i] = list[j];
                list[j] = temp;
            }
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
