using System.Collections.Generic;
using UnityEngine;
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
        Ustensile    // Just points (5 pts)
    }

    /// <summary>
    /// Manages all filler effects in the kitchen phase.
    ///
    /// When fillers are matched (3+ same filler tiles in a row), their effect activates:
    ///   - Charbon: immediate fire gauge boost (+15) via FireGaugeManager.BoostFromCharbonMatch()
    ///   - Maggi: buffs the NEXT dish produced with x2 multiplier (consumed once)
    ///   - Piment: timed x2 score multiplier lasting 8 seconds
    ///   - Eau: immediate area clear of fillers within radius 2 (ingredients protected)
    ///   - Ustensile: awards 5 points, no special effect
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
        /// Determines the FillerEffectType for a given TileType.
        /// Returns FillerEffectType.None if the tile is not a filler.
        /// </summary>
        public static FillerEffectType GetEffectForTileType(TileType tileType)
        {
            return tileType switch
            {
                TileType.Charbon => FillerEffectType.Charbon,
                TileType.Maggi => FillerEffectType.Maggi,
                TileType.Piment => FillerEffectType.Piment,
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
