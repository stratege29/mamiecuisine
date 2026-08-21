using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Piment Atomique power-up: dual effect depending on stage.
    /// Market: destroys entire row + column at target (cross pattern). Requires targeting.
    /// Kitchen: transforms up to 5 random filler tiles into recipe ingredients. No targeting.
    /// Both stages. 1 use per stage.
    /// </summary>
    public class PimentAtomiqueEffect : IPowerUp
    {
        private int _remainingUses = 1;

        // Pre-allocated buffers: max cross = cols + rows - 1 (7+8-1=14), max fillers = 56
        // Sized on demand — the kitchen grid is configurable; a fixed 56-slot
        // buffer overran on larger grids (see LoucheDeMamieEffect).
        private Vector2Int[] _affectedBuffer = new Vector2Int[56];
        private Vector2Int[] _fillerBuffer = new Vector2Int[56];

        private void EnsureBufferCapacity(int cellCount)
        {
            if (_fillerBuffer.Length < cellCount)
            {
                _affectedBuffer = new Vector2Int[cellCount];
                _fillerBuffer = new Vector2Int[cellCount];
            }
        }

        public PowerUpType PowerUpType => PowerUpType.PimentAtomique;
        public string DisplayName => PowerUpTypeHelper.GetDisplayName(PowerUpType.PimentAtomique);
        public PowerUpRarity Rarity => PowerUpRarity.Rare;
        public int RemainingUses => _remainingUses;
        public bool RequiresTargeting => false;
        public int TargetCount => 0;
        public float Duration => 0f;
        public bool IsTimedEffect => false;
        public bool IsActive => false;

        /// <summary>
        /// Kitchen path: transforms random filler tiles into recipe ingredients.
        /// </summary>
        public bool Activate(PowerUpContext context)
        {
            if (_remainingUses <= 0)
            {
                Debug.Log("[PimentAtomiqueEffect] No remaining uses.");
                return false;
            }

            if (context.GridData == null)
            {
                Debug.LogWarning("[PimentAtomiqueEffect] GridData is null, cannot activate.");
                return false;
            }

            if (context.RecipeIngredients == null || context.RecipeIngredients.Length == 0)
            {
                Debug.LogWarning("[PimentAtomiqueEffect] RecipeIngredients is null/empty, cannot activate Kitchen effect.");
                return false;
            }

            var grid = context.GridData;
            EnsureBufferCapacity(grid.Cols * grid.Rows);
            int fillerCount = 0;

            // Collect all filler positions
            for (int col = 0; col < grid.Cols; col++)
            {
                for (int row = 0; row < grid.Rows; row++)
                {
                    var tile = grid.GetTile(col, row);
                    if (tile == null) continue;

                    var tileData = tile as Tile;
                    if (tileData == null) continue;

                    if (TileTypeHelper.IsFiller(tileData.Type))
                    {
                        _fillerBuffer[fillerCount] = new Vector2Int(col, row);
                        fillerCount++;
                    }
                }
            }

            int transformCount = Mathf.Min(GameConstants.PIMENT_FILLER_TRANSFORM_COUNT, fillerCount);
            if (transformCount == 0)
            {
                Debug.Log("[PimentAtomiqueEffect] No filler tiles found to transform.");
                _remainingUses--;
                return true;
            }

            // Fisher-Yates partial shuffle to pick random fillers
            for (int i = 0; i < transformCount; i++)
            {
                int j = Random.Range(i, fillerCount);
                var temp = _fillerBuffer[i];
                _fillerBuffer[i] = _fillerBuffer[j];
                _fillerBuffer[j] = temp;
            }

            var recipes = context.RecipeIngredients;
            var affectedPositions = new Vector2Int[transformCount];

            for (int i = 0; i < transformCount; i++)
            {
                var pos = _fillerBuffer[i];
                var tile = grid.GetTile(pos.x, pos.y) as Tile;
                if (tile != null)
                {
                    var newType = recipes[Random.Range(0, recipes.Length)];
                    tile.SetType(newType);
                }
                affectedPositions[i] = pos;
            }

            _remainingUses--;

            GameEvents.Publish(new GameEvents.PowerUpActivatedEvent
            {
                PowerUpType = "PimentAtomique",
                Position = Vector2Int.zero,
                AffectedPositions = affectedPositions,
                IsMegaCombo = false
            });

            Debug.Log($"[PimentAtomiqueEffect] Kitchen: transformed {transformCount} fillers into recipe ingredients.");
            return true;
        }

        /// <summary>
        /// Market path: destroys entire row + column at target (cross pattern).
        /// </summary>
        public bool ActivateWithTargets(PowerUpContext context, Vector2Int[] targets)
        {
            if (_remainingUses <= 0)
            {
                Debug.Log("[PimentAtomiqueEffect] No remaining uses.");
                return false;
            }

            if (context.GridData == null)
            {
                Debug.LogWarning("[PimentAtomiqueEffect] GridData is null, cannot activate.");
                return false;
            }

            if (targets == null || targets.Length < 1)
            {
                Debug.LogWarning("[PimentAtomiqueEffect] No target provided for Market effect.");
                return false;
            }

            var grid = context.GridData;
            var target = targets[0];
            int affectedCount = 0;

            // Destroy entire column at target.x
            for (int row = 0; row < grid.Rows; row++)
            {
                var cell = grid.GetCell(target.x, row);
                if (cell == null || cell.IsEmpty) continue;

                _affectedBuffer[affectedCount] = new Vector2Int(target.x, row);
                affectedCount++;
                grid.ClearTile(target.x, row);
            }

            // Destroy entire row at target.y (skip intersection, already cleared)
            for (int col = 0; col < grid.Cols; col++)
            {
                if (col == target.x) continue;

                var cell = grid.GetCell(col, target.y);
                if (cell == null || cell.IsEmpty) continue;

                _affectedBuffer[affectedCount] = new Vector2Int(col, target.y);
                affectedCount++;
                grid.ClearTile(col, target.y);
            }

            _remainingUses--;

            var affectedPositions = new Vector2Int[affectedCount];
            System.Array.Copy(_affectedBuffer, affectedPositions, affectedCount);

            GameEvents.Publish(new GameEvents.PowerUpActivatedEvent
            {
                PowerUpType = "PimentAtomique",
                Position = target,
                AffectedPositions = affectedPositions,
                IsMegaCombo = false
            });

            Debug.Log($"[PimentAtomiqueEffect] Market: destroyed {affectedCount} tiles in cross at ({target.x},{target.y}).");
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
