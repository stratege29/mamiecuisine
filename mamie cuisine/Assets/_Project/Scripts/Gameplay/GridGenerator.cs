using UnityEngine;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Generates random grid content with match prevention.
    /// Ensures no 3+ consecutive same-type tiles exist horizontally or vertically on initial fill.
    /// </summary>
    public static class GridGenerator
    {
        private const int MAX_RETRIES = 20;

        /// <summary>
        /// Fills all cells in the grid with random ingredient tiles.
        /// Prevents initial matches by checking horizontal and vertical neighbors.
        /// </summary>
        /// <param name="grid">The grid to fill.</param>
        /// <param name="numTileTypes">Number of ingredient types to use (1-7).</param>
        public static void FillGrid(GridData grid, int numTileTypes)
        {
            for (int c = 0; c < grid.Cols; c++)
            {
                for (int r = 0; r < grid.Rows; r++)
                {
                    var type = GetSafeType(grid, c, r, numTileTypes);
                    var tile = new Tile(type, new Vector2Int(c, r));
                    grid.SetTile(c, r, tile);
                }
            }
        }

        /// <summary>
        /// Fills the grid using specific ingredient types from the recipe.
        /// Used by the market phase to ensure the grid contains the correct recipe ingredients.
        /// </summary>
        public static void FillGrid(GridData grid, TileType[] ingredientTypes)
        {
            for (int c = 0; c < grid.Cols; c++)
            {
                for (int r = 0; r < grid.Rows; r++)
                {
                    var type = GetSafeType(grid, c, r, ingredientTypes);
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

        /// <summary>
        /// Creates a single random tile from specific ingredient types.
        /// Used by GravitySystem when recipe ingredients are specified.
        /// </summary>
        public static Tile CreateRandomTile(int col, int row, TileType[] ingredientTypes)
        {
            var type = ingredientTypes[Random.Range(0, ingredientTypes.Length)];
            return new Tile(type, new Vector2Int(col, row));
        }

        /// <summary>
        /// Returns a random ingredient type that does not create a 3-in-a-row
        /// match with already-placed tiles to the left or below.
        /// </summary>
        private static TileType GetSafeType(GridData grid, int col, int row, int numTileTypes)
        {
            for (int attempt = 0; attempt < MAX_RETRIES; attempt++)
            {
                var candidate = TileTypeHelper.GetRandomIngredient(numTileTypes);
                if (!WouldCreateMatch(grid, col, row, candidate))
                    return candidate;
            }

            // Fallback: find any type that doesn't match
            for (int i = 0; i < numTileTypes; i++)
            {
                var candidate = TileTypeHelper.GetIngredientByIndex(i);
                if (!WouldCreateMatch(grid, col, row, candidate))
                    return candidate;
            }

            // Last resort (should only happen with fewer than 3 tile types)
            return TileTypeHelper.GetRandomIngredient(numTileTypes);
        }

        /// <summary>
        /// Returns a random ingredient type from the given array that does not create
        /// a 3-in-a-row match with already-placed tiles.
        /// </summary>
        private static TileType GetSafeType(GridData grid, int col, int row, TileType[] ingredientTypes)
        {
            for (int attempt = 0; attempt < MAX_RETRIES; attempt++)
            {
                var candidate = ingredientTypes[Random.Range(0, ingredientTypes.Length)];
                if (!WouldCreateMatch(grid, col, row, candidate))
                    return candidate;
            }

            // Fallback: try each type explicitly
            for (int i = 0; i < ingredientTypes.Length; i++)
            {
                if (!WouldCreateMatch(grid, col, row, ingredientTypes[i]))
                    return ingredientTypes[i];
            }

            // Last resort
            return ingredientTypes[Random.Range(0, ingredientTypes.Length)];
        }

        /// <summary>
        /// Checks if placing a tile of the given type at (col, row) would create
        /// a horizontal or vertical run of 3+ same tiles.
        /// Only checks left and down since the grid is filled left-to-right, bottom-to-top.
        /// </summary>
        private static bool WouldCreateMatch(GridData grid, int col, int row, TileType type)
        {
            // Check horizontal: 2 tiles to the left
            if (col >= 2)
            {
                var tileLeft1 = grid.GetTile(col - 1, row) as Tile;
                var tileLeft2 = grid.GetTile(col - 2, row) as Tile;
                if (tileLeft1 != null && tileLeft2 != null
                    && tileLeft1.Type == type && tileLeft2.Type == type)
                    return true;
            }

            // Check vertical: 2 tiles below
            if (row >= 2)
            {
                var tileBelow1 = grid.GetTile(col, row - 1) as Tile;
                var tileBelow2 = grid.GetTile(col, row - 2) as Tile;
                if (tileBelow1 != null && tileBelow2 != null
                    && tileBelow1.Type == type && tileBelow2.Type == type)
                    return true;
            }

            return false;
        }
    }
}
