using UnityEngine;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay.Beverage
{
    public class BeverageScoringManager
    {
        private int _totalScore;

        public int TotalScore => _totalScore;

        public int CalculateMatchScore(int matchCount, int cascadeDepth)
        {
            int baseScore;
            if (matchCount >= 5)
                baseScore = GameConstants.BEVERAGE_MATCH_5_SCORE;
            else if (matchCount >= 4)
                baseScore = GameConstants.BEVERAGE_MATCH_4_SCORE;
            else
                baseScore = GameConstants.BEVERAGE_MATCH_3_SCORE;

            float multiplier = Mathf.Pow(GameConstants.BEVERAGE_CASCADE_MULTIPLIER, cascadeDepth);
            return Mathf.RoundToInt(baseScore * multiplier);
        }

        public void AddMatchScore(int matchCount, int cascadeDepth, bool isIceCube)
        {
            int score = CalculateMatchScore(matchCount, cascadeDepth);
            if (isIceCube) score += GameConstants.BEVERAGE_ICECUBE_BONUS;
            _totalScore += score;
        }

        public void AddRecipeCompleteBonus()
        {
            _totalScore += GameConstants.BEVERAGE_RECIPE_COMPLETE_BONUS;
        }

        public int CalculateStars(float liquidLevel)
        {
            if (liquidLevel >= 1.0f) return 0;
            if (liquidLevel < GameConstants.BEVERAGE_STAR_3_LIQUID_THRESHOLD) return 3;
            if (liquidLevel < GameConstants.BEVERAGE_STAR_2_LIQUID_THRESHOLD) return 2;
            return 1;
        }

        public float GetBonusMultiplier(int stars)
        {
            return stars switch
            {
                3 => GameConstants.BEVERAGE_BONUS_3_STAR,
                2 => GameConstants.BEVERAGE_BONUS_2_STAR,
                1 => GameConstants.BEVERAGE_BONUS_1_STAR,
                _ => GameConstants.BEVERAGE_BONUS_FAIL
            };
        }

        public void Reset()
        {
            _totalScore = 0;
        }
    }
}
