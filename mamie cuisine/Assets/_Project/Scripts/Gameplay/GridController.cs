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
        [SerializeField] private float _cellSize = GameConstants.GRID_CELL_SIZE;
        [SerializeField] private float _cellSpacing = GameConstants.GRID_CELL_SPACING;
        [Tooltip("Shifts grid LEFT on screen to free right-side space for the basket panel. 0 = centred.")]
        [SerializeField] private float _cameraBasketOffset = 0f;

        [Header("Sprite Config")]
        [SerializeField] private SO_TileSpriteConfig _tileSpriteConfig;
        [SerializeField] private bool _isKitchenMode;

        [Header("Background")]
        [SerializeField] private Sprite _backgroundSprite;

        [Header("Grid Frame (Market Theme)")]
        [Tooltip("Optional: sprite for the grid board background (e.g. cream fill). Replaces the dark overlay.")]
        [SerializeField] private Sprite _gridBoardSprite;
        [Tooltip("Optional: sprite for the grid frame border (e.g. wood frame). Drawn behind the board.")]
        [SerializeField] private Sprite _gridFrameSprite;
        [SerializeField] private Color _gridBoardColor = new Color(0.95f, 0.90f, 0.82f, 1f);
        [SerializeField] private Color _gridFrameColor = Color.white;
        [SerializeField] private float _gridFramePadding = 0.4f;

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
        private GameObject _backgroundObj;
        private GameObject _gridOverlayObj;
        private GameObject _gridFrameObj;

        // Input queue for concurrent matching
        private Queue<(Vector2Int from, Vector2Int to)> _swipeQueue = new Queue<(Vector2Int, Vector2Int)>();
        private bool _isProcessingQueue;

        // Tile targeting mode (for power-ups like Pilon, Main de Mamie)
        private bool _isTargetingMode;
        private int _targetCount;
        private List<Vector2Int> _selectedTargets = new List<Vector2Int>();
        private System.Action<Vector2Int[]> _onTargetingComplete;

        public GridData GridData => _gridData;
        public GridView GridView => _gridView;
        public TilePoolManager PoolManager => _poolManager;
        public GravitySystem GravitySystem => _gravitySystem;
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
        /// Fired after RefreshGrid/RegenerateGrid replace GridData and
        /// GravitySystem with fresh instances. Managers holding references to
        /// either (KitchenGameManager, spawn delegates) MUST re-bind here,
        /// otherwise gravity and spawn checks operate on an orphaned grid.
        /// </summary>
        public System.Action OnGridDataRebuilt;

        // Input lock ownership. Several systems hold the lock at the same time
        // (pause menu, cascade processing, popups, countdown, power-ups); input
        // only unlocks once EVERY owner has released. A single boolean here let
        // any UnlockInput() clobber another system's lock (grid live behind the
        // pause menu, swaps during cascades).
        private readonly HashSet<string> _inputLockOwners = new HashSet<string>();

        private const string SwapLockOwner = "GridController.Swap";
        private const string GravityLockOwner = "GridController.Gravity";

        /// <summary>
        /// Locks input processing on behalf of <paramref name="owner"/>.
        /// Input stays locked until every owner has called UnlockInput.
        /// </summary>
        public void LockInput(string owner = "Legacy")
        {
            _inputLockOwners.Add(owner);
            ApplyInputLockState();
            if (_inputManager != null) _inputManager.ResetDragState();
        }

        /// <summary>
        /// Releases <paramref name="owner"/>'s input lock. Processes queued
        /// swipes once no owner holds the lock anymore.
        /// </summary>
        public void UnlockInput(string owner = "Legacy")
        {
            _inputLockOwners.Remove(owner);
            ApplyInputLockState();
            if (_inputLockOwners.Count == 0)
                ProcessQueuedSwipe();
        }

        /// <summary>
        /// Releases every input lock. Only for full-reset paths (grid rebuild,
        /// stage initialization) where owners from killed coroutines must not
        /// leave input dead forever.
        /// </summary>
        public void ForceUnlockAllInput()
        {
            _inputLockOwners.Clear();
            ApplyInputLockState();
        }

        public bool IsInputLocked => _inputLockOwners.Count > 0;

        /// <summary>
        /// True when a system OTHER than <paramref name="owner"/> holds the
        /// input lock. Lets a lock-holding auto-play effect (MamieAdjoua) defer
        /// to cascades, pause and popups without being blocked by its own lock.
        /// </summary>
        public bool IsInputLockedByOther(string owner)
        {
            if (_inputLockOwners.Count == 0) return false;
            if (_inputLockOwners.Count > 1) return true;
            return !_inputLockOwners.Contains(owner);
        }

        private void ApplyInputLockState()
        {
            if (_inputManager == null) return;
            // Targeting mode needs taps, so the swipe lock is suspended while it
            // runs; held owners re-apply the moment targeting exits.
            _inputManager.IsLocked = !_isTargetingMode && _inputLockOwners.Count > 0;
        }

        private void Awake()
        {
            InitializeSystems();
        }

        private void Start()
        {
            GenerateAndRender();
        }

