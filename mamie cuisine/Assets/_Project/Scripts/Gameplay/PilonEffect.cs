using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Pilon power-up: destroys a single tile chosen by the player.
    /// Active power-up with targeting (1 tile). 1 use per stage.
    /// Cost: 60 cauris. Works in both Market and Kitchen phases.
    /// The caller must handle gravity/cascades after activation.
    /// </summary>
    public class PilonEffect : IPowerUp
    {
        private int _remainingUses = GameConstants.PILON_USES;

        public PowerUpType PowerUpType => PowerUpType.Pilon;
        public string DisplayName => PowerUpTypeHelper.GetDisplayName(PowerUpType.Pilon);
        public bool IsPassive => false;
        public int RemainingUses => _remainingUses;
        public bool RequiresTargeting => true;
        public int TargetCount => 1;

        public void Apply(PowerUpContext context)
        {
            // Active power-up: no passive effect
        }

        public bool Activate(PowerUpContext context)
        {
            // Pilon requires targeting; use ActivateWithTargets instead
            return false;
        }

        /// <summary>
        /// Destroys the tile at the targeted position.
        /// Expects exactly 1 target position.
        /// </summary>
        public bool ActivateWithTargets(PowerUpContext context, Vector2Int[] targets)
        {
            if (_remainingUses <= 0)
            {
                Debug.Log("[PilonEffect] No remaining uses.");
                return false;
            }

            if (targets == null || targets.Length < 1)
            {
                Debug.LogWarning("[PilonEffect] No target position provided.");
                return false;
            }

            if (context.GridData == null)
            {
                Debug.LogWarning("[PilonEffect] GridData is null, cannot activate.");
                return false;
            }

            var pos = targets[0];
            if (!context.GridData.IsValidPosition(pos))
            {
                Debug.LogWarning($"[PilonEffect] Invalid position: {pos}");
                return false;
            }

            var tile = context.GridData.GetTile(pos.x, pos.y);
            if (tile == null)
            {
                Debug.LogWarning($"[PilonEffect] No tile at position: {pos}");
                return false;
            }

            // Clear the tile from grid data
            context.GridData.ClearTile(pos.x, pos.y);

            _remainingUses--;

            // Publish activation event for VFX/SFX
            GameEvents.Publish(new GameEvents.PowerUpActivatedEvent
            {
                PowerUpType = "Pilon",
                Position = pos,
                AffectedPositions = new Vector2Int[] { pos },
                IsMegaCombo = false
            });

            Debug.Log($"[PilonEffect] Destroyed tile at {pos}. Uses remaining: {_remainingUses}");
            return true;
        }

        public void OnStageEnd()
        {
            _remainingUses = 0;
        }
    }
}
