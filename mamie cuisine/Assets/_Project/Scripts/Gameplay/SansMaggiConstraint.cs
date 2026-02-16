using MamieCuisine.Data;
using MamieCuisine.Utils;
using UnityEngine;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// "Sans Maggi !" constraint.
    /// Places obstacle tiles at random positions on the kitchen grid.
    /// Obstacles block cells: they cannot be swiped or matched.
    /// They can be destroyed by adjacent Explosion or Tornade special tiles.
    ///
    /// Apply: Places obstacleCount obstacle tiles at random empty/filler positions.
    /// Validate: Always returns true (obstacles are passive blockers).
    /// </summary>
    public class SansMaggiConstraint : IMamieConstraint
    {
        private const int MAX_PLACEMENT_ATTEMPTS = 100;

        private int _obstaclesPlaced;

        public MamieConstraintType ConstraintType => MamieConstraintType.SansMaggi;

        public string DisplayName => "Sans Maggi !";

        public void Apply(MamieChallengeContext context)
        {
            if (context.GridData == null)
            {
                Debug.LogError("[SansMaggiConstraint] GridData is null, cannot place obstacles.");
                return;
            }

            int obstacleCount = context.ObstacleCount > 0
                ? context.ObstacleCount
                : GameConstants.MAMIE_SANS_MAGGI_OBSTACLES;

            _obstaclesPlaced = 0;
            int totalCells = context.GridData.Cols * context.GridData.Rows;

            // Safety: never fill more than 25% of the grid with obstacles
            int maxObstacles = totalCells / 4;
            obstacleCount = Mathf.Min(obstacleCount, maxObstacles);

            for (int i = 0; i < obstacleCount; i++)
            {
                if (TryPlaceObstacle(context.GridData))
                {
                    _obstaclesPlaced++;
                }
            }

            Debug.Log($"[SansMaggiConstraint] Placed {_obstaclesPlaced}/{obstacleCount} obstacles on {context.GridData.Cols}x{context.GridData.Rows} grid.");
        }

        public bool Validate(MamieChallengeContext context, float deltaTime)
        {
            // Obstacles are passive; they never cause a failure on their own
            return true;
        }

        public void OnChallengeEnd()
        {
            _obstaclesPlaced = 0;
        }

        /// <summary>
        /// Attempts to place a single obstacle tile at a random valid position.
        /// Avoids positions that already contain obstacles or are empty.
        /// Prefers filler positions over ingredient positions to avoid
        /// making the challenge unfairly hard by removing recipe ingredients.
        /// </summary>
        private bool TryPlaceObstacle(GridData grid)
        {
            for (int attempt = 0; attempt < MAX_PLACEMENT_ATTEMPTS; attempt++)
            {
                int col = Random.Range(0, grid.Cols);
                int row = Random.Range(0, grid.Rows);

                var existingTile = grid.GetTile(col, row) as Tile;
                if (existingTile == null) continue;

                // Skip if already an obstacle
                if (TileTypeHelper.IsObstacle(existingTile.Type)) continue;

                // Skip special tiles
                if (TileTypeHelper.IsSpecial(existingTile.Type)) continue;

                // Prefer fillers over ingredients: skip ingredients on early attempts
                // to try placing on filler cells first
                if (attempt < MAX_PLACEMENT_ATTEMPTS / 2 && TileTypeHelper.IsIngredient(existingTile.Type))
                    continue;

                // Place the obstacle
                var obstacleTile = new Tile(TileType.Obstacle, new Vector2Int(col, row));
                grid.SetTile(col, row, obstacleTile);
                return true;
            }

            Debug.LogWarning("[SansMaggiConstraint] Could not find a valid position for obstacle after max attempts.");
            return false;
        }
    }
}
