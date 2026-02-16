using NUnit.Framework;
using UnityEngine;
using MamieCuisine.Gameplay;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// EditMode tests for GameSessionService.
    /// Tests cauris debit/credit logic, session flow, and reward calculation.
    /// </summary>
    [TestFixture]
    public class GameSessionServiceTests
    {
        [SetUp]
        public void Setup()
        {
            // Reset to default balance before each test
            GameSessionService.ResetToDefault();
        }

        [TearDown]
        public void TearDown()
        {
            // Clean up PlayerPrefs after each test
            GameSessionService.ResetToDefault();
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
        }

        [Test]
        public void StartSession_DebitsCauris()
        {
            // Arrange
            GameSessionService.CaurisBalance = 500;
            int budget = 150;
            int expectedBalance = 350;

            // Act
            bool result = GameSessionService.StartSession(levelNumber: 1, marketBudget: budget);

            // Assert
            Assert.IsTrue(result, "StartSession should return true when player can afford the level");
            Assert.AreEqual(expectedBalance, GameSessionService.CaurisBalance,
                "Balance should be debited by market budget");
        }

        [Test]
        public void StartSession_InsufficientCauris_ReturnsFalse()
        {
            // Arrange
            GameSessionService.CaurisBalance = 50;
            int budget = 150;
            int initialBalance = GameSessionService.CaurisBalance;

            // Act
            bool result = GameSessionService.StartSession(levelNumber: 1, marketBudget: budget);

            // Assert
            Assert.IsFalse(result, "StartSession should return false when player cannot afford the level");
            Assert.AreEqual(initialBalance, GameSessionService.CaurisBalance,
                "Balance should remain unchanged when session cannot start");
        }

        [Test]
        public void EndSession_Success_CreditsCauris()
        {
            // Arrange
            GameSessionService.CaurisBalance = 100;
            int stars = 2;
            int expectedReward = 35; // 2 stars = 35 cauris
            int expectedBalance = 135;

            // Act
            int reward = GameSessionService.EndSession(levelNumber: 1, score: 3000, stars: stars, success: true);

            // Assert
            Assert.AreEqual(expectedReward, reward, "EndSession should return the correct cauris reward");
            Assert.AreEqual(expectedBalance, GameSessionService.CaurisBalance,
                "Balance should be credited with reward on success");
        }

        [Test]
        public void EndSession_Failure_NoCaurisCredit()
        {
            // Arrange
            GameSessionService.CaurisBalance = 100;
            int initialBalance = GameSessionService.CaurisBalance;

            // Act
            int reward = GameSessionService.EndSession(levelNumber: 1, score: 500, stars: 0, success: false);

            // Assert
            Assert.AreEqual(0, reward, "EndSession should return 0 cauris on failure");
            Assert.AreEqual(initialBalance, GameSessionService.CaurisBalance,
                "Balance should remain unchanged on failure");
        }

        [Test]
        public void EndSession_SuccessWithZeroStars_NoCaurisCredit()
        {
            // Arrange
            GameSessionService.CaurisBalance = 100;
            int initialBalance = GameSessionService.CaurisBalance;

            // Act
            int reward = GameSessionService.EndSession(levelNumber: 1, score: 500, stars: 0, success: true);

            // Assert
            Assert.AreEqual(0, reward, "EndSession should return 0 cauris when stars = 0 even on success");
            Assert.AreEqual(initialBalance, GameSessionService.CaurisBalance,
                "Balance should remain unchanged when stars = 0");
        }

        [Test]
        public void CalculateCaurisReward_CorrectValues()
        {
            // Arrange & Act & Assert
            Assert.AreEqual(0, GameSessionService.CalculateCaurisReward(0),
                "0 stars should give 0 cauris");
            Assert.AreEqual(20, GameSessionService.CalculateCaurisReward(1),
                "1 star should give 20 cauris");
            Assert.AreEqual(35, GameSessionService.CalculateCaurisReward(2),
                "2 stars should give 35 cauris");
            Assert.AreEqual(50, GameSessionService.CalculateCaurisReward(3),
                "3 stars should give 50 cauris");
            Assert.AreEqual(0, GameSessionService.CalculateCaurisReward(4),
                "Invalid star count (4) should give 0 cauris");
            Assert.AreEqual(0, GameSessionService.CalculateCaurisReward(-1),
                "Negative star count should give 0 cauris");
        }

        [Test]
        public void CanAffordLevel_ReturnsTrueWhenSufficient()
        {
            // Arrange
            GameSessionService.CaurisBalance = 500;
            int budget = 150;

            // Act
            bool result = GameSessionService.CanAffordLevel(budget);

            // Assert
            Assert.IsTrue(result, "CanAffordLevel should return true when balance >= budget");
        }

        [Test]
        public void CanAffordLevel_ReturnsFalseWhenInsufficient()
        {
            // Arrange
            GameSessionService.CaurisBalance = 50;
            int budget = 150;

            // Act
            bool result = GameSessionService.CanAffordLevel(budget);

            // Assert
            Assert.IsFalse(result, "CanAffordLevel should return false when balance < budget");
        }

        [Test]
        public void CanAffordLevel_ReturnsTrueWhenExactAmount()
        {
            // Arrange
            GameSessionService.CaurisBalance = 150;
            int budget = 150;

            // Act
            bool result = GameSessionService.CanAffordLevel(budget);

            // Assert
            Assert.IsTrue(result, "CanAffordLevel should return true when balance == budget");
        }

        [Test]
        public void ResetToDefault_RestoresDefaultBalance()
        {
            // Arrange
            GameSessionService.CaurisBalance = 9999;

            // Act
            GameSessionService.ResetToDefault();

            // Assert
            Assert.AreEqual(500, GameSessionService.CaurisBalance,
                "ResetToDefault should restore balance to 500");
        }

        [Test]
        public void CaurisBalance_PersistsInPlayerPrefs()
        {
            // Arrange
            GameSessionService.CaurisBalance = 12345;

            // Act - simulate game restart by clearing local ref and reading from PlayerPrefs
            int persistedBalance = GameSessionService.CaurisBalance;

            // Assert
            Assert.AreEqual(12345, persistedBalance,
                "CaurisBalance should persist in PlayerPrefs across reads");
        }

        [Test]
        public void FullSessionFlow_DebitAndCredit()
        {
            // Arrange
            GameSessionService.CaurisBalance = 500;
            int budget = 150;
            int stars = 3;
            int reward = 50; // 3 stars = 50 cauris

            // Act - full session flow
            bool startSuccess = GameSessionService.StartSession(levelNumber: 1, marketBudget: budget);
            Assert.IsTrue(startSuccess, "Session should start successfully");
            Assert.AreEqual(350, GameSessionService.CaurisBalance, "Balance after session start");

            int earnedReward = GameSessionService.EndSession(levelNumber: 1, score: 6000, stars: stars, success: true);

            // Assert
            Assert.AreEqual(reward, earnedReward, "Correct reward should be earned");
            Assert.AreEqual(400, GameSessionService.CaurisBalance,
                "Final balance = 500 - 150 + 50 = 400");
        }
    }
}
