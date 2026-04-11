using System.Collections.Generic;
using UnityEngine;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Periodically scans the kitchen grid for adjacent recipe ingredient pairs
    /// and applies a subtle glow highlight to help players spot potential matches.
    /// Disabled on higher difficulty zones to maintain challenge.
    ///
    /// Adjacent pairs = two different recipe ingredients that are one swap away
    /// from potentially forming a recipe match (3 DIFFERENT ingredients in a line).
    /// </summary>
    public class RecipeHintOverlay : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private float _scanInterval = 8f;
        [SerializeField] private float _highlightDuration = 1.2f;
        [SerializeField] private Color _hintColor = new Color(1f, 1f, 0.8f, 0.15f);
        [SerializeField] private bool _hintEnabled = true;

        private GridController _gridController;
        private TileType[] _recipeIngredients;
        private float _scanTimer;

        // Reusable collections to avoid GC allocations in Update
        private readonly List<Vector2Int> _highlightedPositions = new List<Vector2Int>(8);
        private HashSet<TileType> _recipeSet;

        // Reusable array for HighlightTiles call (avoids allocation each scan)
        private Vector2Int[] _singlePosArray = new Vector2Int[1];

        public bool HintEnabled
        {
            get => _hintEnabled;
            set => _hintEnabled = value;
        }

        /// <summary>
        /// Initialize with grid controller and recipe ingredients.
        /// Called by KitchenGameManager after grid setup.
        /// </summary>
        public void Initialize(GridController gridController, TileType[] recipeIngredients)
        {
            _gridController = gridController;
            _recipeIngredients = recipeIngredients;

            // Build recipe set once at init (avoids repeated allocation)
            _recipeSet = new HashSet<TileType>();
            if (_recipeIngredients != null)
            {
                for (int i = 0; i < _recipeIngredients.Length; i++)
                    _recipeSet.Add(_recipeIngredients[i]);
            }

            // Start timer at interval so first scan fires immediately
            _scanTimer = _scanInterval;
        }

        private void Update()
        {
            if (!_hintEnabled || _gridController == null || _recipeIngredients == null) return;
            if (_gridController.IsAnimating) return;

            _scanTimer += Time.deltaTime;
            if (_scanTimer >= _scanInterval)
            {
                _scanTimer = 0f;
                ScanAndHighlight();
            }
        }

        private void ScanAndHighlight()
        {
            var gridData = _gridController.GridData;
            if (gridData == null) return;

            _highlightedPositions.Clear();

            int cols = gridData.Cols;
            int rows = gridData.Rows;

            // Scan all cells for adjacent recipe ingredient pairs.
            // Only check right and up neighbors to avoid counting each pair twice.
            for (int c = 0; c < cols; c++)
            {
                for (int r = 0; r < rows; r++)
                {
                    var tile = gridData.GetTile(c, r) as Tile;
                    if (tile == null || !_recipeSet.Contains(tile.Type)) continue;

                    // Check right neighbor
                    if (c + 1 < cols)
                    {
                        var right = gridData.GetTile(c + 1, r) as Tile;
                        if (right != null && _recipeSet.Contains(right.Type) && right.Type != tile.Type)
                        {
                            AddIfAbsent(c, r);
                            AddIfAbsent(c + 1, r);
                        }
                    }

                    // Check up neighbor
                    if (r + 1 < rows)
                    {
                        var up = gridData.GetTile(c, r + 1) as Tile;
                        if (up != null && _recipeSet.Contains(up.Type) && up.Type != tile.Type)
                        {
                            AddIfAbsent(c, r);
                            AddIfAbsent(c, r + 1);
                        }
                    }
                }
            }

            // Apply highlights to at most 2 tiles to keep it subtle
            int count = _highlightedPositions.Count;
            if (count > 2) count = 2;

            for (int i = 0; i < count; i++)
            {
                _singlePosArray[0] = _highlightedPositions[i];
                _gridController.HighlightTiles(_singlePosArray, _highlightDuration, _hintColor);
            }
        }

        /// <summary>
        /// Adds a grid position to the highlight list if not already present.
        /// Uses linear search which is fine for the small list sizes involved (max ~10 entries).
        /// </summary>
        private void AddIfAbsent(int col, int row)
        {
            var pos = new Vector2Int(col, row);
            for (int i = 0; i < _highlightedPositions.Count; i++)
            {
                if (_highlightedPositions[i].x == pos.x && _highlightedPositions[i].y == pos.y)
                    return;
            }
            _highlightedPositions.Add(pos);
        }

        /// <summary>
        /// Cleans up references. Called by KitchenGameManager on destroy/cleanup.
        /// </summary>
        public void Cleanup()
        {
            _gridController = null;
            _recipeIngredients = null;
            _recipeSet = null;
            _highlightedPositions.Clear();
            _scanTimer = 0f;
        }
    }
}
