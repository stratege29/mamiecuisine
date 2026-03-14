using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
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

        // Tile targeting mode (for power-ups like Pilon, Main de Mamie)
        private bool _isTargetingMode;
        private int _targetCount;
        private List<Vector2Int> _selectedTargets = new List<Vector2Int>();
        private System.Action<Vector2Int[]> _onTargetingComplete;

        public GridData GridData => _gridData;
        public int Cols => _cols;
        public int Rows => _rows;
        public bool IsAnimating => _isAnimating;
        public bool IsTargetingMode => _isTargetingMode;
        public IReadOnlyList<Vector2Int> SelectedTargets => _selectedTargets;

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

        private void Awake()
        {
            InitializeSystems();
        }

        private void Start()
        {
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
            _inputManager.OnTapDetected += OnTapDetected;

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
            // Force-reset state in case a previous coroutine was killed
            // mid-animation (e.g. section deactivated during swap animation).
            _isAnimating = false;
            if (_inputManager != null) _inputManager.IsLocked = false;
            _swipeQueue.Clear();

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

        private void OnTapDetected(Vector2Int gridPos)
        {
            // Only process taps during targeting mode
            if (_isTargetingMode)
            {
                OnTileTargeted(gridPos);
            }
        }

        private void OnSwipeDetected(Vector2Int from, Vector2Int to)
        {
            // Ignore swipes during targeting mode
            if (_isTargetingMode) return;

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

            // Juice: squash/stretch on swap start (scale tween, safe alongside move tween)
            if (viewA != null) viewA.PlaySwapSquashStretch();
            if (viewB != null) viewB.PlaySwapSquashStretch();

            Tween tweenA = viewA?.AnimateSwap(posB, GameConstants.SWAP_DURATION);
            Tween tweenB = viewB?.AnimateSwap(posA, GameConstants.SWAP_DURATION);

            while ((tweenA != null && tweenA.IsActive()) || (tweenB != null && tweenB.IsActive()))
                yield return null;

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

                tweenA = viewA?.AnimateSwap(posA, GameConstants.SWAP_DURATION * 0.5f);
                tweenB = viewB?.AnimateSwap(posB, GameConstants.SWAP_DURATION * 0.5f);

                while ((tweenA != null && tweenA.IsActive()) || (tweenB != null && tweenB.IsActive()))
                    yield return null;

                // Juice: shake feedback on invalid swap
                if (viewA != null) viewA.PlayInvalidSwapShake();
                if (viewB != null) viewB.PlayInvalidSwapShake();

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

        #region Power-Up Visual Sync

        /// <summary>
        /// Highlights tiles at the given positions with a pulsing animation.
        /// Used by Oeil de Mamie to show the best available move.
        /// </summary>
        public void HighlightTiles(Vector2Int[] positions, float duration)
        {
            if (_gridView == null || positions == null) return;

            foreach (var pos in positions)
            {
                var tileView = _gridView.GetTileViewAt(pos);
                if (tileView != null)
                {
                    tileView.AnimateHighlight(duration, new Color(1f, 0.85f, 0f)); // Yellow glow
                }
            }
        }

        /// <summary>
        /// Visually destroys a tile at the given position (animate + release to pool).
        /// Called after Pilon clears the tile from GridData.
        /// </summary>
        public Coroutine DestroyTileView(Vector2Int pos)
        {
            if (_gridView == null) return null;

            var view = _gridView.GetTileViewAt(pos);
            if (view == null) return null;

            _gridView.RemoveTileViewAt(pos);
            var coroutine = StartCoroutine(DestroyTileViewRoutine(view));
            return coroutine;
        }

        private IEnumerator DestroyTileViewRoutine(TileView view)
        {
            var tween = view.AnimateDestroy(MamieCuisine.Utils.GameConstants.MATCH_DISAPPEAR_DURATION);
            while (tween != null && tween.IsActive()) yield return null;
            _poolManager.ReleaseTile(view);
        }

        /// <summary>
        /// Visually swaps two tile views (animate swap + update mappings).
        /// Called after MainDeMamie swaps tiles in GridData.
        /// </summary>
        public IEnumerator SwapTileViews(Vector2Int posA, Vector2Int posB)
        {
            if (_gridView == null) yield break;

            var viewA = _gridView.GetTileViewAt(posA);
            var viewB = _gridView.GetTileViewAt(posB);

            // Update view mappings
            _gridView.RemoveTileViewAt(posA);
            _gridView.RemoveTileViewAt(posB);
            if (viewA != null) _gridView.SetTileViewAt(posB, viewA);
            if (viewB != null) _gridView.SetTileViewAt(posA, viewB);

            // Animate both tiles
            Vector3 worldA = _gridView.GridToWorldPosition(posA);
            Vector3 worldB = _gridView.GridToWorldPosition(posB);

            Tween tweenA = viewA?.AnimateSwap(worldB, MamieCuisine.Utils.GameConstants.SWAP_DURATION);
            Tween tweenB = viewB?.AnimateSwap(worldA, MamieCuisine.Utils.GameConstants.SWAP_DURATION);

            while ((tweenA != null && tweenA.IsActive()) || (tweenB != null && tweenB.IsActive()))
                yield return null;
        }

        /// <summary>
        /// Refreshes all tile sprites to match current GridData types.
        /// Called after Melangeur shuffles tile types in data.
        /// </summary>
        public void RefreshAllTileSprites()
        {
            if (_gridView == null || _gridData == null) return;

            for (int col = 0; col < _gridData.Cols; col++)
            {
                for (int row = 0; row < _gridData.Rows; row++)
                {
                    var pos = new Vector2Int(col, row);
                    var view = _gridView.GetTileViewAt(pos);
                    if (view == null) continue;

                    var tile = _gridData.GetTile(col, row) as Tile;
                    if (tile == null) continue;

                    _gridView.AssignSprite(view, tile.Type);
                }
            }
        }

        #endregion

        #region Tile Targeting Mode (Power-ups)

        /// <summary>
        /// Enters targeting mode. Swipes are disabled; taps select tiles.
        /// When targetCount tiles are selected, calls onComplete with the selected positions.
        /// </summary>
        public void EnterTargetingMode(int targetCount, System.Action<Vector2Int[]> onComplete)
        {
            _isTargetingMode = true;
            _targetCount = targetCount;
            _selectedTargets.Clear();
            _onTargetingComplete = onComplete;

            // Keep input UNLOCKED so taps can be detected during targeting.
            // Swipes are blocked by the _isTargetingMode check in OnSwipeDetected.
            if (_inputManager != null) _inputManager.IsLocked = false;

            // Publish event for UI feedback
            MamieCuisine.Core.GameEvents.Publish(new MamieCuisine.Core.GameEvents.TargetingModeEnteredEvent
            {
                PowerUpType = "",
                TargetCount = targetCount
            });
        }

        /// <summary>
        /// Exits targeting mode without completing. Restores normal input.
        /// </summary>
        public void ExitTargetingMode()
        {
            _isTargetingMode = false;
            _targetCount = 0;
            _selectedTargets.Clear();
            _onTargetingComplete = null;

            // Unlock swipe input
            if (_inputManager != null) _inputManager.IsLocked = false;

            MamieCuisine.Core.GameEvents.Publish(new MamieCuisine.Core.GameEvents.TargetingModeExitedEvent
            {
                WasCancelled = true
            });
        }

        /// <summary>
        /// Called when a tile is tapped during targeting mode.
        /// Adds the position to the selection and completes targeting when enough tiles are selected.
        /// </summary>
        public void OnTileTargeted(Vector2Int position)
        {
            if (!_isTargetingMode) return;
            if (!_gridData.IsValidPosition(position)) return;

            // Don't allow selecting the same tile twice
            if (_selectedTargets.Contains(position)) return;

            // Don't allow selecting empty cells
            if (_gridData.GetTile(position.x, position.y) == null) return;

            _selectedTargets.Add(position);

            // Check if we have enough targets
            if (_selectedTargets.Count >= _targetCount)
            {
                var targets = _selectedTargets.ToArray();
                var callback = _onTargetingComplete;

                // Reset targeting state
                _isTargetingMode = false;
                _targetCount = 0;
                _selectedTargets.Clear();
                _onTargetingComplete = null;

                // Unlock swipe input
                if (_inputManager != null) _inputManager.IsLocked = false;

                MamieCuisine.Core.GameEvents.Publish(new MamieCuisine.Core.GameEvents.TargetingModeExitedEvent
                {
                    WasCancelled = false
                });

                // Invoke callback with selected positions
                callback?.Invoke(targets);
            }
        }

        #endregion

        private void OnDestroy()
        {
            if (_inputManager != null)
            {
                _inputManager.OnSwipeDetected -= OnSwipeDetected;
                _inputManager.OnTapDetected -= OnTapDetected;
            }

            GridPopulator = null;
        }
    }
}
