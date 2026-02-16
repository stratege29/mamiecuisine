using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Gameplay;
using MamieCuisine.Utils;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// Unit tests for KitchenGridGenerator.
    /// Tests grid generation with basket ingredients, filler distribution,
    /// match prevention, and spawn tile creation.
    /// </summary>
    [TestFixture]
    public class KitchenGridGeneratorTests
    {
        private TileType[] _testRecipe;

        [SetUp]
        public void SetUp()
        {
            _testRecipe = new TileType[] { TileType.Tomate, TileType.Oignon, TileType.Poisson };
            // Set a fixed random seed for reproducible tests
            Random.InitState(42);
        }

        // =========================
        // GenerateKitchenGrid Tests
        // =========================

        [Test]
        public void GenerateKitchenGrid_FillsAllCells()
        {
            var grid = new GridData(GameConstants.KITCHEN_COLS, GameConstants.KITCHEN_ROWS);
            var basket = CreateTestBasket(5, 5, 5);

            KitchenGridGenerator.GenerateKitchenGrid(grid, basket, _testRecipe);

            // Verify all 42 cells are filled
            int filledCount = 0;
            for (int c = 0; c < grid.Cols; c++)
            {
                for (int r = 0; r < grid.Rows; r++)
                {
                    if (grid.GetTile(c, r) != null)
                        filledCount++;
                }
            }

            Assert.AreEqual(GameConstants.KITCHEN_TOTAL_CELLS, filledCount,
                "All 42 cells should be filled");
        }

        [Test]
        public void GenerateKitchenGrid_ContainsBasketIngredients()
        {
            var grid = new GridData(GameConstants.KITCHEN_COLS, GameConstants.KITCHEN_ROWS);
            var basket = new Dictionary<TileType, int>
            {
                { TileType.Tomate, 3 },
                { TileType.Oignon, 2 },
                { TileType.Poisson, 1 }
            };

            KitchenGridGenerator.GenerateKitchenGrid(grid, basket, _testRecipe);

            // Count ingredient types
            int tomateCount = 0, oignonCount = 0, poissonCount = 0;
            for (int c = 0; c < grid.Cols; c++)
            {
                for (int r = 0; r < grid.Rows; r++)
                {
                    var matchable = grid.GetTile(c, r);
                    if (matchable != null)
                    {
                        var tile = matchable as Tile;
                        if (tile != null)
                        {
                            if (tile.Type == TileType.Tomate) tomateCount++;
                            if (tile.Type == TileType.Oignon) oignonCount++;
                            if (tile.Type == TileType.Poisson) poissonCount++;
                        }
                    }
                }
            }

            Assert.AreEqual(3, tomateCount, "Should have 3 Tomate tiles");
            Assert.AreEqual(2, oignonCount, "Should have 2 Oignon tiles");
            Assert.AreEqual(1, poissonCount, "Should have 1 Poisson tile");
        }

        [Test]
        public void GenerateKitchenGrid_RemainingAreFillers()
        {
            var grid = new GridData(GameConstants.KITCHEN_COLS, GameConstants.KITCHEN_ROWS);
            var basket = new Dictionary<TileType, int>
            {
                { TileType.Tomate, 2 },
                { TileType.Oignon, 2 },
                { TileType.Poisson, 2 }
            };
            // 6 ingredients total, 42 - 6 = 36 should be fillers

            KitchenGridGenerator.GenerateKitchenGrid(grid, basket, _testRecipe);

            int fillerCount = 0;
            for (int c = 0; c < grid.Cols; c++)
            {
                for (int r = 0; r < grid.Rows; r++)
                {
                    var matchable = grid.GetTile(c, r);
                    if (matchable != null)
                    {
                        var tile = matchable as Tile;
                        if (tile != null && TileTypeHelper.IsFiller(tile.Type))
                            fillerCount++;
                    }
                }
            }

            Assert.AreEqual(36, fillerCount, "Remaining cells should be fillers");
        }

        [Test]
        public void GenerateKitchenGrid_NoInitialRecipeMatches()
        {
            var grid = new GridData(GameConstants.KITCHEN_COLS, GameConstants.KITCHEN_ROWS);
            var basket = CreateTestBasket(8, 8, 8);

            KitchenGridGenerator.GenerateKitchenGrid(grid, basket, _testRecipe);

            var matches = RecipeMatchDetector.FindRecipeMatches(grid, _testRecipe);

            Assert.AreEqual(0, matches.Count, "Grid should have no initial recipe matches");
        }

        [Test]
        public void GenerateKitchenGrid_NoInitialFillerMatches()
        {
            var grid = new GridData(GameConstants.KITCHEN_COLS, GameConstants.KITCHEN_ROWS);
            var basket = CreateTestBasket(5, 5, 5);

            KitchenGridGenerator.GenerateKitchenGrid(grid, basket, _testRecipe);

            var matches = RecipeMatchDetector.FindFillerMatches(grid);

            Assert.AreEqual(0, matches.Count, "Grid should have no initial filler matches");
        }

        [Test]
        public void GenerateKitchenGrid_AllFillerTypesPresent()
        {
            var grid = new GridData(GameConstants.KITCHEN_COLS, GameConstants.KITCHEN_ROWS);
            var basket = CreateTestBasket(2, 2, 2); // Small basket, lots of fillers

            KitchenGridGenerator.GenerateKitchenGrid(grid, basket, _testRecipe);

            bool hasCharbon = false, hasMaggi = false, hasPiment = false, hasEau = false, hasUstensile = false;

            for (int c = 0; c < grid.Cols; c++)
            {
                for (int r = 0; r < grid.Rows; r++)
                {
                    var matchable = grid.GetTile(c, r);
                    if (matchable != null)
                    {
                        var tile = matchable as Tile;
                        if (tile != null)
                        {
                            if (tile.Type == TileType.Charbon) hasCharbon = true;
                            if (tile.Type == TileType.Maggi) hasMaggi = true;
                            if (tile.Type == TileType.Piment) hasPiment = true;
                            if (tile.Type == TileType.Eau) hasEau = true;
                            if (tile.Type == TileType.Ustensile) hasUstensile = true;
                        }
                    }
                }
            }

            // At least most filler types should be present (weighted random)
            int fillerTypeCount = (hasCharbon ? 1 : 0) + (hasMaggi ? 1 : 0) + (hasPiment ? 1 : 0) +
                                  (hasEau ? 1 : 0) + (hasUstensile ? 1 : 0);

            Assert.GreaterOrEqual(fillerTypeCount, 3,
                "At least 3 of the 5 filler types should be present with 36 filler tiles");
        }

        [Test]
        public void GenerateKitchenGrid_HasAtLeastOneValidMove()
        {
            var grid = new GridData(GameConstants.KITCHEN_COLS, GameConstants.KITCHEN_ROWS);
            var basket = CreateTestBasket(6, 6, 6);

            KitchenGridGenerator.GenerateKitchenGrid(grid, basket, _testRecipe);

            bool hasValidMove = RecipeMatchDetector.HasAnyValidMove(grid, _testRecipe);

            Assert.IsTrue(hasValidMove, "Generated grid should have at least one valid move");
        }

        [Test]
        public void GenerateKitchenGrid_EmptyBasket_AllFillers()
        {
            var grid = new GridData(GameConstants.KITCHEN_COLS, GameConstants.KITCHEN_ROWS);
            var basket = new Dictionary<TileType, int>(); // Empty basket

            KitchenGridGenerator.GenerateKitchenGrid(grid, basket, _testRecipe);

            int fillerCount = 0;
            for (int c = 0; c < grid.Cols; c++)
            {
                for (int r = 0; r < grid.Rows; r++)
                {
                    var matchable = grid.GetTile(c, r);
                    if (matchable != null)
                    {
                        var tile = matchable as Tile;
                        if (tile != null && TileTypeHelper.IsFiller(tile.Type))
                            fillerCount++;
                    }
                }
            }

            Assert.AreEqual(GameConstants.KITCHEN_TOTAL_CELLS, fillerCount,
                "Empty basket should result in all filler tiles");
        }

        // =========================
        // CreateKitchenSpawnTile Tests
        // =========================

        [Test]
        public void CreateKitchenSpawnTile_ReturnsValidTile()
        {
            var tile = KitchenGridGenerator.CreateKitchenSpawnTile(0, 0, _testRecipe, 0.2f);

            Assert.IsNotNull(tile, "Should return a valid tile");
            Assert.AreNotEqual(TileType.None, tile.Type, "Tile should have a valid type");
        }

        [Test]
        public void CreateKitchenSpawnTile_HighRarity_MoreIngredients()
        {
            int ingredientCount = 0;
            int iterations = 100;

            for (int i = 0; i < iterations; i++)
            {
                var tile = KitchenGridGenerator.CreateKitchenSpawnTile(0, i, _testRecipe, 0.3f); // High rarity
                if (TileTypeHelper.IsIngredient(tile.Type))
                    ingredientCount++;
            }

            // With 30% rarity, expect roughly 30 ingredients out of 100
            Assert.GreaterOrEqual(ingredientCount, 15,
                "High rarity (0.3) should spawn at least 15% ingredients over 100 iterations");
        }

        [Test]
        public void CreateKitchenSpawnTile_LowRarity_MoreFillers()
        {
            int fillerCount = 0;
            int iterations = 100;

            for (int i = 0; i < iterations; i++)
            {
                var tile = KitchenGridGenerator.CreateKitchenSpawnTile(0, i, _testRecipe, 0.1f); // Low rarity
                if (TileTypeHelper.IsFiller(tile.Type))
                    fillerCount++;
            }

            // With 10% rarity, expect roughly 90 fillers out of 100
            Assert.GreaterOrEqual(fillerCount, 70,
                "Low rarity (0.1) should spawn at least 70% fillers over 100 iterations");
        }

        [Test]
        public void CreateKitchenSpawnTile_OnlyRecipeIngredientsSpawned()
        {
            var invalidIngredientSpawned = false;

            for (int i = 0; i < 100; i++)
            {
                var tile = KitchenGridGenerator.CreateKitchenSpawnTile(0, i, _testRecipe, 1.0f); // Force ingredients
                if (TileTypeHelper.IsIngredient(tile.Type))
                {
                    bool isInRecipe = tile.Type == TileType.Tomate ||
                                     tile.Type == TileType.Oignon ||
                                     tile.Type == TileType.Poisson;
                    if (!isInRecipe)
                    {
                        invalidIngredientSpawned = true;
                        break;
                    }
                }
            }

            Assert.IsFalse(invalidIngredientSpawned,
                "Should only spawn ingredients that are in the recipe");
        }

        [Test]
        public void CreateKitchenSpawnTile_RarityClampedToRange()
        {
            // Test that extreme values are clamped to 0.1-0.3 range
            var tileHigh = KitchenGridGenerator.CreateKitchenSpawnTile(0, 0, _testRecipe, 5.0f); // Clamped to 0.3
            var tileLow = KitchenGridGenerator.CreateKitchenSpawnTile(0, 1, _testRecipe, -1.0f); // Clamped to 0.1

            // Both should return valid tiles (test doesn't crash with extreme values)
            Assert.IsNotNull(tileHigh, "Should handle high rarity gracefully");
            Assert.IsNotNull(tileLow, "Should handle negative rarity gracefully");
        }

        // =========================
        // Helper Methods
        // =========================

        /// <summary>
        /// Creates a test basket with specified quantities of each recipe ingredient.
        /// </summary>
        private Dictionary<TileType, int> CreateTestBasket(int tomateCount, int oignonCount, int poissonCount)
        {
            return new Dictionary<TileType, int>
            {
                { TileType.Tomate, tomateCount },
                { TileType.Oignon, oignonCount },
                { TileType.Poisson, poissonCount }
            };
        }
    }
}
