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

        /// <summary>
        /// Resets this Match for reuse from the pool. Avoids allocating a new Match object.
        /// </summary>
        public void Reset()
        {
            Type = MatchType.None;
            Tiles.Clear();
            SpecialTilePosition = Vector2Int.zero;
            IsHorizontal = false;
            IsVertical = false;
        }

        public int Count => Tiles.Count;
    }

    /// <summary>
    /// Detects all types of matches on the grid:
    /// - Horizontal/vertical matches of 3+ tiles (Match3, Match4, Match5)
    /// - L-shaped matches (MatchL)
    ///
    /// Sprint 19 Optimizations:
    /// - Dirty region tracking: only re-scans rows/columns affected by swaps or cascades
    /// - Result caching: cached match results are returned if grid is clean
    /// - Object pooling: Match objects and List&lt;Match&gt; are pooled to avoid GC
    /// - HasAnyValidMove caching: cached until grid changes
    /// - Early exit in HasAnyValidMove: returns as soon as any valid swap is found
    ///
    /// Used for both:
    /// 1. Validation before swap (does this swap create a match?)
    /// 2. Finding all existing matches after gravity/cascades
    /// </summary>
    public static class MatchDetector
    {
        // ──────────────────────────────────────────────
        // Object Pooling: avoids GC from new Match() each frame
        // ──────────────────────────────────────────────

        // Pool of reusable Match objects (max 64 should cover even pathological grids)
        private const int MATCH_POOL_CAPACITY = 64;
        private static readonly Stack<Match> _matchPool = new Stack<Match>(MATCH_POOL_CAPACITY);

        /// <summary>
        /// Gets a Match from the pool or creates a new one if empty.
        /// Always call ReturnMatch() when done to avoid leaking pool objects.
        /// </summary>
        private static Match RentMatch()
        {
            if (_matchPool.Count > 0)
            {
                var m = _matchPool.Pop();
                m.Reset();
                return m;
            }
            return new Match();
        }

        /// <summary>
        /// Returns a Match to the pool for reuse. Clears its tile list.
        /// </summary>
        private static void ReturnMatch(Match m)
        {
            if (m == null) return;
            m.Reset();
            if (_matchPool.Count < MATCH_POOL_CAPACITY)
                _matchPool.Push(m);
        }

        /// <summary>
        /// Returns all matches in a list to the pool, then clears the list.
        /// Call this when you are done processing a previous FindAllMatches result.
        /// </summary>
        public static void ReturnMatches(List<Match> matches)
        {
            if (matches == null) return;
            for (int i = 0; i < matches.Count; i++)
                ReturnMatch(matches[i]);
            matches.Clear();
        }

        // ──────────────────────────────────────────────
        // Dirty Region Tracking
        // ──────────────────────────────────────────────

        // Dirty rows and columns that need re-scanning.
        // When a swap or cascade affects a tile at (col, row), both that column
        // and row are marked dirty. On the next FindAllMatches call, only dirty
        // regions are scanned instead of the full grid.
        private static readonly HashSet<int> _dirtyRows = new HashSet<int>();
        private static readonly HashSet<int> _dirtyCols = new HashSet<int>();
        private static bool _fullScanRequired = true; // Start dirty so first call does full scan

        // Cached result from the last FindAllMatches call.
        // Returned directly if no dirty regions exist.
        private static readonly List<Match> _cachedMatches = new List<Match>(32);
        private static bool _cacheValid;

        // Cached result for HasAnyValidMove
        private static bool _cachedHasValidMove;
        private static bool _hasValidMoveCache;

        /// <summary>
        /// Marks a single tile position as dirty. Call after any tile change
        /// (swap, destroy, gravity drop, spawn) to ensure the next scan covers
        /// the affected row and column.
        /// </summary>
        public static void MarkDirty(int col, int row)
        {
            _dirtyCols.Add(col);
            _dirtyRows.Add(row);
            _cacheValid = false;
            _hasValidMoveCache = false;
        }

        /// <summary>
        /// Marks a position as dirty using a Vector2Int.
        /// </summary>
        public static void MarkDirty(Vector2Int pos)
        {
            MarkDirty(pos.x, pos.y);
        }

        /// <summary>
        /// Marks the entire grid as dirty. Call after a full shuffle or grid regeneration.
        /// </summary>
        public static void MarkAllDirty()
        {
            _fullScanRequired = true;
            _cacheValid = false;
            _hasValidMoveCache = false;
        }

        /// <summary>
        /// Clears all dirty flags. Called internally after a scan completes.
        /// </summary>
        private static void ClearDirtyFlags()
        {
            _dirtyRows.Clear();
            _dirtyCols.Clear();
            _fullScanRequired = false;
        }

        // ──────────────────────────────────────────────
        // Reusable scratch collections (avoid per-call allocations)
        // ──────────────────────────────────────────────

        // processedTiles is used in FindLineMatches to skip tiles already part of a match
        private static readonly HashSet<IMatchable> _processedHorizontal = new HashSet<IMatchable>();
        private static readonly HashSet<IMatchable> _processedVertical = new HashSet<IMatchable>();

        /// <summary>
        /// Finds all matches currently on the grid.
        /// Returns a list of Match objects, each containing the matched tiles.
        ///
        /// Performance: If the grid has not changed since the last call (no dirty
        /// regions), returns the cached result immediately (O(1)).
        /// Otherwise, only dirty rows/columns are re-scanned.
        ///
        /// IMPORTANT: The returned list is owned by MatchDetector. Do NOT cache
        /// the reference across frames or across coroutine yields — the next
        /// FindAllMatches call clears this list and returns Match objects to the
        /// pool, which would crash callers iterating a stale reference.
        /// If you need a long-lived snapshot use <see cref="CopyAllMatches"/>.
        /// </summary>
        public static List<Match> FindAllMatches(GridData grid)
        {
            // Fast path: return cached result if nothing changed
            if (_cacheValid && !_fullScanRequired && _dirtyRows.Count == 0 && _dirtyCols.Count == 0)
            {
                return _cachedMatches;
            }

            // Determine if we need a full scan or partial scan
            bool doFullScan = _fullScanRequired
                || (_dirtyRows.Count > grid.Rows / 2 && _dirtyCols.Count > grid.Cols / 2);

            // Return pooled matches from previous cached result before overwriting
            for (int i = 0; i < _cachedMatches.Count; i++)
                ReturnMatch(_cachedMatches[i]);
            _cachedMatches.Clear();

            if (doFullScan)
            {
                // Full grid scan (original behavior)
                FindLineMatchesFull(grid, _cachedMatches);
                FindLShapeMatchesFull(grid, _cachedMatches);
            }
            else
            {
                // Partial scan: only check dirty rows and columns.
                // This is the common case after a single swap (2 dirty rows + 2 dirty cols).
                FindLineMatchesPartial(grid, _cachedMatches);
                FindLShapeMatchesPartial(grid, _cachedMatches);
            }

            ClearDirtyFlags();
            _cacheValid = true;

            return _cachedMatches;
        }

        /// <summary>
        /// Snapshots the current matches into <paramref name="dest"/> so the caller can
        /// hold the result across yields/frames safely. The destination list is
        /// cleared then refilled with shallow copies of each pooled Match.
        ///
        /// Use this instead of caching the <see cref="FindAllMatches"/> return value.
        /// </summary>
        public static void CopyAllMatches(GridData grid, List<Match> dest)
        {
            if (dest == null) return;
            dest.Clear();
            var live = FindAllMatches(grid);
            for (int i = 0; i < live.Count; i++)
            {
                var src = live[i];
                var copy = new Match
                {
                    Type = src.Type,
                    SpecialTilePosition = src.SpecialTilePosition,
                    IsHorizontal = src.IsHorizontal,
                    IsVertical = src.IsVertical
                };
                copy.Tiles.AddRange(src.Tiles);
                dest.Add(copy);
            }
        }

        /// <summary>
        /// Checks if a swap between two positions would create at least one match.
        /// Used to validate player swaps before executing them.
        /// Does NOT dirty the cache (swap is temporary and reverted).
        /// </summary>
        public static bool WouldCreateMatch(GridData grid, Vector2Int posA, Vector2Int posB)
        {
            // Temporarily swap
            grid.SwapTiles(posA, posB);

            // Check for matches at both positions
            bool matchAtA = HasMatchAt(grid, posA);
            bool matchAtB = !matchAtA && HasMatchAt(grid, posB);
            bool hasMatch = matchAtA || matchAtB;

            // Swap back
            grid.SwapTiles(posA, posB);

            return hasMatch;
        }

        /// <summary>
        /// Checks if there is a match involving the tile at the given position.
        /// Optimized: checks horizontal first with early exit, then vertical.
        /// </summary>
        public static bool HasMatchAt(GridData grid, Vector2Int pos)
        {
            var tile = grid.GetTile(pos.x, pos.y);
            if (tile == null || !tile.CanMatch()) return false;

            string tileType = tile.TileType;

            // Check horizontal — early exit if match found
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

        // ──────────────────────────────────────────────
        // Full Scan (used on first call or after shuffle)
        // ──────────────────────────────────────────────

        /// <summary>
        /// Finds all horizontal and vertical line matches across the entire grid.
        /// </summary>
        private static void FindLineMatchesFull(GridData grid, List<Match> outMatches)
        {
            _processedHorizontal.Clear();
            _processedVertical.Clear();

            // Horizontal matches (scan each row left to right)
            for (int row = 0; row < grid.Rows; row++)
            {
                ScanRowForHorizontalMatches(grid, row, outMatches);
            }

            // Vertical matches (scan each column bottom to top)
            for (int col = 0; col < grid.Cols; col++)
            {
                ScanColForVerticalMatches(grid, col, outMatches);
            }

            _processedHorizontal.Clear();
            _processedVertical.Clear();
        }

        /// <summary>
        /// Finds all L-shaped matches across the entire grid.
        /// </summary>
        private static void FindLShapeMatchesFull(GridData grid, List<Match> outMatches)
        {
            for (int col = 0; col < grid.Cols; col++)
            {
                for (int row = 0; row < grid.Rows; row++)
                {
                    CheckLShapesAt(grid, col, row, outMatches);
                }
            }
        }

        // ──────────────────────────────────────────────
        // Partial Scan (only dirty rows/columns)
        // ──────────────────────────────────────────────

        /// <summary>
        /// Scans only the dirty rows (horizontal) and dirty columns (vertical)
        /// for line matches. After a swap at (c1,r1)↔(c2,r2), only rows r1,r2
        /// and columns c1,c2 need re-scanning — typically 2+2 = 4 scans instead
        /// of scanning all 56 cells on a 7x8 grid.
        /// </summary>
        private static void FindLineMatchesPartial(GridData grid, List<Match> outMatches)
        {
            _processedHorizontal.Clear();
            _processedVertical.Clear();

            // Scan dirty rows for horizontal matches
            foreach (int row in _dirtyRows)
            {
                if (row >= 0 && row < grid.Rows)
                    ScanRowForHorizontalMatches(grid, row, outMatches);
            }

            // Scan dirty columns for vertical matches
            foreach (int col in _dirtyCols)
            {
                if (col >= 0 && col < grid.Cols)
                    ScanColForVerticalMatches(grid, col, outMatches);
            }

            _processedHorizontal.Clear();
            _processedVertical.Clear();
        }

        /// <summary>
        /// Checks only dirty positions for L-shaped matches.
        /// An L-shape requires tiles in both row and column directions, so we
        /// check positions at the intersection of dirty rows and dirty columns,
        /// plus their neighbors (since an L-shape can extend beyond the corner).
        /// </summary>
        private static void FindLShapeMatchesPartial(GridData grid, List<Match> outMatches)
        {
            // For partial L-shape detection, we need to check all cells in dirty
            // rows AND all cells in dirty columns. An L-shape corner can be anywhere
            // along a dirty row or column.
            // Use a set to avoid checking the same cell twice.
            // Allocation note: this HashSet is stack-allocated per call; acceptable
            // because partial scans happen infrequently (only after swaps).
            var checkedCells = new HashSet<long>();

            foreach (int row in _dirtyRows)
            {
                if (row < 0 || row >= grid.Rows) continue;
                for (int col = 0; col < grid.Cols; col++)
                {
                    long key = ((long)col << 32) | (uint)row;
                    if (checkedCells.Add(key))
                        CheckLShapesAt(grid, col, row, outMatches);
                }
            }

            foreach (int col in _dirtyCols)
            {
                if (col < 0 || col >= grid.Cols) continue;
                for (int row = 0; row < grid.Rows; row++)
                {
                    long key = ((long)col << 32) | (uint)row;
                    if (checkedCells.Add(key))
                        CheckLShapesAt(grid, col, row, outMatches);
                }
            }
        }

        // ──────────────────────────────────────────────
        // Row/Column Scanning Helpers
        // ──────────────────────────────────────────────

        /// <summary>
        /// Scans a single row left-to-right for horizontal matches of 3+ tiles.
        /// Uses run-length encoding: counts consecutive same-type tiles and emits
        /// a Match when the run ends at 3+. No per-tile allocation.
        /// </summary>
        private static void ScanRowForHorizontalMatches(GridData grid, int row, List<Match> outMatches)
        {
            int col = 0;
            while (col < grid.Cols)
            {
                var tile = grid.GetTile(col, row);
                if (tile == null || !tile.CanMatch() || _processedHorizontal.Contains(tile))
                {
                    col++;
                    continue;
                }

                string tileType = tile.TileType;
                int runStart = col;
                int runLength = 1;
                col++;

                // Extend the run as long as consecutive tiles match
                while (col < grid.Cols)
                {
                    var next = grid.GetTile(col, row);
                    if (next == null || !next.CanMatch() || next.TileType != tileType
                        || _processedHorizontal.Contains(next))
                        break;
                    runLength++;
                    col++;
                }

                if (runLength >= 3)
                {
                    var match = RentMatch();
                    match.IsHorizontal = true;

                    for (int i = 0; i < runLength; i++)
                    {
                        var t = grid.GetTile(runStart + i, row);
                        if (t != null)
                        {
                            match.Tiles.Add(t);
                            _processedHorizontal.Add(t);
                        }
                    }

                    ClassifyMatch(match);
                    outMatches.Add(match);
                }
            }
        }

        /// <summary>
        /// Scans a single column bottom-to-top for vertical matches of 3+ tiles.
        /// Mirror of ScanRowForHorizontalMatches but in the vertical direction.
        /// </summary>
        private static void ScanColForVerticalMatches(GridData grid, int col, List<Match> outMatches)
        {
            int row = 0;
            while (row < grid.Rows)
            {
                var tile = grid.GetTile(col, row);
                if (tile == null || !tile.CanMatch() || _processedVertical.Contains(tile))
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
                    if (next == null || !next.CanMatch() || next.TileType != tileType
                        || _processedVertical.Contains(next))
                        break;
                    runLength++;
                    row++;
                }

                if (runLength >= 3)
                {
                    var match = RentMatch();
                    match.IsVertical = true;

                    for (int i = 0; i < runLength; i++)
                    {
                        var t = grid.GetTile(col, runStart + i);
                        if (t != null)
                        {
                            match.Tiles.Add(t);
                            _processedVertical.Add(t);
                        }
                    }

                    ClassifyMatch(match);
                    outMatches.Add(match);
                }
            }
        }

        /// <summary>
        /// Sets match Type and SpecialTilePosition based on tile count.
        /// Shared between horizontal and vertical match builders.
        /// </summary>
        private static void ClassifyMatch(Match match)
        {
            int count = match.Count;
            if (count >= 5)
            {
                match.Type = MatchType.Match5;
                match.SpecialTilePosition = GetCenterPosition(match.Tiles);
            }
            else if (count == 4)
            {
                match.Type = MatchType.Match4;
                match.SpecialTilePosition = GetCenterPosition(match.Tiles);
            }
            else
            {
                match.Type = MatchType.Match3;
            }
        }

        // ──────────────────────────────────────────────
        // L-Shape Detection
        // ──────────────────────────────────────────────

        /// <summary>
        /// Checks all 4 L-shape orientations at a single grid position.
        /// </summary>
        private static void CheckLShapesAt(GridData grid, int col, int row, List<Match> outMatches)
        {
            var tile = grid.GetTile(col, row);
            if (tile == null || !tile.CanMatch()) return;

            string tileType = tile.TileType;
            var pos = new Vector2Int(col, row);

            // Check all 4 L orientations (right+up, left+up, right+down, left+down)
            Match m;
            if (IsLShapeAt(grid, pos, tileType, Vector2Int.right, Vector2Int.up, out m))
                outMatches.Add(m);
            if (IsLShapeAt(grid, pos, tileType, Vector2Int.left, Vector2Int.up, out m))
                outMatches.Add(m);
            if (IsLShapeAt(grid, pos, tileType, Vector2Int.right, Vector2Int.down, out m))
                outMatches.Add(m);
            if (IsLShapeAt(grid, pos, tileType, Vector2Int.left, Vector2Int.down, out m))
                outMatches.Add(m);
        }

        /// <summary>
        /// Checks if an L-shape exists at the given position with the specified arms.
        /// Uses pooled Match objects.
        /// </summary>
        private static bool IsLShapeAt(GridData grid, Vector2Int cornerPos, string tileType,
            Vector2Int arm1Dir, Vector2Int arm2Dir, out Match match)
        {
            match = null;

            // Count tiles in arm1 direction (including corner)
            int arm1Count = 1 + CountInDirection(grid, cornerPos, arm1Dir, tileType);

            // Early exit: if arm1 is too short, skip arm2 entirely
            if (arm1Count < 3) return false;

            // Count tiles in arm2 direction (including corner)
            int arm2Count = 1 + CountInDirection(grid, cornerPos, arm2Dir, tileType);

            // L-match requires at least 3 tiles in each arm (including corner counted once per arm)
            if (arm2Count < 3) return false;

            // Create match with all tiles in both arms (from pool)
            match = RentMatch();
            match.Type = MatchType.MatchL;
            match.SpecialTilePosition = cornerPos;
            match.IsHorizontal = (arm1Dir.y == 0 || arm2Dir.y == 0);
            match.IsVertical = (arm1Dir.x == 0 || arm2Dir.x == 0);

            // Add corner tile
            var cornerTile = grid.GetTile(cornerPos.x, cornerPos.y);
            match.Tiles.Add(cornerTile);

            // Add arm1 tiles
            Vector2Int pos = cornerPos + arm1Dir;
            for (int i = 1; i < arm1Count; i++)
            {
                var t = grid.GetTile(pos.x, pos.y);
                if (t != null) match.Tiles.Add(t);
                pos += arm1Dir;
            }

            // Add arm2 tiles
            pos = cornerPos + arm2Dir;
            for (int i = 1; i < arm2Count; i++)
            {
                var t = grid.GetTile(pos.x, pos.y);
                if (t != null) match.Tiles.Add(t);
                pos += arm2Dir;
            }

            return true;
        }

        /// <summary>
        /// Counts how many consecutive matching tiles exist in the given direction.
        /// Does not include the starting tile itself.
        /// Inlined bounds check avoids an extra method call per step on hot path.
        /// </summary>
        private static int CountInDirection(GridData grid, Vector2Int start, Vector2Int direction, string tileType)
        {
            int count = 0;
            int px = start.x + direction.x;
            int py = start.y + direction.y;

            // Inline bounds check + tile comparison for tighter inner loop
            while (px >= 0 && px < grid.Cols && py >= 0 && py < grid.Rows)
            {
                var tile = grid.GetTile(px, py);
                if (tile == null || !tile.CanMatch() || tile.TileType != tileType)
                    break;

                count++;
                px += direction.x;
                py += direction.y;
            }

            return count;
        }

        // ──────────────────────────────────────────────
        // HasAnyValidMove — Deadlock Detection
        // ──────────────────────────────────────────────

        /// <summary>
        /// Checks if any valid swap exists on the grid (for deadlock detection).
        ///
        /// Optimizations vs. original:
        /// 1. Result caching: returns cached result if grid hasn't changed
        /// 2. Early exit: returns true as soon as first valid swap is found
        /// 3. Skips null/blocker/unswappable tiles without allocating Vector2Int
        /// 4. Only checks right and up neighbors (covers all unique adjacent pairs)
        /// </summary>
        public static bool HasAnyValidMove(GridData grid)
        {
            // Fast path: return cached result if grid is clean
            if (_hasValidMoveCache)
                return _cachedHasValidMove;

            bool result = HasAnyValidMoveUncached(grid);
            _cachedHasValidMove = result;
            _hasValidMoveCache = true;
            return result;
        }

        /// <summary>
        /// Uncached implementation of HasAnyValidMove. Iterates all adjacent pairs
        /// with early exit on first valid swap found.
        /// </summary>
        private static bool HasAnyValidMoveUncached(GridData grid)
        {
            int cols = grid.Cols;
            int rows = grid.Rows;

            for (int col = 0; col < cols; col++)
            {
                for (int row = 0; row < rows; row++)
                {
                    var tile = grid.GetTile(col, row);
                    if (tile == null || !tile.CanMatch()) continue;

                    // Check if tile is a blocker (caisse)
                    var tileObj = tile as Tile;
                    if (tileObj != null && tileObj.IsBlocker) continue;

                    // Avoid creating Vector2Int until we know the neighbor is valid.
                    // This saves ~50% of Vector2Int allocations on grids with many
                    // empty/blocker tiles.

                    // Check swap right
                    if (col + 1 < cols)
                    {
                        var rightTile = grid.GetTile(col + 1, row);
                        if (rightTile != null && rightTile.CanMatch())
                        {
                            var rightObj = rightTile as Tile;
                            if (rightObj == null || !rightObj.IsBlocker)
                            {
                                var pos = new Vector2Int(col, row);
                                var right = new Vector2Int(col + 1, row);
                                if (WouldCreateMatch(grid, pos, right)) return true;
                            }
                        }
                    }

                    // Check swap up
                    if (row + 1 < rows)
                    {
                        var upTile = grid.GetTile(col, row + 1);
                        if (upTile != null && upTile.CanMatch())
                        {
                            var upObj = upTile as Tile;
                            if (upObj == null || !upObj.IsBlocker)
                            {
                                var pos = new Vector2Int(col, row);
                                var up = new Vector2Int(col, row + 1);
                                if (WouldCreateMatch(grid, pos, up)) return true;
                            }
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
            for (int i = 0; i < tiles.Count; i++)
            {
                sumX += tiles[i].GridPosition.x;
                sumY += tiles[i].GridPosition.y;
            }

            return new Vector2Int(sumX / tiles.Count, sumY / tiles.Count);
        }
    }
}
