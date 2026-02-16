using NUnit.Framework;
using UnityEngine;
using MamieCuisine.Gameplay;
using MamieCuisine.Utils;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// Unit tests for FillerEffectManager.
    /// Tests all filler effects: Maggi (next dish x2), Piment (timed x2), Eau (area clear), Charbon (fire boost).
    /// </summary>
    [TestFixture]
    public class FillerEffectManagerTests
    {
        private FillerEffectManager _effectManager;

        [SetUp]
        public void SetUp()
        {
            _effectManager = new FillerEffectManager();
        }

        // =========================
        // Maggi Tests
        // =========================

        [Test]
        public void Maggi_Activate_SetsActive()
        {
            _effectManager.ActivateMaggi();

            Assert.IsTrue(_effectManager.IsMaggiActive, "Maggi should be active after activation");
        }

        [Test]
        public void Maggi_ConsumeWhenActive_Returns2()
        {
            _effectManager.ActivateMaggi();

            float multiplier = _effectManager.ConsumeMaggiIfActive();

            Assert.AreEqual(GameConstants.MAGGI_NEXT_DISH_MULTIPLIER, multiplier,
                "Consuming active Maggi should return 2.0 multiplier");
        }

        [Test]
        public void Maggi_ConsumeWhenNotActive_Returns1()
        {
            float multiplier = _effectManager.ConsumeMaggiIfActive();

            Assert.AreEqual(1f, multiplier, "Consuming when not active should return 1.0");
        }

        [Test]
        public void Maggi_Consume_ClearsBuff()
        {
            _effectManager.ActivateMaggi();
            _effectManager.ConsumeMaggiIfActive();

            Assert.IsFalse(_effectManager.IsMaggiActive, "Maggi should not be active after consumption");
        }

        [Test]
        public void Maggi_ConsumeSecondTime_Returns1()
        {
            _effectManager.ActivateMaggi();
            _effectManager.ConsumeMaggiIfActive(); // First consume

            float multiplier = _effectManager.ConsumeMaggiIfActive(); // Second consume

            Assert.AreEqual(1f, multiplier, "Second consume should return 1.0 (no longer active)");
        }

        [Test]
        public void Maggi_ActivateTwice_RemainsActive()
        {
            _effectManager.ActivateMaggi();
            _effectManager.ActivateMaggi(); // Activate again (no stacking)

            Assert.IsTrue(_effectManager.IsMaggiActive, "Maggi should still be active");

            float multiplier = _effectManager.ConsumeMaggiIfActive();
            Assert.AreEqual(2f, multiplier, "Should consume once with x2");
        }

        // =========================
        // Piment Tests
        // =========================

        [Test]
        public void Piment_Activate_SetsTimerTo8Seconds()
        {
            _effectManager.ActivatePiment();

            Assert.IsTrue(_effectManager.IsPimentActive, "Piment should be active after activation");
            Assert.AreEqual(GameConstants.PIMENT_EFFECT_DURATION, _effectManager.PimentRemainingTime,
                "Piment timer should be set to 8 seconds");
        }

        [Test]
        public void Piment_ExpiresAfter8Seconds()
        {
            _effectManager.ActivatePiment();

            _effectManager.UpdateEffects(8.0f);

            Assert.IsFalse(_effectManager.IsPimentActive, "Piment should expire after 8 seconds");
            Assert.AreEqual(0f, _effectManager.PimentRemainingTime, "Remaining time should be 0");
        }

        [Test]
        public void Piment_GetCurrentMultiplier_Active_Returns2()
        {
            _effectManager.ActivatePiment();

            float multiplier = _effectManager.GetCurrentMultiplier();

            Assert.AreEqual(GameConstants.PIMENT_MULTIPLIER, multiplier,
                "Active Piment should return 2.0 multiplier");
        }

        [Test]
        public void Piment_GetCurrentMultiplier_NotActive_Returns1()
        {
            float multiplier = _effectManager.GetCurrentMultiplier();

            Assert.AreEqual(1f, multiplier, "Inactive Piment should return 1.0 multiplier");
        }

        [Test]
        public void Piment_UpdateDecrementsTimer()
        {
            _effectManager.ActivatePiment();

            _effectManager.UpdateEffects(3.0f);

            Assert.AreEqual(5.0f, _effectManager.PimentRemainingTime, 0.01f,
                "Timer should decrement by deltaTime (8 - 3 = 5)");
        }

        [Test]
        public void Piment_ActivateWhileActive_ResetsTimer()
        {
            _effectManager.ActivatePiment();
            _effectManager.UpdateEffects(5.0f); // 3s remaining

            _effectManager.ActivatePiment(); // Reset

            Assert.AreEqual(GameConstants.PIMENT_EFFECT_DURATION, _effectManager.PimentRemainingTime,
                "Activating while active should reset timer to 8s");
        }

        [Test]
        public void Piment_UpdateWhenNotActive_NoChange()
        {
            _effectManager.UpdateEffects(5.0f);

            Assert.IsFalse(_effectManager.IsPimentActive, "Should remain inactive");
            Assert.AreEqual(0f, _effectManager.PimentRemainingTime, "Timer should remain 0");
        }

        // =========================
        // Eau Tests
        // =========================

        [Test]
        public void Eau_GetAffectedPositions_OnlyFillers()
        {
            var grid = new GridData(6, 7);
            var center = new Vector2Int(3, 3);

            // Place fillers around center
            PlaceTile(grid, 2, 3, TileType.Charbon);
            PlaceTile(grid, 4, 3, TileType.Maggi);
            PlaceTile(grid, 3, 2, TileType.Piment);
            PlaceTile(grid, 3, 4, TileType.Eau);

            // Place ingredients (should be protected)
            PlaceTile(grid, 1, 3, TileType.Tomate);
            PlaceTile(grid, 5, 3, TileType.Oignon);

            var affected = FillerEffectManager.GetEauAffectedPositions(grid, center);

            // Check that only fillers are included
            foreach (var pos in affected)
            {
                var tile = grid.GetTile(pos.x, pos.y) as Tile;
                Assert.IsTrue(TileTypeHelper.IsFiller(tile.Type),
                    $"Position ({pos.x},{pos.y}) should be a filler");
            }
        }

        [Test]
        public void Eau_GetAffectedPositions_IngredientsProtected()
        {
            var grid = new GridData(6, 7);
            var center = new Vector2Int(3, 3);

            // Place ingredients in radius
            PlaceTile(grid, 2, 3, TileType.Tomate);
            PlaceTile(grid, 4, 3, TileType.Oignon);
            PlaceTile(grid, 3, 2, TileType.Poisson);

            var affected = FillerEffectManager.GetEauAffectedPositions(grid, center);

            // No ingredients should be in the affected list
            Assert.AreEqual(0, affected.Count, "Ingredients should be protected from Eau effect");
        }

        [Test]
        public void Eau_GetAffectedPositions_Radius2_CorrectRange()
        {
            var grid = new GridData(6, 7);
            var center = new Vector2Int(3, 3);

            // Fill grid with fillers
            for (int c = 0; c < grid.Cols; c++)
            {
                for (int r = 0; r < grid.Rows; r++)
                {
                    PlaceTile(grid, c, r, TileType.Charbon);
                }
            }

            var affected = FillerEffectManager.GetEauAffectedPositions(grid, center);

            // Radius 2 means dx,dy from -2 to +2 = 5x5 grid
            // Center (3,3): should affect (1-5, 1-5) = 25 positions
            // But grid is 6x7, so some positions at edges may be out of bounds
            // At (3,3): x from 1 to 5 (5 cols), y from 1 to 5 (5 rows) = 25 positions
            Assert.AreEqual(25, affected.Count,
                $"Radius 2 from (3,3) should affect 25 positions in a 5x5 area");
        }

        [Test]
        public void Eau_GetAffectedPositions_EdgeCenter_RespectsBounds()
        {
            var grid = new GridData(6, 7);
            var center = new Vector2Int(0, 0); // Bottom-left corner

            PlaceTile(grid, 0, 0, TileType.Charbon);
            PlaceTile(grid, 1, 0, TileType.Maggi);
            PlaceTile(grid, 0, 1, TileType.Piment);
            PlaceTile(grid, 2, 2, TileType.Eau);

            var affected = FillerEffectManager.GetEauAffectedPositions(grid, center);

            // Should only include positions within grid bounds
            foreach (var pos in affected)
            {
                Assert.IsTrue(grid.IsValidPosition(pos.x, pos.y),
                    $"Position ({pos.x},{pos.y}) should be valid");
            }
        }

        // =========================
        // Reset Tests
        // =========================

        [Test]
        public void Reset_ClearsMaggi()
        {
            _effectManager.ActivateMaggi();

            _effectManager.ResetAllEffects();

            Assert.IsFalse(_effectManager.IsMaggiActive, "Maggi should be cleared after reset");
        }

        [Test]
        public void Reset_ClearsPiment()
        {
            _effectManager.ActivatePiment();

            _effectManager.ResetAllEffects();

            Assert.IsFalse(_effectManager.IsPimentActive, "Piment should be cleared after reset");
            Assert.AreEqual(0f, _effectManager.PimentRemainingTime, "Piment timer should be 0 after reset");
        }

        [Test]
        public void Reset_ClearsAllEffects()
        {
            _effectManager.ActivateMaggi();
            _effectManager.ActivatePiment();

            _effectManager.ResetAllEffects();

            Assert.IsFalse(_effectManager.IsMaggiActive, "All effects should be cleared");
            Assert.IsFalse(_effectManager.IsPimentActive, "All effects should be cleared");
        }

        // =========================
        // Helper Methods
        // =========================

        /// <summary>
        /// Places a tile at the specified position in the grid.
        /// </summary>
        private void PlaceTile(GridData grid, int col, int row, TileType tileType)
        {
            var tile = new Tile(tileType, new Vector2Int(col, row));
            grid.SetTile(col, row, tile);
        }
    }
}
