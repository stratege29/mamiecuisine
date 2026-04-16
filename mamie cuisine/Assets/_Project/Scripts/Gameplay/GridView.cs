using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Renders the grid by placing TileViews at world positions.
    /// Handles grid-to-world and world-to-grid coordinate conversion.
    /// Grid is centered at the transform's position.
    /// </summary>
    public class GridView : MonoBehaviour
    {
        [SerializeField] private float _cellSize = GameConstants.GRID_CELL_SIZE;
        [SerializeField] private float _cellSpacing = GameConstants.GRID_CELL_SPACING;

        private GridData _gridData;
        private TilePoolManager _poolManager;
        private SO_TileSpriteConfig _spriteConfig;
        private bool _isKitchenMode;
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

        public void SetSpriteConfig(SO_TileSpriteConfig config, bool isKitchen)
        {
            _spriteConfig = config;
            _isKitchenMode = isKitchen;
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
            if (_gridData == null)
            {
                Debug.LogError("[GridView] GridToWorldPosition called but _gridData is null! Was Initialize() called?");
                return transform.position;
            }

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
            if (_gridData == null)
            {
                // Silently return invalid position — grid may have been cleared after market/kitchen ended
                return new Vector2Int(-1, -1);
            }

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
                    if (cell == null || cell.IsEmpty) continue;

                    var tile = cell.CurrentTile as Tile;
                    if (tile == null) continue;

                    var view = _poolManager.GetTile();
                    Color color = GetColorForType(tile.Type);
                    view.Initialize(tile, color, _cellSize);
                    AssignSprite(view, tile.Type);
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

        /// <summary>
        /// Enumerates all active tile views. Used by tutorial/debug systems
        /// that need to inspect the current grid state.
        /// </summary>
        public System.Collections.Generic.IEnumerable<TileView> AllTileViews => _tileViews.Values;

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

        public void AssignSprite(TileView view, TileType type)
        {
            // Caisse placeholder: black square with "C"
            if (TileTypeHelper.IsCaisse(type))
            {
                view.SetSprite(GetCaisseSprite());
                view.SetColor(Color.white);
                float caisseSize = GetCaisseSprite().bounds.size.x;
                float caisseScale = (_cellSize * GameConstants.TILE_SPRITE_FILL_FACTOR) / caisseSize;
                view.SetScale(caisseScale);
                return;
            }

            if (_spriteConfig == null) return;

            string key = TileTypeHelper.GetSpriteKey(type, _isKitchenMode);
            if (key == null) return;

            Sprite sprite = _spriteConfig.GetSprite(key);
            if (sprite != null)
            {
                view.SetSprite(sprite);
                view.SetColor(Color.white);

                // Recalculate scale to fit the new sprite within the cell.
                // SetScale() updates TileView._baseScale so all juice methods
                // reference the correct scale for this sprite.
                float spriteSize = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
                float scale = (_cellSize * GameConstants.TILE_SPRITE_FILL_FACTOR) / spriteSize;
                view.SetScale(scale);
            }
            else
            {
                // Sprite missing: clear any old sprite and show fallback color.
                // Without this, tiles keep their previous sprite after a type change
                // (e.g. Louche shuffle), causing a data/view desync where the player
                // sees Tomate but the data says Aubergine.
                view.SetSprite(null);
                view.SetColor(TileTypeHelper.GetColorForType(type));
                view.SetScale((_cellSize * GameConstants.TILE_SPRITE_FILL_FACTOR) / 1f);
            }
        }

        private static Sprite _caisseSprite;

        /// <summary>
        /// Creates a black square sprite with a white "C" baked in.
        /// Cached statically so it's only created once.
        /// </summary>
        private static Sprite GetCaisseSprite()
        {
            if (_caisseSprite != null) return _caisseSprite;

            const int size = 64;
            var tex = new Texture2D(size, size);
            var pixels = new Color[size * size];

            // Fill black background
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = Color.black;

            // Draw a simple white "C" character (pixel art style)
            int left = 16, right = 48, top = 50, bottom = 14;
            int thickness = 6;
            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    bool draw = false;
                    // Top horizontal bar
                    if (x >= left && x <= right && y >= top - thickness && y < top) draw = true;
                    // Bottom horizontal bar
                    if (x >= left && x <= right && y >= bottom && y < bottom + thickness) draw = true;
                    // Left vertical bar
                    if (x >= left && x < left + thickness && y >= bottom && y <= top) draw = true;

                    if (draw) pixels[y * size + x] = Color.white;
                }
            }

            tex.SetPixels(pixels);
            tex.filterMode = FilterMode.Point;
            tex.Apply();

            _caisseSprite = Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
            _caisseSprite.name = "CaissePlaceholder";
            return _caisseSprite;
        }

        private static Color GetColorForType(TileType type)
        {
            return TileTypeHelper.GetColorForType(type);
        }
    }
}
