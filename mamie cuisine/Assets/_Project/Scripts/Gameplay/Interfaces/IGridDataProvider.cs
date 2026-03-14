using UnityEngine;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Provides read-only access to grid data for power-up effects.
    /// Enables testing power-ups without a full GridData instance.
    /// </summary>
    public interface IGridDataProvider
    {
        int Cols { get; }
        int Rows { get; }
        GridCell GetCell(Vector2Int pos);
        bool IsValidPosition(Vector2Int pos);
        void SwapTiles(Vector2Int a, Vector2Int b);
        TileType GetTile(int col, int row);
    }
}
