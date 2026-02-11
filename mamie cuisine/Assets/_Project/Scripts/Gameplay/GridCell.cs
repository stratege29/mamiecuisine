using UnityEngine;
using MamieCuisine.Core;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// A single cell in the grid. Holds a reference to the tile occupying it.
    /// </summary>
    public class GridCell : IGridCell
    {
        public int Row { get; }
        public int Col { get; }
        public bool IsEmpty => CurrentTile == null;
        public IMatchable CurrentTile { get; private set; }

        public GridCell(int col, int row)
        {
            Col = col;
            Row = row;
        }

        public void SetTile(IMatchable tile)
        {
            CurrentTile = tile;
            if (tile != null)
                tile.GridPosition = new Vector2Int(Col, Row);
        }

        public void ClearTile()
        {
            CurrentTile = null;
        }
    }
}
