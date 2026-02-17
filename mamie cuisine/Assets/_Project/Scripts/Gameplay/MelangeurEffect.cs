using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Melangeur power-up: shuffles all tiles on the grid once.
    /// Active power-up with 1 use per stage.
    /// Cost: 40 cauris. Effect: randomizes tile positions using Fisher-Yates shuffle.
    ///
    /// Useful when no valid moves exist or to create new match opportunities.
    /// The visual refresh is handled by the caller (KitchenGameManager/MarketGameManager).
    /// </summary>
    public class MelangeurEffect : IPowerUp
    {
        private int _remainingUses = 1;

        public PowerUpType PowerUpType => PowerUpType.Melangeur;
        public string DisplayName => PowerUpTypeHelper.GetDisplayName(PowerUpType.Melangeur);
        public bool IsPassive => false;
        public int RemainingUses => _remainingUses;
        public bool RequiresTargeting => false;
        public int TargetCount => 0;

        /// <summary>
        /// No-op for active power-ups. Melangeur is player-triggered.
        /// </summary>
        public void Apply(PowerUpContext context)
        {
            // Active power-up: no passive effect
        }

        /// <summary>
        /// Shuffles all non-null tile types on the grid using Fisher-Yates algorithm.
        /// Only rearranges the TileType values in GridData; the caller must refresh
        /// the visual GridView after this call.
        /// </summary>
        public bool Activate(PowerUpContext context)
        {
            if (_remainingUses <= 0)
            {
                Debug.Log("[MelangeurEffect] No remaining uses.");
                return false;
            }

            if (context.GridData == null)
            {
                Debug.LogWarning("[MelangeurEffect] GridData is null, cannot activate.");
                return false;
            }

            var gridData = context.GridData;

            // Collect all non-null tile types and their positions
            var tileTypes = new List<TileType>();
            var positions = new List<Vector2Int>();

            for (int col = 0; col < gridData.Cols; col++)
            {
                for (int row = 0; row < gridData.Rows; row++)
                {
                    var tile = gridData.GetTile(col, row) as Tile;
                    if (tile != null && tile.Type != TileType.None)
                    {
                        tileTypes.Add(tile.Type);
                        positions.Add(new Vector2Int(col, row));
                    }
                }
            }

            if (tileTypes.Count <= 1)
            {
                Debug.Log("[MelangeurEffect] Not enough tiles to shuffle.");
                return false;
            }

            // Fisher-Yates shuffle on the tile types list
            for (int i = tileTypes.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                var temp = tileTypes[i];
                tileTypes[i] = tileTypes[j];
                tileTypes[j] = temp;
            }

            // Reassign shuffled types back to grid positions
            for (int i = 0; i < positions.Count; i++)
            {
                var pos = positions[i];
                var tile = gridData.GetTile(pos.x, pos.y) as Tile;
                if (tile != null)
                {
                    tile.SetType(tileTypes[i]);
                }
            }

            _remainingUses--;

            // Publish activation event
            GameEvents.Publish(new GameEvents.PowerUpActivatedEvent
            {
                PowerUpType = "Melangeur",
                Position = Vector2Int.zero,
                AffectedPositions = positions.ToArray(),
                IsMegaCombo = false
            });

            Debug.Log($"[MelangeurEffect] Shuffled {tileTypes.Count} tiles. Uses remaining: {_remainingUses}");
            return true;
        }

        public bool ActivateWithTargets(PowerUpContext context, Vector2Int[] targets)
        {
            return false;
        }

        public void OnStageEnd()
        {
            _remainingUses = 0;
        }
    }
}
