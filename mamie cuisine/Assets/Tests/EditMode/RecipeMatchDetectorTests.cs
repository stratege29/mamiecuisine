using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Gameplay;
using MamieCuisine.Core;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// Unit tests for RecipeMatchDetector.
    /// Tests recipe matching (3 different ingredients aligned) and filler matching (3+ same fillers).
    /// Kitchen matching differs from market: recipe match = 3 DIFFERENT ingredients in recipe,
    /// NOT 3 same ingredients.
    /// </summary>
    [TestFixture]
    public class RecipeMatchDetectorTests
    {
        private TileType[] _testRecipe;

        [SetUp]
        public void SetUp()
        {
            // Standard test recipe: Tomate, Oignon, Poisson
            _testRecipe = new TileType[] { TileType.Tomate, TileType.Oignon, TileType.Poisson };
        }

        // =========================
        // Helper Methods
        // =========================

        /// <summary>
        /// Creates a kitchen-sized grid (6x7 by default).
        /// </summary>
        private GridData CreateGrid(int cols = 6, int rows = 7)
        {
            return new GridData(cols, rows);
        }

        /// <summary>
        /// Places a tile at the specified position.
        /// </summary>
        private void PlaceTile(GridData grid, int col, int row, TileType tileType)
        {
            var tile = new Tile(tileType, new Vector2Int(col, row));
            grid.SetTile(col, row, tile);
        }

        // =========================
        // FindRecipeMatches Tests
        // =========================

        [Test]
        public void FindRecipeMatches_HorizontalMatch_Detected()
        {
            var grid = CreateGrid();
            // Row 0: Tomate, Oignon, Poisson (horizontal recipe match)
            PlaceTile(grid, 0, 0, TileType.Tomate);
            PlaceTile(grid, 1, 0, TileType.Oignon);
            PlaceTile(grid, 2, 0, TileType.Poisson);

            var matches = RecipeMatchDetector.FindRecipeMatches(grid, _testRecipe);

            Assert.AreEqual(1, matches.Count, "Should detect one horizontal recipe match");
            Assert.IsTrue(matches[0].IsHorizontal, "Match should be horizontal");
            Assert.IsFalse(matches[0].IsVertical, "Match should not be vertical");
            Assert.AreEqual(3, matches[0].Tiles.Count, "Match should contain 3 tiles");
        }

        [Test]
        public void FindRecipeMatches_VerticalMatch_Detected()
        {
            var grid = CreateGrid();
            // Col 0: Tomate, Oignon, Poisson (vertical recipe match)
            PlaceTile(grid, 0, 0, TileType.Tomate);
            PlaceTile(grid, 0, 1, TileType.Oignon);
            PlaceTile(grid, 0, 2, TileType.Poisson);

            var matches = RecipeMatchDetector.FindRecipeMatches(grid, _testRecipe);

            Assert.AreEqual(1, matches.Count, "Should detect one vertical recipe match");
            Assert.IsFalse(matches[0].IsHorizontal, "Match should not be horizontal");
            Assert.IsTrue(matches[0].IsVertical, "Match should be vertical");
            Assert.AreEqual(3, matches[0].Tiles.Count, "Match should contain 3 tiles");
        }

        [Test]
        public void FindRecipeMatches_AllPermutationsValid_TomateOignonPoisson()
        {
            var grid = CreateGrid();
            PlaceTile(grid, 0, 0, TileType.Tomate);
            PlaceTile(grid, 1, 0, TileType.Oignon);
            PlaceTile(grid, 2, 0, TileType.Poisson);

            var matches = RecipeMatchDetector.FindRecipeMatches(grid, _testRecipe);
            Assert.AreEqual(1, matches.Count, "Tomate-Oignon-Poisson should match");
        }

        [Test]
        public void FindRecipeMatches_AllPermutationsValid_OignonPoissonTomate()
        {
            var grid = CreateGrid();
            PlaceTile(grid, 0, 1, TileType.Oignon);
            PlaceTile(grid, 1, 1, TileType.Poisson);
            PlaceTile(grid, 2, 1, TileType.Tomate);

            var matches = RecipeMatchDetector.FindRecipeMatches(grid, _testRecipe);
            Assert.AreEqual(1, matches.Count, "Oignon-Poisson-Tomate should match");
        }

        [Test]
        public void FindRecipeMatches_AllPermutationsValid_PoissonTomateOignon()
        {
            var grid = CreateGrid();
            PlaceTile(grid, 0, 2, TileType.Poisson);
            PlaceTile(grid, 1, 2, TileType.Tomate);
            PlaceTile(grid, 2, 2, TileType.Oignon);

            var matches = RecipeMatchDetector.FindRecipeMatches(grid, _testRecipe);
            Assert.AreEqual(1, matches.Count, "Poisson-Tomate-Oignon should match");
        }

        [Test]
        public void FindRecipeMatches_ThreeSameIngredients_NoMatch()
        {
            var grid = CreateGrid();
            // 3 Tomate in a row = NOT a recipe match (must be different)
            PlaceTile(grid, 0, 0, TileType.Tomate);
            PlaceTile(grid, 1, 0, TileType.Tomate);
            PlaceTile(grid, 2, 0, TileType.Tomate);

            var matches = RecipeMatchDetector.FindRecipeMatches(grid, _testRecipe);

            Assert.AreEqual(0, matches.Count, "3 same ingredients should NOT match in kitchen");
        }

        [Test]
        public void FindRecipeMatches_ThreeDifferentButNotInRecipe_NoMatch()
        {
            var grid = CreateGrid();
            // 3 different ingredients, but Ail is not in the recipe
            PlaceTile(grid, 0, 0, TileType.Tomate);
            PlaceTile(grid, 1, 0, TileType.Oignon);
            PlaceTile(grid, 2, 0, TileType.Ail);

            var matches = RecipeMatchDetector.FindRecipeMatches(grid, _testRecipe);

            Assert.AreEqual(0, matches.Count, "Should not match if one ingredient is not in recipe");
        }

        [Test]
        public void FindRecipeMatches_TwoSameOneDifferent_NoMatch()
        {
            var grid = CreateGrid();
            // 2 Tomate + 1 Oignon = no match
            PlaceTile(grid, 0, 0, TileType.Tomate);
            PlaceTile(grid, 1, 0, TileType.Tomate);
            PlaceTile(grid, 2, 0, TileType.Oignon);

            var matches = RecipeMatchDetector.FindRecipeMatches(grid, _testRecipe);

            Assert.AreEqual(0, matches.Count, "Should not match if 2 tiles are the same");
        }

        [Test]
        public void FindRecipeMatches_NonAdjacent_NoMatch()
        {
            var grid = CreateGrid();
            // Non-adjacent ingredients (gaps)
            PlaceTile(grid, 0, 0, TileType.Tomate);
            PlaceTile(grid, 1, 0, TileType.Charbon); // filler breaks the line
            PlaceTile(grid, 2, 0, TileType.Oignon);
            PlaceTile(grid, 3, 0, TileType.Poisson);

            var matches = RecipeMatchDetector.FindRecipeMatches(grid, _testRecipe);

            Assert.AreEqual(0, matches.Count, "Filler breaking the line should prevent match");
        }

        [Test]
        public void FindRecipeMatches_EmptyGrid_NoMatches()
        {
            var grid = CreateGrid();

            var matches = RecipeMatchDetector.FindRecipeMatches(grid, _testRecipe);

            Assert.AreEqual(0, matches.Count, "Empty grid should have no matches");
        }

        [Test]
        public void FindRecipeMatches_MultipleMatches_AllDetected()
        {
            var grid = CreateGrid();
            // Row 0: horizontal match
            PlaceTile(grid, 0, 0, TileType.Tomate);
            PlaceTile(grid, 1, 0, TileType.Oignon);
            PlaceTile(grid, 2, 0, TileType.Poisson);

            // Col 4: vertical match, DISJOINT from the horizontal one.
            // (Each tile may produce at most one dish: overlapping triplets are
            // deduplicated, so sharing a tile with the row would merge them.)
            PlaceTile(grid, 4, 1, TileType.Oignon);
            PlaceTile(grid, 4, 2, TileType.Poisson);
            PlaceTile(grid, 4, 3, TileType.Tomate);

            var matches = RecipeMatchDetector.FindRecipeMatches(grid, _testRecipe);

            Assert.AreEqual(2, matches.Count, "Should detect both horizontal and vertical matches");
        }

        [Test]
        public void FindRecipeMatches_OverlappingTriplets_CountOnce()
        {
            var grid = CreateGrid();
            // Row 0: "Tomate Oignon Poisson Tomate" — two overlapping windows
            // (0-2 and 1-3). Only ONE dish may be produced: double-counting was
            // the double-dish/score exploit.
            PlaceTile(grid, 0, 0, TileType.Tomate);
            PlaceTile(grid, 1, 0, TileType.Oignon);
            PlaceTile(grid, 2, 0, TileType.Poisson);
            PlaceTile(grid, 3, 0, TileType.Tomate);

            var matches = RecipeMatchDetector.FindRecipeMatches(grid, _testRecipe);

            Assert.AreEqual(1, matches.Count, "Overlapping triplets must produce a single dish");
        }

        [Test]
        public void FindRecipeMatches_FillerBreaksMatch_NoMatch()
        {
            var grid = CreateGrid();
            PlaceTile(grid, 0, 0, TileType.Tomate);
            PlaceTile(grid, 1, 0, TileType.Maggi); // filler
            PlaceTile(grid, 2, 0, TileType.Oignon);

            var matches = RecipeMatchDetector.FindRecipeMatches(grid, _testRecipe);

            Assert.AreEqual(0, matches.Count, "Filler should break recipe match");
        }

        [Test]
        public void FindRecipeMatches_MatchHasExactlyThreeTiles()
        {
            var grid = CreateGrid();
            PlaceTile(grid, 0, 0, TileType.Tomate);
            PlaceTile(grid, 1, 0, TileType.Oignon);
            PlaceTile(grid, 2, 0, TileType.Poisson);

            var matches = RecipeMatchDetector.FindRecipeMatches(grid, _testRecipe);

            Assert.AreEqual(1, matches.Count);
            Assert.AreEqual(3, matches[0].Tiles.Count, "Recipe match must have exactly 3 tiles");
            Assert.AreEqual(3, matches[0].Positions.Length, "Recipe match must have exactly 3 positions");
        }

        // =========================
        // FindFillerMatches Tests
        // =========================

        [Test]
        public void FindFillerMatches_ThreeSameFillers_Detected()
        {
            var grid = CreateGrid();
            PlaceTile(grid, 0, 0, TileType.Charbon);
            PlaceTile(grid, 1, 0, TileType.Charbon);
            PlaceTile(grid, 2, 0, TileType.Charbon);

            var matches = RecipeMatchDetector.FindFillerMatches(grid);

            Assert.AreEqual(1, matches.Count, "Should detect one filler match");
            Assert.IsTrue(matches[0].IsHorizontal, "Match should be horizontal");
            Assert.AreEqual(MatchType.Match3, matches[0].Type);
        }

        [Test]
        public void FindFillerMatches_ThreeSameIngredients_NotDetected()
        {
            var grid = CreateGrid();
            PlaceTile(grid, 0, 0, TileType.Tomate);
            PlaceTile(grid, 1, 0, TileType.Tomate);
            PlaceTile(grid, 2, 0, TileType.Tomate);

            var matches = RecipeMatchDetector.FindFillerMatches(grid);

            Assert.AreEqual(0, matches.Count, "3 same ingredients should NOT be detected as filler match");
        }

        [Test]
        public void FindFillerMatches_MixedFillers_NoMatch()
        {
            var grid = CreateGrid();
            PlaceTile(grid, 0, 0, TileType.Charbon);
            PlaceTile(grid, 1, 0, TileType.Maggi);
            PlaceTile(grid, 2, 0, TileType.Piment);

            var matches = RecipeMatchDetector.FindFillerMatches(grid);

            Assert.AreEqual(0, matches.Count, "Mixed filler types should not match");
        }

        [Test]
        public void FindFillerMatches_HorizontalAndVertical_BothDetected()
        {
            var grid = CreateGrid();
            // Horizontal match
            PlaceTile(grid, 0, 0, TileType.Maggi);
            PlaceTile(grid, 1, 0, TileType.Maggi);
            PlaceTile(grid, 2, 0, TileType.Maggi);

            // Vertical match — Eau, NOT Piment: Piment was promoted to a full
            // ingredient and no longer matches as a filler.
            PlaceTile(grid, 4, 0, TileType.Eau);
            PlaceTile(grid, 4, 1, TileType.Eau);
            PlaceTile(grid, 4, 2, TileType.Eau);

            var matches = RecipeMatchDetector.FindFillerMatches(grid);

            Assert.AreEqual(2, matches.Count, "Should detect both horizontal and vertical filler matches");
        }

        [Test]
        public void FindFillerMatches_FourFillers_Match4()
        {
            var grid = CreateGrid();
            PlaceTile(grid, 0, 0, TileType.Ustensile);
            PlaceTile(grid, 1, 0, TileType.Ustensile);
            PlaceTile(grid, 2, 0, TileType.Ustensile);
            PlaceTile(grid, 3, 0, TileType.Ustensile);

            var matches = RecipeMatchDetector.FindFillerMatches(grid);

            Assert.AreEqual(1, matches.Count);
            Assert.AreEqual(MatchType.Match4, matches[0].Type, "4 fillers should be Match4");
            Assert.AreEqual(4, matches[0].Tiles.Count);
        }

        [Test]
        public void FindFillerMatches_FiveFillers_Match5()
        {
            var grid = CreateGrid();
            PlaceTile(grid, 0, 1, TileType.Eau);
            PlaceTile(grid, 1, 1, TileType.Eau);
            PlaceTile(grid, 2, 1, TileType.Eau);
            PlaceTile(grid, 3, 1, TileType.Eau);
            PlaceTile(grid, 4, 1, TileType.Eau);

            var matches = RecipeMatchDetector.FindFillerMatches(grid);

            Assert.AreEqual(1, matches.Count);
            Assert.AreEqual(MatchType.Match5, matches[0].Type, "5 fillers should be Match5");
            Assert.AreEqual(5, matches[0].Tiles.Count);
        }

        // =========================
        // WouldCreateKitchenMatch Tests
        // =========================

        [Test]
        public void WouldCreateKitchenMatch_SwapCreatesRecipe_ReturnsTrue()
        {
            var grid = CreateGrid();
            PlaceTile(grid, 0, 0, TileType.Tomate);
            PlaceTile(grid, 1, 0, TileType.Poisson);
            PlaceTile(grid, 2, 0, TileType.Oignon);
            PlaceTile(grid, 3, 0, TileType.Charbon);

            var posA = new Vector2Int(1, 0); // Poisson
            var posB = new Vector2Int(2, 0); // Oignon
            // Swapping creates: Tomate-Oignon-Poisson (recipe match)

            bool result = RecipeMatchDetector.WouldCreateKitchenMatch(grid, posA, posB, _testRecipe);

            Assert.IsTrue(result, "Swap should create a recipe match");
        }

        [Test]
        public void WouldCreateKitchenMatch_SwapCreatesFillerMatch_ReturnsTrue()
        {
            var grid = CreateGrid();
            PlaceTile(grid, 0, 0, TileType.Charbon);
            PlaceTile(grid, 1, 0, TileType.Tomate);
            PlaceTile(grid, 2, 0, TileType.Charbon);
            PlaceTile(grid, 3, 0, TileType.Charbon);

            // Swapping (0,0)↔(1,0) yields "Tomate Charbon Charbon Charbon":
            // a 3-run of Charbon at columns 1-3. (The old positions (1,0)↔(2,0)
            // produced "C C T C" — no run of 3, the test could never pass.)
            var posA = new Vector2Int(0, 0); // Charbon
            var posB = new Vector2Int(1, 0); // Tomate

            bool result = RecipeMatchDetector.WouldCreateKitchenMatch(grid, posA, posB, _testRecipe);

            Assert.IsTrue(result, "Swap should create a filler match");
        }

        [Test]
        public void WouldCreateKitchenMatch_SwapCreatesNothing_ReturnsFalse()
        {
            var grid = CreateGrid();
            PlaceTile(grid, 0, 0, TileType.Tomate);
            PlaceTile(grid, 1, 0, TileType.Ail);
            PlaceTile(grid, 2, 0, TileType.Charbon);

            var posA = new Vector2Int(0, 0);
            var posB = new Vector2Int(1, 0);

            bool result = RecipeMatchDetector.WouldCreateKitchenMatch(grid, posA, posB, _testRecipe);

            Assert.IsFalse(result, "Swap should not create any match");
        }

        [Test]
        public void WouldCreateKitchenMatch_SwapCreatesThreeSameIngredients_ReturnsFalse()
        {
            var grid = CreateGrid();
            PlaceTile(grid, 0, 0, TileType.Tomate);
            PlaceTile(grid, 1, 0, TileType.Oignon);
            PlaceTile(grid, 2, 0, TileType.Tomate);
            PlaceTile(grid, 3, 0, TileType.Tomate);

            var posA = new Vector2Int(1, 0); // Oignon
            var posB = new Vector2Int(2, 0); // Tomate
            // Swapping creates: Tomate-Tomate-Tomate (NOT a kitchen match)

            bool result = RecipeMatchDetector.WouldCreateKitchenMatch(grid, posA, posB, _testRecipe);

            Assert.IsFalse(result, "3 same ingredients should NOT be a valid kitchen match");
        }

        // =========================
        // HasAnyValidMove Tests
        // =========================

        [Test]
        public void HasAnyValidMove_WithValidMove_ReturnsTrue()
        {
            var grid = CreateGrid();
            PlaceTile(grid, 0, 0, TileType.Tomate);
            PlaceTile(grid, 1, 0, TileType.Charbon);
            PlaceTile(grid, 2, 0, TileType.Oignon);
            PlaceTile(grid, 3, 0, TileType.Poisson);

            // Swapping (1,0) and (2,0) creates Tomate-Oignon-Poisson
            bool result = RecipeMatchDetector.HasAnyValidMove(grid, _testRecipe);

            Assert.IsTrue(result, "Should detect at least one valid move");
        }

        [Test]
        public void HasAnyValidMove_DeadlockedGrid_ReturnsFalse()
        {
            var grid = CreateGrid();
            // Fill with alternating pattern that creates no matches
            for (int c = 0; c < grid.Cols; c++)
            {
                for (int r = 0; r < grid.Rows; r++)
                {
                    TileType type = ((c + r) % 2 == 0) ? TileType.Ail : TileType.Viande;
                    PlaceTile(grid, c, r, type);
                }
            }

            bool result = RecipeMatchDetector.HasAnyValidMove(grid, _testRecipe);

            Assert.IsFalse(result, "Deadlocked grid should have no valid moves");
        }

        [Test]
        public void HasAnyValidMove_EmptyGrid_ReturnsFalse()
        {
            var grid = CreateGrid();

            bool result = RecipeMatchDetector.HasAnyValidMove(grid, _testRecipe);

            Assert.IsFalse(result, "Empty grid should have no valid moves");
        }
    }
}