#if UNITY_EDITOR
        private void Update()
        {
            // Press D in editor to dump grid debug state
            if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.dKey.wasPressedThisFrame)
                DebugDumpGrid();
        }

        private void DebugDumpGrid()
        {
            if (_gridData == null || _gridView == null) return;
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"=== GRID DEBUG ({_gridData.Cols}x{_gridData.Rows}) ===");
            int emptyData = 0, badView = 0, inactive = 0, ok = 0, posWrong = 0;

            for (int r = _gridData.Rows - 1; r >= 0; r--)
            {
                sb.Append($"Row {r}: ");
                for (int c = 0; c < _gridData.Cols; c++)
                {
                    if (!_gridData.IsCellActive(c, r)) { sb.Append("[XX] "); inactive++; continue; }
                    var cell = _gridData.GetCell(c, r);
                    if (cell == null || cell.IsEmpty) { sb.Append("[__] "); emptyData++; continue; }

                    var tile = cell.CurrentTile as Tile;
                    var pos = new Vector2Int(c, r);
                    var view = _gridView.GetTileViewAt(pos);
                    if (view == null) { sb.Append("[!NV] "); badView++; continue; }

                    var sr = view.GetComponent<SpriteRenderer>();
                    bool isActive = view.gameObject.activeSelf;
                    float scale = view.transform.localScale.magnitude;
                    float alpha = sr != null ? sr.color.a : -1;

                    // Position check
                    Vector3 expected = _gridView.GridToWorldPosition(pos);
                    float posDelta = Vector3.Distance(view.transform.position, expected);

                    if (!isActive || scale < 0.01f || alpha < 0.01f || posDelta > 0.1f)
                    {
                        string flags = "";
                        if (!isActive) flags += "A";
                        if (scale < 0.01f) flags += "S";
                        if (alpha < 0.01f) flags += "a";
                        if (posDelta > 0.1f) { flags += "P"; posWrong++; }
                        sb.Append($"[?{flags} d={posDelta:F1}] ");
                        badView++;
                    }
                    else
                    {
                        sb.Append("[ok] ");
                        ok++;
                    }
                }
                sb.AppendLine();
            }
            sb.AppendLine($"Summary: OK={ok} EmptyData={emptyData} BadView={badView} PosWrong={posWrong} Inactive={inactive}");
            sb.AppendLine($"Pool: Active={_poolManager.ActiveCount} Available={_poolManager.AvailableCount}");

            // Count ALL active TileView objects in scene (including orphans outside pool)
            var allViews = Object.FindObjectsByType<TileView>(FindObjectsSortMode.None);
            sb.AppendLine($"Scene TileViews (active): {allViews.Length} (pool active: {_poolManager.ActiveCount}, available: {_poolManager.AvailableCount})");
            if (allViews.Length != _poolManager.ActiveCount)
                sb.AppendLine($"*** ORPHAN VIEWS: {allViews.Length - _poolManager.ActiveCount} views exist outside the pool! ***");

            Debug.Log(sb.ToString());
        }
