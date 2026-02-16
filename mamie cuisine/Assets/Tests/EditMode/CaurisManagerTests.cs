using NUnit.Framework;
using UnityEngine;
using MamieCuisine.Economy;
using MamieCuisine.Utils;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// Unit tests for CaurisManager.
    /// Tests currency balance, earning, spending, transactions, and reset behavior.
    /// </summary>
    [TestFixture]
    public class CaurisManagerTests
    {
        [SetUp]
        public void SetUp()
        {
            // Clear all managers and PlayerPrefs
            CaurisManager.ResetToDefault();
            TransactionLog.ResetToDefault();
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
        }

        [TearDown]
        public void TearDown()
        {
            // Clean up
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
        }

        // =========================
        // Initialize Tests
        // =========================

        [Test]
        public void InitialBalance_IsWelcomeGift_Returns500()
        {
            CaurisManager.Initialize();
            Assert.AreEqual(GameConstants.CAURIS_WELCOME_GIFT, CaurisManager.Balance,
                "Initial balance should be welcome gift (500 cauris)");
        }

        [Test]
        public void Initialize_FirstRun_SetsWelcomeGift()
        {
            CaurisManager.Initialize();
            Assert.AreEqual(500, CaurisManager.Balance, "First run should set welcome gift of 500 cauris");
        }

        // =========================
        // Earn Tests
        // =========================

        [Test]
        public void Earn_PositiveAmount_IncreasesBalance()
        {
            CaurisManager.Initialize();
            int initialBalance = CaurisManager.Balance;

            CaurisManager.Earn(100, "test_reward");

            Assert.AreEqual(initialBalance + 100, CaurisManager.Balance,
                "Earning 100 cauris should increase balance by 100");
        }

        [Test]
        public void Earn_ReturnsNewBalance()
        {
            CaurisManager.Initialize();
            int newBalance = CaurisManager.Earn(50, "test");

            Assert.AreEqual(CaurisManager.Balance, newBalance,
                "Earn should return the new balance");
            Assert.AreEqual(550, newBalance, "500 + 50 = 550");
        }

        [Test]
        public void Earn_LogsTransaction()
        {
            CaurisManager.Initialize();
            TransactionLog.Clear();

            CaurisManager.Earn(75, "level_complete");

            var recent = TransactionLog.GetRecent(1);
            Assert.AreEqual(1, recent.Count, "Earn should log a transaction");
            Assert.AreEqual(75, recent[0].Amount, "Transaction should record correct amount");
            Assert.AreEqual("level_complete", recent[0].Source, "Transaction should record source");
        }

        [Test]
        public void Earn_ZeroAmount_NoChange()
        {
            CaurisManager.Initialize();
            int initialBalance = CaurisManager.Balance;

            CaurisManager.Earn(0, "test");

            Assert.AreEqual(initialBalance, CaurisManager.Balance,
                "Earning 0 cauris should not change balance");
        }

        // =========================
        // Spend Tests
        // =========================

        [Test]
        public void Spend_SufficientBalance_DeductsAndReturnsTrue()
        {
            CaurisManager.Initialize();
            int initialBalance = CaurisManager.Balance;

            bool success = CaurisManager.Spend(100, "purchase");

            Assert.IsTrue(success, "Spending with sufficient balance should succeed");
            Assert.AreEqual(initialBalance - 100, CaurisManager.Balance,
                "Balance should be deducted by 100");
        }

        [Test]
        public void Spend_InsufficientBalance_ReturnsFalse_NoDebit()
        {
            CaurisManager.Initialize();
            int initialBalance = CaurisManager.Balance;

            bool success = CaurisManager.Spend(1000, "expensive_item");

            Assert.IsFalse(success, "Spending more than balance should fail");
            Assert.AreEqual(initialBalance, CaurisManager.Balance,
                "Balance should not change when spend fails");
        }

        [Test]
        public void Spend_ExactBalance_Succeeds()
        {
            CaurisManager.Initialize();
            int balance = CaurisManager.Balance;

            bool success = CaurisManager.Spend(balance, "all_in");

            Assert.IsTrue(success, "Spending exact balance should succeed");
            Assert.AreEqual(0, CaurisManager.Balance, "Balance should be zero after spending all");
        }

        [Test]
        public void Spend_LogsTransaction()
        {
            CaurisManager.Initialize();
            TransactionLog.Clear();

            CaurisManager.Spend(50, "power_up");

            var recent = TransactionLog.GetRecent(1);
            Assert.AreEqual(1, recent.Count, "Spend should log a transaction");
            Assert.AreEqual(-50, recent[0].Amount, "Transaction should record negative amount");
            Assert.AreEqual("power_up", recent[0].Source, "Transaction should record source");
        }

        [Test]
        public void Spend_ZeroAmount_ReturnsFalse()
        {
            CaurisManager.Initialize();
            int initialBalance = CaurisManager.Balance;

            bool success = CaurisManager.Spend(0, "test");

            Assert.IsFalse(success, "Spending 0 cauris should fail");
            Assert.AreEqual(initialBalance, CaurisManager.Balance,
                "Balance should not change");
        }

        // =========================
        // CanAfford Tests
        // =========================

        [Test]
        public void CanAfford_SufficientBalance_ReturnsTrue()
        {
            CaurisManager.Initialize();

            bool canAfford = CaurisManager.CanAfford(100);

            Assert.IsTrue(canAfford, "Should be able to afford 100 cauris with 500 balance");
        }

        [Test]
        public void CanAfford_InsufficientBalance_ReturnsFalse()
        {
            CaurisManager.Initialize();

            bool canAfford = CaurisManager.CanAfford(1000);

            Assert.IsFalse(canAfford, "Should not be able to afford 1000 cauris with 500 balance");
        }

        // =========================
        // Integration Tests
        // =========================

        [Test]
        public void MultipleTransactions_CorrectFinalBalance()
        {
            CaurisManager.Initialize();
            int balance = CaurisManager.Balance; // 500

            CaurisManager.Earn(100, "reward1");     // 600
            CaurisManager.Spend(50, "purchase1");   // 550
            CaurisManager.Earn(200, "reward2");     // 750
            CaurisManager.Spend(150, "purchase2");  // 600

            Assert.AreEqual(600, CaurisManager.Balance,
                "Final balance should be 600 after multiple transactions");
        }

        [Test]
        public void ResetToDefault_RestoresWelcomeGift()
        {
            CaurisManager.Initialize();
            CaurisManager.Earn(500, "test");  // Balance is now 1000
            Assert.AreEqual(1000, CaurisManager.Balance, "Balance should be 1000 after earning");

            CaurisManager.ResetToDefault();

            Assert.AreEqual(GameConstants.CAURIS_WELCOME_GIFT, CaurisManager.Balance,
                "Reset should restore welcome gift balance (500)");
        }
    }
}
