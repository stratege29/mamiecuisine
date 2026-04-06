using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Enumerates the filler effect types triggered by matching fillers in the kitchen.
    /// </summary>
    public enum FillerEffectType
    {
        None,
        Charbon,     // Immediate fire boost
        Maggi,       // Buffs next dish x2
        Piment,      // Timed x2 score multiplier for 8 seconds
        Eau,         // Immediate area clear of fillers in radius 2
        Ustensile    // Horizontal compaction: ingredients slide toward center, fillers pushed to edges
    }

    /// <summary>
    /// Manages all filler effects in the kitchen phase.
    ///
    /// When fillers are matched (3+ same filler tiles in a row), their effect activates:
    ///   - Charbon: immediate fire gauge boost (+15) via FireGaugeManager.BoostFromCharbonMatch()
    ///   - Maggi: buffs the NEXT dish produced with x2 multiplier (consumed once)
    ///   - Piment: timed x2 score multiplier lasting 8 seconds
    ///   - Eau: immediate area clear of fillers within radius 2 (ingredients protected)
    ///   - Ustensile: "Aimant" horizontal compaction — ingredients slide toward center, fillers pushed to edges
    ///
    /// Call UpdateEffects(deltaTime) each frame to tick the Piment countdown.
    /// </summary>
    public class FillerEffectManager
    {
        // Maggi state: buffs next dish x2
        private bool _isMaggiActive;

        // Piment state: timed x2 multiplier
        private bool _isPimentActive;
        private float _pimentRemainingTime;
        private float _pimentTotalDuration;

        /// <summary>True if the Maggi "next dish x2" buff is active.</summary>
        public bool IsMaggiActive => _isMaggiActive;

        /// <summary>True if the Piment timed x2 multiplier is active.</summary>
        public bool IsPimentActive => _isPimentActive;

        /// <summary>Remaining time on the Piment effect (0 if inactive).</summary>
        public float PimentRemainingTime => _isPimentActive ? _pimentRemainingTime : 0f;

        /// <summary>
        /// Fired when Maggi buff is activated.
        /// </summary>
        public System.Action OnMaggiActivated;

        /// <summary>
        /// Fired when Maggi buff is consumed (on next dish production).
        /// </summary>
        public System.Action OnMaggiConsumed;

        /// <summary>
        /// Fired when Piment timed multiplier starts.
        /// Parameter: duration in seconds.
        /// </summary>
        public System.Action<float> OnPimentActivated;

        /// <summary>
        /// Fired each frame while Piment is active.
        /// Parameters: (remainingTime, totalDuration)
        /// </summary>
        public System.Action<float, float> OnPimentUpdated;

        /// <summary>
        /// Fired when Piment timed multiplier expires.
        /// </summary>
        public System.Action OnPimentExpired;

        public FillerEffectManager()
        {
            _isMaggiActive = false;
            _isPimentActive = false;
            _pimentRemainingTime = 0f;
            _pimentTotalDuration = GameConstants.PIMENT_EFFECT_DURATION;
        }

        /// <summary>
        /// Activates the Charbon effect: immediate fire boost.
        /// The caller (KitchenGameManager) should call fireGauge.BoostFromCharbonMatch() directly.
        /// This method is provided for symmetry and logging.
        /// </summary>
        public void ActivateCharbon()
        {
            Debug.Log("[FillerEffectManager] Charbon effect: fire boost activated.");
        }

        /// <summary>
        /// Activates the Maggi effect: next dish produced will score x2.
        /// Stacking is not allowed; if already active, it remains active.
        /// </summary>
        public void ActivateMaggi()
        {
            _isMaggiActive = true;
            Debug.Log("[FillerEffectManager] Maggi effect: next dish x2 activated.");
            OnMaggiActivated?.Invoke();
        }

        /// <summary>
        /// Consumes the Maggi buff if active. Returns the multiplier to apply
        /// to the current dish score.
        /// </summary>
        /// <returns>2.0 if Maggi was active (and is now consumed), 1.0 otherwise.</returns>
        public float ConsumeMaggiIfActive()
        {
            if (_isMaggiActive)
            {
                _isMaggiActive = false;
                Debug.Log("[FillerEffectManager] Maggi effect consumed! x2 applied to dish.");
                OnMaggiConsumed?.Invoke();
                return GameConstants.MAGGI_NEXT_DISH_MULTIPLIER;
            }
            return 1f;
        }

        /// <summary>
        /// Activates the Piment effect: x2 score multiplier for PIMENT_EFFECT_DURATION seconds.
        /// If already active, resets the timer (does not stack).
        /// </summary>
        public void ActivatePiment()
        {
            _isPimentActive = true;
            _pimentTotalDuration = GameConstants.PIMENT_EFFECT_DURATION;
            _pimentRemainingTime = _pimentTotalDuration;

            Debug.Log($"[FillerEffectManager] Piment effect: x2 multiplier for {_pimentTotalDuration}s.");
            OnPimentActivated?.Invoke(_pimentTotalDuration);
        }

        /// <summary>
        /// Returns the current Piment score multiplier (2.0 if active, 1.0 if not).
        /// </summary>
        public float GetCurrentMultiplier()
        {
            return _isPimentActive ? GameConstants.PIMENT_MULTIPLIER : 1f;
        }

        /// <summary>
        /// Activates the Eau effect: returns all filler positions within radius 2
        /// of the given center position. Ingredients are protected (not included).
        /// The caller should destroy tiles at the returned positions.
        /// </summary>
        /// <param name="grid">The kitchen grid data.</param>
        /// <param name="center">Center position of the Eau match.</param>
        /// <returns>List of filler positions within the effect radius.</returns>
        public static List<Vector2Int> GetEauAffectedPositions(GridData grid, Vector2Int center)
        {
            var positions = new List<Vector2Int>();
            int radius = GameConstants.EAU_EFFECT_RADIUS;

            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    int col = center.x + dx;
                    int row = center.y + dy;

                    if (!grid.IsValidPosition(col, row)) continue;

                    // Skip the center itself if it is already being destroyed by the match
                    // (still include it since the caller handles deduplication)

                    var matchable = grid.GetTile(col, row);
                    if (matchable == null) continue;

                    var tile = matchable as Tile;
                    if (tile == null) continue;

                    // Only affect fillers; ingredients are protected
                    if (TileTypeHelper.IsFiller(tile.Type))
                    {
                        positions.Add(new Vector2Int(col, row));
                    }
                }
            }

            return positions;
        }

        /// <summary>
        /// Called once per frame to update timed effects (Piment countdown).
        /// </summary>
        /// <param name="deltaTime">Time elapsed since last frame.</param>
        public void UpdateEffects(float deltaTime)
        {
            if (!_isPimentActive) return;

            _pimentRemainingTime -= deltaTime;
            OnPimentUpdated?.Invoke(_pimentRemainingTime, _pimentTotalDuration);

            if (_pimentRemainingTime <= 0f)
            {
                _isPimentActive = false;
                _pimentRemainingTime = 0f;
                Debug.Log("[FillerEffectManager] Piment effect expired.");
                OnPimentExpired?.Invoke();
            }
        }

        /// <summary>
        /// Computes horizontal compaction moves for the Ustensile "Aimant" effect.
        /// For each affected row, ingredients slide toward the center columns and fillers
        /// are pushed to the edges. Empty cells are ignored.
        /// </summary>
        /// <param name="grid">The kitchen grid data.</param>
        /// <param name="center">Center position of the Ustensile match.</param>
        /// <returns>List of (from, to) moves to execute. Tiles at 'from' move to 'to'.</returns>
        public static List<(Vector2Int from, Vector2Int to)> GetUstensileCompactionMoves(
            GridData grid, Vector2Int center)
        {
            var moves = new List<(Vector2Int from, Vector2Int to)>();
            int radius = GameConstants.USTENSILE_COMPACTION_RADIUS;
            int centerCol = grid.Cols / 2; // 6 cols → center between 2 and 3

            int rowMin = Mathf.Max(0, center.y - radius);
            int rowMax = Mathf.Min(grid.Rows - 1, center.y + radius);

            for (int row = rowMin; row <= rowMax; row++)
            {
                // Collect all non-empty tiles in this row
                var ingredients = new List<(int col, IMatchable tile)>();
                var fillers = new List<(int col, IMatchable tile)>();
                var empties = new List<int>();

                for (int col = 0; col < grid.Cols; col++)
                {
                    var cell = grid.GetCell(col, row);
                    if (cell == null) continue;

                    if (cell.IsEmpty)
                    {
                        empties.Add(col);
                        continue;
                    }

                    var tile = cell.CurrentTile as Tile;
                    if (tile == null) continue;

                    if (TileTypeHelper.IsIngredient(tile.Type) || TileTypeHelper.IsLegendary(tile.Type))
                        ingredients.Add((col, cell.CurrentTile));
                    else if (TileTypeHelper.IsFiller(tile.Type))
                        fillers.Add((col, cell.CurrentTile));
                    // Specials, obstacles stay in place — skip
                }

                // Nothing to compact if no ingredients or no fillers
                if (ingredients.Count == 0 || fillers.Count == 0) continue;

                // Build the new row layout: fillers on left edge, ingredients in center, fillers on right edge
                int totalOccupied = ingredients.Count + fillers.Count;
                // Center the ingredient block
                int ingredientStart = centerCol - (ingredients.Count / 2);
                // Clamp so it fits within the columns that are occupied
                ingredientStart = Mathf.Clamp(ingredientStart, 0, grid.Cols - ingredients.Count);

                // Assign new columns: ingredients get center slots, fillers fill the rest
                var newLayout = new IMatchable[grid.Cols]; // null = empty or special (untouched)
                var occupied = new bool[grid.Cols];

                // Mark columns occupied by specials/obstacles (they don't move)
                for (int col = 0; col < grid.Cols; col++)
                {
                    var cell = grid.GetCell(col, row);
                    if (cell == null) { occupied[col] = true; continue; }
                    if (cell.IsEmpty) continue;

                    var tile = cell.CurrentTile as Tile;
                    if (tile == null) continue;

                    if (!TileTypeHelper.IsIngredient(tile.Type)
                        && !TileTypeHelper.IsLegendary(tile.Type)
                        && !TileTypeHelper.IsFiller(tile.Type))
                    {
                        // Special or obstacle: stays in place
                        occupied[col] = true;
                        newLayout[col] = cell.CurrentTile;
                    }
                }

                // Also mark empty cells as occupied (don't fill them)
                foreach (int emptyCol in empties)
                    occupied[emptyCol] = true;

                // Place ingredients in center, skipping occupied slots
                int placedIngredients = 0;
                int tryCol = ingredientStart;
                // Find available slots from ingredientStart outward
                var ingredientSlots = new List<int>();
                // Expand from center to find free slots
                for (int col = ingredientStart; col < grid.Cols && placedIngredients < ingredients.Count; col++)
                {
                    if (!occupied[col])
                    {
                        ingredientSlots.Add(col);
                        occupied[col] = true;
                        placedIngredients++;
                    }
                }
                // If not enough room on the right, try left
                for (int col = ingredientStart - 1; col >= 0 && placedIngredients < ingredients.Count; col--)
                {
                    if (!occupied[col])
                    {
                        ingredientSlots.Insert(0, col);
                        occupied[col] = true;
                        placedIngredients++;
                    }
                }
                ingredientSlots.Sort();

                // Place fillers in remaining free slots (edges first: alternate left→right)
                var fillerSlots = new List<int>();
                int left = 0, right = grid.Cols - 1;
                int placedFillers = 0;
                while (placedFillers < fillers.Count)
                {
                    // Try left edge first
                    while (left < grid.Cols && occupied[left]) left++;
                    if (left < grid.Cols && placedFillers < fillers.Count)
                    {
                        fillerSlots.Add(left);
                        occupied[left] = true;
                        placedFillers++;
                        left++;
                    }

                    // Then right edge
                    while (right >= 0 && occupied[right]) right--;
                    if (right >= 0 && placedFillers < fillers.Count)
                    {
                        fillerSlots.Add(right);
                        occupied[right] = true;
                        placedFillers++;
                        right--;
                    }

                    // Safety: if we can't place any more, break
                    if (left >= grid.Cols && right < 0) break;
                }
                fillerSlots.Sort();

                // Build move list: ingredients
                for (int i = 0; i < ingredients.Count && i < ingredientSlots.Count; i++)
                {
                    int fromCol = ingredients[i].col;
                    int toCol = ingredientSlots[i];
                    if (fromCol != toCol)
                    {
                        moves.Add((new Vector2Int(fromCol, row), new Vector2Int(toCol, row)));
                    }
                }

                // Build move list: fillers
                for (int i = 0; i < fillers.Count && i < fillerSlots.Count; i++)
                {
                    int fromCol = fillers[i].col;
                    int toCol = fillerSlots[i];
                    if (fromCol != toCol)
                    {
                        moves.Add((new Vector2Int(fromCol, row), new Vector2Int(toCol, row)));
                    }
                }
            }

            return moves;
        }

        /// <summary>
        /// Determines the FillerEffectType for a given TileType.
        /// Returns FillerEffectType.None if the tile is not a filler.
        /// </summary>
        public static FillerEffectType GetEffectForTileType(TileType tileType)
        {
            return tileType switch
            {
                TileType.Charbon => FillerEffectType.Charbon,
                TileType.Maggi => FillerEffectType.Maggi,
                TileType.Eau => FillerEffectType.Eau,
                TileType.Ustensile => FillerEffectType.Ustensile,
                _ => FillerEffectType.None
            };
        }

        /// <summary>
        /// Returns the base score for a filler type from GameConstants.
        /// </summary>
        public static int GetFillerScore(FillerEffectType effectType)
        {
            return effectType switch
            {
                FillerEffectType.Charbon => GameConstants.SCORE_CHARBON,
                FillerEffectType.Maggi => GameConstants.SCORE_MAGGI,
                FillerEffectType.Piment => GameConstants.SCORE_PIMENT,
                FillerEffectType.Eau => GameConstants.SCORE_EAU,
                FillerEffectType.Ustensile => GameConstants.SCORE_USTENSILE,
                _ => 0
            };
        }

        /// <summary>
        /// Resets all active filler effects. Called on kitchen end.
        /// </summary>
        public void ResetAllEffects()
        {
            _isMaggiActive = false;
            _isPimentActive = false;
            _pimentRemainingTime = 0f;

            Debug.Log("[FillerEffectManager] All effects reset.");
        }
    }
}
