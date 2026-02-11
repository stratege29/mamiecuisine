using NUnit.Framework;
using UnityEngine;
using MamieCuisine.Gameplay;
using MamieCuisine.Core;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// EditMode unit tests for Tile and GridCell classes.
    /// Tests tile data model and grid cell management.
    /// </summary>
    [TestFixture]
    public class TileAndGridCellTests
    {
        #region Tile Tests

        [Test]
        public void Tile_Constructor_InitializesProperties()
        {
            var tile = new Tile(TileType.Tomate, new Vector2Int(3, 4));

            Assert.AreEqual(TileType.Tomate, tile.Type, "Type should be Tomate");
            Assert.AreEqual(new Vector2Int(3, 4), tile.GridPosition, "GridPosition should be (3,4)");
            Assert.IsFalse(tile.IsMatched, "IsMatched should default to false");
        }

        [Test]
        public void Tile_TileType_Property_ReturnsDisplayName()
        {
            var tile = new Tile(TileType.Oignon, Vector2Int.zero);
            Assert.AreEqual("Oignon", tile.TileType, "TileType (IMatchable) should return display name");
        }

        [Test]
        public void Tile_GridPosition_CanBeModified()
        {
            var tile = new Tile(TileType.Ail, new Vector2Int(1, 1));
            tile.GridPosition = new Vector2Int(5, 7);

            Assert.AreEqual(new Vector2Int(5, 7), tile.GridPosition, "GridPosition should update");
        }

        [Test]
        public void Tile_IsMatched_CanBeSet()
        {
            var tile = new Tile(TileType.Poisson, Vector2Int.zero);
            Assert.IsFalse(tile.IsMatched, "Should start as false");

            tile.IsMatched = true;
            Assert.IsTrue(tile.IsMatched, "Should be true after setting");

            tile.IsMatched = false;
            Assert.IsFalse(tile.IsMatched, "Should be false after resetting");
        }

        [Test]
        public void Tile_CanMatch_ReturnsTrueForValidTile()
        {
            var tile = new Tile(TileType.Viande, Vector2Int.zero);
            Assert.IsTrue(tile.CanMatch(), "Non-None, unmatched tile should be matchable");
        }

        [Test]
        public void Tile_CanMatch_ReturnsFalseForNone()
        {
            var tile = new Tile(TileType.None, Vector2Int.zero);
            Assert.IsFalse(tile.CanMatch(), "None type should not be matchable");
        }

        [Test]
        public void Tile_CanMatch_ReturnsFalseWhenMatched()
        {
            var tile = new Tile(TileType.BananePlantain, Vector2Int.zero);
            tile.IsMatched = true;

            Assert.IsFalse(tile.CanMatch(), "Already-matched tile should not be matchable again");
        }

        [Test]
        public void Tile_IMatchable_InterfaceFullyImplemented()
        {
            IMatchable matchable = new Tile(TileType.Attieke, new Vector2Int(2, 3));

            Assert.AreEqual("Attieke", matchable.TileType);
            Assert.AreEqual(new Vector2Int(2, 3), matchable.GridPosition);
            Assert.IsFalse(matchable.IsMatched);
            Assert.IsTrue(matchable.CanMatch());
        }

        #endregion

        #region GridCell Tests

        [Test]
        public void GridCell_Constructor_InitializesEmpty()
        {
            var cell = new GridCell(3, 5);

            Assert.AreEqual(3, cell.Col, "Col should be 3");
            Assert.AreEqual(5, cell.Row, "Row should be 5");
            Assert.IsTrue(cell.IsEmpty, "Cell should start empty");
            Assert.IsNull(cell.CurrentTile, "CurrentTile should be null");
        }

        [Test]
        public void GridCell_SetTile_AddsTileToCell()
        {
            var cell = new GridCell(2, 4);
            var tile = new Tile(TileType.Tomate, new Vector2Int(0, 0));

            cell.SetTile(tile);

            Assert.IsFalse(cell.IsEmpty, "Cell should not be empty after SetTile");
            Assert.AreEqual(tile, cell.CurrentTile, "CurrentTile should be the set tile");
        }

        [Test]
        public void GridCell_SetTile_UpdatesTileGridPosition()
        {
            var cell = new GridCell(7, 3);
            var tile = new Tile(TileType.Oignon, new Vector2Int(0, 0));

            cell.SetTile(tile);

            Assert.AreEqual(new Vector2Int(7, 3), tile.GridPosition,
                "Tile GridPosition should update to match cell position");
        }

        [Test]
        public void GridCell_SetTile_ReplacesExistingTile()
        {
            var cell = new GridCell(1, 1);
            var tile1 = new Tile(TileType.Ail, Vector2Int.zero);
            var tile2 = new Tile(TileType.Poisson, Vector2Int.zero);

            cell.SetTile(tile1);
            Assert.AreEqual(tile1, cell.CurrentTile, "First tile should be set");

            cell.SetTile(tile2);
            Assert.AreEqual(tile2, cell.CurrentTile, "Second tile should replace first");
            Assert.AreEqual(new Vector2Int(1, 1), tile2.GridPosition, "New tile position should update");
        }

        [Test]
        public void GridCell_ClearTile_RemovesTile()
        {
            var cell = new GridCell(4, 6);
            var tile = new Tile(TileType.Viande, Vector2Int.zero);

            cell.SetTile(tile);
            cell.ClearTile();

            Assert.IsTrue(cell.IsEmpty, "Cell should be empty after ClearTile");
            Assert.IsNull(cell.CurrentTile, "CurrentTile should be null after ClearTile");
        }

        [Test]
        public void GridCell_ClearTile_OnEmptyCell_DoesNotThrow()
        {
            var cell = new GridCell(0, 0);

            Assert.DoesNotThrow(() => cell.ClearTile(),
                "ClearTile on empty cell should not throw");
        }

        [Test]
        public void GridCell_IGridCell_InterfaceFullyImplemented()
        {
            IGridCell gridCell = new GridCell(5, 8);

            Assert.AreEqual(5, gridCell.Col);
            Assert.AreEqual(8, gridCell.Row);
            Assert.IsTrue(gridCell.IsEmpty);
            Assert.IsNull(gridCell.CurrentTile);

            var tile = new Tile(TileType.BananePlantain, Vector2Int.zero);
            gridCell.SetTile(tile);

            Assert.IsFalse(gridCell.IsEmpty);
            Assert.AreEqual(tile, gridCell.CurrentTile);

            gridCell.ClearTile();

            Assert.IsTrue(gridCell.IsEmpty);
        }

        [Test]
        public void GridCell_MultipleOperations_MaintainsConsistency()
        {
            var cell = new GridCell(3, 3);
            var tile1 = new Tile(TileType.Attieke, Vector2Int.zero);
            var tile2 = new Tile(TileType.Charbon, Vector2Int.zero);

            // Set, clear, set again
            cell.SetTile(tile1);
            Assert.AreEqual(tile1, cell.CurrentTile);

            cell.ClearTile();
            Assert.IsNull(cell.CurrentTile);

            cell.SetTile(tile2);
            Assert.AreEqual(tile2, cell.CurrentTile);
            Assert.AreEqual(new Vector2Int(3, 3), tile2.GridPosition);
        }

        #endregion

        #region Integration Tests

        [Test]
        public void TileAndGridCell_IntegrationTest()
        {
            // Create a cell and tile
            var cell = new GridCell(2, 5);
            var tile = new Tile(TileType.Tomate, new Vector2Int(0, 0));

            // Verify initial state
            Assert.IsTrue(cell.IsEmpty);
            Assert.AreEqual(Vector2Int.zero, tile.GridPosition);

            // Place tile in cell
            cell.SetTile(tile);

            // Verify both are updated correctly
            Assert.IsFalse(cell.IsEmpty);
            Assert.AreEqual(tile, cell.CurrentTile);
            Assert.AreEqual(new Vector2Int(2, 5), tile.GridPosition);

            // Match the tile
            tile.IsMatched = true;
            Assert.IsTrue(tile.IsMatched);
            Assert.IsFalse(tile.CanMatch());

            // Clear the cell
            cell.ClearTile();
            Assert.IsTrue(cell.IsEmpty);
            Assert.IsTrue(tile.IsMatched); // Tile state persists independently
        }

        #endregion
    }
}
