using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay.Beverage
{
    /// <summary>
    /// Manages the tile grid for the Beverage stage.
    /// Delegates match detection to MatchDetector and cascade processing to CascadeController
    /// (shared with Market/Kitchen), while keeping Beverage-specific logic
    /// (shaped container grids, weighted ingredient spawning, container alignment).
    /// </summary>
    public class BeverageGridController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private BeverageGameManager _beverageManager;

        [Header("Grid Visual")]
        [SerializeField] private float _cellSize    = 0.60f;
        [SerializeField] private float _cellSpacing = 0.04f;

        private GridView              _gridView;
        private TilePoolManager       _poolManager;
        private SwipeInputManager     _swipeInput;
        private GravitySystem         _gravitySystem;
        private CascadeController     _cascadeController;
        private BeverageLiquidOverlay _liquidOverlay;
        private bool                  _isAnimating;

        // Camera state saved so we can restore on stage end
        private CameraClearFlags _savedClearFlags;
        private Color            _savedBgColor;

        // ────────────────────────────────────────────────────────────────

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.StageStartedEvent>(OnStageStarted);
            GameEvents.Subscribe<GameEvents.StageEndedEvent>(OnStageEnded);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.StageStartedEvent>(OnStageStarted);
            GameEvents.Unsubscribe<GameEvents.StageEndedEvent>(OnStageEnded);
            if (_swipeInput != null)
                _swipeInput.OnSwipeDetected -= OnSwipeDetected;
            if (_cascadeController != null)
                _cascadeController.OnTilesDestroyed -= OnCascadeTilesDestroyed;
        }

        private void OnStageStarted(GameEvents.StageStartedEvent evt)
        {
            if (evt.StageType == "Beverage")
                StartCoroutine(InitializeGridNextFrame());
        }

        private void OnStageEnded(GameEvents.StageEndedEvent evt)
        {
            if (evt.StageType != "Beverage") return;
            if (_swipeInput != null) _swipeInput.IsLocked = true;
            // Restore camera
            var cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags      = _savedClearFlags;
                cam.backgroundColor = _savedBgColor;
            }
        }

        // ────────────────────────────────────────────────────────────────
        //  Initialization
        // ────────────────────────────────────────────────────────────────

        /// <summary>Wait one frame so BeverageGameManager.Initialize() runs first.</summary>
        private IEnumerator InitializeGridNextFrame()
        {
            yield return null;

            if (_beverageManager == null)
                _beverageManager = GetComponentInParent<BeverageGameManager>();

            if (_beverageManager == null || !_beverageManager.IsActive)
            {
                Debug.LogError("[BeverageGridController] BeverageGameManager not active.");
                yield break;
            }

            var gridData = _beverageManager.Grid;
            if (gridData == null)
            {
                Debug.LogError("[BeverageGridController] GridData is null — BeverageGameManager not initialized.");
                yield break;
            }

            // Pool manager
            if (_poolManager == null)
            {
                _poolManager = gameObject.AddComponent<TilePoolManager>();
                _poolManager.Initialize();
            }

            // Grid view
            if (_gridView == null)
                _gridView = gameObject.AddComponent<GridView>();

            _gridView.SetCellSize(_cellSize, _cellSpacing);
            _gridView.Initialize(gridData, _poolManager);

            // Fill tiles (before alignment, data only — no view yet)
            FillBeverageGrid(gridData, _beverageManager.CurrentBeverage);

            // Align world position + scale to match the canvas ContainerSection
            AlignToContainerCanvas(gridData.Cols);

            // Render after alignment so cell size is final
            _gridView.RenderGrid();

            // Swipe input
            if (_swipeInput == null)
                _swipeInput = gameObject.AddComponent<SwipeInputManager>();

            _swipeInput.Initialize(_gridView);
            _swipeInput.OnSwipeDetected -= OnSwipeDetected;
            _swipeInput.OnSwipeDetected += OnSwipeDetected;
            _swipeInput.IsLocked = false;

            // Gravity (uses SpawnTileFunc for beverage refill)
            _gravitySystem = new GravitySystem(gridData, _gridView, _poolManager);
            _gravitySystem.SpawnTileFunc = (col, row) =>
            {
                var t = GetRefillType();
                return new Tile(t, new Vector2Int(col, row));
            };

            // Cascade controller (shared system — replaces inline cascade loop)
            _cascadeController = new CascadeController(gridData, _gridView, _poolManager, _gravitySystem);
            _cascadeController.OnTilesDestroyed += OnCascadeTilesDestroyed;

            // Liquid overlay — rising water visual on the grid
            if (_liquidOverlay == null)
                _liquidOverlay = gameObject.AddComponent<BeverageLiquidOverlay>();

            Color liquidColor = _beverageManager.CurrentBeverage != null
                ? _beverageManager.CurrentBeverage.liquidColor
                : Color.blue;
            _liquidOverlay.Initialize(_gridView, gridData, liquidColor);

            Debug.Log($"[BeverageGridController] Initialized — {gridData.Cols}x{gridData.Rows}");
        }

        // ────────────────────────────────────────────────────────────────
        //  Grid fill
        // ────────────────────────────────────────────────────────────────

        private void FillBeverageGrid(GridData grid, SO_BeverageData data)
        {
            var types   = new List<TileType>();
            var weights = new List<float>();

            // Recipe ingredients
            if (data?.ingredients != null && data.ingredients.Length > 0)
            {
                foreach (var ing in data.ingredients)
                {
                    types.Add((TileType)ing.tileType);
                    weights.Add(ing.spawnWeight > 0f ? ing.spawnWeight : 1f);
                }
            }
            else
            {
                // Fallback when no data assigned
                types.Add(TileType.BevSucre);
                types.Add(TileType.BevCitron);
                types.Add(TileType.BevMiel);
                weights.Add(1f); weights.Add(1f); weights.Add(1f);
            }

            // Fillers
            if (data?.fillerTypes != null && data.fillerSpawnWeight > 0f)
            {
                foreach (var filler in data.fillerTypes)
                {
                    types.Add((TileType)filler);
                    weights.Add(data.fillerSpawnWeight);
                }
            }

            // Power-ups
            float puW = data != null ? data.powerUpSpawnWeight : 0.10f;
            types.Add(TileType.Glacon);
            weights.Add(puW);
            if (data != null && data.isHot)
            {
                types.Add(TileType.Souffle);
                weights.Add(puW);
            }

            float[] cumulative = BuildCumulative(weights);

            for (int c = 0; c < grid.Cols; c++)
            for (int r = 0; r < grid.Rows; r++)
            {
                if (!grid.IsCellActive(c, r)) continue;
                var chosen = PickWeighted(types, cumulative);
                grid.SetTile(c, r, new Tile(chosen, new Vector2Int(c, r)));
            }
        }

        // ────────────────────────────────────────────────────────────────
        //  Input & swap
        // ────────────────────────────────────────────────────────────────

        private void OnSwipeDetected(Vector2Int from, Vector2Int to)
        {
            if (_isAnimating || !_beverageManager.IsActive) return;
            StartCoroutine(ProcessSwipe(from, to));
        }

        private IEnumerator ProcessSwipe(Vector2Int from, Vector2Int to)
        {
            _isAnimating = true;
            _swipeInput.IsLocked = true;

            var grid = _beverageManager.Grid;
            var cellFrom = grid.GetCell(from.x, from.y);
            var cellTo   = grid.GetCell(to.x, to.y);

            if (cellFrom == null || cellTo == null || cellFrom.IsEmpty || cellTo.IsEmpty)
            {
                _isAnimating = false;
                _swipeInput.IsLocked = false;
                yield break;
            }

            // Validate swap using shared MatchDetector
            bool wouldMatch = MatchDetector.WouldCreateMatch(grid, from, to);

            var viewFrom = _gridView.GetTileViewAt(from);
            var viewTo   = _gridView.GetTileViewAt(to);

            // Animate swap
            if (viewFrom != null && viewTo != null)
            {
                var destFrom = _gridView.GridToWorldPosition(to);
                var destTo   = _gridView.GridToWorldPosition(from);

                if (viewFrom != null) viewFrom.PlaySwapSquashStretch();
                if (viewTo != null)   viewTo.PlaySwapSquashStretch();
                var t1 = viewFrom.AnimateSwap(destFrom, GameConstants.SWAP_DURATION);
                var t2 = viewTo.AnimateSwap(destTo, GameConstants.SWAP_DURATION);
                while ((t1 != null && t1.IsActive()) || (t2 != null && t2.IsActive()))
                    yield return null;
            }

            grid.SwapTiles(from, to);
            _gridView.SetTileViewAt(to, viewFrom);
            _gridView.SetTileViewAt(from, viewTo);

            if (!wouldMatch)
            {
                // Bounce back — no match created
                grid.SwapTiles(from, to);
                _gridView.SetTileViewAt(from, viewFrom);
                _gridView.SetTileViewAt(to, viewTo);

                if (viewFrom != null && viewTo != null)
                {
                    var posA = _gridView.GridToWorldPosition(from);
                    var posB = _gridView.GridToWorldPosition(to);
                    var t1 = viewFrom.AnimateSwap(posA, GameConstants.SWAP_DURATION * 0.5f);
                    var t2 = viewTo.AnimateSwap(posB, GameConstants.SWAP_DURATION * 0.5f);
                    while ((t1 != null && t1.IsActive()) || (t2 != null && t2.IsActive()))
                        yield return null;
                }

                _isAnimating = false;
                _swipeInput.IsLocked = false;
                yield break;
            }

            // Valid swap — delegate cascade processing to shared CascadeController
            yield return StartCoroutine(_cascadeController.ProcessCascades());

            _isAnimating = false;
            _swipeInput.IsLocked = false;
        }

        // ────────────────────────────────────────────────────────────────
        //  Cascade callback — notify BeverageGameManager of destroyed tiles
        // ────────────────────────────────────────────────────────────────

        /// <summary>
        /// Called by CascadeController.OnTilesDestroyed for each cascade step.
        /// Routes tile destruction events to BeverageGameManager for recipe tracking,
        /// ice cube effects, and scoring.
        /// </summary>
        private void OnCascadeTilesDestroyed(List<Match> matches, int cascadeMultiplier)
        {
            int totalDestroyed = 0;
            var processedPositions = new HashSet<Vector2Int>();

            foreach (var match in matches)
            {
                foreach (var matchable in match.Tiles)
                {
                    if (processedPositions.Contains(matchable.GridPosition)) continue;
                    processedPositions.Add(matchable.GridPosition);

                    var tile = matchable as Tile;
                    if (tile == null) continue;

                    totalDestroyed++;

                    if (TileTypeHelper.IsIceCube(tile.Type))
                    {
                        _beverageManager.OnMatchDetected(tile.Type, 1, cascadeMultiplier - 1);
                    }
                    else if (TileTypeHelper.IsBeverageIngredient(tile.Type))
                    {
                        _beverageManager.OnIngredientMatched(tile.Type, 1);
                    }
                }
            }

            // Notify overall match event for scoring
            if (totalDestroyed > 0)
            {
                _beverageManager.OnMatchDetected(TileType.None, totalDestroyed, cascadeMultiplier - 1);
            }
        }

        // ────────────────────────────────────────────────────────────────
        //  Helpers
        // ────────────────────────────────────────────────────────────────

        private TileType GetRefillType()
        {
            var data = _beverageManager.CurrentBeverage;
            if (data?.ingredients != null && data.ingredients.Length > 0)
                return (TileType)data.ingredients[Random.Range(0, data.ingredients.Length)].tileType;
            return TileType.BevSucre;
        }

        private static float[] BuildCumulative(List<float> weights)
        {
            float total = 0f;
            foreach (var w in weights) total += w;
            float[] cum = new float[weights.Count];
            float sum = 0f;
            for (int i = 0; i < weights.Count; i++)
            {
                sum += weights[i];
                cum[i] = sum / total;
            }
            return cum;
        }

        private static TileType PickWeighted(List<TileType> types, float[] cumulative)
        {
            float roll = Random.value;
            for (int i = 0; i < cumulative.Length; i++)
                if (roll <= cumulative[i]) return types[i];
            return types[types.Count - 1];
        }

        /// <summary>
        /// Positions this GO at the canvas ContainerSection center in world space,
        /// and scales cellSize so the grid fits inside the container's pixel width.
        /// Falls back to camera fit if ContainerSection is not found.
        /// </summary>
        private void AlignToContainerCanvas(int gridCols)
        {
            var cam = Camera.main;
            if (cam == null || !cam.orthographic) return;

            // Dark solid background so world-space tiles are visible (no skybox)
            _savedClearFlags = cam.clearFlags;
            _savedBgColor    = cam.backgroundColor;
            cam.clearFlags      = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.04f, 0.08f, 1f);

            var containerObj = GameObject.Find("ContainerSection");
            if (containerObj != null)
            {
                var rt = containerObj.GetComponent<RectTransform>();
                if (rt != null)
                {
                    Vector3[] corners = new Vector3[4];
                    rt.GetWorldCorners(corners);

                    Vector3 pixelCenter = (corners[0] + corners[2]) / 2f;
                    float depth = Mathf.Abs(cam.transform.position.z);
                    Vector3 worldCenter = cam.ScreenToWorldPoint(
                        new Vector3(pixelCenter.x, pixelCenter.y, depth));
                    worldCenter.z = 0f;
                    transform.position = worldCenter;

                    float containerPixelW = Vector3.Distance(corners[0], corners[3]);
                    float worldPerPixel = (cam.orthographicSize * 2f * cam.aspect) / Screen.width;
                    float containerWorldW = containerPixelW * worldPerPixel;
                    float newCell = (containerWorldW / gridCols) * 0.88f;
                    _gridView.SetCellSize(Mathf.Max(newCell, 0.10f), newCell * 0.05f);
                    _gridView.Initialize(_beverageManager.Grid, _poolManager);

                    Debug.Log($"[BeverageGridController] Aligned to ContainerSection — " +
                              $"pos={worldCenter}, cellSize={newCell:F3}");
                    return;
                }
            }

            // Fallback: just fit the camera
            float h = _gridView.TotalHeight / 2f + 0.8f;
            float w = _gridView.TotalWidth  / 2f / cam.aspect + 0.8f;
            if (cam.orthographicSize < Mathf.Max(h, w))
                cam.orthographicSize = Mathf.Max(h, w);
        }
    }
}
