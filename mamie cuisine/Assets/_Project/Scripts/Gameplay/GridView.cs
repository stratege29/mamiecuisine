using System.Collections.Generic;
using UnityEngine;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Renders the grid by placing TileViews at world positions.
    /// Handles grid-to-world and world-to-grid coordinate conversion.
    /// Grid is centered at the transform's position.
    /// </summary>
    public class GridView : MonoBehaviour
    {
        [SerializeField] private float _cellSize = 0.8f;
        [SerializeField] private float _cellSpacing = 0.05f;

        private GridData _gridData;
        private TilePoolManager _poolManager;
        private readonly Dictionary<Vector2Int, TileView> _tileViews = new();

        public float CellSize => _cellSize;
        public float CellStep => _cellSize + _cellSpacing;
        public float TotalWidth => _gridData != null ? _gridData.Cols * CellStep - _cellSpacing : 0f;
        public float TotalHeight => _gridData != null ? _gridData.Rows * CellStep - _cellSpacing : 0f;

        public void Initialize(GridData gridData, TilePoolManager poolManager)
        {
            _gridData = gridData;
            _poolManager = poolManager;
        }

        public void SetCellSize(float cellSize, float spacing)
        {
            _cellSize = cellSize;
            _cellSpacing = spacing;
        }

        #region Coordinate Conversion

        /// <summary>
        /// Converts a grid position (col, row) to a world position, centered on the grid origin.
        /// </summary>
        public Vector3 GridToWorldPosition(int col, int row)
        {
            float step = CellStep;
            float offsetX = ((_gridData.Cols - 1) * step) / 2f;
            float offsetY = ((_gridData.Rows - 1) * step) / 2f;

            float x = col * step - offsetX;
            float y = row * step - offsetY;

            return transform.position + new Vector3(x, y, 0f);
        }

        public Vector3 GridToWorldPosition(Vector2Int pos)
        {
            return GridToWorldPosition(pos.x, pos.y);
        }

        /// <summary>
        /// Converts a world position to the nearest grid position.
        /// </summary>
        public Vector2Int WorldToGridPosition(Vector3 worldPos)
        {
            float step = CellStep;
            float offsetX = ((_gridData.Cols - 1) * step) / 2f;
            float offsetY = ((_gridData.Rows - 1) * step) / 2f;

            Vector3 local = worldPos - transform.position;
            int col = Mathf.RoundToInt((local.x + offsetX) / step);
            int row = Mathf.RoundToInt((local.y + offsetY) / step);

            return new Vector2Int(col, row);
        }

        #endregion

        #region Rendering

        /// <summary>
        /// Creates TileViews for all non-empty cells and positions them.
        /// </summary>
        public void RenderGrid()
        {
            ClearGrid();

            for (int c = 0; c < _gridData.Cols; c++)
            {
                for (int r = 0; r < _gridData.Rows; r++)
                {
                    var cell = _gridData.GetCell(c, r);
                    if (cell.IsEmpty) continue;

                    var tile = cell.CurrentTile as Tile;
                    if (tile == null) continue;

                    var view = _poolManager.GetTile();
                    Color color = GetColorForType(tile.Type);
                    view.Initialize(tile, color, _cellSize);
                    view.SetWorldPosition(GridToWorldPosition(c, r));
                    view.gameObject.name = $"Tile_{tile.Type}_{c}_{r}";

                    _tileViews[new Vector2Int(c, r)] = view;
                }
            }
        }

        /// <summary>
        /// Releases all active TileViews back to the pool.
        /// </summary>
        public void ClearGrid()
        {
            foreach (var kvp in _tileViews)
            {
                if (kvp.Value != null)
                    _poolManager.ReleaseTile(kvp.Value);
            }
            _tileViews.Clear();
        }

        #endregion

        #region View Access

        public TileView GetTileViewAt(Vector2Int gridPos)
        {
            _tileViews.TryGetValue(gridPos, out var view);
            return view;
        }

        public void SetTileViewAt(Vector2Int gridPos, TileView view)
        {
            _tileViews[gridPos] = view;
        }

        public void RemoveTileViewAt(Vector2Int gridPos)
        {
            _tileViews.Remove(gridPos);
        }

        /// <summary>
        /// Updates a TileView's world position to match its current grid position.
        /// </summary>
        public void UpdateTileViewPosition(Vector2Int gridPos)
        {
            if (_tileViews.TryGetValue(gridPos, out var view))
                view.SetWorldPosition(GridToWorldPosition(gridPos));
        }

        #endregion

        private static Color GetColorForType(TileType type)
        {
            return TileTypeHelper.GetColorForType(type);
        }
    }
}
