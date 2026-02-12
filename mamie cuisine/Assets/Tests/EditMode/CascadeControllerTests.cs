using NUnit.Framework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TestTools;
using MamieCuisine.Gameplay;
using MamieCuisine.Core;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// Unit tests for CascadeController.
    /// Tests cascade loop logic, event firing, and time bonus calculations.
    /// </summary>
    [TestFixture]
    public class CascadeControllerTests
    {
        // =========================
        // GetTimeBonusForCascade Tests
        // =========================

        [Test]
        public void GetTimeBonusForCascade_x1_Returns0()
        {
            int bonus = CascadeController.GetTimeBonusForCascade(1);
            Assert.AreEqual(0, bonus, "x1 multiplier (initial match) should give no bonus");
        }

        [Test]
        public void GetTimeBonusForCascade_x2_Returns2()
        {
            int bonus = CascadeController.GetTimeBonusForCascade(2);
            Assert.AreEqual(2, bonus, "x2 multiplier should give +2s bonus");
        }

        [Test]
        public void GetTimeBonusForCascade_x3_Returns4()
        {
            int bonus = CascadeController.GetTimeBonusForCascade(3);
            Assert.AreEqual(4, bonus, "x3 multiplier should give +4s bonus");
        }

        [Test]
        public void GetTimeBonusForCascade_x4_Returns6()
        {
            int bonus = CascadeController.GetTimeBonusForCascade(4);
            Assert.AreEqual(6, bonus, "x4 multiplier should give +6s bonus");
        }

        [Test]
        public void GetTimeBonusForCascade_x5_Returns8()
        {
            int bonus = CascadeController.GetTimeBonusForCascade(5);
            Assert.AreEqual(8, bonus, "x5 multiplier should give +8s bonus");
        }

        [Test]
        public void GetTimeBonusForCascade_x10_Returns8()
        {
            int bonus = CascadeController.GetTimeBonusForCascade(10);
            Assert.AreEqual(8, bonus, "x10+ multiplier should cap at +8s bonus");
        }

        [Test]
        public void GetTimeBonusForCascade_x0_Returns0()
        {
            int bonus = CascadeController.GetTimeBonusForCascade(0);
            Assert.AreEqual(0, bonus, "x0 (no cascades) should give no bonus");
        }

        [Test]
        public void GetTimeBonusForCascade_NegativeInput_Returns0()
        {
            int bonus = CascadeController.GetTimeBonusForCascade(-1);
            Assert.AreEqual(0, bonus, "Negative multiplier should give no bonus");
        }

        // =========================
        // Cascade Multiplier Tests
        // =========================

        [Test]
        public void LastCascadeMultiplier_InitiallyZero()
        {
            var gridData = new GridData(5, 5);
            var cascadeController = CreateMockCascadeController(gridData);

            Assert.AreEqual(0, cascadeController.LastCascadeMultiplier,
                "LastCascadeMultiplier should be 0 before any cascades");
        }

        // Note: Full cascade integration tests would require Unity Test Runner (PlayMode)
        // since ProcessCascades uses coroutines and MonoBehaviour dependencies.
        // These EditMode tests focus on pure logic methods.

        // =========================
        // Helper Methods
        // =========================

        /// <summary>
        /// Creates a mock CascadeController for testing.
        /// Note: This requires mock implementations of GridView, TilePoolManager, and GravitySystem.
        /// Full integration tests should be done in PlayMode tests.
        /// </summary>
        private CascadeController CreateMockCascadeController(GridData gridData)
        {
            // For EditMode tests, we can only test static methods and constructor
            // Full coroutine-based tests require PlayMode with Unity runtime
            return new CascadeController(gridData, null, null, null);
        }
    }
}
