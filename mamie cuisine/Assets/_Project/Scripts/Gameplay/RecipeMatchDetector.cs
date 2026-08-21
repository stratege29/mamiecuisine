using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Core;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Represents a recipe match: 3 DIFFERENT recipe ingredients aligned in a line.
    /// Unlike classic match-3 (3 same tiles), kitchen recipe matches require all tiles
    /// to be different ingredient types that all belong to the current recipe.
    /// </summary>
    public class RecipeMatch
    {
        /// <summary>The 3 matched ingredient tiles.</summary>
        public List<IMatchable> Tiles { get; set; }

        /// <summary>Grid positions of the matched tiles.</summary>
        public Vector2Int[] Positions { get; set; }

        /// <summary>True if the match is horizontal.</summary>
        public bool IsHorizontal { get; set; }

        /// <summary>True if the match is vertical.</summary>
        public bool IsVertical { get; set; }

        /// <summary>True if this match resulted from a cascade (not player input).</summary>
        public bool FromCascade { get; set; }

        public RecipeMatch()
        {
            Tiles = new List<IMatchable>(3);
        }
    }

    /// <summary>
    /// Detects recipe matches and filler matches on the kitchen grid.
    ///
    /// Kitchen matching rules:
    /// - Recipe match: 3 DIFFERENT ingredient tiles in a horizontal or vertical line,
    ///   where all 3 belong to the recipe's required ingredients (any permutation).
    /// - Filler match: 3+ SAME filler tiles in a horizontal or vertical line (classic match-3).
    /// - 3 same ingredients in a row = NOT a match in kitchen.
    /// - Special tiles only destroy fillers; ingredients are protected.
    /// </summary>
    public static class RecipeMatchDetector
    {
        // Pre-allocated for hot-path scanning to avoid per-frame allocations
        private static readonly TileType[] _tripletBuffer = new TileType[3];
        private static readonly IMatchable[] _tileBuffer = new IMatchable[3];
        private static readonly Vector2Int[] _posBuffer = new Vector2Int[3];

        /// <summary>
        /// Finds all recipe matches on the grid. A recipe match is 3 consecutive tiles
        /// in a horizontal or vertical line where all 3 are different and all belong to
        /// the recipe's required ingredients.
        /// </summary>
        /// <param name="grid">The kitchen grid data.</param>
        /// <param name="recipeIngredients">The 3 TileTypes required by the current recipe.</param>
        /// <returns>List of all recipe matches found.</returns>
        // Positions already consumed by an accepted triplet during one
        // FindRecipeMatches scan. Each tile may produce at most ONE dish:
        // without this, a row "A B C A" emitted two overlapping triplets →
        // two dishes, double score and double fire boost for 4 tiles.
        private static readonly HashSet<Vector2Int> _consumedPositions = new HashSet<Vector2Int>();

        public static List<RecipeMatch> FindRecipeMatches(GridData grid, TileType[] recipeIngredients)
        {
            var matches = new List<RecipeMatch>();

            if (grid == null || recipeIngredients == null || recipeIngredients.Length < 3)
                return matches;

            _consumedPositions.Clear();

            // Scan horizontal triplets
            for (int row = 0; row < grid.Rows; row++)
            {
                for (int col = 0; col <= grid.Cols - 3; col++)
                {
                    if (TryGetRecipeTriplet(grid, col, row, 1, 0, recipeIngredients))
                    {
                        if (_consumedPositions.Contains(_posBuffer[0])
                            || _consumedPositions.Contains(_posBuffer[1])
                            || _consumedPositions.Contains(_posBuffer[2]))
                            continue;

                        var match = new RecipeMatch
                        {
                            IsHorizontal = true,
                            IsVertical = false,
                            Positions = new Vector2Int[]
                            {
                                _posBuffer[0], _posBuffer[1], _posBuffer[2]
                            }
                        };
                        match.Tiles.Add(_tileBuffer[0]);
                        match.Tiles.Add(_tileBuffer[1]);
                        match.Tiles.Add(_tileBuffer[2]);
                        matches.Add(match);

                        _consumedPositions.Add(_posBuffer[0]);
                        _consumedPositions.Add(_posBuffer[1]);
                        _consumedPositions.Add(_posBuffer[2]);
                    }
                }
            }

            // Scan vertical triplets
            for (int col = 0; col < grid.Cols; col++)
            {
                for (int row = 0; row <= grid.Rows - 3; row++)
                {
                    if (TryGetRecipeTriplet(grid, col, row, 0, 1, recipeIngredients))
                    {
                        if (_consumedPositions.Contains(_posBuffer[0])
                            || _consumedPositions.Contains(_posBuffer[1])
                            || _consumedPositions.Contains(_posBuffer[2]))
                            continue;

                        var match = new RecipeMatch
                        {
                            IsHorizontal = false,
                            IsVertical = true,
                            Positions = new Vector2Int[]
                            {
                                _posBuffer[0], _posBuffer[1], _posBuffer[2]
                            }
                        };
                        match.Tiles.Add(_tileBuffer[0]);
                        match.Tiles.Add(_tileBuffer[1]);
                        match.Tiles.Add(_tileBuffer[2]);
                        matches.Add(match);

                        _consumedPositions.Add(_posBuffer[0]);
                        _consumedPositions.Add(_posBuffer[1]);
                        _consumedPositions.Add(_posBuffer[2]);
                    }
                }
            }

            return matches;
        }

        /// <summary>
        /// Finds classic filler matches: 3+ same filler tiles in a horizontal or vertical line.
        /// Ingredients never match same-type in the kitchen. Only fillers use classic matching.
        /// </summary>
        /// <param name="grid">The kitchen grid data.</param>
        /// <returns>List of all filler matches found.</returns>
        public static List<Match> FindFillerMatches(GridData grid)
        {
            var matches = new List<Match>();

            if (grid == null) return matches;

            // Horizontal filler matches
            for (int row = 0; row < grid.Rows; row++)
            {
                int col = 0;
                while (col < grid.Cols)
                {
                    var tile = grid.GetTile(col, row);
                    if (tile == null || !tile.CanMatch())
                    {
                        col++;
                        continue;
                    }

                    // Only check fillers
                    var tileObj = tile as Tile;
                    if (tileObj == null || !TileTypeHelper.IsFiller(tileObj.Type))
                    {
                        col++;
                        continue;
                    }

                    string tileType = tile.TileType;
                    int runStart = col;
                    int runLength = 1;
                    col++;

                    while (col < grid.Cols)
                    {
                        var next = grid.GetTile(col, row);
                        if (next == null || !next.CanMatch() || next.TileType != tileType)
                            break;
                        runLength++;
                        col++;
                    }

                    if (runLength >= 3)
                    {
                        var match = new Match
                        {
                            IsHorizontal = true,
                            Type = runLength >= 5 ? MatchType.Match5
                                 : runLength == 4 ? MatchType.Match4
                                 : MatchType.Match3
                        };
                        for (int i = 0; i < runLength; i++)
                        {
                            var t = grid.GetTile(runStart + i, row);
                            if (t != null) match.Tiles.Add(t);
                        }
                        matches.Add(match);
                    }
                }
            }

            // Vertical filler matches
            for (int col = 0; col < grid.Cols; col++)
            {
                int row = 0;
                while (row < grid.Rows)
                {
                    var tile = grid.GetTile(col, row);
                    if (tile == null || !tile.CanMatch())
                    {
                        row++;
                        continue;
                    }

                    var tileObj = tile as Tile;
                    if (tileObj == null || !TileTypeHelper.IsFiller(tileObj.Type))
                    {
                        row++;
                        continue;
                    }

                    string tileType = tile.TileType;
                    int runStart = row;
                    int runLength = 1;
                    row++;

                    while (row < grid.Rows)
                    {
                        var next = grid.GetTile(col, row);
                        if (next == null || !next.CanMatch() || next.TileType != tileType)
                            break;
                        runLength++;
                        row++;
                    }

                    if (runLength >= 3)
                    {
                        var match = new Match
                        {
                            IsVertical = true,
                            Type = runLength >= 5 ? MatchType.Match5
                                 : runLength == 4 ? MatchType.Match4
                                 : MatchType.Match3
                        };
                        for (int i = 0; i < runLength; i++)
                        {
                            var t = grid.GetTile(col, runStart + i);
                            if (t != null) match.Tiles.Add(t);
                        }
                        matches.Add(match);
                    }
                }
            }

            return matches;
        }

        /// <summary>
        /// Checks if swapping tiles at posA and posB would create a recipe match or filler match.
        /// Performs a temporary swap, checks both positions, then reverts.
        /// </summary>
        /// <param name="grid">The kitchen grid data.</param>
        /// <param name="posA">First swap position.</param>
        /// <param name="posB">Second swap position.</param>
        /// <param name="recipeIngredients">The 3 TileTypes required by the current recipe.</param>
        /// <returns>True if the swap creates at least one valid kitchen match.</returns>
        public static bool WouldCreateKitchenMatch(GridData grid, Vector2Int posA, Vector2Int posB, TileType[] recipeIngredients)
        {
            if (grid == null) return false;

            // Temporarily swap
            grid.SwapTiles(posA, posB);

            bool recipeA = HasRecipeMatchAt(grid, posA, recipeIngredients);
            bool recipeB = HasRecipeMatchAt(grid, posB, recipeIngredients);
            bool fillerA = HasFillerMatchAt(grid, posA);
            bool fillerB = HasFillerMatchAt(grid, posB);
            bool found = recipeA || recipeB || fillerA || fillerB;

            // Swap back
            grid.SwapTiles(posA, posB);

            return found;
        }

        /// <summary>
        /// Checks if any valid move exists on the grid (for deadlock detection).
        /// Scans all adjacent pairs and checks if swapping them would create any match.
        /// </summary>
        /// <param name="grid">The kitchen grid data.</param>
        /// <param name="recipeIngredients">The 3 TileTypes required by the current recipe.</param>
        /// <returns>True if at least one valid swap exists.</returns>
        public static bool HasAnyValidMove(GridData grid, TileType[] recipeIngredients)
        {
            if (grid == null) return false;

            for (int col = 0; col < grid.Cols; col++)
            {
                for (int row = 0; row < grid.Rows; row++)
                {
                    var pos = new Vector2Int(col, row);

                    // Check swap right
                    if (col < grid.Cols - 1)
                    {
                        var right = new Vector2Int(col + 1, row);
                        if (IsSwappablePair(grid, pos, right)
                            && WouldCreateKitchenMatch(grid, pos, right, recipeIngredients))
                            return true;
                    }

                    // Check swap up
                    if (row < grid.Rows - 1)
                    {
                        var up = new Vector2Int(col, row + 1);
                        if (IsSwappablePair(grid, pos, up)
                            && WouldCreateKitchenMatch(grid, pos, up, recipeIngredients))
                            return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Mirrors GridController's swap validation: swaps involving empty cells
        /// or blockers (Obstacle, Caisse) are refused by the input layer, so
        /// deadlock detection must not count them as "valid moves" — it reported
        /// a playable board while the player had zero legal swaps (soft-lock on
        /// "Sans Maggi" challenges with obstacles).
        /// </summary>
        private static bool IsSwappablePair(GridData grid, Vector2Int a, Vector2Int b)
        {
            var tileA = grid.GetTile(a.x, a.y);
            var tileB = grid.GetTile(b.x, b.y);
            if (tileA == null || tileB == null) return false;

            var objA = tileA as Tile;
            var objB = tileB as Tile;
            if (objA != null && objA.IsBlocker) return false;
            if (objB != null && objB.IsBlocker) return false;
            return true;
        }

        /// <summary>
        /// Checks if a recipe match involves the tile at the given position.
        /// Examines all horizontal and vertical triplets that include this position.
        /// </summary>
        private static bool HasRecipeMatchAt(GridData grid, Vector2Int pos, TileType[] recipeIngredients)
        {
            // Check horizontal triplets including pos
            for (int offset = 0; offset < 3; offset++)
            {
                int startCol = pos.x - offset;
                if (startCol >= 0 && startCol + 2 < grid.Cols)
                {
                    if (TryGetRecipeTriplet(grid, startCol, pos.y, 1, 0, recipeIngredients))
                        return true;
                }
            }

            // Check vertical triplets including pos
            for (int offset = 0; offset < 3; offset++)
            {
                int startRow = pos.y - offset;
                if (startRow >= 0 && startRow + 2 < grid.Rows)
                {
                    if (TryGetRecipeTriplet(grid, pos.x, startRow, 0, 1, recipeIngredients))
                        return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Checks if a classic filler match (3+ same fillers) involves the tile at the given position.
        /// </summary>
        private static bool HasFillerMatchAt(GridData grid, Vector2Int pos)
        {
            var tile = grid.GetTile(pos.x, pos.y);
            if (tile == null || !tile.CanMatch()) return false;

            var tileObj = tile as Tile;
            if (tileObj == null || !TileTypeHelper.IsFiller(tileObj.Type)) return false;

            string tileType = tile.TileType;

            // Check horizontal run through this position
            int hCount = 1;
            int c = pos.x - 1;
            while (c >= 0)
            {
                var t = grid.GetTile(c, pos.y);
                if (t == null || !t.CanMatch() || t.TileType != tileType) break;
                hCount++;
                c--;
            }
            c = pos.x + 1;
            while (c < grid.Cols)
            {
                var t = grid.GetTile(c, pos.y);
                if (t == null || !t.CanMatch() || t.TileType != tileType) break;
                hCount++;
                c++;
            }
            if (hCount >= 3) return true;

            // Check vertical run through this position
            int vCount = 1;
            int r = pos.y - 1;
            while (r >= 0)
            {
                var t = grid.GetTile(pos.x, r);
                if (t == null || !t.CanMatch() || t.TileType != tileType) break;
                vCount++;
                r--;
            }
            r = pos.y + 1;
            while (r < grid.Rows)
            {
                var t = grid.GetTile(pos.x, r);
                if (t == null || !t.CanMatch() || t.TileType != tileType) break;
                vCount++;
                r++;
            }
            if (vCount >= 3) return true;

            return false;
        }

        /// <summary>
        /// Checks if 3 consecutive tiles starting at (startCol, startRow) stepping by (dCol, dRow)
        /// form a valid recipe triplet: all different, all ingredients, all in recipeIngredients.
        /// Populates shared buffers on success to avoid allocations.
        /// </summary>
        private static bool TryGetRecipeTriplet(GridData grid, int startCol, int startRow,
            int dCol, int dRow, TileType[] recipeIngredients)
        {
            for (int i = 0; i < 3; i++)
            {
                int col = startCol + i * dCol;
                int row = startRow + i * dRow;

                var matchable = grid.GetTile(col, row);
                if (matchable == null || !matchable.CanMatch()) return false;

                var tile = matchable as Tile;
                if (tile == null || !TileTypeHelper.IsIngredient(tile.Type)) return false;

                _tripletBuffer[i] = tile.Type;
                _tileBuffer[i] = matchable;
                _posBuffer[i] = new Vector2Int(col, row);
            }

            // All 3 must be different
            if (_tripletBuffer[0] == _tripletBuffer[1]
                || _tripletBuffer[0] == _tripletBuffer[2]
                || _tripletBuffer[1] == _tripletBuffer[2])
                return false;

            // All 3 must belong to recipeIngredients
            for (int i = 0; i < 3; i++)
            {
                if (!IsInRecipe(_tripletBuffer[i], recipeIngredients))
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Checks if any valid swap exists that creates a RECIPE match specifically.
        /// Unlike HasAnyValidMove which also counts filler matches, this only considers
        /// recipe matches (3 different recipe ingredients). Used to detect "recipe deadlocks"
        /// where filler matches exist but no progress toward dish production is possible.
        /// </summary>
        public static bool HasAnyRecipeMove(GridData grid, TileType[] recipeIngredients)
        {
            if (grid == null || recipeIngredients == null || recipeIngredients.Length < 3)
                return false;

            for (int col = 0; col < grid.Cols; col++)
            {
                for (int row = 0; row < grid.Rows; row++)
                {
                    var pos = new Vector2Int(col, row);

                    // Check swap right
                    if (col < grid.Cols - 1)
                    {
                        var right = new Vector2Int(col + 1, row);
                        if (IsSwappablePair(grid, pos, right)
                            && WouldCreateRecipeMatch(grid, pos, right, recipeIngredients))
                            return true;
                    }

                    // Check swap up
                    if (row < grid.Rows - 1)
                    {
                        var up = new Vector2Int(col, row + 1);
                        if (IsSwappablePair(grid, pos, up)
                            && WouldCreateRecipeMatch(grid, pos, up, recipeIngredients))
                            return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Checks if swapping tiles at posA and posB would create a recipe match only.
        /// Does not check filler matches.
        /// </summary>
        private static bool WouldCreateRecipeMatch(GridData grid, Vector2Int posA, Vector2Int posB, TileType[] recipeIngredients)
        {
            grid.SwapTiles(posA, posB);

            bool found = HasRecipeMatchAt(grid, posA, recipeIngredients)
                      || HasRecipeMatchAt(grid, posB, recipeIngredients);

            grid.SwapTiles(posA, posB);
            return found;
        }

        /// <summary>
        /// Counts how many tiles of each recipe ingredient type are currently on the grid.
        /// Returns a dictionary mapping each recipe ingredient to its count on the grid.
        /// Used to detect ingredient depletion and determine what needs purchasing.
        /// </summary>
        public static Dictionary<TileType, int> CountRecipeIngredientsOnGrid(GridData grid, TileType[] recipeIngredients)
        {
            var counts = new Dictionary<TileType, int>();
            if (grid == null || recipeIngredients == null) return counts;

            foreach (var type in recipeIngredients)
                counts[type] = 0;

            for (int col = 0; col < grid.Cols; col++)
            {
                for (int row = 0; row < grid.Rows; row++)
                {
                    var tile = grid.GetTile(col, row) as Tile;
                    if (tile == null) continue;

                    if (counts.ContainsKey(tile.Type))
                        counts[tile.Type]++;
                }
            }

            return counts;
        }

        /// <summary>
        /// Returns the list of recipe ingredient types that have 0 tiles on the grid.
        /// These are the types the player needs to purchase to continue.
        /// </summary>
        public static List<TileType> GetMissingRecipeTypes(GridData grid, TileType[] recipeIngredients)
        {
            var missing = new List<TileType>();
            var counts = CountRecipeIngredientsOnGrid(grid, recipeIngredients);

            foreach (var kvp in counts)
            {
                if (kvp.Value == 0)
                    missing.Add(kvp.Key);
            }

            return missing;
        }

        /// <summary>
        /// Checks if a tile type is one of the recipe's required ingredients.
        /// </summary>
        private static bool IsInRecipe(TileType type, TileType[] recipeIngredients)
        {
            for (int i = 0; i < recipeIngredients.Length; i++)
            {
                if (recipeIngredients[i] == type) return true;
            }
            return false;
        }
    }
}
