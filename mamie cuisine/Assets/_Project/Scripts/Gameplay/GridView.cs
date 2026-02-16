using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;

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
        private SO_TileSpriteConfig _spriteConfig;
        private bool _isKitchenMode;
        private readonly Dictionary<Vector2Int, TileView> _tileViews = new();
        private Vector3 _originalPosition;
        private Coroutine _shakeCoroutine;

        public float CellSize => _cellSize;
        public float CellStep => _cellSize + _cellSpacing;
        public float TotalWidth => _gridData != null ? _gridData.Cols * CellStep - _cellSpacing : 0f;
        public float TotalHeight => _gridData != null ? _gridData.Rows * CellStep - _cellSpacing : 0f;

        private void Start()
        {
            _originalPosition = transform.position;
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.ScreenShakeEvent>(OnScreenShake);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.ScreenShakeEvent>(OnScreenShake);
            if (_shakeCoroutine != null)
            {
                StopCoroutine(_shakeCoroutine);
                transform.position = _originalPosition;
            }
        }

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
            if (_spriteConfig == null) return;

            string key = TileTypeHelper.GetSpriteKey(type, _isKitchenMode);
            if (key == null) return;

            Sprite sprite = _spriteConfig.GetSprite(key);
            if (sprite != null)
            {
                view.SetSprite(sprite);
                view.SetColor(Color.white);

                // Recalculate scale to fit the new sprite within the cell
                float spriteSize = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
                float scale = (_cellSize * 0.85f) / spriteSize;
                view.transform.localScale = Vector3.one * scale;
            }
        }

        private static Color GetColorForType(TileType type)
        {
            return TileTypeHelper.GetColorForType(type);
        }

        #region Screen Shake

        private void OnScreenShake(GameEvents.ScreenShakeEvent evt)
        {
            if (_shakeCoroutine != null)
                StopCoroutine(_shakeCoroutine);
            _shakeCoroutine = StartCoroutine(ShakeRoutine(evt.Intensity, evt.Duration));
        }

        private IEnumerator ShakeRoutine(float intensity, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float decay = 1f - (elapsed / duration);
                float x = Random.Range(-1f, 1f) * intensity * decay;
                float y = Random.Range(-1f, 1f) * intensity * decay;
                transform.position = _originalPosition + new Vector3(x, y, 0f);
                yield return null;
            }
            transform.position = _originalPosition;
            _shakeCoroutine = null;
        }

        #endregion
    }
}
