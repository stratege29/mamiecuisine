using NUnit.Framework;
using UnityEngine;
using System;
using MamieCuisine.Economy;
using MamieCuisine.Utils;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// Unit tests for CreditMamieManager.
    /// Tests the safety net system that grants 200 cauris when balance is below 100 (once per day).
    /// </summary>
    [TestFixture]
    public class CreditMamieManagerTests
    {
        private System.Func<DateTime> _originalGetToday;

        [SetUp]
        public void SetUp()
        {
            CaurisManager.ResetToDefault();
            CreditMamieManager.ResetToDefault();
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();

            CaurisManager.Initialize();

            // Store original date func
            _originalGetToday = CreditMamieManager._getToday;
        }

        [TearDown]
        public void TearDown()
        {
            // Restore original date func
            CreditMamieManager._getToday = _originalGetToday;
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
        }

        // =========================
        // Eligibility Tests
        // =========================

        [Test]
        public void IsEligible_BalanceBelow100_NotClaimedToday_True()
        {
            DateTime fakeDate = new DateTime(2025, 1, 1);
            CreditMamieManager._getToday = () => fakeDate;

            // Spend enough to go below threshold
            CaurisManager.Spend(450, "test");  // Balance is now 50

            bool eligible = CreditMamieManager.IsEligible;

            Assert.IsTrue(eligible, "Should be eligible when balance < 100 and not claimed today");
        }

        [Test]
        public void IsEligible_BalanceAbove100_False()
        {
            DateTime fakeDate = new DateTime(2025, 1, 1);
            CreditMamieManager._getToday = () => fakeDate;

            // Balance is 500 (above 100)
            bool eligible = CreditMamieManager.IsEligible;

            Assert.IsFalse(eligible, "Should not be eligible when balance >= 100");
        }

        [Test]
        public void IsEligible_AlreadyClaimedToday_False()
        {
            DateTime fakeDate = new DateTime(2025, 1, 1);
            CreditMamieManager._getToday = () => fakeDate;

            // Spend to go below threshold
            CaurisManager.Spend(450, "test");  // Balance is now 50

            // Claim once
            CreditMamieManager.ClaimCredit();

            // Try to check eligibility again same day
            bool eligible = CreditMamieManager.IsEligible;

            Assert.IsFalse(eligible, "Should not be eligible after claiming today");
        }

        // =========================
        // Claim Tests
        // =========================

        [Test]
        public void ClaimCredit_Adds200Cauris()
        {
            DateTime fakeDate = new DateTime(2025, 1, 1);
            CreditMamieManager._getToday = () => fakeDate;

            // Spend to go below threshold
            CaurisManager.Spend(450, "test");  // Balance is now 50
            int balanceBefore = CaurisManager.Balance;

            bool success = CreditMamieManager.ClaimCredit();

            Assert.IsTrue(success, "Claim should succeed when eligible");
            Assert.AreEqual(balanceBefore + GameConstants.CAURIS_CREDIT_MAMIE, CaurisManager.Balance,
                "Balance should increase by 200 cauris");
            Assert.AreEqual(250, CaurisManager.Balance, "50 + 200 = 250");
        }

        [Test]
        public void ClaimCredit_SameDay_ReturnsFalse()
        {
            DateTime fakeDate = new DateTime(2025, 1, 1);
            CreditMamieManager._getToday = () => fakeDate;

            CaurisManager.Spend(450, "test");  // Balance is now 50

            // First claim
            bool success1 = CreditMamieManager.ClaimCredit();
            Assert.IsTrue(success1, "First claim should succeed");

            // Spend again to go below 100
            CaurisManager.Spend(200, "test");  // Balance is now 50 again

            // Second claim same day
            bool success2 = CreditMamieManager.ClaimCredit();

            Assert.IsFalse(success2, "Second claim on same day should fail");
        }

        [Test]
        public void ClaimCredit_NextDay_SucceedsAgain()
        {
            DateTime day1 = new DateTime(2025, 1, 1);
            DateTime day2 = new DateTime(2025, 1, 2);

            // Day 1: claim
            CreditMamieManager._getToday = () => day1;
            CaurisManager.Spend(450, "test");  // Balance is now 50
            bool success1 = CreditMamieManager.ClaimCredit();
            Assert.IsTrue(success1, "Day 1 claim should succeed");

            // Day 2: spend again and claim
            CreditMamieManager._getToday = () => day2;
            CaurisManager.Spend(200, "test");  // Balance is now 50 again
            bool success2 = CreditMamieManager.ClaimCredit();

            Assert.IsTrue(success2, "Day 2 claim should succeed (new day)");
        }

        [Test]
        public void ClaimCredit_BalanceAbove100_ReturnsFalse()
        {
            DateTime fakeDate = new DateTime(2025, 1, 1);
            CreditMamieManager._getToday = () => fakeDate;

            // Balance is 500 (above threshold)
            bool success = CreditMamieManager.ClaimCredit();

            Assert.IsFalse(success, "Claim should fail when balance >= 100");
            Assert.AreEqual(500, CaurisManager.Balance, "Balance should not change");
        }

        // =========================
        // Reset Tests
        // =========================

        [Test]
        public void ResetToDefault_ClearsState()
        {
            DateTime fakeDate = new DateTime(2025, 1, 1);
            CreditMamieManager._getToday = () => fakeDate;

            CaurisManager.Spend(450, "test");  // Balance is now 50
            CreditMamieManager.ClaimCredit();

            Assert.IsFalse(CreditMamieManager.IsEligible, "Should not be eligible after claim");

            CreditMamieManager.ResetToDefault();
            // Spend again to go below 100
            CaurisManager.Spend(200, "test");

            Assert.IsTrue(CreditMamieManager.IsEligible, "Should be eligible after reset");
        }
    }
}
