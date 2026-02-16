using NUnit.Framework;
using UnityEngine;
using System;
using MamieCuisine.Economy;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// Unit tests for DailyRewardManager.
    /// Tests daily reward claims, streaks, 7-day cycles, power-up/legendary bonuses, and date injection.
    /// </summary>
    [TestFixture]
    public class DailyRewardManagerTests
    {
        private System.Func<DateTime> _originalGetToday;

        [SetUp]
        public void SetUp()
        {
            CaurisManager.ResetToDefault();
            InventoryManager.ResetToDefault();
            DailyRewardManager.ResetToDefault();
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();

            CaurisManager.Initialize();

            // Store original date func
            _originalGetToday = DailyRewardManager._getToday;
        }

        [TearDown]
        public void TearDown()
        {
            // Restore original date func
            DailyRewardManager._getToday = _originalGetToday;
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
        }

        // =========================
        // First Claim Tests
        // =========================

        [Test]
        public void FirstClaim_Day0_Gives25Cauris()
        {
            DateTime fakeDate = new DateTime(2025, 1, 1);
            DailyRewardManager._getToday = () => fakeDate;

            int initialBalance = CaurisManager.Balance;
            var result = DailyRewardManager.TryClaimToday();

            Assert.IsNotNull(result, "First claim should succeed");
            Assert.AreEqual(GameConstants.DAILY_LOGIN_CAURIS[0], result.Value.CaurisAmount,
                "Day 1 reward should be 25 cauris");
            Assert.AreEqual(initialBalance + 25, CaurisManager.Balance,
                "Balance should increase by 25");
            Assert.AreEqual(0, DailyRewardManager.CurrentStreakDay,
                "Streak day should be 0 (first day)");
        }

        // =========================
        // Consecutive Days Tests
        // =========================

        [Test]
        public void SecondConsecutiveDay_Day1_Gives35Cauris()
        {
            DateTime day1 = new DateTime(2025, 1, 1);
            DateTime day2 = new DateTime(2025, 1, 2);

            // Day 1 claim
            DailyRewardManager._getToday = () => day1;
            DailyRewardManager.TryClaimToday();

            // Day 2 claim
            DailyRewardManager._getToday = () => day2;
            int balanceBefore = CaurisManager.Balance;
            var result = DailyRewardManager.TryClaimToday();

            Assert.IsNotNull(result, "Day 2 claim should succeed");
            Assert.AreEqual(GameConstants.DAILY_LOGIN_CAURIS[1], result.Value.CaurisAmount,
                "Day 2 reward should be 35 cauris");
            Assert.AreEqual(balanceBefore + 35, CaurisManager.Balance,
                "Balance should increase by 35");
            Assert.AreEqual(1, DailyRewardManager.CurrentStreakDay,
                "Streak day should be 1 (second day)");
        }

        [Test]
        public void Day3_GivesBonusPowerUp_OeilDeMamie()
        {
            DateTime startDate = new DateTime(2025, 1, 1);

            // Claim days 0, 1, 2, 3
            for (int i = 0; i <= 3; i++)
            {
                DailyRewardManager._getToday = () => startDate.AddDays(i);
                DailyRewardManager.TryClaimToday();
            }

            // Check Day 3 (index 3) gave Oeil de Mamie
            Assert.AreEqual(1, InventoryManager.GetPowerUpCount(PowerUpType.OeilDeMamie),
                "Day 4 should grant 1 Oeil de Mamie power-up");
        }

        [Test]
        public void Day6_GivesRandomLegendary()
        {
            DateTime startDate = new DateTime(2025, 1, 1);

            // Claim days 0-6
            for (int i = 0; i <= 6; i++)
            {
                DailyRewardManager._getToday = () => startDate.AddDays(i);
                DailyRewardManager.TryClaimToday();
            }

            // Check that one legendary was granted on day 7 (index 6)
            int totalLegendaries = InventoryManager.GetLegendaryCount(LegendaryIngredientType.Adjovan)
                                 + InventoryManager.GetLegendaryCount(LegendaryIngredientType.Kankankan)
                                 + InventoryManager.GetLegendaryCount(LegendaryIngredientType.SelDuVillage);

            Assert.AreEqual(1, totalLegendaries,
                "Day 7 should grant 1 random legendary ingredient");
        }

        // =========================
        // Same Day Tests
        // =========================

        [Test]
        public void SameDay_SecondClaim_ReturnsNull()
        {
            DateTime fakeDate = new DateTime(2025, 1, 1);
            DailyRewardManager._getToday = () => fakeDate;

            // First claim
            var result1 = DailyRewardManager.TryClaimToday();
            Assert.IsNotNull(result1, "First claim should succeed");

            // Second claim same day
            var result2 = DailyRewardManager.TryClaimToday();
            Assert.IsNull(result2, "Second claim on same day should return null");
        }

        [Test]
        public void HasClaimedToday_FalseOnNewDay()
        {
            DateTime day1 = new DateTime(2025, 1, 1);
            DateTime day2 = new DateTime(2025, 1, 2);

            DailyRewardManager._getToday = () => day1;
            DailyRewardManager.TryClaimToday();

            Assert.IsTrue(DailyRewardManager.HasClaimedToday, "Should be true on day 1 after claim");

            DailyRewardManager._getToday = () => day2;

            Assert.IsFalse(DailyRewardManager.HasClaimedToday, "Should be false on new day before claim");
        }

        [Test]
        public void HasClaimedToday_TrueAfterClaim()
        {
            DateTime fakeDate = new DateTime(2025, 1, 1);
            DailyRewardManager._getToday = () => fakeDate;

            Assert.IsFalse(DailyRewardManager.HasClaimedToday, "Should be false before claim");

            DailyRewardManager.TryClaimToday();

            Assert.IsTrue(DailyRewardManager.HasClaimedToday, "Should be true after claim");
        }

        // =========================
        // Missed Day Tests
        // =========================

        [Test]
        public void MissedDay_ResetsStreak()
        {
            DateTime day1 = new DateTime(2025, 1, 1);
            DateTime day3 = new DateTime(2025, 1, 3); // Skip day 2

            // Claim day 1
            DailyRewardManager._getToday = () => day1;
            DailyRewardManager.TryClaimToday();
            Assert.AreEqual(0, DailyRewardManager.CurrentStreakDay, "Day 1 streak should be 0");

            // Claim day 3 (missed day 2)
            DailyRewardManager._getToday = () => day3;
            var result = DailyRewardManager.TryClaimToday();

            Assert.AreEqual(0, DailyRewardManager.CurrentStreakDay,
                "Streak should reset to 0 after missing a day");
            Assert.AreEqual(GameConstants.DAILY_LOGIN_CAURIS[0], result.Value.CaurisAmount,
                "Should get day 1 reward again after streak reset");
        }

        // =========================
        // 7-Day Cycle Tests
        // =========================

        [Test]
        public void SevenDayCycle_Resets_BackToDay0()
        {
            DateTime startDate = new DateTime(2025, 1, 1);

            // Claim 7 days (day 0-6)
            for (int i = 0; i < 7; i++)
            {
                DailyRewardManager._getToday = () => startDate.AddDays(i);
                DailyRewardManager.TryClaimToday();
            }

            Assert.AreEqual(6, DailyRewardManager.CurrentStreakDay, "After 7 days, streak should be 6");

            // Claim day 8 (should reset to day 0)
            DailyRewardManager._getToday = () => startDate.AddDays(7);
            var result = DailyRewardManager.TryClaimToday();

            Assert.AreEqual(0, DailyRewardManager.CurrentStreakDay,
                "After day 7, streak should reset to 0");
            Assert.AreEqual(GameConstants.DAILY_LOGIN_CAURIS[0], result.Value.CaurisAmount,
                "Day 8 should give day 1 reward (25 cauris)");
        }

        // =========================
        // GetRewardForDay Tests
        // =========================

        [Test]
        public void GetRewardForDay_ReturnsCorrectInfo()
        {
            var info = DailyRewardManager.GetRewardForDay(0);

            Assert.AreEqual(25, info.CaurisAmount, "Day 1 should reward 25 cauris");
            Assert.IsTrue(string.IsNullOrEmpty(info.BonusItem), "Day 1 has no bonus item");
        }

        [Test]
        public void CurrentStreakDay_AfterThreeDays_Returns2()
        {
            DateTime startDate = new DateTime(2025, 1, 1);

            // Claim days 1, 2, 3
            for (int i = 0; i < 3; i++)
            {
                DailyRewardManager._getToday = () => startDate.AddDays(i);
                DailyRewardManager.TryClaimToday();
            }

            Assert.AreEqual(2, DailyRewardManager.CurrentStreakDay,
                "After claiming 3 days, current streak should be 2 (0-indexed)");
        }

        // =========================
        // Reset Tests
        // =========================

        [Test]
        public void ResetToDefault_ClearsState()
        {
            DateTime fakeDate = new DateTime(2025, 1, 1);
            DailyRewardManager._getToday = () => fakeDate;

            DailyRewardManager.TryClaimToday();
            Assert.IsTrue(DailyRewardManager.HasClaimedToday, "Should be claimed");

            DailyRewardManager.ResetToDefault();

            Assert.IsFalse(DailyRewardManager.HasClaimedToday, "Should be reset");
            Assert.AreEqual(0, DailyRewardManager.CurrentStreakDay, "Streak should be 0 after reset");
        }
    }
}
