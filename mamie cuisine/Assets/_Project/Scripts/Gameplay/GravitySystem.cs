using System.Collections;
using System.Collections.Generic;
using UnityEngine;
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
                    if (_gridData.GetCell(c, r).IsEmpty)
                        return true;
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
                var animations = new List<IEnumerator>();

                // For each column, shift tiles down into empty spaces
                for (int c = 0; c < _gridData.Cols; c++)
                {
                    int writeRow = 0; // next row to write to (from bottom)

                    for (int r = 0; r < _gridData.Rows; r++)
                    {
                        var cell = _gridData.GetCell(c, r);
                        if (cell.IsEmpty) continue;

                        if (r != writeRow)
                        {
                            // Move tile data down
                            var tile = cell.CurrentTile;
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
                                animations.Add(view.AnimateMoveTo(targetWorld, duration));
                            }

                            anyMoved = true;
                        }

                        writeRow++;
                    }
                }

                // Run all fall animations simultaneously
                if (animations.Count > 0)
                    yield return RunParallel(animations);

                // Spawn new tiles for remaining empty cells at top
                var spawnAnimations = new List<IEnumerator>();

                for (int c = 0; c < _gridData.Cols; c++)
                {
                    int emptyCount = 0;
                    for (int r = _gridData.Rows - 1; r >= 0; r--)
                    {
                        if (!_gridData.GetCell(c, r).IsEmpty) break;
                        emptyCount++;
                    }

                    for (int i = 0; i < emptyCount; i++)
                    {
                        int row = _gridData.Rows - emptyCount + i;
                        SpawnTileAt(c, row, emptyCount - i, spawnAnimations);
                        anyMoved = true;
                    }
                }

                if (spawnAnimations.Count > 0)
                    yield return RunParallel(spawnAnimations);
            }
        }

        private void SpawnTileAt(int col, int row, int dropDistance, List<IEnumerator> animations)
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
            animations.Add(view.AnimateMoveTo(targetPos, duration));
        }

        /// <summary>
        /// Runs multiple coroutines in parallel and waits for all to complete.
        /// Must be used inside a MonoBehaviour coroutine context.
        /// </summary>
        private static IEnumerator RunParallel(List<IEnumerator> coroutines)
        {
            // Manual tick all coroutines each frame until all complete
            while (coroutines.Count > 0)
            {
                for (int i = coroutines.Count - 1; i >= 0; i--)
                {
                    if (!coroutines[i].MoveNext())
                        coroutines.RemoveAt(i);
                }
                yield return null;
            }
        }

        private static Color GetColorForType(TileType type)
        {
            return TileTypeHelper.GetColorForType(type);
        }
    }
}
