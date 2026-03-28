using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Core;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Match patterns that can be detected on the grid.
    /// </summary>
    public enum MatchType
    {
        None,
        Match3,  // 3 tiles in a row
        Match4,  // 4 tiles in a row → creates Élan
        Match5,  // 5+ tiles in a row → creates Tornade
        MatchL   // L-shape (3+3) → creates Explosion
    }

    /// <summary>
    /// Represents a single match found on the grid.
    /// Contains all tiles involved and metadata about the match type.
    /// </summary>
    public class Match
    {
        public MatchType Type { get; set; }
        public List<IMatchable> Tiles { get; set; }
        public Vector2Int SpecialTilePosition { get; set; } // Where to create special tile
        public bool IsHorizontal { get; set; } // For Élan orientation
        public bool IsVertical { get; set; }

        public Match()
        {
            Tiles = new List<IMatchable>();
            Type = MatchType.None;
            SpecialTilePosition = Vector2Int.zero;
        }

        public int Count => Tiles.Count;
    }

    /// <summary>
    /// Detects all types of matches on the grid:
    /// - Horizontal/vertical matches of 3+ tiles (Match3, Match4, Match5)
    /// - L-shaped matches (MatchL)
    ///
    /// Used for both:
    /// 1. Validation before swap (does this swap create a match?)
    /// 2. Finding all existing matches after gravity/cascades
    /// </summary>
    public static class MatchDetector
    {
        /// <summary>
        /// Finds all matches currently on the grid.
        /// Returns a list of Match objects, each containing the matched tiles.
        /// Tiles may appear in multiple overlapping matches.
        /// </summary>
        public static List<Match> FindAllMatches(GridData grid)
        {
            var allMatches = new List<Match>();

            // First, find all horizontal and vertical line matches
            var lineMatches = FindLineMatches(grid);
            allMatches.AddRange(lineMatches);

            // Then, find L-shaped matches
            var lMatches = FindLShapeMatches(grid);
            allMatches.AddRange(lMatches);

            return allMatches;
        }

        /// <summary>
        /// Checks if a swap between two positions would create at least one match.
        /// Used to validate player swaps before executing them.
        /// </summary>
        public static bool WouldCreateMatch(GridData grid, Vector2Int posA, Vector2Int posB)
        {
            // Temporarily swap
            grid.SwapTiles(posA, posB);

            // Check for matches at both positions
            bool hasMatch = HasMatchAt(grid, posA) || HasMatchAt(grid, posB);

            // Swap back
            grid.SwapTiles(posA, posB);

            return hasMatch;
        }

        /// <summary>
        /// Checks if there is a match involving the tile at the given position.
        /// </summary>
        public static bool HasMatchAt(GridData grid, Vector2Int pos)
        {
            var tile = grid.GetTile(pos.x, pos.y);
            if (tile == null || !tile.CanMatch()) return false;

            string tileType = tile.TileType;

            // Check horizontal
            int horizontalCount = 1;
            horizontalCount += CountInDirection(grid, pos, Vector2Int.left, tileType);
            horizontalCount += CountInDirection(grid, pos, Vector2Int.right, tileType);

            if (horizontalCount >= 3) return true;

            // Check vertical
            int verticalCount = 1;
            verticalCount += CountInDirection(grid, pos, Vector2Int.down, tileType);
            verticalCount += CountInDirection(grid, pos, Vector2Int.up, tileType);

            if (verticalCount >= 3) return true;

            return false;
        }

        /// <summary>
        /// Finds all horizontal and vertical line matches (3, 4, 5+ tiles).
        /// </summary>
        private static List<Match> FindLineMatches(GridData grid)
        {
            var matches = new List<Match>();
            var processedTiles = new HashSet<IMatchable>();

            // Horizontal matches (scan each row left to right)
            for (int row = 0; row < grid.Rows; row++)
            {
                for (int col = 0; col < grid.Cols; col++)
                {
                    var tile = grid.GetTile(col, row);
                    if (tile == null || !tile.CanMatch() || processedTiles.Contains(tile))
                        continue;

                    var horizontalMatch = FindHorizontalMatchAt(grid, new Vector2Int(col, row));
                    if (horizontalMatch != null && horizontalMatch.Count >= 3)
                    {
                        matches.Add(horizontalMatch);
                        foreach (var t in horizontalMatch.Tiles)
                            processedTiles.Add(t);
                    }
                }
            }

            // Vertical matches (scan each column bottom to top)
            processedTiles.Clear();
            for (int col = 0; col < grid.Cols; col++)
            {
                for (int row = 0; row < grid.Rows; row++)
                {
                    var tile = grid.GetTile(col, row);
                    if (tile == null || !tile.CanMatch() || processedTiles.Contains(tile))
                        continue;

                    var verticalMatch = FindVerticalMatchAt(grid, new Vector2Int(col, row));
                    if (verticalMatch != null && verticalMatch.Count >= 3)
                    {
                        matches.Add(verticalMatch);
                        foreach (var t in verticalMatch.Tiles)
                            processedTiles.Add(t);
                    }
                }
            }

            return matches;
        }

        /// <summary>
        /// Finds a horizontal match starting at the given position.
        /// Returns null if fewer than 3 tiles match.
        /// </summary>
        private static Match FindHorizontalMatchAt(GridData grid, Vector2Int startPos)
        {
            var tile = grid.GetTile(startPos.x, startPos.y);
            if (tile == null || !tile.CanMatch()) return null;

            string tileType = tile.TileType;
            var match = new Match { IsHorizontal = true };
            match.Tiles.Add(tile);

            // Scan right
            int col = startPos.x + 1;
            while (col < grid.Cols)
            {
                var nextTile = grid.GetTile(col, startPos.y);
                if (nextTile == null || !nextTile.CanMatch() || nextTile.TileType != tileType)
                    break;

                match.Tiles.Add(nextTile);
                col++;
            }

            if (match.Count < 3) return null;

            // Determine match type and special tile position
            if (match.Count >= 5)
            {
                match.Type = MatchType.Match5;
                match.SpecialTilePosition = GetCenterPosition(match.Tiles);
            }
            else if (match.Count == 4)
            {
                match.Type = MatchType.Match4;
                match.SpecialTilePosition = GetCenterPosition(match.Tiles);
            }
            else
            {
                match.Type = MatchType.Match3;
            }

            return match;
        }

        /// <summary>
        /// Finds a vertical match starting at the given position.
        /// Returns null if fewer than 3 tiles match.
        /// </summary>
        private static Match FindVerticalMatchAt(GridData grid, Vector2Int startPos)
        {
            var tile = grid.GetTile(startPos.x, startPos.y);
            if (tile == null || !tile.CanMatch()) return null;

            string tileType = tile.TileType;
            var match = new Match { IsVertical = true };
            match.Tiles.Add(tile);

            // Scan up
            int row = startPos.y + 1;
            while (row < grid.Rows)
            {
                var nextTile = grid.GetTile(startPos.x, row);
                if (nextTile == null || !nextTile.CanMatch() || nextTile.TileType != tileType)
                    break;

                match.Tiles.Add(nextTile);
                row++;
            }

            if (match.Count < 3) return null;

            // Determine match type and special tile position
            if (match.Count >= 5)
            {
                match.Type = MatchType.Match5;
                match.SpecialTilePosition = GetCenterPosition(match.Tiles);
            }
            else if (match.Count == 4)
            {
                match.Type = MatchType.Match4;
                match.SpecialTilePosition = GetCenterPosition(match.Tiles);
            }
            else
            {
                match.Type = MatchType.Match3;
            }

            return match;
        }

        /// <summary>
        /// Finds all L-shaped matches on the grid.
        /// An L-match is formed by:
        /// - 3+ horizontal tiles AND 3+ vertical tiles meeting at a corner
        /// Example:
        ///   X X X
        ///   X
        ///   X
        /// </summary>
        private static List<Match> FindLShapeMatches(GridData grid)
        {
            var lMatches = new List<Match>();

            for (int col = 0; col < grid.Cols; col++)
            {
                for (int row = 0; row < grid.Rows; row++)
                {
                    var tile = grid.GetTile(col, row);
                    if (tile == null || !tile.CanMatch()) continue;

                    string tileType = tile.TileType;
                    var pos = new Vector2Int(col, row);

                    // Check all 4 L orientations:
                    // 1. Bottom-left corner (right + up)
                    // 2. Bottom-right corner (left + up)
                    // 3. Top-left corner (right + down)
                    // 4. Top-right corner (left + down)

                    if (IsLShapeAt(grid, pos, tileType, Vector2Int.right, Vector2Int.up, out Match match1))
                        lMatches.Add(match1);

                    if (IsLShapeAt(grid, pos, tileType, Vector2Int.left, Vector2Int.up, out Match match2))
                        lMatches.Add(match2);

                    if (IsLShapeAt(grid, pos, tileType, Vector2Int.right, Vector2Int.down, out Match match3))
                        lMatches.Add(match3);

                    if (IsLShapeAt(grid, pos, tileType, Vector2Int.left, Vector2Int.down, out Match match4))
                        lMatches.Add(match4);
                }
            }

            return lMatches;
        }

        /// <summary>
        /// Checks if an L-shape exists at the given position with the specified arms.
        /// </summary>
        private static bool IsLShapeAt(GridData grid, Vector2Int cornerPos, string tileType,
            Vector2Int arm1Dir, Vector2Int arm2Dir, out Match match)
        {
            match = null;

            // Count tiles in arm1 direction (including corner)
            int arm1Count = 1 + CountInDirection(grid, cornerPos, arm1Dir, tileType);

            // Count tiles in arm2 direction (including corner)
            int arm2Count = 1 + CountInDirection(grid, cornerPos, arm2Dir, tileType);

            // L-match requires at least 3 tiles in each arm (including corner tile counted twice)
            if (arm1Count < 3 || arm2Count < 3) return false;

            // Create match with all tiles in both arms
            match = new Match
            {
                Type = MatchType.MatchL,
                SpecialTilePosition = cornerPos,
                IsHorizontal = (arm1Dir.y == 0 || arm2Dir.y == 0),
                IsVertical = (arm1Dir.x == 0 || arm2Dir.x == 0)
            };

            // Add corner tile
            var cornerTile = grid.GetTile(cornerPos.x, cornerPos.y);
            match.Tiles.Add(cornerTile);

            // Add arm1 tiles
            Vector2Int pos = cornerPos + arm1Dir;
            for (int i = 1; i < arm1Count; i++)
            {
                var tile = grid.GetTile(pos.x, pos.y);
                if (tile != null) match.Tiles.Add(tile);
                pos += arm1Dir;
            }

            // Add arm2 tiles
            pos = cornerPos + arm2Dir;
            for (int i = 1; i < arm2Count; i++)
            {
                var tile = grid.GetTile(pos.x, pos.y);
                if (tile != null) match.Tiles.Add(tile);
                pos += arm2Dir;
            }

            return true;
        }

        /// <summary>
        /// Counts how many consecutive matching tiles exist in the given direction.
        /// Does not include the starting tile itself.
        /// </summary>
        private static int CountInDirection(GridData grid, Vector2Int start, Vector2Int direction, string tileType)
        {
            int count = 0;
            Vector2Int pos = start + direction;

            while (grid.IsValidPosition(pos))
            {
                var tile = grid.GetTile(pos.x, pos.y);
                if (tile == null || !tile.CanMatch() || tile.TileType != tileType)
                    break;

                count++;
                pos += direction;
            }

            return count;
        }

        /// <summary>
        /// Checks if any valid swap exists on the grid (for deadlock detection).
        /// Iterates all adjacent pairs and checks WouldCreateMatch.
        /// </summary>
        public static bool HasAnyValidMove(GridData grid)
        {
            for (int col = 0; col < grid.Cols; col++)
            {
                for (int row = 0; row < grid.Rows; row++)
                {
                    var tile = grid.GetTile(col, row);
                    if (tile == null || !tile.CanMatch()) continue;

                    // Check if tile is a blocker (caisse)
                    var tileObj = tile as Tile;
                    if (tileObj != null && tileObj.IsBlocker) continue;

                    var pos = new Vector2Int(col, row);

                    // Check swap right
                    if (col + 1 < grid.Cols)
                    {
                        var right = new Vector2Int(col + 1, row);
                        var rightTile = grid.GetTile(right.x, right.y) as Tile;
                        if (rightTile != null && !rightTile.IsBlocker && rightTile.CanMatch())
                        {
                            if (WouldCreateMatch(grid, pos, right)) return true;
                        }
                    }

                    // Check swap up
                    if (row + 1 < grid.Rows)
                    {
                        var up = new Vector2Int(col, row + 1);
                        var upTile = grid.GetTile(up.x, up.y) as Tile;
                        if (upTile != null && !upTile.IsBlocker && upTile.CanMatch())
                        {
                            if (WouldCreateMatch(grid, pos, up)) return true;
                        }
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Returns the center position of a list of tiles (rounded down).
        /// Used to determine where to place special tiles on match 4/5/L.
        /// </summary>
        private static Vector2Int GetCenterPosition(List<IMatchable> tiles)
        {
            if (tiles == null || tiles.Count == 0)
                return Vector2Int.zero;

            int sumX = 0, sumY = 0;
            foreach (var tile in tiles)
            {
                sumX += tile.GridPosition.x;
                sumY += tile.GridPosition.y;
            }

            return new Vector2Int(sumX / tiles.Count, sumY / tiles.Count);
        }
    }
}
