using NUnit.Framework;
using MamieCuisine.Gameplay.Beverage;
using MamieCuisine.Utils;

namespace MamieCuisine.Tests.EditMode
{
    public class BeverageScoringTests
    {
        private BeverageScoringManager _scoring;

        [SetUp]
        public void SetUp()
        {
            _scoring = new BeverageScoringManager();
            _scoring.Reset();
        }

        [Test]
        public void Reset_SetsScoreToZero()
        {
            Assert.AreEqual(0, _scoring.TotalScore);
        }

        [Test]
        public void CalculateMatchScore_Match3()
        {
            int score = _scoring.CalculateMatchScore(3, 0);
            Assert.AreEqual(GameConstants.BEVERAGE_MATCH_3_SCORE, score);
        }

        [Test]
        public void CalculateMatchScore_Match4()
        {
            int score = _scoring.CalculateMatchScore(4, 0);
            Assert.AreEqual(GameConstants.BEVERAGE_MATCH_4_SCORE, score);
        }

        [Test]
        public void CalculateMatchScore_Match5()
        {
            int score = _scoring.CalculateMatchScore(5, 0);
            Assert.AreEqual(GameConstants.BEVERAGE_MATCH_5_SCORE, score);
        }

        [Test]
        public void CalculateMatchScore_CascadeMultiplier()
        {
            int score = _scoring.CalculateMatchScore(3, 1);
            int expected = UnityEngine.Mathf.RoundToInt(
                GameConstants.BEVERAGE_MATCH_3_SCORE * GameConstants.BEVERAGE_CASCADE_MULTIPLIER);
            Assert.AreEqual(expected, score);
        }

        [Test]
        public void AddMatchScore_AddsToTotal()
        {
            _scoring.AddMatchScore(3, 0, false);
            Assert.AreEqual(GameConstants.BEVERAGE_MATCH_3_SCORE, _scoring.TotalScore);
        }

        [Test]
        public void AddMatchScore_IceCubeBonus()
        {
            _scoring.AddMatchScore(3, 0, true);
            int expected = GameConstants.BEVERAGE_MATCH_3_SCORE + GameConstants.BEVERAGE_ICECUBE_BONUS;
            Assert.AreEqual(expected, _scoring.TotalScore);
        }

        [Test]
        public void AddRecipeCompleteBonus_AddsBonus()
        {
            _scoring.AddRecipeCompleteBonus();
            Assert.AreEqual(GameConstants.BEVERAGE_RECIPE_COMPLETE_BONUS, _scoring.TotalScore);
        }

        [Test]
        public void CalculateStars_Overflow_Returns0()
        {
            Assert.AreEqual(0, _scoring.CalculateStars(1.0f));
        }

        [Test]
        public void CalculateStars_Low_Returns3()
        {
            Assert.AreEqual(3, _scoring.CalculateStars(0.2f));
        }

        [Test]
        public void CalculateStars_Medium_Returns2()
        {
            Assert.AreEqual(2, _scoring.CalculateStars(0.5f));
        }

        [Test]
        public void CalculateStars_High_Returns1()
        {
            Assert.AreEqual(1, _scoring.CalculateStars(0.7f));
        }

        [Test]
        public void GetBonusMultiplier_ReturnsCorrectValues()
        {
            Assert.AreEqual(GameConstants.BEVERAGE_BONUS_3_STAR, _scoring.GetBonusMultiplier(3), 0.001f);
            Assert.AreEqual(GameConstants.BEVERAGE_BONUS_2_STAR, _scoring.GetBonusMultiplier(2), 0.001f);
            Assert.AreEqual(GameConstants.BEVERAGE_BONUS_1_STAR, _scoring.GetBonusMultiplier(1), 0.001f);
            Assert.AreEqual(GameConstants.BEVERAGE_BONUS_FAIL, _scoring.GetBonusMultiplier(0), 0.001f);
        }
    }
}
