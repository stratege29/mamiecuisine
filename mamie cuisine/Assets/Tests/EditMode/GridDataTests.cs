using NUnit.Framework;
using UnityEngine;
using MamieCuisine.Gameplay;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// EditMode unit tests for GridData class.
    /// Tests grid initialization, cell access, tile management, and swapping.
    /// </summary>
    [TestFixture]
    public class GridDataTests
    {
        private GridData _grid;

        [SetUp]
        public void Setup()
        {
            _grid = new GridData(7, 8); // Market grid dimensions
        }

        #region Initialization Tests

        [Test]
        public void Constructor_InitializesGridDimensions()
        {
            Assert.AreEqual(7, _grid.Cols, "Cols should be 7");
            Assert.AreEqual(8, _grid.Rows, "Rows should be 8");
            Assert.AreEqual(56, _grid.TotalCells, "TotalCells should be 56");
        }

        [Test]
        public void Constructor_InitializesAllCellsEmpty()
        {
            for (int c = 0; c < _grid.Cols; c++)
            {
                for (int r = 0; r < _grid.Rows; r++)
                {
                    var cell = _grid.GetCell(c, r);
                    Assert.IsNotNull(cell, $"Cell at ({c},{r}) should not be null");
                    Assert.IsTrue(cell.IsEmpty, $"Cell at ({c},{r}) should be empty");
                }
            }
        }

        #endregion

        #region Position Validation Tests

        [Test]
        public void IsValidPosition_ValidPositions_ReturnsTrue()
        {
            Assert.IsTrue(_grid.IsValidPosition(0, 0), "Bottom-left corner should be valid");
            Assert.IsTrue(_grid.IsValidPosition(6, 7), "Top-right corner should be valid");
            Assert.IsTrue(_grid.IsValidPosition(3, 4), "Middle position should be valid");
        }

        [Test]
        public void IsValidPosition_InvalidPositions_ReturnsFalse()
        {
            Assert.IsFalse(_grid.IsValidPosition(-1, 0), "Negative col should be invalid");
            Assert.IsFalse(_grid.IsValidPosition(0, -1), "Negative row should be invalid");
            Assert.IsFalse(_grid.IsValidPosition(7, 0), "Col >= Cols should be invalid");
            Assert.IsFalse(_grid.IsValidPosition(0, 8), "Row >= Rows should be invalid");
            Assert.IsFalse(_grid.IsValidPosition(100, 100), "Far out of bounds should be invalid");
        }

        [Test]
        public void IsValidPosition_Vector2Int_WorksCorrectly()
        {
            Assert.IsTrue(_grid.IsValidPosition(new Vector2Int(3, 4)), "Valid Vector2Int should return true");
            Assert.IsFalse(_grid.IsValidPosition(new Vector2Int(-1, 5)), "Invalid Vector2Int should return false");
        }

        #endregion

        #region Cell Access Tests

        [Test]
        public void GetCell_ValidPosition_ReturnsCell()
        {
            var cell = _grid.GetCell(3, 4);
            Assert.IsNotNull(cell, "Cell should not be null");
            Assert.AreEqual(3, cell.Col, "Cell col should be 3");
            Assert.AreEqual(4, cell.Row, "Cell row should be 4");
        }

        [Test]
        public void GetCell_InvalidPosition_ReturnsNull()
        {
            var cell = _grid.GetCell(-1, 0);
            Assert.IsNull(cell, "Invalid position should return null");
        }

        [Test]
        public void GetCell_Vector2Int_WorksCorrectly()
        {
            var cell = _grid.GetCell(new Vector2Int(2, 3));
            Assert.IsNotNull(cell, "Cell should not be null");
            Assert.AreEqual(2, cell.Col, "Cell col should be 2");
            Assert.AreEqual(3, cell.Row, "Cell row should be 3");
        }

        #endregion

        #region Tile Management Tests

        [Test]
        public void SetTile_AddsTileToCell()
        {
            var tile = new Tile(TileType.Tomate, new Vector2Int(2, 3));
            _grid.SetTile(2, 3, tile);

            var cell = _grid.GetCell(2, 3);
            Assert.IsFalse(cell.IsEmpty, "Cell should not be empty after SetTile");
            Assert.AreEqual(tile, cell.CurrentTile, "CurrentTile should match set tile");
        }

        [Test]
        public void GetTile_ReturnsCorrectTile()
        {
            var tile = new Tile(TileType.Oignon, new Vector2Int(1, 2));
            _grid.SetTile(1, 2, tile);

            var retrieved = _grid.GetTile(1, 2);
            Assert.AreEqual(tile, retrieved, "GetTile should return the same tile");
        }

        [Test]
        public void GetTile_EmptyCell_ReturnsNull()
        {
            var tile = _grid.GetTile(0, 0);
            Assert.IsNull(tile, "GetTile on empty cell should return null");
        }

        [Test]
        public void ClearTile_RemovesTileFromCell()
        {
            var tile = new Tile(TileType.Ail, new Vector2Int(3, 3));
            _grid.SetTile(3, 3, tile);
            _grid.ClearTile(3, 3);

            var cell = _grid.GetCell(3, 3);
            Assert.IsTrue(cell.IsEmpty, "Cell should be empty after ClearTile");
            Assert.IsNull(cell.CurrentTile, "CurrentTile should be null after ClearTile");
        }

        #endregion

        #region Swap Tests

        [Test]
        public void SwapTiles_TwoOccupiedCells_SwapsCorrectly()
        {
            var tileA = new Tile(TileType.Tomate, new Vector2Int(0, 0));
            var tileB = new Tile(TileType.Oignon, new Vector2Int(1, 0));
            _grid.SetTile(0, 0, tileA);
            _grid.SetTile(1, 0, tileB);

            _grid.SwapTiles(new Vector2Int(0, 0), new Vector2Int(1, 0));

            Assert.AreEqual(tileB, _grid.GetTile(0, 0), "Tile B should now be at (0,0)");
            Assert.AreEqual(tileA, _grid.GetTile(1, 0), "Tile A should now be at (1,0)");
            Assert.AreEqual(new Vector2Int(0, 0), tileB.GridPosition, "Tile B GridPosition should update");
            Assert.AreEqual(new Vector2Int(1, 0), tileA.GridPosition, "Tile A GridPosition should update");
        }

        [Test]
        public void SwapTiles_OneEmptyCell_SwapsCorrectly()
        {
            var tile = new Tile(TileType.Poisson, new Vector2Int(2, 2));
            _grid.SetTile(2, 2, tile);

            _grid.SwapTiles(new Vector2Int(2, 2), new Vector2Int(3, 2));

            Assert.IsNull(_grid.GetTile(2, 2), "Original position should be empty");
            Assert.AreEqual(tile, _grid.GetTile(3, 2), "Tile should move to new position");
            Assert.AreEqual(new Vector2Int(3, 2), tile.GridPosition, "Tile GridPosition should update");
        }

        [Test]
        public void SwapTiles_BothEmpty_DoesNothing()
        {
            _grid.SwapTiles(new Vector2Int(0, 0), new Vector2Int(1, 0));

            Assert.IsNull(_grid.GetTile(0, 0), "Both cells should remain empty");
            Assert.IsNull(_grid.GetTile(1, 0), "Both cells should remain empty");
        }

        #endregion

        #region Adjacent Tests

        [Test]
        public void AreAdjacent_OrthogonalNeighbors_ReturnsTrue()
        {
            Assert.IsTrue(GridData.AreAdjacent(new Vector2Int(2, 2), new Vector2Int(3, 2)), "Right neighbor should be adjacent");
            Assert.IsTrue(GridData.AreAdjacent(new Vector2Int(2, 2), new Vector2Int(1, 2)), "Left neighbor should be adjacent");
            Assert.IsTrue(GridData.AreAdjacent(new Vector2Int(2, 2), new Vector2Int(2, 3)), "Top neighbor should be adjacent");
            Assert.IsTrue(GridData.AreAdjacent(new Vector2Int(2, 2), new Vector2Int(2, 1)), "Bottom neighbor should be adjacent");
        }

        [Test]
        public void AreAdjacent_DiagonalNeighbors_ReturnsFalse()
        {
            Assert.IsFalse(GridData.AreAdjacent(new Vector2Int(2, 2), new Vector2Int(3, 3)), "Diagonal should not be adjacent");
            Assert.IsFalse(GridData.AreAdjacent(new Vector2Int(2, 2), new Vector2Int(1, 1)), "Diagonal should not be adjacent");
        }

        [Test]
        public void AreAdjacent_SamePosition_ReturnsFalse()
        {
            Assert.IsFalse(GridData.AreAdjacent(new Vector2Int(2, 2), new Vector2Int(2, 2)), "Same position should not be adjacent");
        }

        [Test]
        public void AreAdjacent_FarApart_ReturnsFalse()
        {
            Assert.IsFalse(GridData.AreAdjacent(new Vector2Int(0, 0), new Vector2Int(5, 5)), "Far apart positions should not be adjacent");
        }

        #endregion

        #region Count Tests

        [Test]
        public void CountNonEmptyCells_EmptyGrid_ReturnsZero()
        {
            Assert.AreEqual(0, _grid.CountNonEmptyCells(), "Empty grid should have 0 non-empty cells");
        }

        [Test]
        public void CountNonEmptyCells_PartiallyFilled_ReturnsCorrectCount()
        {
            _grid.SetTile(0, 0, new Tile(TileType.Tomate, new Vector2Int(0, 0)));
            _grid.SetTile(1, 1, new Tile(TileType.Oignon, new Vector2Int(1, 1)));
            _grid.SetTile(2, 2, new Tile(TileType.Ail, new Vector2Int(2, 2)));

            Assert.AreEqual(3, _grid.CountNonEmptyCells(), "Grid should have 3 non-empty cells");
        }

        [Test]
        public void CountNonEmptyCells_FullyFilled_ReturnsTotal()
        {
            for (int c = 0; c < _grid.Cols; c++)
            {
                for (int r = 0; r < _grid.Rows; r++)
                {
                    _grid.SetTile(c, r, new Tile(TileType.Tomate, new Vector2Int(c, r)));
                }
            }

            Assert.AreEqual(56, _grid.CountNonEmptyCells(), "Fully filled grid should have 56 non-empty cells");
        }

        #endregion
    }
}
