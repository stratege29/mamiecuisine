using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Main de Mamie power-up: swaps any two tiles on the grid, regardless of adjacency.
    /// Active power-up with targeting (2 tiles). 1 use per stage.
    /// Cost: 50 cauris. Works in both Market and Kitchen phases.
    /// No match validation is required - it's a free swap.
    /// The caller must handle cascades after activation.
    /// </summary>
    public class MainDeMamieEffect : IPowerUp
    {
        private int _remainingUses = GameConstants.MAIN_DE_MAMIE_USES;

        public PowerUpType PowerUpType => PowerUpType.MainDeMamie;
        public string DisplayName => PowerUpTypeHelper.GetDisplayName(PowerUpType.MainDeMamie);
        public bool IsPassive => false;
        public int RemainingUses => _remainingUses;
        public bool RequiresTargeting => true;
        public int TargetCount => 2;

        public void Apply(PowerUpContext context)
        {
            // Active power-up: no passive effect
        }

        public bool Activate(PowerUpContext context)
        {
            // Main de Mamie requires targeting; use ActivateWithTargets instead
            return false;
        }

        /// <summary>
        /// Swaps the two targeted tiles on the grid.
        /// Expects exactly 2 target positions. Both must contain valid tiles.
        /// </summary>
        public bool ActivateWithTargets(PowerUpContext context, Vector2Int[] targets)
        {
            if (_remainingUses <= 0)
            {
                Debug.Log("[MainDeMamieEffect] No remaining uses.");
                return false;
            }

            if (targets == null || targets.Length < 2)
            {
                Debug.LogWarning("[MainDeMamieEffect] Need 2 target positions.");
                return false;
            }

            if (context.GridData == null)
            {
                Debug.LogWarning("[MainDeMamieEffect] GridData is null, cannot activate.");
                return false;
            }

            var posA = targets[0];
            var posB = targets[1];

            if (!context.GridData.IsValidPosition(posA) || !context.GridData.IsValidPosition(posB))
            {
                Debug.LogWarning($"[MainDeMamieEffect] Invalid positions: {posA}, {posB}");
                return false;
            }

            if (posA == posB)
            {
                Debug.LogWarning("[MainDeMamieEffect] Cannot swap a tile with itself.");
                return false;
            }

            var tileA = context.GridData.GetTile(posA.x, posA.y);
            var tileB = context.GridData.GetTile(posB.x, posB.y);

            if (tileA == null || tileB == null)
            {
                Debug.LogWarning($"[MainDeMamieEffect] Missing tile at {posA} or {posB}");
                return false;
            }

            // Perform the free swap in grid data
            context.GridData.SwapTiles(posA, posB);

            _remainingUses--;

            // Publish activation event for VFX/SFX
            GameEvents.Publish(new GameEvents.PowerUpActivatedEvent
            {
                PowerUpType = "MainDeMamie",
                Position = posA,
                AffectedPositions = new Vector2Int[] { posA, posB },
                IsMegaCombo = false
            });

            Debug.Log($"[MainDeMamieEffect] Swapped tiles at {posA} <-> {posB}. Uses remaining: {_remainingUses}");
            return true;
        }

        public void OnStageEnd()
        {
            _remainingUses = 0;
        }
    }
}
