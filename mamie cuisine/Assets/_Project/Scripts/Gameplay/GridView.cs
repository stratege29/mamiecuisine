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
            // Safety net: silently overwriting a mapping dropped the previous
            // TileView from the dictionary while it was still active and owned
            // by the pool — a permanently visible ghost sprite plus eventual
            // pool exhaustion. Release the orphan instead, and say so.
            // (view == null means the caller manages the release themselves —
            // just clear the mapping.)
            if (view != null
                && _tileViews.TryGetValue(gridPos, out var existing)
                && existing != null && !ReferenceEquals(existing, view))
            {
                Debug.LogWarning($"[GridView] SetTileViewAt({gridPos}) overwrote an existing view '{existing.name}'. Releasing it to the pool.");
                if (_poolManager != null)
                    _poolManager.ReleaseTile(existing);
            }

            if (view == null)
            {
                _tileViews.Remove(gridPos);
                return;
            }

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
            // Caisse: wooden crate sprite from Resources
            if (TileTypeHelper.IsCaisse(type))
            {
                var caisseSprite = GetCaisseSprite();
                if (caisseSprite != null)
                {
                    view.SetSprite(caisseSprite);
                    view.SetColor(Color.white);
                    float caisseSize = Mathf.Max(caisseSprite.bounds.size.x, caisseSprite.bounds.size.y);
                    if (caisseSize > 0f)
                    {
                        float caisseScale = (_cellSize * GameConstants.TILE_SPRITE_FILL_FACTOR) / caisseSize;
                        view.SetScale(caisseScale);
                    }
                }
                else
                {
                    // Sprite load + fallback both failed (e.g. OOM on budget Android).
                    // Don't crash — fall back to the colored-square rendering path.
                    view.SetSprite(null);
                    view.SetColor(TileTypeHelper.GetColorForType(type));
                    view.SetScale((_cellSize * GameConstants.TILE_SPRITE_FILL_FACTOR) / 1f);
                }
                ApplyBackgroundColor(view, type);
                return;
            }

            if (_spriteConfig == null)
            {
                ApplyBackgroundColor(view, type);
                return;
            }

            string key = TileTypeHelper.GetSpriteKey(type, _isKitchenMode);
            if (key == null)
            {
                ApplyBackgroundColor(view, type);
                return;
            }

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

            ApplyBackgroundColor(view, type);
        }

        private static Sprite _caisseSprite;

        /// <summary>
        /// Loads the wooden crate sprite from the Sprites folder.
        /// Falls back to a simple brown square if not found.
        /// </summary>
        private static Sprite GetCaisseSprite()
        {
            if (_caisseSprite != null) return _caisseSprite;

            // Try loading the art asset
            _caisseSprite = Resources.Load<Sprite>("MarketTheme/Caisse_Wood");
            if (_caisseSprite != null) return _caisseSprite;

            // Fallback: simple brown square.
            // Wrap in try/catch — Texture2D/Sprite.Create can throw on OOM on
            // budget Android devices; callers must tolerate a null return.
            try
            {
                const int size = 64;
                var tex = new Texture2D(size, size);
                var pixels = new Color[size * size];
                var brown = new Color(0.45f, 0.30f, 0.15f, 1f);
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = brown;
                tex.SetPixels(pixels);
                tex.Apply();
                _caisseSprite = Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
                _caisseSprite.name = "CaisseFallback";
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[GridView] Failed to allocate Caisse fallback sprite: {e.Message}");
                _caisseSprite = null;
            }
            return _caisseSprite;
        }

        // Background colors per tile category
        // Ingredients keep the default warm cream from TileView.EnsureBackground()
        private static readonly Color FillerBgColor = new Color(0.72f, 0.68f, 0.62f, 0.95f);   // Gris sable — contraste net vs blanc ingrédients
        private static readonly Color CaisseBgColor = new Color(0.50f, 0.35f, 0.18f, 0.90f);   // Bois foncé
        private static readonly Color SpecialBgColor = new Color(1f, 0.85f, 0.25f, 0.90f);      // Doré lumineux
        private static readonly Color ObstacleBgColor = new Color(0.35f, 0.35f, 0.35f, 0.85f);  // Gris foncé
        private static readonly Color LegendaryBgColor = new Color(1f, 0.75f, 0f, 0.95f);       // Or vif

        /// <summary>
        /// Sets the tile background color based on its category.
        /// - Kitchen mode: fillers get a distinct brown background
        /// - Market mode: all ingredients (recipe + parasites) keep cream
        /// - Caisses, specials, obstacles always get their own color
        /// </summary>
        public void ApplyBackgroundColor(TileView view, TileType type)
        {
            if (TileTypeHelper.IsCaisse(type))
                view.SetBackgroundColor(CaisseBgColor);
            else if (TileTypeHelper.IsSpecial(type))
                view.SetBackgroundColor(SpecialBgColor);
            else if (TileTypeHelper.IsObstacle(type))
                view.SetBackgroundColor(ObstacleBgColor);
            else if (TileTypeHelper.IsFiller(type))
                view.SetBackgroundColor(FillerBgColor);
            // Ingredients (recipe + parasites) and market fillers keep default cream
        }

        private static Color GetColorForType(TileType type)
        {
            return TileTypeHelper.GetColorForType(type);
        }
    }
}
