using System.Collections;
using UnityEngine;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Main orchestrator for the grid prototype scene.
    /// Wires up GridData, GridView, TilePoolManager, SwipeInput, and GravitySystem.
    /// </summary>
    public class GridController : MonoBehaviour
    {
        [Header("Grid Settings")]
        [SerializeField] private int _cols = GameConstants.MARKET_COLS;
        [SerializeField] private int _rows = GameConstants.MARKET_ROWS;
        [SerializeField] private int _numTileTypes = 3;

        [Header("Visual Settings")]
        [SerializeField] private float _cellSize = 0.8f;
        [SerializeField] private float _cellSpacing = 0.05f;

        [Header("References (optional, auto-created if null)")]
        [SerializeField] private TileView _tilePrefab;

        private GridData _gridData;
        private GridView _gridView;
        private TilePoolManager _poolManager;
        private SwipeInputManager _inputManager;
        private GravitySystem _gravitySystem;
        private bool _isAnimating;

        public GridData GridData => _gridData;
        public int Cols => _cols;
        public int Rows => _rows;
        public bool IsAnimating => _isAnimating;

        private void Start()
        {
            InitializeSystems();
            GenerateAndRender();
        }

        private void InitializeSystems()
        {
            // Pool manager
            _poolManager = gameObject.AddComponent<TilePoolManager>();
            _poolManager.Initialize(_tilePrefab);

            // Grid data
            _gridData = new GridData(_cols, _rows);

            // Grid view
            _gridView = gameObject.AddComponent<GridView>();
            _gridView.SetCellSize(_cellSize, _cellSpacing);
            _gridView.Initialize(_gridData, _poolManager);

            // Swipe input
            _inputManager = gameObject.AddComponent<SwipeInputManager>();
            _inputManager.Initialize(_gridView);
            _inputManager.OnSwipeDetected += OnSwipeDetected;

            // Gravity
            _gravitySystem = new GravitySystem(_gridData, _gridView, _poolManager);
            _gravitySystem.NumTileTypes = _numTileTypes;

            // Adjust camera to fit grid
            AdjustCamera();
        }

        private void GenerateAndRender()
        {
            GridGenerator.FillGrid(_gridData, _numTileTypes);
            _gridView.RenderGrid();
        }

        private void AdjustCamera()
        {
            var cam = Camera.main;
            if (cam == null || !cam.orthographic) return;

            float gridHeight = _gridView.TotalHeight + 2f; // padding
            float gridWidth = _gridView.TotalWidth + 2f;
            float screenRatio = (float)Screen.width / Screen.height;

            float sizeForHeight = gridHeight / 2f;
            float sizeForWidth = (gridWidth / 2f) / screenRatio;

            cam.orthographicSize = Mathf.Max(sizeForHeight, sizeForWidth);
        }

        #region Swipe Handler

        private void OnSwipeDetected(Vector2Int from, Vector2Int to)
        {
            if (_isAnimating) return;

            // Validate positions
            if (!_gridData.IsValidPosition(from) || !_gridData.IsValidPosition(to)) return;
            if (_gridData.GetCell(from).IsEmpty) return;
            if (!GridData.AreAdjacent(from, to)) return;

            StartCoroutine(PerformSwap(from, to));
        }

        private IEnumerator PerformSwap(Vector2Int from, Vector2Int to)
        {
            _isAnimating = true;
            _inputManager.IsLocked = true;

            // Validate swap: check if it would create a match
            bool wouldCreateMatch = MatchDetector.WouldCreateMatch(_gridData, from, to);

            // Get views
            var viewA = _gridView.GetTileViewAt(from);
            var viewB = _gridView.GetTileViewAt(to);

            // Swap data
            _gridData.SwapTiles(from, to);

            // Update view mapping
            _gridView.RemoveTileViewAt(from);
            _gridView.RemoveTileViewAt(to);
            if (viewA != null) _gridView.SetTileViewAt(to, viewA);
            if (viewB != null) _gridView.SetTileViewAt(from, viewB);

            // Animate both tiles simultaneously
            Vector3 posA = _gridView.GridToWorldPosition(from);
            Vector3 posB = _gridView.GridToWorldPosition(to);

            Coroutine animA = null;
            Coroutine animB = null;

            if (viewA != null) animA = StartCoroutine(viewA.AnimateSwap(posB, GameConstants.SWAP_DURATION));
            if (viewB != null) animB = StartCoroutine(viewB.AnimateSwap(posA, GameConstants.SWAP_DURATION));

            if (animA != null) yield return animA;
            if (animB != null) yield return animB;

            // If swap is invalid (no match created), bounce back
            if (!wouldCreateMatch)
            {
                // Swap back
                _gridData.SwapTiles(from, to);

                // Update view mapping back
                _gridView.RemoveTileViewAt(from);
                _gridView.RemoveTileViewAt(to);
                if (viewA != null) _gridView.SetTileViewAt(from, viewA);
                if (viewB != null) _gridView.SetTileViewAt(to, viewB);

                // Bounce animation (shorter duration, same positions)
                posA = _gridView.GridToWorldPosition(from);
                posB = _gridView.GridToWorldPosition(to);

                if (viewA != null) animA = StartCoroutine(viewA.AnimateSwap(posA, GameConstants.SWAP_DURATION * 0.5f));
                if (viewB != null) animB = StartCoroutine(viewB.AnimateSwap(posB, GameConstants.SWAP_DURATION * 0.5f));

                if (animA != null) yield return animA;
                if (animB != null) yield return animB;

                _isAnimating = false;
                _inputManager.IsLocked = false;
                yield break;
            }

            // Valid swap: Apply gravity (fills any gaps)
            if (_gravitySystem.HasEmptyCells())
                yield return StartCoroutine(_gravitySystem.ApplyGravity());

            _isAnimating = false;
            _inputManager.IsLocked = false;
        }

        #endregion

        #region Public Debug API

        /// <summary>
        /// Clears and regenerates the grid with current settings.
        /// </summary>
        public void RegenerateGrid()
        {
            if (_isAnimating) return;

            _gridView.ClearGrid();
            _gridData = new GridData(_cols, _rows);
            _gridView.Initialize(_gridData, _poolManager);
            _gravitySystem = new GravitySystem(_gridData, _gridView, _poolManager);
            _gravitySystem.NumTileTypes = _numTileTypes;

            GenerateAndRender();
            AdjustCamera();
        }

        /// <summary>
        /// Changes grid dimensions and regenerates.
        /// </summary>
        public void SetGridSize(int cols, int rows, int numTileTypes = -1)
        {
            if (_isAnimating) return;

            _cols = Mathf.Clamp(cols, 3, 12);
            _rows = Mathf.Clamp(rows, 3, 14);
            if (numTileTypes > 0)
                _numTileTypes = Mathf.Clamp(numTileTypes, 2, 7);

            RegenerateGrid();
        }

        /// <summary>
        /// Removes a tile at the given position and applies gravity.
        /// For debug/testing purposes.
        /// </summary>
        public void RemoveTileAt(Vector2Int pos)
        {
            if (_isAnimating) return;
            if (!_gridData.IsValidPosition(pos)) return;
            if (_gridData.GetCell(pos).IsEmpty) return;

            // Release the view
            var view = _gridView.GetTileViewAt(pos);
            if (view != null)
            {
                _gridView.RemoveTileViewAt(pos);
                _poolManager.ReleaseTile(view);
            }

            // Clear the data
            _gridData.ClearTile(pos.x, pos.y);

            // Apply gravity to fill the gap
            StartCoroutine(ApplyGravityAfterRemove());
        }

        private IEnumerator ApplyGravityAfterRemove()
        {
            _isAnimating = true;
            _inputManager.IsLocked = true;

            yield return StartCoroutine(_gravitySystem.ApplyGravity());

            _isAnimating = false;
            _inputManager.IsLocked = false;
        }

        #endregion

        private void OnDestroy()
        {
            if (_inputManager != null)
                _inputManager.OnSwipeDetected -= OnSwipeDetected;
        }
    }
}
