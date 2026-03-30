using NUnit.Framework;
using UnityEngine;
using MamieCuisine.Gameplay;
using MamieCuisine.Utils;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// Integration tests for the full level flow: PowerUpSelection → Market → MarketRecap → Kitchen → Victory/Defeat.
    /// Covers star calculation (StageStarTracker), scoring (ScoringManager), cauris reward calculation
    /// (GameSessionService.CalculateCaurisReward), and LevelFlowManager.FlowState enum correctness.
    ///
    /// Sprint 6.5.1 - authored by QA agent.
    /// </summary>
    [TestFixture]
    public class LevelFlowIntegrationTests
    {
        // =========================================================
        // A. Star Calculation Integration (StageStarTracker)
        // =========================================================

        /// <summary>
        /// Objective met but fire average below 50: expect 1 star.
        /// </summary>
        [Test]
        public void OneStar_WhenObjectiveReached_ButLowFire()
        {
            var tracker = new StageStarTracker("Kitchen");
            // avgFire = 30 (well below STAR_2_MIN_FIRE_AVERAGE = 50)
            tracker.RecordFireSample(30f, 10f);
            tracker.MarkObjectiveAchieved();

            int stars = tracker.CalculateStars();

            Assert.AreEqual(1, stars,
                "Low fire average (<50) with objective met should yield exactly 1 star.");
        }

        /// <summary>
        /// Objective met and fire average in the 50-65 range (Good zone): expect 2 stars.
        /// </summary>
        [Test]
        public void TwoStars_WhenObjectiveReached_AndGoodFire()
        {
            var tracker = new StageStarTracker("Kitchen");
            // avgFire = 58 — above STAR_2_MIN_FIRE_AVERAGE (50) but below STAR_3_MIN_FIRE_AVERAGE (66)
            tracker.RecordFireSample(58f, 10f);
            tracker.MarkObjectiveAchieved();

            int stars = tracker.CalculateStars();

            Assert.AreEqual(2, stars,
                "Fire average >= 50 and < 66 with objective met should yield exactly 2 stars.");
        }

        /// <summary>
        /// Objective met, fire average >= 66 (Hot zone), and 2+ cascade x3 chains: expect 3 stars.
        /// </summary>
        [Test]
        public void ThreeStars_WhenObjectiveReached_HighFire_AndCascades()
        {
            var tracker = new StageStarTracker("Kitchen");
            // avgFire = 70 — above STAR_3_MIN_FIRE_AVERAGE (66)
            tracker.RecordFireSample(70f, 10f);
            // 2 cascades with depth >= 3 — meets STAR_3_MIN_CASCADE_X3 (2)
            tracker.RecordCascade(3);
            tracker.RecordCascade(4);
            tracker.MarkObjectiveAchieved();

            int stars = tracker.CalculateStars();

            Assert.AreEqual(3, stars,
                "Fire average >= 66 plus 2 cascade x3+ chains with objective met should yield 3 stars.");
        }

        /// <summary>
        /// Objective NOT met (dishes < target): expect 0 stars regardless of fire or cascades.
        /// </summary>
        [Test]
        public void ZeroStars_WhenObjectiveNotReached()
        {
            var tracker = new StageStarTracker("Kitchen");
            // Excellent fire and many cascades — irrelevant without objective
            tracker.RecordFireSample(90f, 60f);
            tracker.RecordCascade(5);
            tracker.RecordCascade(5);
            tracker.RecordCascade(5);
            // Note: MarkObjectiveAchieved is intentionally NOT called.

            int stars = tracker.CalculateStars();

            Assert.AreEqual(0, stars,
                "Without the objective being marked, stars must be 0 regardless of fire/cascades.");
        }

        /// <summary>
        /// Verifies that fire average is correctly time-weighted across multiple samples.
        /// Two samples: value=80 for 3s, value=20 for 1s → weighted avg = (80×3 + 20×1)/4 = 65.
        /// </summary>
        [Test]
        public void FireAverage_TracksCorrectly_OverMultipleSamples()
        {
            var tracker = new StageStarTracker("Kitchen");
            tracker.RecordFireSample(80f, 3f);
            tracker.RecordFireSample(20f, 1f);

            float expected = (80f * 3f + 20f * 1f) / (3f + 1f); // 65.0
            Assert.AreEqual(expected, tracker.AverageFireValue, 0.01f,
                "Time-weighted average should be (80*3 + 20*1)/(3+1) = 65.0.");
        }

        /// <summary>
        /// Cascades with depth < 3 must NOT increment the cascade counter used for star calculation.
        /// Cascades of depth 1 and 2 are ignored; depth 3+ are counted.
        /// </summary>
        [Test]
        public void CascadeCount_OnlyCountsDepth3Plus()
        {
            var tracker = new StageStarTracker("Kitchen");
            tracker.RecordCascade(1); // ignored
            tracker.RecordCascade(2); // ignored
            tracker.RecordCascade(3); // counted
            tracker.RecordCascade(4); // counted

            Assert.AreEqual(2, tracker.CascadeX3Count,
                "Only cascades with depth >= 3 should be counted. Depth 1 and 2 must be ignored.");
        }

        // =========================================================
        // B. Scoring Integration (ScoringManager)
        // =========================================================

        /// <summary>
        /// Dish scored in the Hot zone (fire multiplier 3.0): result should be BASE_MATCH_SCORE × 3.
        /// </summary>
        [Test]
        public void DishScore_AppliesFireMultiplier_InHotZone()
        {
            var scoring = new ScoringManager();
            int result = scoring.ScoreRecipeMatch(3f, 1f, 1f, false);

            int expected = Mathf.RoundToInt(GameConstants.BASE_MATCH_SCORE * 3f);
            Assert.AreEqual(expected, result,
                "Hot zone fire multiplier (3.0x) should triple the base dish score.");
        }

        /// <summary>
        /// Maggi filler is active (multiplier 2.0): dish score should be BASE_MATCH_SCORE × 2.
        /// </summary>
        [Test]
        public void DishScore_AppliesMaggiMultiplier()
        {
            var scoring = new ScoringManager();
            int result = scoring.ScoreRecipeMatch(1f, 2f, 1f, false);

            int expected = Mathf.RoundToInt(GameConstants.BASE_MATCH_SCORE * 2f);
            Assert.AreEqual(expected, result,
                "Maggi multiplier (2.0x) should double the base dish score.");
        }

        /// <summary>
        /// Piment timed buff is active (multiplier 2.0): dish score should be BASE_MATCH_SCORE × 2.
        /// </summary>
        [Test]
        public void DishScore_AppliesPimentMultiplier()
        {
            var scoring = new ScoringManager();
            int result = scoring.ScoreRecipeMatch(1f, 1f, 2f, false);

            int expected = Mathf.RoundToInt(GameConstants.BASE_MATCH_SCORE * 2f);
            Assert.AreEqual(expected, result,
                "Piment multiplier (2.0x) should double the base dish score.");
        }

        /// <summary>
        /// A cascade of depth exactly 3 awards COMBO_BONUS_3 (200 pts) and nothing at depth 2.
        /// </summary>
        [Test]
        public void CascadeBonus_Adds200_AtDepth3()
        {
            var scoring = new ScoringManager();

            int bonusDepth2 = scoring.ScoreCascadeCombo(2);
            int bonusDepth3 = scoring.ScoreCascadeCombo(3);

            Assert.AreEqual(0, bonusDepth2,
                "Cascade depth 2 is below the threshold and must award 0 bonus.");
            Assert.AreEqual(GameConstants.COMBO_BONUS_3, bonusDepth3,
                "Cascade depth 3 must award COMBO_BONUS_3 (200 pts).");
        }

        /// <summary>
        /// A cascade of depth 5 or more triggers the DJAKOUADJO bonus (COMBO_BONUS_5 = 500 pts).
        /// </summary>
        [Test]
        public void CascadeBonus_Adds500_AtDepth5Plus()
        {
            var scoring = new ScoringManager();

            int bonusDepth5 = scoring.ScoreCascadeCombo(5);
            int bonusDepth7 = scoring.ScoreCascadeCombo(7);

            Assert.AreEqual(GameConstants.COMBO_BONUS_5, bonusDepth5,
                "Cascade depth 5 must award COMBO_BONUS_5 (500 pts) — DJAKOUADJO!");
            Assert.AreEqual(GameConstants.COMBO_BONUS_5, bonusDepth7,
                "Cascade depth 7 must also award COMBO_BONUS_5 (500 pts) — DJAKOUADJO!");
        }

        /// <summary>
        /// Validates the raw filler score values returned by ScoreFillerMatch:
        ///   Charbon=10, Maggi=20, Piment=15, Eau=10, Ustensile=5.
        /// Uses no piment multiplier (1.0) to isolate base values.
        /// </summary>
        [Test]
        public void FillerScore_ReturnsCorrectValues()
        {
            var scoring = new ScoringManager();

            Assert.AreEqual(GameConstants.SCORE_CHARBON,
                scoring.ScoreFillerMatch(FillerEffectType.Charbon, 1f),
                "Charbon filler score must equal SCORE_CHARBON (10).");

            scoring.Reset();
            Assert.AreEqual(GameConstants.SCORE_MAGGI,
                scoring.ScoreFillerMatch(FillerEffectType.Maggi, 1f),
                "Maggi filler score must equal SCORE_MAGGI (20).");

            scoring.Reset();
            Assert.AreEqual(GameConstants.SCORE_PIMENT,
                scoring.ScoreFillerMatch(FillerEffectType.Piment, 1f),
                "Piment filler score must equal SCORE_PIMENT (15).");

            scoring.Reset();
            Assert.AreEqual(GameConstants.SCORE_EAU,
                scoring.ScoreFillerMatch(FillerEffectType.Eau, 1f),
                "Eau filler score must equal SCORE_EAU (10).");

            scoring.Reset();
            Assert.AreEqual(GameConstants.SCORE_USTENSILE,
                scoring.ScoreFillerMatch(FillerEffectType.Ustensile, 1f),
                "Ustensile filler score must equal SCORE_USTENSILE (5).");
        }

        // =========================================================
        // C. Cauris Reward Calculation (GameSessionService)
        // =========================================================

        /// <summary>
        /// 1-star completion rewards 50% of the market budget.
        /// Uses the default budget of 150 from GameSessionService.CalculateCaurisReward.
        /// </summary>
        [Test]
        public void CaurisReward_1Star_Returns50Percent()
        {
            int budget = 150;
            int reward = GameSessionService.CalculateCaurisReward(1, budget);
            int expected = Mathf.RoundToInt(budget * GameConstants.CAURIS_REWARD_RATIO_1_STAR);

            Assert.AreEqual(expected, reward,
                "1-star reward must equal 50% of the market budget (CAURIS_REWARD_RATIO_1_STAR).");
        }

        /// <summary>
        /// 2-star completion rewards 80% of the market budget.
        /// </summary>
        [Test]
        public void CaurisReward_2Stars_Returns80Percent()
        {
            int budget = 150;
            int reward = GameSessionService.CalculateCaurisReward(2, budget);
            int expected = Mathf.RoundToInt(budget * GameConstants.CAURIS_REWARD_RATIO_2_STAR);

            Assert.AreEqual(expected, reward,
                "2-star reward must equal 80% of the market budget (CAURIS_REWARD_RATIO_2_STAR).");
        }

        /// <summary>
        /// 3-star completion rewards 110% of the market budget (slight profit — rewards mastery).
        /// </summary>
        [Test]
        public void CaurisReward_3Stars_Returns110Percent()
        {
            int budget = 150;
            int reward = GameSessionService.CalculateCaurisReward(3, budget);
            int expected = Mathf.RoundToInt(budget * GameConstants.CAURIS_REWARD_RATIO_3_STAR);

            Assert.AreEqual(expected, reward,
                "3-star reward must equal 110% of the market budget (CAURIS_REWARD_RATIO_3_STAR).");
        }

        /// <summary>
        /// Validates that star ratios produce strictly increasing rewards:
        ///   1★ reward < 2★ reward < 3★ reward.
        /// This is a regression guard against accidental constant reordering.
        /// </summary>
        [Test]
        public void CaurisReward_RewardsAreStrictlyIncreasing()
        {
            int budget = 200;
            int reward1 = GameSessionService.CalculateCaurisReward(1, budget);
            int reward2 = GameSessionService.CalculateCaurisReward(2, budget);
            int reward3 = GameSessionService.CalculateCaurisReward(3, budget);

            Assert.Less(reward1, reward2,
                "2-star reward must be greater than 1-star reward.");
            Assert.Less(reward2, reward3,
                "3-star reward must be greater than 2-star reward.");
        }

        /// <summary>
        /// 0 stars (defeat / no objective) should yield 0 cauris.
        /// </summary>
        [Test]
        public void CaurisReward_ZeroStars_Returns0()
        {
            int reward = GameSessionService.CalculateCaurisReward(0, 150);

            Assert.AreEqual(0, reward,
                "0-star result (defeat) must award 0 cauris.");
        }

        // =========================================================
        // D. Flow State Validation (LevelFlowManager.FlowState)
        // =========================================================

        /// <summary>
        /// The default/initial FlowState value for a new enum must be Idle (value 0).
        /// This ensures scene boot does not accidentally start with an active flow.
        /// </summary>
        [Test]
        public void FlowState_InitialState_IsIdle()
        {
            LevelFlowManager.FlowState defaultState = default;

            Assert.AreEqual(LevelFlowManager.FlowState.Idle, defaultState,
                "Default FlowState must be Idle (value 0) to avoid spurious flow on scene load.");
        }

        /// <summary>
        /// All 7 expected states must exist in the FlowState enum:
        ///   Idle, PowerUpSelection, Market, MarketRecap, Kitchen, Victory, Defeat.
        /// Compilation already enforces this, but the test makes the contract explicit
        /// and will fail if a state is accidentally removed or renamed.
        /// </summary>
        [Test]
        public void FlowState_AllStatesExist()
        {
            // Accessing each value forces a compile error if any state is removed.
            var states = new[]
            {
                LevelFlowManager.FlowState.Idle,
                LevelFlowManager.FlowState.PowerUpSelection,
                LevelFlowManager.FlowState.Market,
                LevelFlowManager.FlowState.MarketRecap,
                LevelFlowManager.FlowState.Kitchen,
                LevelFlowManager.FlowState.Victory,
                LevelFlowManager.FlowState.Defeat
            };

            Assert.AreEqual(7, states.Length,
                "FlowState enum must contain exactly 7 values covering the full level flow.");

            // Verify no duplicate values in the enum definition
            var defined = System.Enum.GetValues(typeof(LevelFlowManager.FlowState));
            Assert.AreEqual(7, defined.Length,
                "FlowState enum must have exactly 7 declared values — no extras or deletions.");
        }

        // =========================================================
        // E. Boundary and regression tests
        // =========================================================

        /// <summary>
        /// Fire average exactly at the 2-star threshold (50.0) must grant 2 stars.
        /// This guards against off-by-one errors using strict greater-than instead of >=.
        /// </summary>
        [Test]
        public void TwoStars_AtExactFireThreshold_50()
        {
            var tracker = new StageStarTracker("Kitchen");
            tracker.RecordFireSample(GameConstants.STAR_2_MIN_FIRE_AVERAGE, 1f);
            tracker.MarkObjectiveAchieved();

            int stars = tracker.CalculateStars();

            Assert.AreEqual(2, stars,
                "Fire average exactly at STAR_2_MIN_FIRE_AVERAGE (50.0) must qualify for 2 stars (>=, not >).");
        }

        /// <summary>
        /// Fire average exactly at the 3-star fire threshold (66.0) with exactly 2 cascades
        /// must grant 3 stars — boundary test for both conditions simultaneously.
        /// </summary>
        [Test]
        public void ThreeStars_AtExactBoundaries_Fire66_Cascades2()
        {
            var tracker = new StageStarTracker("Kitchen");
            tracker.RecordFireSample(GameConstants.STAR_3_MIN_FIRE_AVERAGE, 1f); // exactly 66.0
            tracker.RecordCascade(3); // first qualifying cascade
            tracker.RecordCascade(3); // second qualifying cascade — meets STAR_3_MIN_CASCADE_X3 (2)
            tracker.MarkObjectiveAchieved();

            int stars = tracker.CalculateStars();

            Assert.AreEqual(3, stars,
                "Fire average exactly at 66.0 with exactly 2 cascade x3+ chains must yield 3 stars.");
        }

        /// <summary>
        /// Hot fire (>= 66) with only 1 cascade x3 chain must NOT reach 3 stars — only 2 stars.
        /// This validates that both conditions are required, not just fire.
        /// </summary>
        [Test]
        public void TwoStars_HotFire_InsufficientCascades()
        {
            var tracker = new StageStarTracker("Kitchen");
            tracker.RecordFireSample(75f, 10f); // Hot zone
            tracker.RecordCascade(5);           // Only 1 cascade (need 2)
            tracker.MarkObjectiveAchieved();

            int stars = tracker.CalculateStars();

            Assert.AreEqual(2, stars,
                "Hot fire with only 1 cascade x3+ chain must yield 2 stars (not 3 — both conditions required).");
        }

        /// <summary>
        /// ScoringManager.OnScoreChanged callback must fire with correct previous, new, and delta values.
        /// </summary>
        [Test]
        public void ScoringManager_OnScoreChanged_FiresWithCorrectValues()
        {
            var scoring = new ScoringManager();
            int capturedPrevious = -1;
            int capturedNew = -1;
            int capturedDelta = -1;

            scoring.OnScoreChanged += (prev, next, delta) =>
            {
                capturedPrevious = prev;
                capturedNew = next;
                capturedDelta = delta;
            };

            scoring.ScoreRecipeMatch(1f, 1f, 1f, false); // +100

            Assert.AreEqual(0, capturedPrevious,
                "OnScoreChanged previous score must be 0 before the first match.");
            Assert.AreEqual(GameConstants.BASE_MATCH_SCORE, capturedNew,
                "OnScoreChanged new score must equal BASE_MATCH_SCORE after the first match.");
            Assert.AreEqual(GameConstants.BASE_MATCH_SCORE, capturedDelta,
                "OnScoreChanged delta must equal BASE_MATCH_SCORE for the first match.");
        }

        /// <summary>
        /// ScoringManager.Reset must set TotalScore back to 0 without affecting configuration.
        /// </summary>
        [Test]
        public void ScoringManager_Reset_ClearsScore()
        {
            var scoring = new ScoringManager();
            scoring.ScoreRecipeMatch(3f, 2f, 2f, false);
            Assert.Greater(scoring.TotalScore, 0, "Pre-condition: score must be > 0 before reset.");

            scoring.Reset();

            Assert.AreEqual(0, scoring.TotalScore,
                "Reset must clear TotalScore to 0.");
        }

        /// <summary>
        /// Cascade bonus is added on top of the existing total — not replacing it.
        /// </summary>
        [Test]
        public void ScoringManager_CascadeBonus_AccumulatesOnTopOfDishScore()
        {
            var scoring = new ScoringManager();
            scoring.ScoreRecipeMatch(1f, 1f, 1f, false); // +100
            scoring.ScoreCascadeCombo(3);                 // +200

            int expected = GameConstants.BASE_MATCH_SCORE + GameConstants.COMBO_BONUS_3;
            Assert.AreEqual(expected, scoring.TotalScore,
                "Cascade combo bonus must accumulate on top of the dish score total.");
        }

        /// <summary>
        /// StageStarTracker.AverageFireValue must return 0 when no fire samples have been recorded.
        /// Division by zero guard test.
        /// </summary>
        [Test]
        public void FireAverage_ReturnsZero_WhenNoSamplesRecorded()
        {
            var tracker = new StageStarTracker("Kitchen");

            Assert.AreEqual(0f, tracker.AverageFireValue,
                "AverageFireValue must be 0 when no RecordFireSample calls have been made.");
        }
    }
}
