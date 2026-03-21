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
                    if (!grid.IsCellActive(c, r)) continue;
                    // Skip cells occupied by blockers (caisses)
                    var existing = grid.GetTile(c, r) as Tile;
                    if (existing != null && existing.IsBlocker) continue;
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
                    if (!grid.IsCellActive(c, r)) continue;
                    // Skip cells occupied by blockers (caisses)
                    var existing = grid.GetTile(c, r) as Tile;
                    if (existing != null && existing.IsBlocker) continue;
                    var type = GetSafeType(grid, c, r, ingredientTypes);
                    var tile = new Tile(type, new Vector2Int(c, r));
                    grid.SetTile(c, r, tile);
                }
            }
        }

        /// <summary>
        /// Fills the grid with a weighted mix of recipe and parasite ingredients.
        /// Recipe types get (1 - parasiteRatio) of the grid, parasites get parasiteRatio.
        /// Skips cells that already contain a blocker (Caisse).
        /// </summary>
        public static void FillGridWithParasites(GridData grid, TileType[] recipeTypes, TileType[] parasiteTypes, float parasiteRatio)
        {
            // Build combined pool: recipe types repeated more often than parasites
            // We use weighted random selection per tile
            for (int c = 0; c < grid.Cols; c++)
            {
                for (int r = 0; r < grid.Rows; r++)
                {
                    if (!grid.IsCellActive(c, r)) continue;
                    // Skip cells occupied by caisses
                    var existing = grid.GetTile(c, r) as Tile;
                    if (existing != null && existing.IsBlocker) continue;

                    TileType[] pool;
                    if (parasiteTypes != null && parasiteTypes.Length > 0 && Random.value < parasiteRatio)
                        pool = parasiteTypes;
                    else
                        pool = recipeTypes;

                    var type = GetSafeType(grid, c, r, pool);
                    var tile = new Tile(type, new Vector2Int(c, r));
                    grid.SetTile(c, r, tile);
                }
            }
        }

        /// <summary>
        /// Places caisse obstacles on the grid in aligned clusters (horizontal or vertical lines).
        /// Should be called BEFORE FillGrid/FillGridWithParasites on an empty grid.
        /// </summary>
        public static void PlaceCaisses(GridData grid, int count, int health)
        {
            if (count <= 0 || health <= 0) return;

            int placed = 0;
            int maxGroupAttempts = count * 10;
            int groupAttempts = 0;

            while (placed < count && groupAttempts < maxGroupAttempts)
            {
                groupAttempts++;

                int remaining = count - placed;
                // Each line: 2-4 caisses (capped by remaining)
                int lineLength = Mathf.Min(Random.Range(2, 5), remaining);

                // Choose horizontal or vertical
                bool horizontal = Random.value < 0.5f;

                // Pick a random start position (interior, 1-cell margin from edges)
                int startC, startR;
                if (horizontal)
                {
                    startC = Random.Range(1, grid.Cols - lineLength);
                    startR = Random.Range(1, grid.Rows - 1);
                }
                else
                {
                    startC = Random.Range(1, grid.Cols - 1);
                    startR = Random.Range(1, grid.Rows - lineLength);
                }

                // Check all positions in the line are free and not adjacent to existing caisses
                bool canPlace = true;
                for (int i = 0; i < lineLength; i++)
                {
                    int c = horizontal ? startC + i : startC;
                    int r = horizontal ? startR : startR + i;

                    if (c < 1 || c >= grid.Cols - 1 || r < 1 || r >= grid.Rows - 1)
                    { canPlace = false; break; }

                    var existing = grid.GetTile(c, r) as Tile;
                    if (existing != null && existing.Type != TileType.None)
                    { canPlace = false; break; }

                    if (HasAdjacentCaisseExcludingLine(grid, c, r, startC, startR, horizontal, lineLength))
                    { canPlace = false; break; }
                }

                if (!canPlace) continue;

                // Place the entire line
                for (int i = 0; i < lineLength; i++)
                {
                    int c = horizontal ? startC + i : startC;
                    int r = horizontal ? startR : startR + i;
                    var caisse = Tile.CreateCaisse(new Vector2Int(c, r), health);
                    grid.SetTile(c, r, caisse);
                    placed++;
                }
            }

            // Fallback: place remaining caisses individually if lines couldn't fit
            int fallbackAttempts = 0;
            while (placed < count && fallbackAttempts < count * 20)
            {
                fallbackAttempts++;
                int c = Random.Range(1, grid.Cols - 1);
                int r = Random.Range(1, grid.Rows - 1);

                var existing = grid.GetTile(c, r) as Tile;
                if (existing != null && existing.Type != TileType.None) continue;

                var caisse = Tile.CreateCaisse(new Vector2Int(c, r), health);
                grid.SetTile(c, r, caisse);
                placed++;
            }

            if (placed < count)
                Debug.LogWarning($"[GridGenerator] Only placed {placed}/{count} caisses (grid too small)");
        }

        /// <summary>
        /// Checks if a position has an adjacent caisse, excluding positions that belong
        /// to the line currently being placed.
        /// </summary>
        private static bool HasAdjacentCaisseExcludingLine(GridData grid, int col, int row,
            int lineStartC, int lineStartR, bool horizontal, int lineLength)
        {
            int[][] offsets = { new[] { 0, 1 }, new[] { 0, -1 }, new[] { 1, 0 }, new[] { -1, 0 } };
            foreach (var o in offsets)
            {
                int nc = col + o[0];
                int nr = row + o[1];
                if (nc < 0 || nc >= grid.Cols || nr < 0 || nr >= grid.Rows) continue;

                // Skip if this neighbor is part of the current line
                if (horizontal && nr == lineStartR && nc >= lineStartC && nc < lineStartC + lineLength) continue;
                if (!horizontal && nc == lineStartC && nr >= lineStartR && nr < lineStartR + lineLength) continue;

                var neighbor = grid.GetTile(nc, nr) as Tile;
                if (neighbor != null && neighbor.IsCaisse) return true;
            }
            return false;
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
