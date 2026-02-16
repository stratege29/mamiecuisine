using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Data;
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

        [Header("Sprite Config")]
        [SerializeField] private SO_TileSpriteConfig _tileSpriteConfig;
        [SerializeField] private bool _isKitchenMode;

        [Header("References (optional, auto-created if null)")]
        [SerializeField] private TileView _tilePrefab;

        [Header("Concurrent Matching")]
        [SerializeField] private bool _enableInputQueuing = true;
        [SerializeField] private int _maxQueuedSwipes = 3;

        private GridData _gridData;
        private GridView _gridView;
        private TilePoolManager _poolManager;
        private SwipeInputManager _inputManager;
        private GravitySystem _gravitySystem;
        private bool _isAnimating;

        // Input queue for concurrent matching
        private Queue<(Vector2Int from, Vector2Int to)> _swipeQueue = new Queue<(Vector2Int, Vector2Int)>();
        private bool _isProcessingQueue;

        public GridData GridData => _gridData;
        public int Cols => _cols;
        public int Rows => _rows;
        public bool IsAnimating => _isAnimating;

        /// <summary>
        /// Optional swap validation delegate. When set, overrides the default
        /// MatchDetector.WouldCreateMatch check. Used by KitchenGameManager
        /// to validate swaps using kitchen match rules (recipe + filler matches).
        /// </summary>
        public System.Func<GridData, Vector2Int, Vector2Int, bool> SwapValidator;

        /// <summary>
        /// Optional grid population delegate. When set, overrides the default
        /// GridGenerator.FillGrid call. Used by KitchenGameManager to populate
        /// the grid with basket ingredients + fillers via KitchenGridGenerator.
        /// </summary>
        public System.Action<GridData> GridPopulator;

        /// <summary>
        /// Event fired when a valid swap completes (before gravity/cascades).
        /// Parameters: (from position, to position)
        /// </summary>
        public System.Action<Vector2Int, Vector2Int> OnValidSwapComplete;

        /// <summary>
        /// Locks input processing (used during cascade processing by MarketGameManager).
        /// </summary>
        public void LockInput()
        {
            _inputManager.IsLocked = true;
        }

        /// <summary>
        /// Unlocks input and processes any queued swipes.
        /// </summary>
        public void UnlockInput()
        {
            _inputManager.IsLocked = false;
            ProcessQueuedSwipe();
        }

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
            if (_tileSpriteConfig != null)
                _gridView.SetSpriteConfig(_tileSpriteConfig, _isKitchenMode);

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
            if (GridPopulator != null)
                GridPopulator(_gridData);
            else
                GridGenerator.FillGrid(_gridData, _numTileTypes);

            _gridView.RenderGrid();
        }

        /// <summary>
        /// Clears and re-populates the grid using the current GridPopulator (or default).
        /// Called by KitchenGameManager when basket data changes at runtime.
        /// </summary>
        public void RefreshGrid()
        {
            if (_isAnimating) return;

            _gridView.ClearGrid();
            _gridData = new GridData(_cols, _rows);
            _gridView.Initialize(_gridData, _poolManager);
            _gravitySystem = new GravitySystem(_gridData, _gridView, _poolManager);
            _gravitySystem.NumTileTypes = _numTileTypes;

            GenerateAndRender();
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
            // If concurrent matching enabled and currently animating, queue the input
            if (_isAnimating && _enableInputQueuing)
            {
                if (_swipeQueue.Count < _maxQueuedSwipes)
                {
                    _swipeQueue.Enqueue((from, to));
                    Debug.Log($"[GridController] Queued swipe ({from} → {to}). Queue size: {_swipeQueue.Count}");
                }
                else
                {
                    Debug.Log($"[GridController] Swipe queue full ({_maxQueuedSwipes}), ignoring input");
                }
                return;
            }

            // If not queuing or not animating, reject input during animation
            if (_isAnimating) return;

            // Validate positions
            if (!_gridData.IsValidPosition(from) || !_gridData.IsValidPosition(to)) return;
            if (_gridData.GetCell(from).IsEmpty) return;
            if (!GridData.AreAdjacent(from, to)) return;

            StartCoroutine(PerformSwap(from, to));
        }

        /// <summary>
        /// Processes the next queued swipe if available.
        /// </summary>
        private void ProcessQueuedSwipe()
        {
            if (_isProcessingQueue || _swipeQueue.Count == 0) return;
            if (_isAnimating) return;

            _isProcessingQueue = true;

            var (from, to) = _swipeQueue.Dequeue();
            Debug.Log($"[GridController] Processing queued swipe ({from} → {to}). Remaining: {_swipeQueue.Count}");

            // Validate positions (grid may have changed since queuing)
            if (_gridData.IsValidPosition(from) && _gridData.IsValidPosition(to) &&
                !_gridData.GetCell(from).IsEmpty && GridData.AreAdjacent(from, to))
            {
                StartCoroutine(PerformSwap(from, to));
            }

            _isProcessingQueue = false;
        }

        private IEnumerator PerformSwap(Vector2Int from, Vector2Int to)
        {
            _isAnimating = true;
            _inputManager.IsLocked = true;

            // Validate swap: use SwapValidator if set (kitchen mode), else default match detection
            bool wouldCreateMatch = SwapValidator != null
                ? SwapValidator(_gridData, from, to)
                : MatchDetector.WouldCreateMatch(_gridData, from, to);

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

                // Process next queued swipe if any
                ProcessQueuedSwipe();
                yield break;
            }

            // Valid swap: Notify listeners (MarketGameManager/KitchenGameManager will handle cascades)
            OnValidSwapComplete?.Invoke(from, to);

            if (OnValidSwapComplete != null)
            {
                // External manager handles cascades and input unlocking
                _isAnimating = false;
                yield break;
            }

            // Prototype mode (no external manager): apply gravity and unlock input
            if (_gravitySystem.HasEmptyCells())
                yield return StartCoroutine(_gravitySystem.ApplyGravity());

            _isAnimating = false;
            _inputManager.IsLocked = false;

            // Process next queued swipe if any
            ProcessQueuedSwipe();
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

            GridPopulator = null;
        }
    }
}
