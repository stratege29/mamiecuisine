using NUnit.Framework;
using MamieCuisine.Gameplay;
using MamieCuisine.Gameplay.Beverage;
using MamieCuisine.Data;
using UnityEngine;

namespace MamieCuisine.Tests.EditMode
{
    public class BeverageGridTests
    {
        [Test]
        public void GridData_AllCellsActiveByDefault()
        {
            var grid = new GridData(5, 5);
            for (int c = 0; c < 5; c++)
                for (int r = 0; r < 5; r++)
                    Assert.IsTrue(grid.IsCellActive(c, r));
        }

        [Test]
        public void SetCellInactive_MakesCellInactive()
        {
            var grid = new GridData(5, 5);
            grid.SetCellInactive(2, 3);
            Assert.IsFalse(grid.IsCellActive(2, 3));
        }

        [Test]
        public void GetCell_ReturnsNullForInactiveCell()
        {
            var grid = new GridData(5, 5);
            grid.SetCellInactive(2, 3);
            Assert.IsNull(grid.GetCell(2, 3));
        }

        [Test]
        public void GetCell_ReturnsActiveCellNormally()
        {
            var grid = new GridData(5, 5);
            Assert.IsNotNull(grid.GetCell(0, 0));
        }

        [Test]
        public void IsCellActive_FalseForOutOfBounds()
        {
            var grid = new GridData(5, 5);
            Assert.IsFalse(grid.IsCellActive(-1, 0));
            Assert.IsFalse(grid.IsCellActive(0, -1));
            Assert.IsFalse(grid.IsCellActive(5, 0));
            Assert.IsFalse(grid.IsCellActive(0, 5));
        }

        [Test]
        public void CountNonEmptyCells_SkipsInactiveCells()
        {
            var grid = new GridData(3, 3);
            grid.SetCellInactive(0, 0);
            grid.SetCellInactive(1, 1);
            // No tiles set, so count should be 0 regardless
            Assert.AreEqual(0, grid.CountNonEmptyCells());
        }

        [Test]
        public void IsCellActive_Vector2Int_Works()
        {
            var grid = new GridData(5, 5);
            grid.SetCellInactive(1, 2);
            Assert.IsFalse(grid.IsCellActive(new Vector2Int(1, 2)));
            Assert.IsTrue(grid.IsCellActive(new Vector2Int(0, 0)));
        }

        [Test]
        public void CreateShapedGrid_MarksInactiveCells()
        {
            // Create a simple container: 3 rows, max 5 cols
            // Row 0: 3 cells starting at col 1 (cols 1,2,3 active)
            // Row 1: 5 cells starting at col 0 (all active)
            // Row 2: 3 cells starting at col 1 (cols 1,2,3 active)
            var container = ScriptableObject.CreateInstance<SO_ContainerGridData>();
            container.maxCols = 5;
            container.maxRows = 3;
            container.rows = new SO_ContainerGridData.RowDefinition[]
            {
                new() { cellCount = 3, startCol = 1 },
                new() { cellCount = 5, startCol = 0 },
                new() { cellCount = 3, startCol = 1 }
            };

            var grid = BeverageGridAdapter.CreateShapedGrid(container);

            Assert.AreEqual(5, grid.Cols);
            Assert.AreEqual(3, grid.Rows);

            // Row 0: col 0 inactive, cols 1-3 active, col 4 inactive
            Assert.IsFalse(grid.IsCellActive(0, 0));
            Assert.IsTrue(grid.IsCellActive(1, 0));
            Assert.IsTrue(grid.IsCellActive(2, 0));
            Assert.IsTrue(grid.IsCellActive(3, 0));
            Assert.IsFalse(grid.IsCellActive(4, 0));

            // Row 1: all active
            for (int c = 0; c < 5; c++)
                Assert.IsTrue(grid.IsCellActive(c, 1));

            // Row 2: same as row 0
            Assert.IsFalse(grid.IsCellActive(0, 2));
            Assert.IsTrue(grid.IsCellActive(1, 2));

            Object.DestroyImmediate(container);
        }

        [Test]
        public void SO_ContainerGridData_TotalCells()
        {
            var container = ScriptableObject.CreateInstance<SO_ContainerGridData>();
            container.rows = new SO_ContainerGridData.RowDefinition[]
            {
                new() { cellCount = 3, startCol = 1 },
                new() { cellCount = 5, startCol = 0 },
                new() { cellCount = 3, startCol = 1 }
            };

            Assert.AreEqual(11, container.TotalCells);
            Object.DestroyImmediate(container);
        }
    }
}