#endif

        private void InitializeSystems()
        {
            // Destroy ALL existing runtime components to start fresh.
            // Prevents duplicate-component bugs where GetComponent returns
            // the wrong (uninitialized) instance.
            CleanupExistingComponents<SwipeInputManager>();
            CleanupExistingComponents<GridView>();
            CleanupExistingComponents<TilePoolManager>();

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

            // Adjust the camera FIRST so CreateBackground sizes the world-space sprite
            // for the actual viewport. Otherwise the sprite is scaled to the default
            // orthographicSize=6 and leaves dark bars at the top/bottom on tall devices.
            AdjustCamera();

            // Background behind grid
            CreateBackground();
            CreateGridOverlay();
        }

        private void CreateBackground()
        {
            if (_backgroundSprite == null)
            {
                Debug.LogWarning($"[GridController] _backgroundSprite is null on '{gameObject.name}'. Assign it in the Inspector or re-run Setup LevelPlay Scene (Fresh).");
                return;
            }

            if (_backgroundObj != null)
                Destroy(_backgroundObj);

            _backgroundObj = new GameObject("GridBackground");
            _backgroundObj.transform.SetParent(transform, false);
            _backgroundObj.transform.localPosition = new Vector3(0f, 0f, 1f);

            var sr = _backgroundObj.AddComponent<SpriteRenderer>();
            sr.sprite = _backgroundSprite;
            sr.sortingOrder = -10;

            // Cover the full camera viewport while preserving sprite aspect ratio.
            // Min = fit entire image (may show camera bgcolor on sides).
            // Max = fill screen (crops the image). Min is better for landscape-on-portrait.
            var cam = Camera.main;
            float camH = cam != null ? cam.orthographicSize * 2f : 12f;
            float camW = cam != null ? camH * cam.aspect : 7f;
            float spriteW = _backgroundSprite.bounds.size.x;
            float spriteH = _backgroundSprite.bounds.size.y;
            float scaleW = camW / spriteW;
            float scaleH = camH / spriteH;
            float scale = Mathf.Max(scaleW, scaleH);
            _backgroundObj.transform.localScale = new Vector3(scale, scale, 1f);

            // Center on camera, not on grid
            if (cam != null)
                _backgroundObj.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 1f);
        }

        /// <summary>
        /// Creates visual layers behind the grid tiles:
        /// 1. Grid frame (wood border) at z=0.6 — if _gridFrameSprite assigned
        /// 2. Grid board (cream fill or dark overlay) at z=0.5
        /// Both are world-space SpriteRenderers, perfectly aligned with the grid.
        /// </summary>
        private void CreateGridOverlay()
        {
            if (_gridOverlayObj != null)
                Destroy(_gridOverlayObj);
            if (_gridFrameObj != null)
                Destroy(_gridFrameObj);

            float padding = _cellSize * 0.6f;
            float gridW = _gridView.TotalWidth + padding * 2f;
            float gridH = _gridView.TotalHeight + padding * 2f;

            // --- Grid Frame (outer border, e.g. wood) ---
            if (_gridFrameSprite != null)
            {
                _gridFrameObj = new GameObject("GridFrame");
                _gridFrameObj.transform.SetParent(transform, false);
                _gridFrameObj.transform.localPosition = new Vector3(0f, 0f, 0.6f);

                var frameSR = _gridFrameObj.AddComponent<SpriteRenderer>();
                frameSR.sprite = _gridFrameSprite;
                frameSR.color = _gridFrameColor;
                frameSR.sortingOrder = -6;

                float frameW = gridW + _gridFramePadding * 2f;
                float frameH = gridH + _gridFramePadding * 2f;

                // Use Sliced draw mode if sprite has 9-slice borders, otherwise scale
                if (_gridFrameSprite.border != Vector4.zero)
                {
                    frameSR.drawMode = SpriteDrawMode.Sliced;
                    frameSR.size = new Vector2(frameW, frameH);
                }
                else
                {
                    float sprW = _gridFrameSprite.bounds.size.x;
                    float sprH = _gridFrameSprite.bounds.size.y;
                    _gridFrameObj.transform.localScale = new Vector3(frameW / sprW, frameH / sprH, 1f);
                }
            }

            // --- Grid Board (inner fill) ---
            _gridOverlayObj = new GameObject("GridOverlay");
            _gridOverlayObj.transform.SetParent(transform, false);
            _gridOverlayObj.transform.localPosition = new Vector3(0f, 0f, 0.5f);

            var sr = _gridOverlayObj.AddComponent<SpriteRenderer>();

            if (_gridBoardSprite != null)
            {
                // Use themed board sprite (cream/wood fill)
                sr.sprite = _gridBoardSprite;
                sr.color = _gridBoardColor;
                sr.sortingOrder = -5;

                if (_gridBoardSprite.border != Vector4.zero)
                {
                    sr.drawMode = SpriteDrawMode.Sliced;
                    sr.size = new Vector2(gridW, gridH);
                }
                else
                {
                    float sprW = _gridBoardSprite.bounds.size.x;
                    float sprH = _gridBoardSprite.bounds.size.y;
                    _gridOverlayObj.transform.localScale = new Vector3(gridW / sprW, gridH / sprH, 1f);
                }
            }
            else
            {
                // Fallback: dark semi-transparent overlay for tile visibility
                var tex = new Texture2D(4, 4);
                var pixels = new Color[16];
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = Color.white;
                tex.SetPixels(pixels);
                tex.Apply();
                var sprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), Vector2.one * 0.5f, 4f);

                sr.sprite = sprite;
                sr.color = new Color(0f, 0f, 0f, 0.45f);
                sr.sortingOrder = -5;
                _gridOverlayObj.transform.localScale = new Vector3(gridW, gridH, 1f);
            }
        }

        /// <summary>
        /// Removes ALL existing components of type T so we can add a fresh one.
        /// Uses DestroyImmediate to avoid stale references within the same frame
        /// (Destroy is deferred, so old Update() loops still run with dead refs).
        /// </summary>
        private void CleanupExistingComponents<T>() where T : Component
        {
            var all = GetComponents<T>();
            if (all.Length == 0) return;

            if (all.Length > 1)
                Debug.LogWarning($"[GridController] Found {all.Length} {typeof(T).Name} components — removing all to start fresh");

            for (int i = all.Length - 1; i >= 0; i--)
                DestroyImmediate(all[i]);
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
            ForceUnlockAllInput();
            _swipeQueue.Clear();

            // Full grid rebuild — invalidate all MatchDetector caches
            MatchDetector.MarkAllDirty();

            _gridView.ClearGrid();
            _gridData = new GridData(_cols, _rows);
            _gridView.Initialize(_gridData, _poolManager);
            _gravitySystem = new GravitySystem(_gridData, _gridView, _poolManager);
            _gravitySystem.NumTileTypes = _numTileTypes;

            // Defensive re-subscribe: after a Quit→Restart, GridController persists
            // but event subscriptions may have been dropped. Unsubscribe-then-subscribe
            // prevents duplicates and guarantees input works again.
            if (_inputManager != null)
            {
                _inputManager.OnSwipeDetected -= OnSwipeDetected;
                _inputManager.OnTapDetected -= OnTapDetected;
                _inputManager.OnSwipeDetected += OnSwipeDetected;
                _inputManager.OnTapDetected += OnTapDetected;
            }

            GenerateAndRender();

            // Let managers re-bind their gravity/spawn systems to the fresh
            // GridData (they would otherwise keep operating on the old instance).
            OnGridDataRebuilt?.Invoke();
        }

        /// <summary>
        /// Replaces the controller's gravity system with an externally configured
        /// one (kitchen fillers-only spawning). Ensures RemoveTileAt and other
        /// controller-driven gravity paths use the same rules as the stage.
        /// </summary>
        public void SetGravitySystem(GravitySystem gravitySystem)
        {
            if (gravitySystem != null)
                _gravitySystem = gravitySystem;
        }

        private void AdjustCamera()
        {
            var cam = Camera.main;
            if (cam == null || !cam.orthographic) return;

            float screenRatio = (float)Screen.width / Screen.height;

            // Vertical: room for top HUD (header + recipe panel) + power-up slots bottom
            float gridHeight = _gridView.TotalHeight + GameConstants.GRID_CAMERA_PADDING_VERTICAL;
            // Horizontal: tight side margins only
            float gridWidth = _gridView.TotalWidth + GameConstants.GRID_CAMERA_PADDING_HORIZONTAL;

            float sizeForHeight = gridHeight / 2f;
            float sizeForWidth = (gridWidth / 2f) / screenRatio;

            float desiredSize = Mathf.Max(sizeForHeight, sizeForWidth);

            // Market: enforce minimum size to prevent excessive zoom on wide screens.
            // Kitchen: use natural size (smaller grid should fill the screen more).
            if (!_isKitchenMode)
            {
                desiredSize = Mathf.Max(desiredSize, GameConstants.GRID_CAMERA_MIN_SIZE);
            }

            cam.orthographicSize = desiredSize;

            // Move camera right → grid appears shifted LEFT → frees right-side space for basket
            if (_cameraBasketOffset > 0f)
            {
                var pos = cam.transform.position;
                cam.transform.position = new Vector3(_cameraBasketOffset, pos.y, pos.z);
            }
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
            if (_gridData.GetCell(from).IsEmpty || _gridData.GetCell(to).IsEmpty) return;
            if (!GridData.AreAdjacent(from, to)) return;

            // Prevent swapping blockers (caisses) — play reject feedback
            var tileFrom = _gridData.GetTile(from.x, from.y) as Tile;
            var tileTo = _gridData.GetTile(to.x, to.y) as Tile;
            if ((tileFrom != null && tileFrom.IsBlocker) || (tileTo != null && tileTo.IsBlocker))
            {
                PlayBlockerRejectFeedback(from, tileFrom, to, tileTo);
                return;
            }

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
                !_gridData.GetCell(from).IsEmpty && !_gridData.GetCell(to).IsEmpty &&
                GridData.AreAdjacent(from, to))
            {
                // Prevent swapping blockers (caisses) — play reject feedback
                var qFrom = _gridData.GetTile(from.x, from.y) as Tile;
                var qTo = _gridData.GetTile(to.x, to.y) as Tile;
                if ((qFrom != null && qFrom.IsBlocker) || (qTo != null && qTo.IsBlocker))
                {
                    PlayBlockerRejectFeedback(from, qFrom, to, qTo);
                    _isProcessingQueue = false;
                    return;
                }
                StartCoroutine(PerformSwap(from, to));
            }

            _isProcessingQueue = false;
        }

        /// <summary>
        /// Plays reject feedback on blocker tiles involved in a failed swap attempt.
        /// </summary>
        private void PlayBlockerRejectFeedback(Vector2Int from, Tile tileFrom, Vector2Int to, Tile tileTo)
        {
            if (tileFrom != null && tileFrom.IsBlocker)
            {
                var view = _gridView.GetTileViewAt(from);
                view?.PlayBlockerReject();
            }
            if (tileTo != null && tileTo.IsBlocker)
            {
                var view = _gridView.GetTileViewAt(to);
                view?.PlayBlockerReject();
            }
        }

        private IEnumerator PerformSwap(Vector2Int from, Vector2Int to)
        {
            _isAnimating = true;
            LockInput(SwapLockOwner);

            // Any swap involving a SpecialTile is implicitly valid: the special
            // detonates after the swap regardless of whether a traditional match forms.
            var preTileFrom = _gridData.GetTile(from.x, from.y);
            var preTileTo = _gridData.GetTile(to.x, to.y);
            bool involvesSpecial = preTileFrom is SpecialTile || preTileTo is SpecialTile;

            // Validate swap: use SwapValidator if set (kitchen mode), else default match detection
            bool wouldCreateMatch = involvesSpecial || (SwapValidator != null
                ? SwapValidator(_gridData, from, to)
                : MatchDetector.WouldCreateMatch(_gridData, from, to));

            var _dbgFrom = _gridData.GetTile(from.x, from.y) as Tile;
            var _dbgTo = _gridData.GetTile(to.x, to.y) as Tile;
            Debug.Log($"[GridController] Swap ({from} → {to}): wouldCreateMatch={wouldCreateMatch}" +
                $" | From={_dbgFrom?.Type} To={_dbgTo?.Type}");

            // Get views
            var viewA = _gridView.GetTileViewAt(from);
            var viewB = _gridView.GetTileViewAt(to);

            // Swap data
            _gridData.SwapTiles(from, to);

            // Mark swapped positions dirty for MatchDetector's partial scan
            MatchDetector.MarkDirty(from);
            MatchDetector.MarkDirty(to);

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

                // Revert dirty marks since the grid is back to its pre-swap state
                MatchDetector.MarkDirty(from);
                MatchDetector.MarkDirty(to);

                // Update view mapping back
                _gridView.RemoveTileViewAt(from);
                _gridView.RemoveTileViewAt(to);
                if (viewA != null) _gridView.SetTileViewAt(from, viewA);
                if (viewB != null) _gridView.SetTileViewAt(to, viewB);

                // Kill lingering squash/stretch scale tweens before revert animation
                // PlaySwapSquashStretch lasts 0.45s but swap animation only 0.25s,
                // so the scale tween is still running and can interfere with revert visuals.
                if (viewA != null) viewA.KillAllTweens();
                if (viewB != null) viewB.KillAllTweens();

                // Bounce animation (shorter duration, same positions)
                posA = _gridView.GridToWorldPosition(from);
                posB = _gridView.GridToWorldPosition(to);

                tweenA = viewA?.AnimateSwap(posA, GameConstants.SWAP_DURATION * 0.5f);
                tweenB = viewB?.AnimateSwap(posB, GameConstants.SWAP_DURATION * 0.5f);

                while ((tweenA != null && tweenA.IsActive()) || (tweenB != null && tweenB.IsActive()))
                    yield return null;

                // Snap to exact grid positions to prevent DOTween float drift
                if (viewA != null) viewA.SetWorldPosition(posA);
                if (viewB != null) viewB.SetWorldPosition(posB);

                // Juice: shake feedback on invalid swap
                if (viewA != null) viewA.PlayInvalidSwapShake();
                if (viewB != null) viewB.PlayInvalidSwapShake();

                _isAnimating = false;
                UnlockInput(SwapLockOwner);
                yield break;
            }

            // Valid swap: Notify listeners (MarketGameManager/KitchenGameManager will handle cascades)
            Debug.Log($"[GridController] Valid swap complete ({from} → {to}). OnValidSwapComplete subscribers: {OnValidSwapComplete?.GetInvocationList()?.Length ?? 0}");
            // Turn-counter power-ups (Oeil de Mamie) listen for this; it had no
            // publisher before, so those power-ups never ticked.
            MamieCuisine.Core.GameEvents.Publish(new MamieCuisine.Core.GameEvents.SwapCompletedEvent());
            OnValidSwapComplete?.Invoke(from, to);

            if (OnValidSwapComplete != null)
            {
                // External manager handles cascades; it acquired its own input
                // lock synchronously inside the OnValidSwapComplete handler, so
                // releasing the swap lock here cannot open an input window.
                _isAnimating = false;
                UnlockInput(SwapLockOwner);
                yield break;
            }

            // Prototype mode (no external manager): apply gravity and unlock input
            if (_gravitySystem.HasEmptyCells())
                yield return StartCoroutine(_gravitySystem.ApplyGravity());

            _isAnimating = false;
            UnlockInput(SwapLockOwner);
        }

        /// <summary>
        /// Programmatically executes a swap (used by AI auto-play like MamieAdjoua).
        /// Bypasses swipe detection but follows the same validation + cascade flow.
        /// </summary>
        public void ExecuteSwap(Vector2Int from, Vector2Int to)
        {
            if (_isAnimating) return;
            if (!_gridData.IsValidPosition(from) || !_gridData.IsValidPosition(to)) return;
            if (_gridData.GetCell(from).IsEmpty || _gridData.GetCell(to).IsEmpty) return;
            if (!GridData.AreAdjacent(from, to)) return;

            StartCoroutine(PerformSwap(from, to));
        }

        #endregion

        #region Public Debug API

        /// <summary>
        /// Clears and regenerates the grid with current settings.
        /// </summary>
        public void RegenerateGrid()
        {
            if (_isAnimating) return;

            // Full grid rebuild — invalidate all MatchDetector caches
            MatchDetector.MarkAllDirty();

            _gridView.ClearGrid();
            _gridData = new GridData(_cols, _rows);
            _gridView.Initialize(_gridData, _poolManager);
            _gravitySystem = new GravitySystem(_gridData, _gridView, _poolManager);
            _gravitySystem.NumTileTypes = _numTileTypes;

            GenerateAndRender();
            AdjustCamera();

            OnGridDataRebuilt?.Invoke();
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
            LockInput(GravityLockOwner);

            yield return StartCoroutine(_gravitySystem.ApplyGravity());

            _isAnimating = false;
            UnlockInput(GravityLockOwner);
        }

        #endregion

        #region Power-Up Visual Sync

        /// <summary>
        /// Highlights tiles at the given positions with a pulsing animation.
        /// Used by Oeil de Mamie to show the best available move.
        /// </summary>
        public void HighlightTiles(Vector2Int[] positions, float duration)
        {
            HighlightTiles(positions, duration, new Color(1f, 0.85f, 0f));
        }

        public void HighlightTiles(Vector2Int[] positions, float duration, Color color)
        {
            if (_gridView == null || positions == null) return;

            foreach (var pos in positions)
            {
                var tileView = _gridView.GetTileViewAt(pos);
                if (tileView != null)
                {
                    tileView.AnimateHighlight(duration, color);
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
            var tween = view.AnimateMatchBurst(MamieCuisine.Utils.GameConstants.MATCH_BURST_DURATION);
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
                    RefreshTileViewAt(pos);
                }
            }
        }

        /// <summary>
        /// Recreates the TileView at a position to match GridData.
        /// Handles both regular Tile and SpecialTile (using companion Tile for visuals).
        /// Used by power-ups like Coup de Pouce de Mamie that mutate grid data
        /// to spawn special tiles outside the cascade pipeline.
        /// </summary>
        public void RefreshTileViewAt(Vector2Int pos)
        {
            if (_gridView == null || _gridData == null) return;

            var matchable = _gridData.GetTile(pos.x, pos.y);
            if (matchable == null) return;

            var existingView = _gridView.GetTileViewAt(pos);

            if (matchable is SpecialTile special)
            {
                // Release the old view (was a regular ingredient tile)
                if (existingView != null)
                {
                    _poolManager.ReleaseTile(existingView);
                    _gridView.SetTileViewAt(pos, null);
                }

                TileType visualType = SpecialTileFactory.GetTileTypeForSpecial(special.SpecialType);
                var companionTile = new Tile(visualType, pos);

                var view = _poolManager.GetTile();
                Color color = TileTypeHelper.GetColorForType(visualType);
                view.Initialize(companionTile, color, _gridView.CellSize);
                _gridView.AssignSprite(view, visualType);
                view.SetWorldPosition(_gridView.GridToWorldPosition(pos));
                view.gameObject.name = $"Tile_{visualType}_{pos.x}_{pos.y}";

                _gridView.SetTileViewAt(pos, view);
                view.SetAsSpecialTile(true);
                view.PlayStaggeredSpawn(0);
                return;
            }

            if (matchable is Tile tile && existingView != null)
            {
                _gridView.AssignSprite(existingView, tile.Type);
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

            // Targeting suspends the swipe lock so taps can be detected; held
            // lock owners re-apply automatically when targeting exits.
            // Swipes are blocked by the _isTargetingMode check in OnSwipeDetected.
            ApplyInputLockState();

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

            // Re-apply whatever locks other systems still hold (pause, popups…)
            ApplyInputLockState();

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

                // Re-apply whatever locks other systems still hold
                ApplyInputLockState();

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
            OnGridDataRebuilt = null;
        }
    }
}
