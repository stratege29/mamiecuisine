using UnityEngine;
using MamieCuisine.Core;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// 2D grid data structure. Holds a rectangular array of GridCell.
    /// Coordinate system: (0,0) = bottom-left, col = x, row = y.
    /// </summary>
    public class GridData
    {
        private readonly GridCell[,] _cells; // [col, row]
        private readonly bool[,] _activeMask; // true = active cell, false = inactive (outside container)

        public int Cols { get; }
        public int Rows { get; }
        public int TotalCells => Cols * Rows;

        public GridData(int cols, int rows)
        {
            Cols = cols;
            Rows = rows;
            _cells = new GridCell[cols, rows];
            _activeMask = new bool[cols, rows];

            for (int c = 0; c < cols; c++)
                for (int r = 0; r < rows; r++)
                {
                    _cells[c, r] = new GridCell(c, r);
                    _activeMask[c, r] = true;
                }
        }

        public bool IsValidPosition(int col, int row)
        {
            return col >= 0 && col < Cols && row >= 0 && row < Rows;
        }

        public bool IsValidPosition(Vector2Int pos)
        {
            return IsValidPosition(pos.x, pos.y);
        }

        public GridCell GetCell(int col, int row)
        {
            if (!IsValidPosition(col, row))
            {
                Debug.LogWarning($"[GridData] Invalid position ({col},{row}) on {Cols}x{Rows} grid.");
                return null;
            }
            if (!_activeMask[col, row]) return null;
            return _cells[col, row];
        }

        public void SetCellInactive(int col, int row)
        {
            if (IsValidPosition(col, row))
                _activeMask[col, row] = false;
        }

        public bool IsCellActive(int col, int row)
        {
            return IsValidPosition(col, row) && _activeMask[col, row];
        }

        public bool IsCellActive(Vector2Int pos)
        {
            return IsCellActive(pos.x, pos.y);
        }

        public GridCell GetCell(Vector2Int pos)
        {
            return GetCell(pos.x, pos.y);
        }

        public void SetTile(int col, int row, IMatchable tile)
        {
            var cell = GetCell(col, row);
            cell?.SetTile(tile);
        }

        public IMatchable GetTile(int col, int row)
        {
            var cell = GetCell(col, row);
            return cell?.CurrentTile;
        }

        public void ClearTile(int col, int row)
        {
            var cell = GetCell(col, row);
            cell?.ClearTile();
        }

        /// <summary>
        /// Swaps the tiles in two cells. Updates both cells and tile GridPositions.
        /// </summary>
        public void SwapTiles(Vector2Int posA, Vector2Int posB)
        {
            var cellA = GetCell(posA);
            var cellB = GetCell(posB);
            if (cellA == null || cellB == null) return;

            var tileA = cellA.CurrentTile;
            var tileB = cellB.CurrentTile;

            cellA.ClearTile();
            cellB.ClearTile();

            if (tileB != null) cellA.SetTile(tileB);
            if (tileA != null) cellB.SetTile(tileA);
        }

        /// <summary>
        /// Returns true if the two positions are orthogonally adjacent (1 step apart).
        /// </summary>
        public static bool AreAdjacent(Vector2Int a, Vector2Int b)
        {
            int dx = Mathf.Abs(a.x - b.x);
            int dy = Mathf.Abs(a.y - b.y);
            return (dx + dy) == 1;
        }

        /// <summary>
        /// Counts non-empty cells in the grid.
        /// </summary>
        public int CountNonEmptyCells()
        {
            int count = 0;
            for (int c = 0; c < Cols; c++)
                for (int r = 0; r < Rows; r++)
                    if (_activeMask[c, r] && !_cells[c, r].IsEmpty) count++;
            return count;
        }
    }
}
