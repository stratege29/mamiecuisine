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
            bool anyMoved = true;

            // Repeat until stable (cascading gravity)
            while (anyMoved)
            {
                anyMoved = false;
                var tweens = new List<Tween>();
                var fallenViews = new List<TileView>();

                // For each column, shift tiles down into empty spaces
                // Caisses (blockers) are anchored: they don't fall, and tiles above them
                // fall into the segment below the caisse, not through it.
                for (int c = 0; c < _gridData.Cols; c++)
                {
                    int writeRow = 0; // next row to write to (from bottom)

                    for (int r = 0; r < _gridData.Rows; r++)
                    {
                        if (!_gridData.IsCellActive(c, r)) continue;
                        var cell = _gridData.GetCell(c, r);
                        if (cell == null || cell.IsEmpty) continue;

                        var tile = cell.CurrentTile as Tile;

                        // Caisses are anchored: reset writeRow to above the caisse
                        if (tile != null && tile.IsBlocker)
                        {
                            writeRow = r + 1;
                            continue;
                        }

                        if (r != writeRow)
                        {
                            // Move tile data down
                            cell.ClearTile();
                            _gridData.SetTile(c, writeRow, tile);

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

                            anyMoved = true;
                        }

                        writeRow++;
                    }
                }

                // Wait for all fall tweens to complete
                if (tweens.Count > 0)
                {
                    yield return WaitForTweens(tweens);
                    // Juice: bounce on landing
                    foreach (var v in fallenViews) v.PlayLandBounce();
                }

                // Spawn new tiles for empty cells in each column segment.
                // A "segment" is a contiguous run of active cells between blockers
                // (caisses) or grid boundaries. We fill the top empty portion of
                // each segment so that gaps below caisses are also refilled.
                var spawnTweens = new List<Tween>();
                var spawnedViews = new List<TileView>();

                for (int c = 0; c < _gridData.Cols; c++)
                {
                    // Walk the column and identify segments separated by blockers / inactive cells.
                    // For each segment, count contiguous empty rows at the top of that segment.
                    int segStart = 0;
                    while (segStart < _gridData.Rows)
                    {
                        // Skip inactive cells
                        if (!_gridData.IsCellActive(c, segStart)) { segStart++; continue; }

                        // Skip blockers — they mark segment boundaries
                        var startCell = _gridData.GetCell(c, segStart);
                        if (startCell != null && !startCell.IsEmpty)
                        {
                            var startTile = startCell.CurrentTile as Tile;
                            if (startTile != null && startTile.IsBlocker) { segStart++; continue; }
                        }

                        // Find the end of this segment (up to next blocker, inactive cell, or grid edge)
                        int segEnd = segStart;
                        while (segEnd < _gridData.Rows)
                        {
                            if (!_gridData.IsCellActive(c, segEnd)) break;
                            var sc = _gridData.GetCell(c, segEnd);
                            if (sc != null && !sc.IsEmpty)
                            {
                                var st = sc.CurrentTile as Tile;
                                if (st != null && st.IsBlocker) break;
                            }
                            segEnd++;
                        }
                        // Segment covers rows [segStart, segEnd)

                        // Count contiguous empty cells at the TOP of this segment
                        int emptyCount = 0;
                        for (int r = segEnd - 1; r >= segStart; r--)
                        {
                            var cell = _gridData.GetCell(c, r);
                            if (cell != null && cell.IsEmpty)
                                emptyCount++;
                            else
                                break;
                        }

                        // Spawn into each empty row (drop from above the segment top)
                        for (int i = 0; i < emptyCount; i++)
                        {
                            int row = (segEnd - emptyCount) + i;
                            SpawnTileAt(c, row, emptyCount - i, spawnTweens, spawnedViews);
                            anyMoved = true;
                        }

                        segStart = segEnd;
                    }
                }

                if (spawnTweens.Count > 0)
                {
                    yield return WaitForTweens(spawnTweens);
                    // Juice: bounce on landing for spawned tiles
                    foreach (var v in spawnedViews) v.PlayLandBounce();
                }
            }
        }

        private void SpawnTileAt(int col, int row, int dropDistance, List<Tween> tweens, List<TileView> spawnedViews = null)
        {
            Tile tile;
            if (SpawnTileFunc != null)
            {
                tile = SpawnTileFunc(col, row);
            }
            else if (_recipeIngredients != null && _recipeIngredients.Length > 0)
            {
                tile = GridGenerator.CreateRandomTile(col, row, _recipeIngredients);
            }
            else
            {
                tile = GridGenerator.CreateRandomTile(col, row, _numTileTypes);
            }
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
