using NUnit.Framework;
using UnityEngine;
using MamieCuisine.Gameplay;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// EditMode unit tests for GridGenerator class.
    /// Tests random grid filling and initial match prevention logic.
    /// </summary>
    [TestFixture]
    public class GridGeneratorTests
    {
        #region FillGrid Tests

        [Test]
        public void FillGrid_FillsAllCells()
        {
            var grid = new GridData(7, 8);
            GridGenerator.FillGrid(grid, 3);

            Assert.AreEqual(56, grid.CountNonEmptyCells(), "All 56 cells should be filled");
        }

        [Test]
        public void FillGrid_UsesOnlySpecifiedTileTypes()
        {
            var grid = new GridData(7, 8);
            GridGenerator.FillGrid(grid, 3); // Only Tomate, Oignon, Ail

            for (int c = 0; c < grid.Cols; c++)
            {
                for (int r = 0; r < grid.Rows; r++)
                {
                    var tile = grid.GetTile(c, r) as Tile;
                    Assert.IsNotNull(tile, $"Tile at ({c},{r}) should not be null");
                    int typeValue = (int)tile.Type;
                    Assert.IsTrue(typeValue >= 1 && typeValue <= 3,
                        $"Tile type at ({c},{r}) should be 1-3, but was {typeValue}");
                }
            }
        }

        [Test]
        public void FillGrid_NoHorizontalMatches()
        {
            var grid = new GridData(7, 8);
            GridGenerator.FillGrid(grid, 3);

            // Check all horizontal sequences
            for (int r = 0; r < grid.Rows; r++)
            {
                for (int c = 0; c < grid.Cols - 2; c++)
                {
                    var tile1 = grid.GetTile(c, r) as Tile;
                    var tile2 = grid.GetTile(c + 1, r) as Tile;
                    var tile3 = grid.GetTile(c + 2, r) as Tile;

                    bool hasMatch = (tile1.Type == tile2.Type && tile2.Type == tile3.Type);
                    Assert.IsFalse(hasMatch,
                        $"Found horizontal match at row {r}, cols {c}-{c + 2}: {tile1.Type}");
                }
            }
        }

        [Test]
        public void FillGrid_NoVerticalMatches()
        {
            var grid = new GridData(7, 8);
            GridGenerator.FillGrid(grid, 3);

            // Check all vertical sequences
            for (int c = 0; c < grid.Cols; c++)
            {
                for (int r = 0; r < grid.Rows - 2; r++)
                {
                    var tile1 = grid.GetTile(c, r) as Tile;
                    var tile2 = grid.GetTile(c, r + 1) as Tile;
                    var tile3 = grid.GetTile(c, r + 2) as Tile;

                    bool hasMatch = (tile1.Type == tile2.Type && tile2.Type == tile3.Type);
                    Assert.IsFalse(hasMatch,
                        $"Found vertical match at col {c}, rows {r}-{r + 2}: {tile1.Type}");
                }
            }
        }

        [Test]
        public void FillGrid_WithDifferentTileTypeCounts_NoMatches()
        {
            // Note: numTypes < 3 makes match-free grids mathematically impossible
            int[] tileTypeCounts = { 3, 4, 5, 6, 7 };

            foreach (int numTypes in tileTypeCounts)
            {
                var grid = new GridData(7, 8);
                GridGenerator.FillGrid(grid, numTypes);

                // Verify no horizontal matches
                for (int r = 0; r < grid.Rows; r++)
                {
                    for (int c = 0; c < grid.Cols - 2; c++)
                    {
                        var t1 = (grid.GetTile(c, r) as Tile).Type;
                        var t2 = (grid.GetTile(c + 1, r) as Tile).Type;
                        var t3 = (grid.GetTile(c + 2, r) as Tile).Type;
                        Assert.IsFalse(t1 == t2 && t2 == t3,
                            $"Horizontal match with {numTypes} types at row {r}, col {c}");
                    }
                }

                // Verify no vertical matches
                for (int c = 0; c < grid.Cols; c++)
                {
                    for (int r = 0; r < grid.Rows - 2; r++)
                    {
                        var t1 = (grid.GetTile(c, r) as Tile).Type;
                        var t2 = (grid.GetTile(c, r + 1) as Tile).Type;
                        var t3 = (grid.GetTile(c, r + 2) as Tile).Type;
                        Assert.IsFalse(t1 == t2 && t2 == t3,
                            $"Vertical match with {numTypes} types at col {c}, row {r}");
                    }
                }
            }
        }

        [Test]
        public void FillGrid_KitchenGrid_NoMatches()
        {
            var grid = new GridData(6, 7); // Kitchen dimensions
            GridGenerator.FillGrid(grid, 3);

            Assert.AreEqual(42, grid.CountNonEmptyCells(), "All 42 cells should be filled");

            // No horizontal matches
            for (int r = 0; r < grid.Rows; r++)
            {
                for (int c = 0; c < grid.Cols - 2; c++)
                {
                    var t1 = (grid.GetTile(c, r) as Tile).Type;
                    var t2 = (grid.GetTile(c + 1, r) as Tile).Type;
                    var t3 = (grid.GetTile(c + 2, r) as Tile).Type;
                    Assert.IsFalse(t1 == t2 && t2 == t3, "No horizontal matches in kitchen grid");
                }
            }

            // No vertical matches
            for (int c = 0; c < grid.Cols; c++)
            {
                for (int r = 0; r < grid.Rows - 2; r++)
                {
                    var t1 = (grid.GetTile(c, r) as Tile).Type;
                    var t2 = (grid.GetTile(c, r + 1) as Tile).Type;
                    var t3 = (grid.GetTile(c, r + 2) as Tile).Type;
                    Assert.IsFalse(t1 == t2 && t2 == t3, "No vertical matches in kitchen grid");
                }
            }
        }

        #endregion

        #region CreateRandomTile Tests

        [Test]
        public void CreateRandomTile_CreatesValidTile()
        {
            var tile = GridGenerator.CreateRandomTile(5, 3, 4);

            Assert.IsNotNull(tile, "Created tile should not be null");
            Assert.AreEqual(new Vector2Int(5, 3), tile.GridPosition, "Tile should have correct grid position");
            int typeValue = (int)tile.Type;
            Assert.IsTrue(typeValue >= 1 && typeValue <= 4, "Tile type should be within specified range");
        }

        [Test]
        public void CreateRandomTile_MultipleInvocations_ProducesDifferentTypes()
        {
            var types = new System.Collections.Generic.HashSet<TileType>();

            // Create 20 tiles, should see variety with 3 types
            for (int i = 0; i < 20; i++)
            {
                var tile = GridGenerator.CreateRandomTile(0, 0, 3);
                types.Add(tile.Type);
            }

            Assert.GreaterOrEqual(types.Count, 2,
                "Should produce at least 2 different types in 20 tiles (randomness check)");
        }

        #endregion

        #region Edge Case Tests

        [Test]
        public void FillGrid_SmallGrid_NoMatches()
        {
            var grid = new GridData(3, 3);
            GridGenerator.FillGrid(grid, 3);

            Assert.AreEqual(9, grid.CountNonEmptyCells(), "All 9 cells should be filled");

            // Check horizontal
            for (int r = 0; r < 3; r++)
            {
                var t1 = (grid.GetTile(0, r) as Tile).Type;
                var t2 = (grid.GetTile(1, r) as Tile).Type;
                var t3 = (grid.GetTile(2, r) as Tile).Type;
                Assert.IsFalse(t1 == t2 && t2 == t3, "No horizontal matches");
            }

            // Check vertical
            for (int c = 0; c < 3; c++)
            {
                var t1 = (grid.GetTile(c, 0) as Tile).Type;
                var t2 = (grid.GetTile(c, 1) as Tile).Type;
                var t3 = (grid.GetTile(c, 2) as Tile).Type;
                Assert.IsFalse(t1 == t2 && t2 == t3, "No vertical matches");
            }
        }

        [Test]
        public void FillGrid_LargeGrid_CompletesInReasonableTime()
        {
            var grid = new GridData(12, 14); // Large test grid
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();

            GridGenerator.FillGrid(grid, 7);

            stopwatch.Stop();
            Assert.Less(stopwatch.ElapsedMilliseconds, 1000,
                "FillGrid should complete large grid within 1 second");
            Assert.AreEqual(168, grid.CountNonEmptyCells(), "All cells should be filled");
        }

        #endregion
    }
}
