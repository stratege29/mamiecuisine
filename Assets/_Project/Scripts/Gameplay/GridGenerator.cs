using UnityEngine;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Generates random grid content. For the Sprint 2 prototype, no match-avoidance is needed.
    /// </summary>
    public static class GridGenerator
    {
        /// <summary>
        /// Fills all cells in the grid with random ingredient tiles.
        /// </summary>
        /// <param name="grid">The grid to fill.</param>
        /// <param name="numTileTypes">Number of ingredient types to use (1-7).</param>
        public static void FillGrid(GridData grid, int numTileTypes)
        {
            for (int c = 0; c < grid.Cols; c++)
            {
                for (int r = 0; r < grid.Rows; r++)
                {
                    var type = TileTypeHelper.GetRandomIngredient(numTileTypes);
                    var tile = new Tile(type, new Vector2Int(c, r));
                    grid.SetTile(c, r, tile);
                }
            }
        }

        /// <summary>
        /// Creates a single random tile at the given position.
        /// </summary>
        public static Tile CreateRandomTile(int col, int row, int numTileTypes)
        {
            var type = TileTypeHelper.GetRandomIngredient(numTileTypes);
            return new Tile(type, new Vector2Int(col, row));
        }
    }
}
