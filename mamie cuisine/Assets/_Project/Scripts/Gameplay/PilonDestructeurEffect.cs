using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Pilon Destructeur power-up: destroys a 3x3 zone around a player-selected tile.
    /// Market-only targeted effect. 1 use per stage.
    /// </summary>
    public class PilonDestructeurEffect : IPowerUp
    {
        private int _remainingUses = 1;

        // Pre-allocated buffer: 3x3 = 9 max affected tiles
        private readonly Vector2Int[] _affectedBuffer = new Vector2Int[9];

        public PowerUpType PowerUpType => PowerUpType.PilonDestructeur;
        public string DisplayName => PowerUpTypeHelper.GetDisplayName(PowerUpType.PilonDestructeur);
        public PowerUpRarity Rarity => PowerUpRarity.Rare;
        public int RemainingUses => _remainingUses;
        public bool RequiresTargeting => true;
        public int TargetCount => 1;
        public float Duration => 0f;
        public bool IsTimedEffect => false;
        public bool IsActive => false;

        public bool Activate(PowerUpContext context)
        {
            // Requires targeting, must use ActivateWithTargets
            Debug.Log("[PilonDestructeurEffect] Requires targeting. Use ActivateWithTargets.");
            return false;
        }

        public bool ActivateWithTargets(PowerUpContext context, Vector2Int[] targets)
        {
            if (_remainingUses <= 0)
            {
                Debug.Log("[PilonDestructeurEffect] No remaining uses.");
                return false;
            }

            if (context.GridData == null)
            {
                Debug.LogWarning("[PilonDestructeurEffect] GridData is null, cannot activate.");
                return false;
            }

            if (targets == null || targets.Length < 1)
            {
                Debug.LogWarning("[PilonDestructeurEffect] No target provided.");
                return false;
            }

            var grid = context.GridData;
            var center = targets[0];
            int radius = GameConstants.PILON_DESTRUCTEUR_RADIUS;
            int affectedCount = 0;

            // Iterate offsets [-radius..+radius] for 3x3 zone
            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    int col = center.x + dx;
                    int row = center.y + dy;

                    if (!grid.IsValidPosition(col, row)) continue;

                    var cell = grid.GetCell(col, row);
                    if (cell == null || cell.IsEmpty) continue;

                    // Kitchen invariant: only recipe matches may consume
                    // ingredients. The unfiltered 3x3 could delete the player's
                    // last recipe tile and push the board straight into the
                    // ingredient-purchase deadlock popup.
                    var tileData = cell.CurrentTile as Tile;
                    if (tileData != null && TileTypeHelper.IsIngredient(tileData.Type)) continue;

                    _affectedBuffer[affectedCount] = new Vector2Int(col, row);
                    affectedCount++;
                    grid.ClearTile(col, row);
                }
            }

            _remainingUses--;

            var affectedPositions = new Vector2Int[affectedCount];
            System.Array.Copy(_affectedBuffer, affectedPositions, affectedCount);

            GameEvents.Publish(new GameEvents.PowerUpActivatedEvent
            {
                PowerUpType = "PilonDestructeur",
                Position = center,
                AffectedPositions = affectedPositions,
                IsMegaCombo = false
            });

            Debug.Log($"[PilonDestructeurEffect] Destroyed {affectedCount} tiles in 3x3 zone at ({center.x},{center.y}).");
            return true;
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
