using NUnit.Framework;
using UnityEngine;
using MamieCuisine.Gameplay;
using System.Linq;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// EditMode unit tests for MatchDetector class.
    /// Tests all match patterns: Match3, Match4, Match5, and L-shapes.
    /// </summary>
    [TestFixture]
    public class MatchDetectorTests
    {
        private GridData _grid;

        [SetUp]
        public void Setup()
        {
            _grid = new GridData(7, 8); // Market grid dimensions

            // MatchDetector is static with a result cache keyed on dirty
            // regions. Production code invalidates it whenever a grid is
            // rebuilt (GridController.RefreshGrid); tests must do the same,
            // otherwise a previous test's clean cache makes FindAllMatches
            // return a stale empty list for this brand-new grid.
            MatchDetector.MarkAllDirty();
        }

        #region Horizontal Match 3 Tests

        [Test]
        public void FindAllMatches_HorizontalMatch3_DetectsCorrectly()
        {
            // Arrange: Create horizontal match at row 0
            _grid.SetTile(0, 0, new Tile(TileType.Tomate, new Vector2Int(0, 0)));
            _grid.SetTile(1, 0, new Tile(TileType.Tomate, new Vector2Int(1, 0)));
            _grid.SetTile(2, 0, new Tile(TileType.Tomate, new Vector2Int(2, 0)));

            // Act
            var matches = MatchDetector.FindAllMatches(_grid);

            // Assert
            Assert.AreEqual(1, matches.Count, "Should find exactly 1 match");
            Assert.AreEqual(MatchType.Match3, matches[0].Type, "Should be Match3");
            Assert.AreEqual(3, matches[0].Count, "Should have 3 tiles");
            Assert.IsTrue(matches[0].IsHorizontal, "Should be horizontal");
        }

        [Test]
        public void FindAllMatches_MultipleHorizontalMatch3_DetectsAll()
        {
            // Arrange: Create two separate horizontal matches
            _grid.SetTile(0, 0, new Tile(TileType.Tomate, new Vector2Int(0, 0)));
            _grid.SetTile(1, 0, new Tile(TileType.Tomate, new Vector2Int(1, 0)));
            _grid.SetTile(2, 0, new Tile(TileType.Tomate, new Vector2Int(2, 0)));

            _grid.SetTile(4, 2, new Tile(TileType.Oignon, new Vector2Int(4, 2)));
            _grid.SetTile(5, 2, new Tile(TileType.Oignon, new Vector2Int(5, 2)));
            _grid.SetTile(6, 2, new Tile(TileType.Oignon, new Vector2Int(6, 2)));

            // Act
            var matches = MatchDetector.FindAllMatches(_grid);

            // Assert
            Assert.AreEqual(2, matches.Count, "Should find 2 matches");
        }

        [Test]
        public void HasMatchAt_HorizontalMatch3_ReturnsTrue()
        {
            // Arrange
            _grid.SetTile(2, 3, new Tile(TileType.Ail, new Vector2Int(2, 3)));
            _grid.SetTile(3, 3, new Tile(TileType.Ail, new Vector2Int(3, 3)));
            _grid.SetTile(4, 3, new Tile(TileType.Ail, new Vector2Int(4, 3)));

            // Act & Assert
            Assert.IsTrue(MatchDetector.HasMatchAt(_grid, new Vector2Int(2, 3)), "Left tile should detect match");
            Assert.IsTrue(MatchDetector.HasMatchAt(_grid, new Vector2Int(3, 3)), "Middle tile should detect match");
            Assert.IsTrue(MatchDetector.HasMatchAt(_grid, new Vector2Int(4, 3)), "Right tile should detect match");
        }

        #endregion

        #region Vertical Match 3 Tests

        [Test]
        public void FindAllMatches_VerticalMatch3_DetectsCorrectly()
        {
            // Arrange: Create vertical match at column 3
            _grid.SetTile(3, 0, new Tile(TileType.Poisson, new Vector2Int(3, 0)));
            _grid.SetTile(3, 1, new Tile(TileType.Poisson, new Vector2Int(3, 1)));
            _grid.SetTile(3, 2, new Tile(TileType.Poisson, new Vector2Int(3, 2)));

            // Act
            var matches = MatchDetector.FindAllMatches(_grid);

            // Assert
            Assert.AreEqual(1, matches.Count, "Should find exactly 1 match");
            Assert.AreEqual(MatchType.Match3, matches[0].Type, "Should be Match3");
            Assert.AreEqual(3, matches[0].Count, "Should have 3 tiles");
            Assert.IsTrue(matches[0].IsVertical, "Should be vertical");
        }

        [Test]
        public void HasMatchAt_VerticalMatch3_ReturnsTrue()
        {
            // Arrange
            _grid.SetTile(5, 4, new Tile(TileType.Viande, new Vector2Int(5, 4)));
            _grid.SetTile(5, 5, new Tile(TileType.Viande, new Vector2Int(5, 5)));
            _grid.SetTile(5, 6, new Tile(TileType.Viande, new Vector2Int(5, 6)));

            // Act & Assert
            Assert.IsTrue(MatchDetector.HasMatchAt(_grid, new Vector2Int(5, 4)), "Bottom tile should detect match");
            Assert.IsTrue(MatchDetector.HasMatchAt(_grid, new Vector2Int(5, 5)), "Middle tile should detect match");
            Assert.IsTrue(MatchDetector.HasMatchAt(_grid, new Vector2Int(5, 6)), "Top tile should detect match");
        }

        #endregion

        #region Horizontal Match 4 Tests

        [Test]
        public void FindAllMatches_HorizontalMatch4_DetectsCorrectly()
        {
            // Arrange: Create horizontal match of 4
            _grid.SetTile(1, 1, new Tile(TileType.BananePlantain, new Vector2Int(1, 1)));
            _grid.SetTile(2, 1, new Tile(TileType.BananePlantain, new Vector2Int(2, 1)));
            _grid.SetTile(3, 1, new Tile(TileType.BananePlantain, new Vector2Int(3, 1)));
            _grid.SetTile(4, 1, new Tile(TileType.BananePlantain, new Vector2Int(4, 1)));

            // Act
            var matches = MatchDetector.FindAllMatches(_grid);

            // Assert
            Assert.AreEqual(1, matches.Count, "Should find exactly 1 match");
            Assert.AreEqual(MatchType.Match4, matches[0].Type, "Should be Match4");
            Assert.AreEqual(4, matches[0].Count, "Should have 4 tiles");
            Assert.IsTrue(matches[0].IsHorizontal, "Should be horizontal");
            // Special tile position should be around the center
            Assert.IsTrue(matches[0].SpecialTilePosition.x >= 1 && matches[0].SpecialTilePosition.x <= 4,
                "Special tile position should be within match range");
        }

        [Test]
        public void FindAllMatches_VerticalMatch4_DetectsCorrectly()
        {
            // Arrange: Create vertical match of 4
            _grid.SetTile(2, 2, new Tile(TileType.Attieke, new Vector2Int(2, 2)));
            _grid.SetTile(2, 3, new Tile(TileType.Attieke, new Vector2Int(2, 3)));
            _grid.SetTile(2, 4, new Tile(TileType.Attieke, new Vector2Int(2, 4)));
            _grid.SetTile(2, 5, new Tile(TileType.Attieke, new Vector2Int(2, 5)));

            // Act
            var matches = MatchDetector.FindAllMatches(_grid);

            // Assert
            Assert.AreEqual(1, matches.Count, "Should find exactly 1 match");
            Assert.AreEqual(MatchType.Match4, matches[0].Type, "Should be Match4");
            Assert.AreEqual(4, matches[0].Count, "Should have 4 tiles");
            Assert.IsTrue(matches[0].IsVertical, "Should be vertical");
        }

        #endregion

        #region Horizontal Match 5+ Tests

        [Test]
        public void FindAllMatches_HorizontalMatch5_DetectsCorrectly()
        {
            // Arrange: Create horizontal match of 5
            _grid.SetTile(0, 4, new Tile(TileType.Tomate, new Vector2Int(0, 4)));
            _grid.SetTile(1, 4, new Tile(TileType.Tomate, new Vector2Int(1, 4)));
            _grid.SetTile(2, 4, new Tile(TileType.Tomate, new Vector2Int(2, 4)));
            _grid.SetTile(3, 4, new Tile(TileType.Tomate, new Vector2Int(3, 4)));
            _grid.SetTile(4, 4, new Tile(TileType.Tomate, new Vector2Int(4, 4)));

            // Act
            var matches = MatchDetector.FindAllMatches(_grid);

            // Assert
            Assert.AreEqual(1, matches.Count, "Should find exactly 1 match");
            Assert.AreEqual(MatchType.Match5, matches[0].Type, "Should be Match5");
            Assert.AreEqual(5, matches[0].Count, "Should have 5 tiles");
            Assert.IsTrue(matches[0].IsHorizontal, "Should be horizontal");
        }

        [Test]
        public void FindAllMatches_HorizontalMatch6_DetectsAsMatch5()
        {
            // Arrange: Create horizontal match of 6
            _grid.SetTile(0, 5, new Tile(TileType.Oignon, new Vector2Int(0, 5)));
            _grid.SetTile(1, 5, new Tile(TileType.Oignon, new Vector2Int(1, 5)));
            _grid.SetTile(2, 5, new Tile(TileType.Oignon, new Vector2Int(2, 5)));
            _grid.SetTile(3, 5, new Tile(TileType.Oignon, new Vector2Int(3, 5)));
            _grid.SetTile(4, 5, new Tile(TileType.Oignon, new Vector2Int(4, 5)));
            _grid.SetTile(5, 5, new Tile(TileType.Oignon, new Vector2Int(5, 5)));

            // Act
            var matches = MatchDetector.FindAllMatches(_grid);

            // Assert
            Assert.AreEqual(1, matches.Count, "Should find exactly 1 match");
            Assert.AreEqual(MatchType.Match5, matches[0].Type, "Should be Match5 (5+ tiles)");
            Assert.AreEqual(6, matches[0].Count, "Should have 6 tiles");
        }

        [Test]
        public void FindAllMatches_VerticalMatch5_DetectsCorrectly()
        {
            // Arrange: Create vertical match of 5
            _grid.SetTile(4, 0, new Tile(TileType.Ail, new Vector2Int(4, 0)));
            _grid.SetTile(4, 1, new Tile(TileType.Ail, new Vector2Int(4, 1)));
            _grid.SetTile(4, 2, new Tile(TileType.Ail, new Vector2Int(4, 2)));
            _grid.SetTile(4, 3, new Tile(TileType.Ail, new Vector2Int(4, 3)));
            _grid.SetTile(4, 4, new Tile(TileType.Ail, new Vector2Int(4, 4)));

            // Act
            var matches = MatchDetector.FindAllMatches(_grid);

            // Assert
            Assert.AreEqual(1, matches.Count, "Should find exactly 1 match");
            Assert.AreEqual(MatchType.Match5, matches[0].Type, "Should be Match5");
            Assert.AreEqual(5, matches[0].Count, "Should have 5 tiles");
            Assert.IsTrue(matches[0].IsVertical, "Should be vertical");
        }

        #endregion

        #region L-Shape Match Tests

        [Test]
        public void FindAllMatches_LShapeBottomLeft_DetectsCorrectly()
        {
            // Arrange: Create L-shape (bottom-left corner, extends right and up)
            //   X
            //   X
            // X X X
            _grid.SetTile(0, 0, new Tile(TileType.Poisson, new Vector2Int(0, 0))); // Corner
            _grid.SetTile(1, 0, new Tile(TileType.Poisson, new Vector2Int(1, 0)));
            _grid.SetTile(2, 0, new Tile(TileType.Poisson, new Vector2Int(2, 0)));
            _grid.SetTile(0, 1, new Tile(TileType.Poisson, new Vector2Int(0, 1)));
            _grid.SetTile(0, 2, new Tile(TileType.Poisson, new Vector2Int(0, 2)));

            // Act
            var matches = MatchDetector.FindAllMatches(_grid);

            // Assert
            var lMatches = matches.Where(m => m.Type == MatchType.MatchL).ToList();
            Assert.Greater(lMatches.Count, 0, "Should find at least one L-match");
            Assert.AreEqual(MatchType.MatchL, lMatches[0].Type, "Should be MatchL");
            Assert.AreEqual(5, lMatches[0].Tiles.Count, "Should have 5 tiles (3+3, corner counted once)");
        }

        [Test]
        public void FindAllMatches_LShapeBottomRight_DetectsCorrectly()
        {
            // Arrange: Create L-shape (bottom-right corner, extends left and up)
            //     X
            //     X
            // X X X
            _grid.SetTile(2, 0, new Tile(TileType.Viande, new Vector2Int(2, 0))); // Corner
            _grid.SetTile(1, 0, new Tile(TileType.Viande, new Vector2Int(1, 0)));
            _grid.SetTile(0, 0, new Tile(TileType.Viande, new Vector2Int(0, 0)));
            _grid.SetTile(2, 1, new Tile(TileType.Viande, new Vector2Int(2, 1)));
            _grid.SetTile(2, 2, new Tile(TileType.Viande, new Vector2Int(2, 2)));

            // Act
            var matches = MatchDetector.FindAllMatches(_grid);

            // Assert
            var lMatches = matches.Where(m => m.Type == MatchType.MatchL).ToList();
            Assert.Greater(lMatches.Count, 0, "Should find at least one L-match");
            Assert.AreEqual(5, lMatches[0].Tiles.Count, "Should have 5 tiles");
        }

        [Test]
        public void FindAllMatches_LShapeTopLeft_DetectsCorrectly()
        {
            // Arrange: Create L-shape (top-left corner, extends right and down)
            // X X X
            // X
            // X
            _grid.SetTile(0, 2, new Tile(TileType.BananePlantain, new Vector2Int(0, 2))); // Corner
            _grid.SetTile(1, 2, new Tile(TileType.BananePlantain, new Vector2Int(1, 2)));
            _grid.SetTile(2, 2, new Tile(TileType.BananePlantain, new Vector2Int(2, 2)));
            _grid.SetTile(0, 1, new Tile(TileType.BananePlantain, new Vector2Int(0, 1)));
            _grid.SetTile(0, 0, new Tile(TileType.BananePlantain, new Vector2Int(0, 0)));

            // Act
            var matches = MatchDetector.FindAllMatches(_grid);

            // Assert
            var lMatches = matches.Where(m => m.Type == MatchType.MatchL).ToList();
            Assert.Greater(lMatches.Count, 0, "Should find at least one L-match");
            Assert.AreEqual(5, lMatches[0].Tiles.Count, "Should have 5 tiles");
        }

        [Test]
        public void FindAllMatches_LShapeTopRight_DetectsCorrectly()
        {
            // Arrange: Create L-shape (top-right corner, extends left and down)
            // X X X
            //     X
            //     X
            _grid.SetTile(2, 2, new Tile(TileType.Attieke, new Vector2Int(2, 2))); // Corner
            _grid.SetTile(1, 2, new Tile(TileType.Attieke, new Vector2Int(1, 2)));
            _grid.SetTile(0, 2, new Tile(TileType.Attieke, new Vector2Int(0, 2)));
            _grid.SetTile(2, 1, new Tile(TileType.Attieke, new Vector2Int(2, 1)));
            _grid.SetTile(2, 0, new Tile(TileType.Attieke, new Vector2Int(2, 0)));

            // Act
            var matches = MatchDetector.FindAllMatches(_grid);

            // Assert
            var lMatches = matches.Where(m => m.Type == MatchType.MatchL).ToList();
            Assert.Greater(lMatches.Count, 0, "Should find at least one L-match");
            Assert.AreEqual(5, lMatches[0].Tiles.Count, "Should have 5 tiles");
        }

        #endregion

        #region No Match Tests

        [Test]
        public void FindAllMatches_EmptyGrid_ReturnsEmpty()
        {
            // Act
            var matches = MatchDetector.FindAllMatches(_grid);

            // Assert
            Assert.AreEqual(0, matches.Count, "Empty grid should have no matches");
        }

        [Test]
        public void FindAllMatches_NoMatches_ReturnsEmpty()
        {
            // Arrange: Create a grid with no matches (alternating pattern)
            _grid.SetTile(0, 0, new Tile(TileType.Tomate, new Vector2Int(0, 0)));
            _grid.SetTile(1, 0, new Tile(TileType.Oignon, new Vector2Int(1, 0)));
            _grid.SetTile(2, 0, new Tile(TileType.Tomate, new Vector2Int(2, 0)));
            _grid.SetTile(0, 1, new Tile(TileType.Oignon, new Vector2Int(0, 1)));
            _grid.SetTile(1, 1, new Tile(TileType.Tomate, new Vector2Int(1, 1)));
            _grid.SetTile(2, 1, new Tile(TileType.Oignon, new Vector2Int(2, 1)));

            // Act
            var matches = MatchDetector.FindAllMatches(_grid);

            // Assert
            Assert.AreEqual(0, matches.Count, "Alternating pattern should have no matches");
        }

        [Test]
        public void HasMatchAt_NoMatch_ReturnsFalse()
        {
            // Arrange
            _grid.SetTile(3, 3, new Tile(TileType.Tomate, new Vector2Int(3, 3)));
            _grid.SetTile(3, 4, new Tile(TileType.Oignon, new Vector2Int(3, 4)));
            _grid.SetTile(4, 3, new Tile(TileType.Ail, new Vector2Int(4, 3)));

            // Act & Assert
            Assert.IsFalse(MatchDetector.HasMatchAt(_grid, new Vector2Int(3, 3)), "Should not detect match");
        }

        #endregion

        #region Swap Validation Tests

        [Test]
        public void WouldCreateMatch_ValidSwapCreatesHorizontalMatch_ReturnsTrue()
        {
            // Arrange: Set up where swapping creates a match
            // Before: T T O T  → After swap: T T T O
            _grid.SetTile(0, 0, new Tile(TileType.Tomate, new Vector2Int(0, 0)));
            _grid.SetTile(1, 0, new Tile(TileType.Tomate, new Vector2Int(1, 0)));
            _grid.SetTile(2, 0, new Tile(TileType.Oignon, new Vector2Int(2, 0)));
            _grid.SetTile(3, 0, new Tile(TileType.Tomate, new Vector2Int(3, 0)));

            // Act
            bool wouldMatch = MatchDetector.WouldCreateMatch(_grid, new Vector2Int(2, 0), new Vector2Int(3, 0));

            // Assert
            Assert.IsTrue(wouldMatch, "Swapping should create a match");
        }

        [Test]
        public void WouldCreateMatch_ValidSwapCreatesVerticalMatch_ReturnsTrue()
        {
            // Arrange
            _grid.SetTile(4, 0, new Tile(TileType.Poisson, new Vector2Int(4, 0)));
            _grid.SetTile(4, 1, new Tile(TileType.Poisson, new Vector2Int(4, 1)));
            _grid.SetTile(4, 2, new Tile(TileType.Ail, new Vector2Int(4, 2)));
            _grid.SetTile(4, 3, new Tile(TileType.Poisson, new Vector2Int(4, 3)));

            // Act
            bool wouldMatch = MatchDetector.WouldCreateMatch(_grid, new Vector2Int(4, 2), new Vector2Int(4, 3));

            // Assert
            Assert.IsTrue(wouldMatch, "Swapping should create a vertical match");
        }

        [Test]
        public void WouldCreateMatch_InvalidSwap_ReturnsFalse()
        {
            // Arrange: Swapping doesn't create any match
            _grid.SetTile(0, 0, new Tile(TileType.Tomate, new Vector2Int(0, 0)));
            _grid.SetTile(1, 0, new Tile(TileType.Oignon, new Vector2Int(1, 0)));
            _grid.SetTile(2, 0, new Tile(TileType.Ail, new Vector2Int(2, 0)));

            // Act
            bool wouldMatch = MatchDetector.WouldCreateMatch(_grid, new Vector2Int(0, 0), new Vector2Int(1, 0));

            // Assert
            Assert.IsFalse(wouldMatch, "Swapping should not create a match");
        }

        [Test]
        public void WouldCreateMatch_GridUnchangedAfterCheck_GridRestored()
        {
            // Arrange
            var tileA = new Tile(TileType.Tomate, new Vector2Int(1, 1));
            var tileB = new Tile(TileType.Oignon, new Vector2Int(2, 1));
            _grid.SetTile(1, 1, tileA);
            _grid.SetTile(2, 1, tileB);

            // Act
            MatchDetector.WouldCreateMatch(_grid, new Vector2Int(1, 1), new Vector2Int(2, 1));

            // Assert: Grid should be restored to original state
            Assert.AreEqual(tileA, _grid.GetTile(1, 1), "Tile A should be back at original position");
            Assert.AreEqual(tileB, _grid.GetTile(2, 1), "Tile B should be back at original position");
        }

        #endregion

        #region Edge Case Tests

        [Test]
        public void FindAllMatches_MatchAtLeftEdge_DetectsCorrectly()
        {
            // Arrange: Match at column 0
            _grid.SetTile(0, 3, new Tile(TileType.Viande, new Vector2Int(0, 3)));
            _grid.SetTile(0, 4, new Tile(TileType.Viande, new Vector2Int(0, 4)));
            _grid.SetTile(0, 5, new Tile(TileType.Viande, new Vector2Int(0, 5)));

            // Act
            var matches = MatchDetector.FindAllMatches(_grid);

            // Assert
            Assert.AreEqual(1, matches.Count, "Should detect match at left edge");
        }

        [Test]
        public void FindAllMatches_MatchAtRightEdge_DetectsCorrectly()
        {
            // Arrange: Match at rightmost column (col 6)
            _grid.SetTile(6, 2, new Tile(TileType.BananePlantain, new Vector2Int(6, 2)));
            _grid.SetTile(6, 3, new Tile(TileType.BananePlantain, new Vector2Int(6, 3)));
            _grid.SetTile(6, 4, new Tile(TileType.BananePlantain, new Vector2Int(6, 4)));

            // Act
            var matches = MatchDetector.FindAllMatches(_grid);

            // Assert
            Assert.AreEqual(1, matches.Count, "Should detect match at right edge");
        }

        [Test]
        public void FindAllMatches_MatchAtTopEdge_DetectsCorrectly()
        {
            // Arrange: Match at topmost row (row 7)
            _grid.SetTile(3, 7, new Tile(TileType.Attieke, new Vector2Int(3, 7)));
            _grid.SetTile(4, 7, new Tile(TileType.Attieke, new Vector2Int(4, 7)));
            _grid.SetTile(5, 7, new Tile(TileType.Attieke, new Vector2Int(5, 7)));

            // Act
            var matches = MatchDetector.FindAllMatches(_grid);

            // Assert
            Assert.AreEqual(1, matches.Count, "Should detect match at top edge");
        }

        [Test]
        public void HasMatchAt_EmptyCell_ReturnsFalse()
        {
            // Act & Assert
            Assert.IsFalse(MatchDetector.HasMatchAt(_grid, new Vector2Int(2, 2)), "Empty cell should not have match");
        }

        #endregion
    }
}
