using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Louche de Mamie power-up: Fisher-Yates shuffles all non-empty tiles on the grid,
    /// guaranteeing at least LOUCHE_GUARANTEED_MATCHES matches. Reshuffles up to 10 times.
    /// Both stages. 1 use per stage.
    /// </summary>
    public class LoucheDeMamieEffect : IPowerUp
    {
        private int _remainingUses = 1;
        private const int MAX_SHUFFLE_ATTEMPTS = 10;

        // Pre-allocated buffers for shuffle (max grid 7x8 = 56)
        // Sized on demand: the kitchen grid is configurable (up to 12×14 = 168
        // cells), so a fixed 56-slot buffer threw IndexOutOfRangeException on
        // larger grids, killing the activation mid-mutation.
        private Vector2Int[] _positionBuffer = new Vector2Int[56];
        private TileType[] _typeBuffer = new TileType[56];

        private void EnsureBufferCapacity(int cellCount)
        {
            if (_positionBuffer.Length < cellCount)
            {
                _positionBuffer = new Vector2Int[cellCount];
                _typeBuffer = new TileType[cellCount];
            }
        }

        public PowerUpType PowerUpType => PowerUpType.LoucheDeMamie;
        public string DisplayName => PowerUpTypeHelper.GetDisplayName(PowerUpType.LoucheDeMamie);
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
                Debug.Log("[LoucheDeMamieEffect] No remaining uses.");
                return false;
            }

            if (context.GridData == null)
            {
                Debug.LogWarning("[LoucheDeMamieEffect] GridData is null, cannot activate.");
                return false;
            }

            var grid = context.GridData;
            bool success = false;

            for (int attempt = 0; attempt < MAX_SHUFFLE_ATTEMPTS; attempt++)
            {
                ShuffleTiles(grid);
                MatchDetector.MarkAllDirty(); // Shuffle invalidates all match caches

                // Kitchen uses recipe matches (3 different ingredients) + filler matches (3+ same fillers)
                // Market uses standard same-type matching
                int matchCount;
                if (context.CurrentStageType == "Kitchen")
                {
                    var recipeMatches = RecipeMatchDetector.FindRecipeMatches(grid, context.RecipeIngredients);
                    var fillerMatches = RecipeMatchDetector.FindFillerMatches(grid);
                    matchCount = recipeMatches.Count + fillerMatches.Count;
                }
                else
                {
                    matchCount = MatchDetector.FindAllMatches(grid).Count;
                }

                if (matchCount >= GameConstants.LOUCHE_GUARANTEED_MATCHES)
                {
                    success = true;
                    break;
                }
            }

            if (!success)
            {
                Debug.LogWarning($"[LoucheDeMamieEffect] Could not guarantee {GameConstants.LOUCHE_GUARANTEED_MATCHES} matches after {MAX_SHUFFLE_ATTEMPTS} attempts.");
            }

            _remainingUses--;

            GameEvents.Publish(new GameEvents.PowerUpActivatedEvent
            {
                PowerUpType = "LoucheDeMamie",
                Position = Vector2Int.zero,
                AffectedPositions = System.Array.Empty<Vector2Int>(),
                IsMegaCombo = false
            });

            Debug.Log("[LoucheDeMamieEffect] Grid shuffled.");
            return true;
        }

        /// <summary>
        /// Fisher-Yates shuffle of all non-empty tile types on the grid.
        /// Collects positions and types into pre-allocated buffers, shuffles types, reassigns.
        /// </summary>
        private void ShuffleTiles(GridData grid)
        {
            EnsureBufferCapacity(grid.Cols * grid.Rows);
            int count = 0;

            // Collect only matchable tile positions and types.
            // Blockers (Caisses, Obstacles) and SpecialTiles must stay in place —
            // shuffling them scatters immovable tiles across the grid, breaking
            // match detection and leaving Caisses with invalid health.
            for (int col = 0; col < grid.Cols; col++)
            {
                for (int row = 0; row < grid.Rows; row++)
                {
                    var tile = grid.GetTile(col, row);
                    if (tile == null) continue;

                    var tileData = tile as Tile;
                    if (tileData == null) continue;

                    // Skip blockers (Caisse, Obstacle) and special tiles
                    if (tileData.IsBlocker) continue;
                    if (TileTypeHelper.IsSpecial(tileData.Type)) continue;

                    _positionBuffer[count] = new Vector2Int(col, row);
                    _typeBuffer[count] = tileData.Type;
                    count++;
                }
            }

            if (count <= 1) return;

            // Fisher-Yates shuffle on the type buffer
            for (int i = count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                var temp = _typeBuffer[i];
                _typeBuffer[i] = _typeBuffer[j];
                _typeBuffer[j] = temp;
            }

            // Reassign shuffled types back to tiles
            for (int i = 0; i < count; i++)
            {
                var pos = _positionBuffer[i];
                var tile = grid.GetTile(pos.x, pos.y) as Tile;
                if (tile != null)
                {
                    tile.SetType(_typeBuffer[i]);
                }
            }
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
