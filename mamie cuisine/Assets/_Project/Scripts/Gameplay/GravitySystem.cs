using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Handles tile gravity (falling) and spawning new tiles from the top.
    /// After tiles are removed, call ApplyGravity() to fill gaps.
    /// </summary>
    public class GravitySystem
    {
        private readonly GridData _gridData;
        private readonly GridView _gridView;
        private readonly TilePoolManager _poolManager;
        private int _numTileTypes = 3;
        private TileType[] _recipeIngredients;

        public int NumTileTypes
        {
            get => _numTileTypes;
            set => _numTileTypes = Mathf.Clamp(value, 1, 7);
        }

        /// <summary>
        /// When set, gravity spawns only these specific ingredient types
        /// instead of the first N types by index. Used by the market phase
        /// to ensure spawned tiles match the recipe ingredients.
        /// </summary>
        public TileType[] RecipeIngredients
        {
            get => _recipeIngredients;
            set => _recipeIngredients = value;
        }

        /// <summary>
        /// Probability (0-1) that a spawned tile is a caisse instead of an ingredient.
        /// Set by MarketGameManager based on initial caisse count / total cells.
        /// </summary>
        public float CaisseSpawnRatio { get; set; }

        /// <summary>Health for newly spawned caisses.</summary>
        public int CaisseSpawnHealth { get; set; } = 1;

        /// <summary>
        /// Optional custom tile spawn function for gravity refill.
        /// When set, overrides the default ingredient-only spawning.
        /// Used by kitchen/Mamie phases to spawn a mix of ingredients and fillers
        /// via KitchenGridGenerator.CreateKitchenSpawnTile.
        /// Signature: (col, row) => Tile
        /// </summary>
        public System.Func<int, int, Tile> SpawnTileFunc { get; set; }

        public GravitySystem(GridData gridData, GridView gridView, TilePoolManager poolManager)
        {
            _gridData = gridData;
            _gridView = gridView;
            _poolManager = poolManager;
        }

        /// <summary>
        /// Returns true if any cell in the grid is empty.
        /// </summary>
        public bool HasEmptyCells()
        {
            for (int c = 0; c < _gridData.Cols; c++)
                for (int r = 0; r < _gridData.Rows; r++)
                {
                    if (!_gridData.IsCellActive(c, r)) continue;
                    var cell = _gridData.GetCell(c, r);
                    if (cell != null && cell.IsEmpty)
                        return true;
                }
            return false;
        }

        /// <summary>
        /// Main gravity pass: shift tiles down, animate falling, spawn new tiles at top.
        /// Returns a coroutine that completes when all animations finish.
        /// </summary>
        public IEnumerator ApplyGravity()
        {
            // Debug.Log("[GravitySystem] ApplyGravity START");
            const int MAX_ITERATIONS = 30;
            int iteration = 0;
            bool anyMoved = true;

            // Repeat until stable (cascading gravity)
            while (anyMoved && iteration < MAX_ITERATIONS)
            {
                iteration++;
                anyMoved = false;
                var tweens = new List<Tween>();
                var fallenViews = new List<TileView>();

                // ── Phase 1: Compact tiles downward ──
                for (int c = 0; c < _gridData.Cols; c++)
                {
                    int writeRow = 0;

                    for (int r = 0; r < _gridData.Rows; r++)
                    {
                        if (!_gridData.IsCellActive(c, r))
                        {
                            // Inactive cells act as floors — reset writeRow above them
                            writeRow = r + 1;
                            continue;
                        }

                        var cell = _gridData.GetCell(c, r);
                        if (cell == null || cell.IsEmpty) continue;

                        var matchable = cell.CurrentTile;
                        var tile = matchable as Tile;

                        // Caisses are anchored: reset writeRow to above the caisse
                        if (tile != null && tile.IsBlocker)
                        {
                            writeRow = r + 1;
                            continue;
                        }

                        if (r != writeRow)
                        {
                            // Move tile data down (use matchable, not tile, to preserve SpecialTiles)
                            cell.ClearTile();
                            _gridData.SetTile(c, writeRow, matchable);

                            // Move view
                            var oldPos = new Vector2Int(c, r);
                            var newPos = new Vector2Int(c, writeRow);
                            var view = _gridView.GetTileViewAt(oldPos);

                            if (view != null)
                            {
                                _gridView.RemoveTileViewAt(oldPos);
                                _gridView.SetTileViewAt(newPos, view);

                                Vector3 targetWorld = _gridView.GridToWorldPosition(newPos);
                                float distance = Mathf.Abs(r - writeRow);
                                float duration = distance / GameConstants.TILE_FALL_SPEED;
                                tweens.Add(view.AnimateMoveTo(targetWorld, duration));
                                fallenViews.Add(view);
                            }
                            else if (tile != null)
                            {
                                // Data/view desync — create a repair view
                                CreateRepairView(tile, newPos);
                            }

                            anyMoved = true;
                        }
                        else
                        {
                            // Tile stays in place — verify it has a view
                            var stayPos = new Vector2Int(c, r);
                            if (_gridView.GetTileViewAt(stayPos) == null && tile != null)
                            {
                                CreateRepairView(tile, stayPos);
                            }
                        }

                        writeRow++;
                    }
                }

                // Wait for all fall tweens to complete, then snap to exact positions
                if (tweens.Count > 0)
                {
                    yield return WaitForTweens(tweens);
                    // Snap all fallen views to their exact grid positions.
                    // Tweens with SetAutoKill can complete mid-frame, leaving views
                    // a fraction off their target. Force exact placement.
                    SnapAllViewsToGridPositions();
                    foreach (var v in fallenViews) v.PlayLandBounce();
                }

                // ── Phase 2: Spawn new tiles into ALL empty cells ──
                // Simple approach: scan every cell, fill every empty one.
                // Group by column to calculate drop distances.
                var spawnTweens = new List<Tween>();
                var spawnedViews = new List<TileView>();

                for (int c = 0; c < _gridData.Cols; c++)
                {
                    // Collect all empty positions in this column, per segment
                    // A segment is bounded by blockers or inactive cells
                    int emptyRunStart = -1;
                    int emptyRunCount = 0;

                    for (int r = _gridData.Rows - 1; r >= -1; r--)
                    {
                        bool isEmpty = false;

                        if (r >= 0 && _gridData.IsCellActive(c, r))
                        {
                            var cell = _gridData.GetCell(c, r);
                            isEmpty = (cell != null && cell.IsEmpty);
                        }

                        if (isEmpty)
                        {
                            if (emptyRunStart < 0) emptyRunStart = r;
                            emptyRunCount++;
                        }
                        else
                        {
                            // End of an empty run — spawn tiles into it.
                            // Every tile in the run gets the SAME drop distance
                            // (the run length): start rows are then distinct
                            // (spawnRow + N) and durations identical, so the
                            // column falls in formation. The old `i + 1` made
                            // (spawnRow + dropDist) collapse to the same start
                            // row for every tile — all sprites stacked on one
                            // point, departing at different speeds and visibly
                            // passing through each other.
                            if (emptyRunCount > 0)
                            {
                                for (int i = 0; i < emptyRunCount; i++)
                                {
                                    int spawnRow = emptyRunStart - i;
                                    SpawnTileAt(c, spawnRow, emptyRunCount, spawnTweens, spawnedViews);
                                    anyMoved = true;
                                }
                                emptyRunCount = 0;
                                emptyRunStart = -1;
                            }
                        }
                    }
                }

                if (spawnTweens.Count > 0)
                {
                    yield return WaitForTweens(spawnTweens);
                    SnapAllViewsToGridPositions();
                    foreach (var v in spawnedViews) v.PlayLandBounce();
                }
            }

            if (iteration >= MAX_ITERATIONS)
            {
                Debug.LogWarning($"[GravitySystem] Reached max iterations ({MAX_ITERATIONS}).");
            }

            // ── Safety net: force-fill any remaining empty cells ──
            ForceFillEmptyCells();
            // Debug.Log("[GravitySystem] ApplyGravity END");
        }

        /// <summary>
        /// Absolute last resort: if any active cell is still empty after gravity,
        /// spawn a tile directly (no animation). Logs a warning for each cell filled.
        /// </summary>
        private void ForceFillEmptyCells()
        {
            // Debug.Log("[GravitySystem] ForceFillEmptyCells START");
            int issuesFound = 0;

            for (int c = 0; c < _gridData.Cols; c++)
            {
                for (int r = 0; r < _gridData.Rows; r++)
                {
                    if (!_gridData.IsCellActive(c, r)) continue;
                    var cell = _gridData.GetCell(c, r);

                    if (cell == null || cell.IsEmpty)
                    {
                        // Cell is empty — force-spawn a tile
                        Tile tile = CreateTile(c, r);
                        _gridData.SetTile(c, r, tile);

                        var view = _poolManager.GetTile();
                        Color color = GetColorForType(tile.Type);
                        view.Initialize(tile, color, _gridView.CellSize);
                        _gridView.AssignSprite(view, tile.Type);

                        var pos = new Vector2Int(c, r);
                        view.SetWorldPosition(_gridView.GridToWorldPosition(pos));
                        _gridView.SetTileViewAt(pos, view);

                        // Without this the force-filled tile is invisible to the
                        // next partial match scan (its row/col stays "clean").
                        MatchDetector.MarkDirty(pos);

                        Debug.LogWarning($"[GravitySystem] FORCE-FILLED empty cell at ({c},{r}) with {tile.Type}");
                        issuesFound++;
                        continue;
                    }

                    var tileData = cell.CurrentTile as Tile;
                    if (tileData == null) continue;

                    var viewPos = new Vector2Int(c, r);
                    var tileView = _gridView.GetTileViewAt(viewPos);

                    if (tileView == null)
                    {
                        CreateRepairView(tileData, viewPos);
                        issuesFound++;
                        continue;
                    }

                    // ── Comprehensive invisibility checks ──
                    bool repaired = false;
                    var sr = tileView.GetComponent<SpriteRenderer>();

                    // Check 1: GameObject deactivated
                    if (!tileView.gameObject.activeSelf)
                    {
                        Debug.LogWarning($"[GravitySystem] ({c},{r}) gameObject INACTIVE — reactivating");
                        tileView.gameObject.SetActive(true);
                        repaired = true;
                    }

                    // Check 2: Scale zero
                    if (tileView.transform.localScale.sqrMagnitude < 0.001f)
                    {
                        Debug.LogWarning($"[GravitySystem] ({c},{r}) scale ZERO — repairing");
                        repaired = true;
                    }

                    // Check 3: Alpha zero
                    if (sr != null && sr.color.a < 0.01f)
                    {
                        Debug.LogWarning($"[GravitySystem] ({c},{r}) alpha ZERO ({sr.color.a}) — repairing");
                        repaired = true;
                    }

                    // Check 4: SpriteRenderer disabled
                    if (sr != null && !sr.enabled)
                    {
                        Debug.LogWarning($"[GravitySystem] ({c},{r}) SpriteRenderer DISABLED — enabling");
                        sr.enabled = true;
                        repaired = true;
                    }

                    // Check 5: Sprite null
                    if (sr != null && sr.sprite == null)
                    {
                        Debug.LogWarning($"[GravitySystem] ({c},{r}) sprite NULL — repairing");
                        repaired = true;
                    }

                    // Check 6: World position mismatch (threshold = 10% of cell size)
                    Vector3 expectedPos = _gridView.GridToWorldPosition(viewPos);
                    float posDelta = Vector3.Distance(tileView.transform.position, expectedPos);
                    if (posDelta > _gridView.CellSize * 0.1f)
                    {
                        Debug.LogWarning($"[GravitySystem] ({c},{r}) position WRONG: delta={posDelta:F2} — snapping to correct position");
                        repaired = true;
                    }

                    if (repaired)
                    {
                        tileView.KillAllTweens();
                        DOTween.Kill(tileView.transform, false);
                        tileView.gameObject.SetActive(true);
                        Color color = GetColorForType(tileData.Type);
                        tileView.Initialize(tileData, color, _gridView.CellSize);
                        _gridView.AssignSprite(tileView, tileData.Type);
                        tileView.SetWorldPosition(expectedPos);
                        issuesFound++;
                    }
                }
            }

            if (issuesFound > 0)
                Debug.LogWarning($"[GravitySystem] ForceFillEmptyCells fixed {issuesFound} issues");
        }

        /// <summary>
        /// Forces every tracked view to its exact grid world position.
        /// Fixes sub-pixel drift from DOTween auto-kill timing.
        /// </summary>
        private void SnapAllViewsToGridPositions()
        {
            for (int c = 0; c < _gridData.Cols; c++)
            {
                for (int r = 0; r < _gridData.Rows; r++)
                {
                    if (!_gridData.IsCellActive(c, r)) continue;
                    var pos = new Vector2Int(c, r);
                    var view = _gridView.GetTileViewAt(pos);
                    if (view == null) continue;

                    Vector3 expected = _gridView.GridToWorldPosition(pos);
                    view.SetWorldPosition(expected);
                }
            }
        }

        private void SpawnTileAt(int col, int row, int dropDistance, List<Tween> tweens, List<TileView> spawnedViews = null)
        {
            Tile tile = CreateTile(col, row);
            _gridData.SetTile(col, row, tile);

            var view = _poolManager.GetTile();
            Color color = GetColorForType(tile.Type);
            view.Initialize(tile, color, _gridView.CellSize);
            _gridView.AssignSprite(view, tile.Type);

            // Start above the grid
            Vector3 targetPos = _gridView.GridToWorldPosition(col, row);
            Vector3 startPos = _gridView.GridToWorldPosition(col, row + dropDistance);
            view.SetWorldPosition(startPos);

            _gridView.SetTileViewAt(new Vector2Int(col, row), view);

            float duration = dropDistance / GameConstants.TILE_FALL_SPEED;
            tweens.Add(view.AnimateMoveTo(targetPos, duration));
            spawnedViews?.Add(view);
        }

        /// <summary>
        /// Creates a tile using the configured spawn strategy.
        /// </summary>
        private Tile CreateTile(int col, int row)
        {
            // Chance to spawn a caisse instead of a regular tile
            if (CaisseSpawnRatio > 0f && Random.value < CaisseSpawnRatio)
            {
                return Tile.CreateCaisse(new Vector2Int(col, row), CaisseSpawnHealth);
            }

            if (SpawnTileFunc != null)
            {
                var tile = SpawnTileFunc(col, row);
                if (tile != null) return tile;
                // Fallback if SpawnTileFunc returns null
                Debug.LogWarning($"[GravitySystem] SpawnTileFunc returned null at ({col},{row}), using fallback");
            }

            if (_recipeIngredients != null && _recipeIngredients.Length > 0)
                return GridGenerator.CreateRandomTile(col, row, _recipeIngredients);

            return GridGenerator.CreateRandomTile(col, row, _numTileTypes);
        }

        /// <summary>
        /// Creates a view for a tile that has data but no view (desync repair).
        /// </summary>
        private void CreateRepairView(Tile tile, Vector2Int pos)
        {
            var repairView = _poolManager.GetTile();
            Color color = GetColorForType(tile.Type);
            repairView.Initialize(tile, color, _gridView.CellSize);
            _gridView.AssignSprite(repairView, tile.Type);
            repairView.SetWorldPosition(_gridView.GridToWorldPosition(pos));
            _gridView.SetTileViewAt(pos, repairView);
            Debug.LogWarning($"[GravitySystem] Repaired missing view at ({pos.x},{pos.y}) for {tile.Type}");
        }

        /// <summary>
        /// Yields until all tweens in the list have finished.
        /// </summary>
        private static IEnumerator WaitForTweens(List<Tween> tweens)
        {
            bool anyActive = true;
            while (anyActive)
            {
                anyActive = false;
                for (int i = 0; i < tweens.Count; i++)
                {
                    if (tweens[i] != null && tweens[i].IsActive())
                    {
                        anyActive = true;
                        break;
                    }
                }
                if (anyActive) yield return null;
            }
        }

        private static Color GetColorForType(TileType type)
        {
            return TileTypeHelper.GetColorForType(type);
        }
    }
}
