using NUnit.Framework;
using UnityEngine;
using MamieCuisine.Gameplay;
using MamieCuisine.Utils;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// EditMode tests for LivesManager static class.
    /// Tests lives consumption, regeneration over time, and persistence.
    /// Uses a fake timestamp to control time passage without waiting for real time.
    /// </summary>
    [TestFixture]
    public class LivesManagerTests
    {
        private double _fakeTimestamp;

        [SetUp]
        public void SetUp()
        {
            // Reset PlayerPrefs and setup fake time
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();

            _fakeTimestamp = 1000000.0;
            LivesManager._getTimestamp = () => _fakeTimestamp;
            LivesManager.ResetToDefault();
        }

        [TearDown]
        public void TearDown()
        {
            // Restore real timestamp function
            LivesManager._getTimestamp = () => System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
        }

        // =========================
        // Initial State Tests
        // =========================

        [Test]
        public void InitialState_HasMaxLives()
        {
            // Arrange & Act - after reset in SetUp

            // Assert
            Assert.AreEqual(GameConstants.MAX_LIVES, LivesManager.CurrentLives,
                $"Initial state should have MAX_LIVES ({GameConstants.MAX_LIVES})");
        }

        // =========================
        // ConsumeLife Tests
        // =========================

        [Test]
        public void ConsumeLife_DecrementsBy1()
        {
            // Arrange
            int initialLives = LivesManager.CurrentLives;

            // Act
            bool result = LivesManager.ConsumeLife();

            // Assert
            Assert.IsTrue(result, "ConsumeLife should return true when lives are available");
            Assert.AreEqual(initialLives - 1, LivesManager.CurrentLives,
                "Lives should decrement by 1");
        }

        [Test]
        public void ConsumeLife_AtZero_ReturnsFalse()
        {
            // Arrange - consume all lives
            for (int i = 0; i < GameConstants.MAX_LIVES; i++)
            {
                LivesManager.ConsumeLife();
            }
            Assert.AreEqual(0, LivesManager.CurrentLives);

            // Act - try to consume when at zero
            bool result = LivesManager.ConsumeLife();

            // Assert
            Assert.IsFalse(result, "ConsumeLife should return false when lives are at 0");
        }

        [Test]
        public void ConsumeLife_AtZero_LivesStayZero()
        {
            // Arrange - consume all lives
            for (int i = 0; i < GameConstants.MAX_LIVES; i++)
            {
                LivesManager.ConsumeLife();
            }

            // Act - try to consume again
            LivesManager.ConsumeLife();

            // Assert
            Assert.AreEqual(0, LivesManager.CurrentLives,
                "Lives should remain at 0 when consuming at 0");
        }

        // =========================
        // HasLives Tests
        // =========================

        [Test]
        public void HasLives_WhenFull_ReturnsTrue()
        {
            // Arrange - at max lives

            // Act & Assert
            Assert.IsTrue(LivesManager.HasLives,
                "HasLives should return true when lives are at maximum");
        }

        [Test]
        public void HasLives_WhenZero_ReturnsFalse()
        {
            // Arrange - consume all lives
            for (int i = 0; i < GameConstants.MAX_LIVES; i++)
            {
                LivesManager.ConsumeLife();
            }

            // Act & Assert
            Assert.IsFalse(LivesManager.HasLives,
                "HasLives should return false when lives are at 0");
        }

        // =========================
        // AddLife Tests
        // =========================

        [Test]
        public void AddLife_IncrementsBy1()
        {
            // Arrange - consume one life first
            LivesManager.ConsumeLife();
            int livesBeforeAdd = LivesManager.CurrentLives;

            // Act
            LivesManager.AddLife(1);

            // Assert
            Assert.AreEqual(livesBeforeAdd + 1, LivesManager.CurrentLives,
                "AddLife should increment lives by 1");
        }

        [Test]
        public void AddLife_CapsAtMax()
        {
            // Arrange - at 4 lives
            LivesManager.ConsumeLife();
            Assert.AreEqual(GameConstants.MAX_LIVES - 1, LivesManager.CurrentLives);

            // Act - try to add 3 lives (would be 7 without cap)
            LivesManager.AddLife(3);

            // Assert
            Assert.AreEqual(GameConstants.MAX_LIVES, LivesManager.CurrentLives,
                $"Lives should cap at MAX_LIVES ({GameConstants.MAX_LIVES}), not exceed it");
        }

        // =========================
        // GetSecondsUntilNextLife Tests
        // =========================

        [Test]
        public void GetSecondsUntilNextLife_WhenFull_ReturnsNegative()
        {
            // Arrange - at max lives

            // Act
            float seconds = LivesManager.GetSecondsUntilNextLife();

            // Assert
            Assert.AreEqual(-1f, seconds,
                "GetSecondsUntilNextLife should return -1 when lives are at maximum");
        }

        // =========================
        // Regeneration Over Time Tests
        // =========================

        [Test]
        public void Regen_After1800Seconds_AddsOneLife()
        {
            // Arrange - consume 2 lives (down to 3)
            LivesManager.ConsumeLife();
            LivesManager.ConsumeLife();
            Assert.AreEqual(3, LivesManager.CurrentLives);

            // Act - advance time by 1800 seconds (LIFE_REGEN_TIME)
            _fakeTimestamp += GameConstants.LIFE_REGEN_TIME;
            int livesAfterRegen = LivesManager.CurrentLives;

            // Assert
            Assert.AreEqual(4, livesAfterRegen,
                $"After {GameConstants.LIFE_REGEN_TIME} seconds, 1 life should regenerate");
        }

        [Test]
        public void Regen_After3600Seconds_AddsTwoLives()
        {
            // Arrange - consume 3 lives (down to 2)
            LivesManager.ConsumeLife();
            LivesManager.ConsumeLife();
            LivesManager.ConsumeLife();
            Assert.AreEqual(2, LivesManager.CurrentLives);

            // Act - advance time by 3600 seconds (2 * LIFE_REGEN_TIME)
            _fakeTimestamp += GameConstants.LIFE_REGEN_TIME * 2;
            int livesAfterRegen = LivesManager.CurrentLives;

            // Assert
            Assert.AreEqual(4, livesAfterRegen,
                $"After {GameConstants.LIFE_REGEN_TIME * 2} seconds, 2 lives should regenerate");
        }

        [Test]
        public void Regen_CapsAtMax()
        {
            // Arrange - consume 1 life (down to 4)
            LivesManager.ConsumeLife();
            Assert.AreEqual(4, LivesManager.CurrentLives);

            // Act - advance time by 3600 seconds (2 * LIFE_REGEN_TIME, would add 2 lives)
            _fakeTimestamp += GameConstants.LIFE_REGEN_TIME * 2;
            int livesAfterRegen = LivesManager.CurrentLives;

            // Assert
            Assert.AreEqual(GameConstants.MAX_LIVES, livesAfterRegen,
                $"Regeneration should cap at MAX_LIVES ({GameConstants.MAX_LIVES})");
        }
    }
}
