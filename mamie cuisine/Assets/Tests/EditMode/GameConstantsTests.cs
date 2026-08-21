using NUnit.Framework;
using MamieCuisine.Utils;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// EditMode unit tests for GameConstants.
    /// Validates that all game balancing constants match the GDD specifications.
    /// </summary>
    [TestFixture]
    public class GameConstantsTests
    {
        #region Grid Dimensions

        [Test]
        public void GridDimensions_Market_AreCorrect()
        {
            // Assert
            Assert.AreEqual(8, GameConstants.MARKET_ROWS,
                "Market grid should have 8 rows per GDD.");
            Assert.AreEqual(7, GameConstants.MARKET_COLS,
                "Market grid should have 7 columns per GDD.");
            Assert.AreEqual(56, GameConstants.MARKET_TOTAL_CELLS,
                "Market grid should have 56 total cells (8 x 7).");
        }

        [Test]
        public void GridDimensions_Kitchen_AreCorrect()
        {
            // Assert
            Assert.AreEqual(7, GameConstants.KITCHEN_ROWS,
                "Kitchen grid should have 7 rows per GDD.");
            Assert.AreEqual(6, GameConstants.KITCHEN_COLS,
                "Kitchen grid should have 6 columns per GDD.");
            Assert.AreEqual(42, GameConstants.KITCHEN_TOTAL_CELLS,
                "Kitchen grid should have 42 total cells (7 x 6).");
        }

        [Test]
        public void GridDimensions_TotalCells_MatchCalculation()
        {
            // Assert
            Assert.AreEqual(GameConstants.MARKET_ROWS * GameConstants.MARKET_COLS,
                GameConstants.MARKET_TOTAL_CELLS,
                "MARKET_TOTAL_CELLS should equal MARKET_ROWS * MARKET_COLS.");
            Assert.AreEqual(GameConstants.KITCHEN_ROWS * GameConstants.KITCHEN_COLS,
                GameConstants.KITCHEN_TOTAL_CELLS,
                "KITCHEN_TOTAL_CELLS should equal KITCHEN_ROWS * KITCHEN_COLS.");
        }

        #endregion

        #region Fire Gauge Zones

        [Test]
        public void FireGauge_ZonesAreOrdered()
        {
            // Assert
            Assert.Less(GameConstants.FIRE_ZONE_LOW, GameConstants.FIRE_ZONE_MEDIUM,
                "FIRE_ZONE_LOW (33) should be less than FIRE_ZONE_MEDIUM (66).");
            Assert.Less(GameConstants.FIRE_ZONE_MEDIUM, GameConstants.FIRE_MAX,
                "FIRE_ZONE_MEDIUM (66) should be less than FIRE_MAX (100).");
        }

        [Test]
        public void FireGauge_MultipliersAreOrdered()
        {
            // Assert
            Assert.Less(GameConstants.FIRE_MULTIPLIER_COLD, GameConstants.FIRE_MULTIPLIER_TEPID,
                "COLD multiplier (0) should be less than TEPID multiplier (0.5).");
            Assert.Less(GameConstants.FIRE_MULTIPLIER_TEPID, GameConstants.FIRE_MULTIPLIER_OK,
                "TEPID multiplier (0.5) should be less than OK multiplier (1).");
            Assert.Less(GameConstants.FIRE_MULTIPLIER_OK, GameConstants.FIRE_MULTIPLIER_GOOD,
                "OK multiplier (1) should be less than GOOD multiplier (2).");
            Assert.Less(GameConstants.FIRE_MULTIPLIER_GOOD, GameConstants.FIRE_MULTIPLIER_HOT,
                "GOOD multiplier (2) should be less than HOT multiplier (3).");
        }

        [Test]
        public void FireGauge_MaxValueIsPositive()
        {
            // Assert
            Assert.Greater(GameConstants.FIRE_MAX, 0f,
                "FIRE_MAX should be positive.");
            Assert.AreEqual(100f, GameConstants.FIRE_MAX,
                "FIRE_MAX should be 100 per GDD.");
        }

        [Test]
        public void FireGauge_BoostsArePositive()
        {
            // Assert
            Assert.Greater(GameConstants.FIRE_BOOST_DISH, 0f,
                "FIRE_BOOST_DISH should be positive.");
            Assert.Greater(GameConstants.FIRE_BOOST_FILLER, 0f,
                "FIRE_BOOST_FILLER should be positive.");
            Assert.Greater(GameConstants.FIRE_BOOST_CHARBON, 0f,
                "FIRE_BOOST_CHARBON should be positive.");
            Assert.Greater(GameConstants.FIRE_BOOST_CASCADE, 0f,
                "FIRE_BOOST_CASCADE should be positive.");
        }

        [Test]
        public void FireGauge_CharbonBoostIsHighest()
        {
            // Assert
            Assert.Greater(GameConstants.FIRE_BOOST_CHARBON, GameConstants.FIRE_BOOST_FILLER,
                "Charbon fire boost (15) should be higher than generic filler boost (5).");
        }

        #endregion

        #region Star Thresholds

        [Test]
        public void StarThresholds_AreOrdered()
        {
            // Assert
            Assert.Less(GameConstants.STAR_1_THRESHOLD, GameConstants.STAR_2_THRESHOLD,
                "STAR_1_THRESHOLD (1000) should be less than STAR_2_THRESHOLD (2500).");
            Assert.Less(GameConstants.STAR_2_THRESHOLD, GameConstants.STAR_3_THRESHOLD,
                "STAR_2_THRESHOLD (2500) should be less than STAR_3_THRESHOLD (5000).");
        }

        [Test]
        public void StarThresholds_ArePositive()
        {
            // Assert
            Assert.Greater(GameConstants.STAR_1_THRESHOLD, 0,
                "STAR_1_THRESHOLD should be positive.");
            Assert.Greater(GameConstants.STAR_2_THRESHOLD, 0,
                "STAR_2_THRESHOLD should be positive.");
            Assert.Greater(GameConstants.STAR_3_THRESHOLD, 0,
                "STAR_3_THRESHOLD should be positive.");
        }

        [Test]
        public void StarThresholds_MatchGDDValues()
        {
            // Assert
            Assert.AreEqual(1000, GameConstants.STAR_1_THRESHOLD,
                "STAR_1_THRESHOLD should be 1000 per GDD.");
            Assert.AreEqual(2500, GameConstants.STAR_2_THRESHOLD,
                "STAR_2_THRESHOLD should be 2500 per GDD.");
            Assert.AreEqual(5000, GameConstants.STAR_3_THRESHOLD,
                "STAR_3_THRESHOLD should be 5000 per GDD.");
        }

        #endregion

        #region Ingredient and Filler Counts

        [Test]
        public void IngredientNames_HasCorrectCount()
        {
            // 24 since the Sprint 13 ingredient expansion (7 original + 17 new).
            Assert.AreEqual(24, GameConstants.MAX_INGREDIENTS,
                "Update this pin when the ingredient roster changes.");
            Assert.AreEqual(GameConstants.MAX_INGREDIENTS, GameConstants.INGREDIENT_NAMES.Length,
                "INGREDIENT_NAMES must stay in sync with MAX_INGREDIENTS.");
        }

        [Test]
        public void IngredientNames_AllAreNotEmpty()
        {
            // Assert
            foreach (var ingredient in GameConstants.INGREDIENT_NAMES)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(ingredient),
                    $"Ingredient name should not be null or empty. Found: '{ingredient}'");
            }
        }

        [Test]
        public void IngredientNames_ContainsExpectedIngredients()
        {
            // Assert
            Assert.Contains("Tomate", GameConstants.INGREDIENT_NAMES);
            Assert.Contains("Oignon", GameConstants.INGREDIENT_NAMES);
            Assert.Contains("Ail", GameConstants.INGREDIENT_NAMES);
            Assert.Contains("Poisson", GameConstants.INGREDIENT_NAMES);
            Assert.Contains("Viande", GameConstants.INGREDIENT_NAMES);
            Assert.Contains("BananePlantain", GameConstants.INGREDIENT_NAMES);
            Assert.Contains("Attieke", GameConstants.INGREDIENT_NAMES);
        }

        [Test]
        public void FillerNames_HasCorrectCount()
        {
            // Piment was promoted from filler to ingredient (TileTypeHelper.IsFiller
            // no longer includes it), so the canonical filler list is 4 entries.
            Assert.AreEqual(4, GameConstants.FILLER_TYPES,
                "FILLER_TYPES should be 4 (Piment is now an ingredient).");
            Assert.AreEqual(4, GameConstants.FILLER_NAMES.Length,
                "FILLER_NAMES array should contain 4 fillers.");
        }

        [Test]
        public void FillerNames_AllAreNotEmpty()
        {
            // Assert
            foreach (var filler in GameConstants.FILLER_NAMES)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(filler),
                    $"Filler name should not be null or empty. Found: '{filler}'");
            }
        }

        [Test]
        public void FillerNames_ContainsExpectedFillers()
        {
            // Assert
            Assert.Contains("Charbon", GameConstants.FILLER_NAMES);
            Assert.Contains("Maggi", GameConstants.FILLER_NAMES);
            Assert.Contains("Eau", GameConstants.FILLER_NAMES);
            Assert.Contains("Ustensile", GameConstants.FILLER_NAMES);

            // Piment is an INGREDIENT now — listing it as a filler filled the
            // grid with unmatchable tiles (guaranteed soft-lock).
            CollectionAssert.DoesNotContain(GameConstants.FILLER_NAMES, "Piment");
        }

        [Test]
        public void MaxRecipeIngredients_IsThree()
        {
            // Assert
            Assert.AreEqual(3, GameConstants.MAX_RECIPE_INGREDIENTS,
                "MAX_RECIPE_INGREDIENTS should be 3 per GDD (4 for Mamie VIP challenge).");
        }

        #endregion

        #region Market Constants

        [Test]
        public void Market_IngredientCapIsCorrect()
        {
            // Assert
            Assert.AreEqual(8, GameConstants.MARKET_CAP_PER_INGREDIENT,
                "Market cap per ingredient should be 8 per GDD.");
            Assert.AreEqual(24, GameConstants.MARKET_CAP_TOTAL,
                "Market total cap should be 24 (8 x 3 ingredients).");
        }

        [Test]
        public void Market_BudgetsAreOrdered()
        {
            // Assert
            Assert.Less(GameConstants.MARKET_BUDGET_ZONE_1, GameConstants.MARKET_BUDGET_ZONE_2,
                "Zone 1 budget should be less than Zone 2 budget.");
            Assert.Less(GameConstants.MARKET_BUDGET_ZONE_2, GameConstants.MARKET_BUDGET_ZONE_3,
                "Zone 2 budget should be less than Zone 3 budget.");
            Assert.Less(GameConstants.MARKET_BUDGET_ZONE_3, GameConstants.MARKET_BUDGET_ZONE_4,
                "Zone 3 budget should be less than Zone 4 budget.");
        }

        [Test]
        public void Market_BudgetsArePositive()
        {
            // Assert
            Assert.Greater(GameConstants.MARKET_BUDGET_ZONE_1, 0,
                "Zone 1 budget should be positive.");
            Assert.Greater(GameConstants.MARKET_BUDGET_ZONE_2, 0,
                "Zone 2 budget should be positive.");
            Assert.Greater(GameConstants.MARKET_BUDGET_ZONE_3, 0,
                "Zone 3 budget should be positive.");
            Assert.Greater(GameConstants.MARKET_BUDGET_ZONE_4, 0,
                "Zone 4 budget should be positive.");
        }

        [Test]
        public void Market_BudgetDrainRateIsPositive()
        {
            // Assert
            Assert.Greater(GameConstants.MARKET_BUDGET_DRAIN_RATE, 0f,
                "Budget drain rate should be positive.");
        }

        #endregion

        #region Power-Up Costs

        [Test]
        public void PowerUpCosts_ArePositive()
        {
            Assert.Greater(GameConstants.COST_EVENTAIL_DE_MAMIE, 0,
                "Eventail de Mamie cost should be positive.");
            Assert.Greater(GameConstants.COST_OEIL_DE_MAMIE, 0,
                "Oeil de Mamie cost should be positive.");
            Assert.Greater(GameConstants.COST_CHARBON_ARDENT, 0,
                "Charbon Ardent cost should be positive.");
            Assert.Greater(GameConstants.COST_LOUCHE_DE_MAMIE, 0,
                "Louche de Mamie cost should be positive.");
            Assert.Greater(GameConstants.COST_PILON_DESTRUCTEUR, 0,
                "Pilon Destructeur cost should be positive.");
        }

        [Test]
        public void PowerUpCosts_MamieAdjouaIsHighest()
        {
            Assert.Greater(GameConstants.COST_MAMIE_ADJOUA, GameConstants.COST_EVENTAIL_DE_MAMIE,
                "Mamie Adjoua should cost more than Eventail de Mamie.");
            Assert.Greater(GameConstants.COST_MAMIE_ADJOUA, GameConstants.COST_OEIL_DE_MAMIE,
                "Mamie Adjoua should cost more than Oeil de Mamie.");
            Assert.Greater(GameConstants.COST_MAMIE_ADJOUA, GameConstants.COST_CHARBON_ARDENT,
                "Mamie Adjoua should cost more than Charbon Ardent.");
            Assert.Greater(GameConstants.COST_MAMIE_ADJOUA, GameConstants.COST_LOUCHE_DE_MAMIE,
                "Mamie Adjoua should cost more than Louche de Mamie.");
        }

        #endregion

        #region Cauris Economy

        [Test]
        public void CaurisRewards_RatiosAreValid()
        {
            // Assert - reward ratios are positive and ordered
            Assert.Greater(GameConstants.CAURIS_REWARD_RATIO_1_STAR, 0f,
                "1-star reward ratio should be positive.");
            Assert.Greater(GameConstants.CAURIS_REWARD_RATIO_2_STAR, GameConstants.CAURIS_REWARD_RATIO_1_STAR,
                "2-star ratio should exceed 1-star ratio.");
            Assert.Greater(GameConstants.CAURIS_REWARD_RATIO_3_STAR, GameConstants.CAURIS_REWARD_RATIO_2_STAR,
                "3-star ratio should exceed 2-star ratio.");
            Assert.Greater(GameConstants.CAURIS_REWARD_RATIO_3_STAR, 1.0f,
                "3-star ratio must exceed 100% so mastery is rewarded.");
        }

        [Test]
        public void CaurisRewards_ConstantsArePositive()
        {
            // Assert
            Assert.Greater(GameConstants.CAURIS_MAMIE_BONUS, 0,
                "Mamie challenge bonus should be positive.");
            Assert.Greater(GameConstants.CAURIS_REPLAY_3_STARS, 0,
                "Replay 3-stars reward should be positive.");
            Assert.Greater(GameConstants.CAURIS_WELCOME_GIFT, 0,
                "Welcome gift should be positive.");
            Assert.Greater(GameConstants.CAURIS_AD_REWARD, 0,
                "Ad reward should be positive.");
        }

        [Test]
        public void CaurisSafetyNet_IsConfiguredCorrectly()
        {
            // Assert
            Assert.Greater(GameConstants.CAURIS_SAFETY_NET_THRESHOLD, 0,
                "Safety net threshold should be positive.");
            Assert.Greater(GameConstants.CAURIS_CREDIT_MAMIE, 0,
                "Credit Mamie amount should be positive.");
            Assert.Greater(GameConstants.CAURIS_CREDIT_MAMIE, GameConstants.CAURIS_SAFETY_NET_THRESHOLD,
                "Credit Mamie should give more than the safety net threshold.");
        }

        #endregion

        #region Daily Login Rewards

        [Test]
        public void DailyLoginRewards_HasSevenDays()
        {
            // Assert
            Assert.AreEqual(7, GameConstants.DAILY_LOGIN_CAURIS.Length,
                "Daily login rewards should have 7 entries (one per day of the week).");
        }

        [Test]
        public void DailyLoginRewards_AllArePositive()
        {
            // Assert
            for (int i = 0; i < GameConstants.DAILY_LOGIN_CAURIS.Length; i++)
            {
                Assert.Greater(GameConstants.DAILY_LOGIN_CAURIS[i], 0,
                    $"Daily login reward for day {i + 1} should be positive.");
            }
        }

        [Test]
        public void DailyLoginRewards_Day7IsHighest()
        {
            // Assert - Day 7 should be the best reward
            int maxReward = 0;
            foreach (var reward in GameConstants.DAILY_LOGIN_CAURIS)
            {
                if (reward > maxReward)
                    maxReward = reward;
            }
            Assert.AreEqual(maxReward, GameConstants.DAILY_LOGIN_CAURIS[6],
                "Day 7 reward should be the highest daily login reward.");
        }

        #endregion

        #region Animation Timings

        [Test]
        public void AnimationTimings_ArePositive()
        {
            // Assert
            Assert.Greater(GameConstants.SWAP_DURATION, 0f,
                "Swap duration should be positive.");
            Assert.Greater(GameConstants.MATCH_DISAPPEAR_DURATION, 0f,
                "Match disappear duration should be positive.");
            Assert.Greater(GameConstants.CASCADE_DELAY, 0f,
                "Cascade delay should be positive.");
            Assert.Greater(GameConstants.TILE_FALL_SPEED, 0f,
                "Tile fall speed should be positive.");
            Assert.Greater(GameConstants.DISH_PRODUCTION_DURATION, 0f,
                "Dish production duration should be positive.");
        }

        [Test]
        public void AnimationTimings_SpecialEffectDurationsArePositive()
        {
            // Assert
            Assert.Greater(GameConstants.ELAN_EFFECT_DURATION, 0f,
                "Elan effect duration should be positive.");
            Assert.Greater(GameConstants.EXPLOSION_EFFECT_DURATION, 0f,
                "Explosion effect duration should be positive.");
            Assert.Greater(GameConstants.TORNADE_EFFECT_DURATION, 0f,
                "Tornade effect duration should be positive.");
            Assert.Greater(GameConstants.MEGA_COMBO_DURATION, 0f,
                "Mega combo duration should be positive.");
        }

        #endregion

        #region Lives System

        [Test]
        public void LivesSystem_MaxLivesIsPositive()
        {
            // Assert
            Assert.Greater(GameConstants.MAX_LIVES, 0,
                "MAX_LIVES should be positive.");
            Assert.AreEqual(5, GameConstants.MAX_LIVES,
                "MAX_LIVES should be 5 per GDD.");
        }

        [Test]
        public void LivesSystem_RegenTimeIsPositive()
        {
            // Assert
            Assert.Greater(GameConstants.LIFE_REGEN_TIME, 0f,
                "Life regen time should be positive.");
            Assert.AreEqual(1800f, GameConstants.LIFE_REGEN_TIME,
                "Life regen time should be 1800 seconds (30 minutes) per GDD.");
        }

        #endregion

        #region Touch and Input

        [Test]
        public void TouchInput_SwipeDeadZoneIsPositive()
        {
            // Assert
            Assert.Greater(GameConstants.SWIPE_DEAD_ZONE, 0f,
                "Swipe dead zone should be positive to prevent accidental swipes.");
        }

        [Test]
        public void TouchInput_TileSizesArePositive()
        {
            // Assert
            Assert.Greater(GameConstants.TILE_SIZE_MARKET_MIN, 0f,
                "Minimum market tile size should be positive.");
            Assert.Greater(GameConstants.TILE_SIZE_KITCHEN_MIN, 0f,
                "Minimum kitchen tile size should be positive.");
        }

        [Test]
        public void TouchInput_TileSizesAreTouchFriendly()
        {
            // Assert - Minimum 44pt touch target is iOS guideline, 48dp is Android
            // We use 46pt+ for tight grids on budget phones
            Assert.GreaterOrEqual(GameConstants.TILE_SIZE_MARKET_MIN, 46f,
                "Market tile size should be at least 46pt for touch accuracy.");
            Assert.GreaterOrEqual(GameConstants.TILE_SIZE_KITCHEN_MIN, 46f,
                "Kitchen tile size should be at least 46pt for touch accuracy.");
        }

        #endregion

        #region Performance Targets

        [Test]
        public void PerformanceTargets_ArePositive()
        {
            // Assert
            Assert.Greater(GameConstants.TARGET_FRAME_RATE, 0,
                "Target frame rate should be positive.");
            Assert.Greater(GameConstants.TARGET_FRAME_RATE_BUDGET, 0,
                "Budget phone target frame rate should be positive.");
            Assert.Greater(GameConstants.MAX_RAM_BUDGET_MB, 0,
                "Max RAM budget should be positive.");
            Assert.Greater(GameConstants.MAX_APK_SIZE_MB, 0,
                "Max APK size should be positive.");
        }

        [Test]
        public void PerformanceTargets_BudgetPhoneRateIsLower()
        {
            // Assert
            Assert.Less(GameConstants.TARGET_FRAME_RATE_BUDGET, GameConstants.TARGET_FRAME_RATE,
                "Budget phone frame rate target should be lower than standard target.");
        }

        [Test]
        public void PerformanceTargets_MatchGDDValues()
        {
            // Assert
            Assert.AreEqual(60, GameConstants.TARGET_FRAME_RATE,
                "Standard target frame rate should be 60 FPS per GDD.");
            Assert.AreEqual(30, GameConstants.TARGET_FRAME_RATE_BUDGET,
                "Budget phone target frame rate should be 30 FPS per GDD.");
            Assert.AreEqual(300, GameConstants.MAX_RAM_BUDGET_MB,
                "Max RAM budget should be 300 MB per GDD.");
            Assert.AreEqual(80, GameConstants.MAX_APK_SIZE_MB,
                "Max APK size should be 80 MB per GDD.");
        }

        #endregion

        #region Cascade and Combo

        [Test]
        public void CascadeBonuses_AreOrdered()
        {
            // Assert
            Assert.Less(GameConstants.CASCADE_2_MARKET_BONUS_SECONDS, GameConstants.CASCADE_3_MARKET_BONUS_SECONDS,
                "2-cascade bonus should be less than 3-cascade bonus.");
            Assert.Less(GameConstants.CASCADE_3_MARKET_BONUS_SECONDS, GameConstants.CASCADE_5_MARKET_BONUS_SECONDS,
                "3-cascade bonus should be less than 5-cascade bonus.");
        }

        [Test]
        public void CascadeBonuses_ArePositive()
        {
            // Assert
            Assert.Greater(GameConstants.CASCADE_2_MARKET_BONUS_SECONDS, 0f,
                "2-cascade market bonus should be positive.");
            Assert.Greater(GameConstants.CASCADE_3_MARKET_BONUS_SECONDS, 0f,
                "3-cascade market bonus should be positive.");
            Assert.Greater(GameConstants.CASCADE_5_MARKET_BONUS_SECONDS, 0f,
                "5-cascade market bonus should be positive.");
        }

        [Test]
        public void MegaComboThreshold_IsReasonable()
        {
            // Assert
            Assert.AreEqual(5, GameConstants.MEGA_COMBO_THRESHOLD,
                "Mega combo threshold should be 5 cascades per GDD (DJAKOUADJO!).");
            Assert.Greater(GameConstants.MEGA_COMBO_THRESHOLD, 0,
                "Mega combo threshold should be positive.");
        }

        #endregion
    }
}
