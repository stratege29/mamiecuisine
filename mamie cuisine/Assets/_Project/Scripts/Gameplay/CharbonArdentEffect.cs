using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Charbon Ardent power-up: destroys all Charbon filler tiles and boosts fire gauge by 15%.
    /// Kitchen-only instant effect. 1 use per stage.
    /// </summary>
    public class CharbonArdentEffect : IPowerUp
    {
        private int _remainingUses = 1;

        // Pre-allocated buffer: max grid is 7x8 = 56 tiles
        // Sized on demand — the kitchen grid is configurable; a fixed 56-slot
        // buffer overran on larger grids (see LoucheDeMamieEffect).
        private Vector2Int[] _affectedBuffer = new Vector2Int[56];

        private void EnsureBufferCapacity(int cellCount)
        {
            if (_affectedBuffer.Length < cellCount)
                _affectedBuffer = new Vector2Int[cellCount];
        }

        public PowerUpType PowerUpType => PowerUpType.CharbonArdent;
        public string DisplayName => PowerUpTypeHelper.GetDisplayName(PowerUpType.CharbonArdent);
        public PowerUpRarity Rarity => PowerUpRarity.Uncommon;
        public int RemainingUses => _remainingUses;
        public bool RequiresTargeting => false;
        public int TargetCount => 0;
        public float Duration => 0f;
        public bool IsTimedEffect => false;
        public bool IsActive => false;

        public bool Activate(PowerUpContext context)
        {
            if (_remainingUses <= 0)
            {
                Debug.Log("[CharbonArdentEffect] No remaining uses.");
                return false;
            }

            if (context.GridData == null)
            {
                Debug.LogWarning("[CharbonArdentEffect] GridData is null, cannot activate.");
                return false;
            }

            if (context.FireGauge == null)
            {
                Debug.LogWarning("[CharbonArdentEffect] FireGauge is null, cannot activate.");
                return false;
            }

            var grid = context.GridData;
            EnsureBufferCapacity(grid.Cols * grid.Rows);
            int affectedCount = 0;

            // Scan grid for all Charbon tiles
            for (int col = 0; col < grid.Cols; col++)
            {
                for (int row = 0; row < grid.Rows; row++)
                {
                    var tile = grid.GetTile(col, row);
                    if (tile == null) continue;

                    var tileData = tile as Tile;
                    if (tileData == null) continue;

                    if (tileData.Type == TileType.Charbon)
                    {
                        _affectedBuffer[affectedCount] = new Vector2Int(col, row);
                        affectedCount++;
                        grid.ClearTile(col, row);
                    }
                }
            }

            // Apply fire boost regardless of charbon count
            float boost = context.FireGauge.MaxValue * GameConstants.CHARBON_ARDENT_FIRE_BOOST_PERCENT;
            context.FireGauge.AddBoost(boost);

            _remainingUses--;

            // Build affected positions array for the event
            var affectedPositions = new Vector2Int[affectedCount];
            System.Array.Copy(_affectedBuffer, affectedPositions, affectedCount);

            GameEvents.Publish(new GameEvents.PowerUpActivatedEvent
            {
                PowerUpType = "CharbonArdent",
                Position = Vector2Int.zero,
                AffectedPositions = affectedPositions,
                IsMegaCombo = false
            });

            Debug.Log($"[CharbonArdentEffect] Cleared {affectedCount} Charbon tiles, boosted fire by {boost:F1}.");
            return true;
        }

        public bool ActivateWithTargets(PowerUpContext context, Vector2Int[] targets)
        {
            return false;
        }

        public void Update(float deltaTime)
        {
            // Instant effect, no update needed
        }

        public void Deactivate()
        {
            // Instant effect, no deactivation needed
        }

        public void OnStageEnd()
        {
            _remainingUses = 0;
        }
    }
}
