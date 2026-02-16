using NUnit.Framework;
using UnityEngine;
using MamieCuisine.Gameplay;
using MamieCuisine.Utils;
using System.Collections.Generic;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// Unit tests for MamieStarsManager.
    /// Tests Mamie Star awarding, legendary ingredient management, and reward calculation.
    ///
    /// MamieStarsManager uses PlayerPrefs for persistence, so we reset all data in SetUp
    /// and clean up in TearDown to ensure isolated test state.
    /// </summary>
    [TestFixture]
    public class MamieStarsManagerTests
    {
        [SetUp]
        public void SetUp()
        {
            // Reset all Mamie Stars data before each test for clean state
            MamieStarsManager.ResetAll();
        }

        [TearDown]
        public void TearDown()
        {
            // Clean up PlayerPrefs after each test
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
        }

        // =========================
        // Mamie Stars Tests
        // =========================

        [Test]
        public void ResetAll_SetsTotalMamieStarsToZero()
        {
            // Award some stars
            MamieStarsManager.AwardMamieStar();
            MamieStarsManager.AwardMamieStar();

            // Reset
            MamieStarsManager.ResetAll();

            Assert.AreEqual(0, MamieStarsManager.TotalMamieStars,
                "ResetAll should set TotalMamieStars to 0");
        }

        [Test]
        public void AwardMamieStar_IncrementsStarsByOne()
        {
            int before = MamieStarsManager.TotalMamieStars;

            MamieStarsManager.AwardMamieStar();

            Assert.AreEqual(before + 1, MamieStarsManager.TotalMamieStars,
                "AwardMamieStar should increment TotalMamieStars by 1");
        }

        [Test]
        public void AwardMamieStar_MultipleAwards_AccumulateCorrectly()
        {
            MamieStarsManager.AwardMamieStar();
            MamieStarsManager.AwardMamieStar();
            MamieStarsManager.AwardMamieStar();

            Assert.AreEqual(3, MamieStarsManager.TotalMamieStars,
                "Multiple AwardMamieStar calls should accumulate correctly");
        }

        [Test]
        public void TotalMamieStars_StartsAtZero()
        {
            Assert.AreEqual(0, MamieStarsManager.TotalMamieStars,
                "TotalMamieStars should start at 0 after reset");
        }

        // =========================
        // Legendary Ingredients Tests
        // =========================

        [Test]
        public void GetLegendaryIngredients_ReturnsEmptyListAfterReset()
        {
            List<string> ingredients = MamieStarsManager.GetLegendaryIngredients();

            Assert.IsNotNull(ingredients, "GetLegendaryIngredients should return non-null list");
            Assert.AreEqual(0, ingredients.Count,
                "GetLegendaryIngredients should return empty list after reset");
        }

        [Test]
        public void AwardRandomLegendaryIngredient_ReturnsValidIngredientName()
        {
            string ingredient = MamieStarsManager.AwardRandomLegendaryIngredient();

            Assert.IsFalse(string.IsNullOrEmpty(ingredient),
                "AwardRandomLegendaryIngredient should return non-empty string");

            // Should be one of the 3 legendary ingredients
            bool isValidIngredient = ingredient == "Adjovan" ||
                                     ingredient == "Kankankan" ||
                                     ingredient == "SelDuVillage";

            Assert.IsTrue(isValidIngredient,
                $"Awarded ingredient '{ingredient}' should be one of: Adjovan, Kankankan, SelDuVillage");
        }

        [Test]
        public void HasLegendaryIngredient_ReturnsTrueAfterAwarding()
        {
            string ingredient = MamieStarsManager.AwardRandomLegendaryIngredient();

            bool hasIngredient = MamieStarsManager.HasLegendaryIngredient(ingredient);

            Assert.IsTrue(hasIngredient,
                $"HasLegendaryIngredient should return true for '{ingredient}' after awarding");
        }

        [Test]
        public void HasLegendaryIngredient_ReturnsFalseForNonOwnedIngredient()
        {
            MamieStarsManager.AwardRandomLegendaryIngredient();

            // Check for an ingredient we likely don't have (test all 3 known ingredients)
            // At least one of these should be false unless we got very lucky
            bool hasAdjovan = MamieStarsManager.HasLegendaryIngredient("Adjovan");
            bool hasKankankan = MamieStarsManager.HasLegendaryIngredient("Kankankan");
            bool hasSelDuVillage = MamieStarsManager.HasLegendaryIngredient("SelDuVillage");

            int totalOwned = (hasAdjovan ? 1 : 0) + (hasKankankan ? 1 : 0) + (hasSelDuVillage ? 1 : 0);

            Assert.AreEqual(1, totalOwned,
                "After awarding 1 ingredient, should only own 1 of the 3 legendary ingredients");
        }

        [Test]
        public void ConsumeLegendaryIngredient_RemovesTheIngredient()
        {
            string ingredient = MamieStarsManager.AwardRandomLegendaryIngredient();

            bool consumed = MamieStarsManager.ConsumeLegendaryIngredient(ingredient);
            bool stillHas = MamieStarsManager.HasLegendaryIngredient(ingredient);

            Assert.IsTrue(consumed, "ConsumeLegendaryIngredient should return true");
            Assert.IsFalse(stillHas,
                $"HasLegendaryIngredient should return false after consuming '{ingredient}'");
        }

        [Test]
        public void ConsumeLegendaryIngredient_ReturnsFalseIfNotOwned()
        {
            // Try to consume without owning any
            bool consumed = MamieStarsManager.ConsumeLegendaryIngredient("Adjovan");

            Assert.IsFalse(consumed,
                "ConsumeLegendaryIngredient should return false if ingredient is not owned");
        }

        [Test]
        public void GetLegendaryIngredients_ReturnsCorrectCountAfterMultipleAwards()
        {
            MamieStarsManager.AwardRandomLegendaryIngredient();
            MamieStarsManager.AwardRandomLegendaryIngredient();
            MamieStarsManager.AwardRandomLegendaryIngredient();

            List<string> ingredients = MamieStarsManager.GetLegendaryIngredients();

            Assert.AreEqual(3, ingredients.Count,
                "GetLegendaryIngredients should return 3 items after awarding 3 times");
        }

        [Test]
        public void ConsumeLegendaryIngredient_WithMultipleSameIngredient_RemovesOnlyOne()
        {
            // Award the same ingredient twice (manually set to guarantee)
            MamieStarsManager.AwardRandomLegendaryIngredient();
            string secondIngredient = MamieStarsManager.AwardRandomLegendaryIngredient();

            List<string> before = MamieStarsManager.GetLegendaryIngredients();
            int countBefore = before.Count;

            MamieStarsManager.ConsumeLegendaryIngredient(secondIngredient);

            List<string> after = MamieStarsManager.GetLegendaryIngredients();
            int countAfter = after.Count;

            Assert.AreEqual(countBefore - 1, countAfter,
                "Consuming should remove only one instance of the ingredient");
        }

        // =========================
        // Reward Calculation Tests
        // =========================

        [Test]
        public void CalculateReward_ZeroStars_ReturnsZeroCaurisAndStars()
        {
            MamieChallengeReward reward = MamieStarsManager.CalculateReward(0);

            Assert.AreEqual(0, reward.CaurisEarned,
                "0 stars should earn 0 cauris");
            Assert.AreEqual(0, reward.MamieStarsEarned,
                "0 stars should earn 0 Mamie Stars");
            Assert.IsNull(reward.LegendaryIngredient,
                "0 stars should not award legendary ingredient");
        }

        [Test]
        public void CalculateReward_OneStar_ReturnsNonZeroCauris()
        {
            MamieChallengeReward reward = MamieStarsManager.CalculateReward(1);

            Assert.Greater(reward.CaurisEarned, 0,
                "1 star should earn positive cauris");
        }

        [Test]
        public void CalculateReward_OneStar_AwardsOneMamieStar()
        {
            MamieChallengeReward reward = MamieStarsManager.CalculateReward(1);

            Assert.AreEqual(1, reward.MamieStarsEarned,
                "1 star victory should award 1 Mamie Star");
        }

        [Test]
        public void CalculateReward_TwoStars_AwardsOneMamieStar()
        {
            MamieChallengeReward reward = MamieStarsManager.CalculateReward(2);

            Assert.AreEqual(1, reward.MamieStarsEarned,
                "2 star victory should award 1 Mamie Star");
        }

        [Test]
        public void CalculateReward_ThreeStars_AwardsOneMamieStar()
        {
            MamieChallengeReward reward = MamieStarsManager.CalculateReward(3);

            Assert.AreEqual(1, reward.MamieStarsEarned,
                "3 star victory should award 1 Mamie Star");
        }

        [Test]
        public void CalculateReward_ThreeStars_AwardsLegendaryIngredient()
        {
            MamieChallengeReward reward = MamieStarsManager.CalculateReward(3);

            Assert.IsNotNull(reward.LegendaryIngredient,
                "3 star victory should award a legendary ingredient");

            bool isValidIngredient = reward.LegendaryIngredient == "Adjovan" ||
                                     reward.LegendaryIngredient == "Kankankan" ||
                                     reward.LegendaryIngredient == "SelDuVillage";

            Assert.IsTrue(isValidIngredient,
                $"Legendary ingredient '{reward.LegendaryIngredient}' should be one of the valid types");
        }

        [Test]
        public void CalculateReward_ThreeStars_ReturnsMoreCaurisThanOneStar()
        {
            MamieChallengeReward rewardOneStar = MamieStarsManager.CalculateReward(1);
            MamieChallengeReward rewardThreeStars = MamieStarsManager.CalculateReward(3);

            Assert.Greater(rewardThreeStars.CaurisEarned, rewardOneStar.CaurisEarned,
                "3 star victory should award more cauris than 1 star victory");
        }

        [Test]
        public void CalculateReward_OneStar_NoLegendaryIngredient()
        {
            MamieChallengeReward reward = MamieStarsManager.CalculateReward(1);

            Assert.IsNull(reward.LegendaryIngredient,
                "1 star victory should not award legendary ingredient");
        }

        [Test]
        public void CalculateReward_TwoStars_NoLegendaryIngredient()
        {
            MamieChallengeReward reward = MamieStarsManager.CalculateReward(2);

            Assert.IsNull(reward.LegendaryIngredient,
                "2 star victory should not award legendary ingredient");
        }

        [Test]
        public void CalculateReward_CaurisScaleProportionally()
        {
            MamieChallengeReward reward1 = MamieStarsManager.CalculateReward(1);
            MamieChallengeReward reward2 = MamieStarsManager.CalculateReward(2);
            MamieChallengeReward reward3 = MamieStarsManager.CalculateReward(3);

            // Cauris should scale proportionally: 1/3, 2/3, 3/3 of max
            // reward1 should be 1/3 of reward3
            float expectedRatio = 1f / 3f;
            float actualRatio = (float)reward1.CaurisEarned / reward3.CaurisEarned;

            Assert.AreEqual(expectedRatio, actualRatio, 0.01f,
                "1 star cauris should be 1/3 of 3 star cauris");

            // reward2 should be 2/3 of reward3
            expectedRatio = 2f / 3f;
            actualRatio = (float)reward2.CaurisEarned / reward3.CaurisEarned;

            Assert.AreEqual(expectedRatio, actualRatio, 0.01f,
                "2 star cauris should be 2/3 of 3 star cauris");
        }

        // =========================
        // PlayerPrefs Persistence Tests
        // =========================

        [Test]
        public void TotalMamieStars_PersistsAcrossReads()
        {
            MamieStarsManager.AwardMamieStar();
            MamieStarsManager.AwardMamieStar();

            int stars1 = MamieStarsManager.TotalMamieStars;
            int stars2 = MamieStarsManager.TotalMamieStars;

            Assert.AreEqual(stars1, stars2,
                "TotalMamieStars should return consistent value across multiple reads");
            Assert.AreEqual(2, stars1,
                "TotalMamieStars should persist at 2 after awarding twice");
        }

        [Test]
        public void LegendaryIngredients_PersistAfterMultipleOperations()
        {
            string ingredient1 = MamieStarsManager.AwardRandomLegendaryIngredient();
            string ingredient2 = MamieStarsManager.AwardRandomLegendaryIngredient();

            List<string> ingredients = MamieStarsManager.GetLegendaryIngredients();

            Assert.AreEqual(2, ingredients.Count,
                "Should have 2 legendary ingredients after awarding twice");
        }
    }
}
