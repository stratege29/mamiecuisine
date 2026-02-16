using NUnit.Framework;
using UnityEngine;
using MamieCuisine.Gameplay;
using MamieCuisine.Utils;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// Unit tests for Sprint 10 scoring, star tracking, and level score systems.
    /// Tests ScoringManager, StageStarTracker, LevelScoreManager, and FireGaugeManager progressive decay.
    /// </summary>
    [TestFixture]
    public class Sprint10ScoringTests
    {
        // =========================
        // ScoringManager Tests
        // =========================

        [Test]
        public void ScoringManager_ScoreRecipeMatch_BaseScore()
        {
            var scoring = new ScoringManager();
            int result = scoring.ScoreRecipeMatch(1f, 1f, 1f, false);

            Assert.AreEqual(GameConstants.BASE_MATCH_SCORE, result,
                "Base recipe match should award BASE_MATCH_SCORE (100)");
            Assert.AreEqual(result, scoring.TotalScore);
        }

        [Test]
        public void ScoringManager_ScoreRecipeMatch_WithFireMultiplier()
        {
            var scoring = new ScoringManager();
            int result = scoring.ScoreRecipeMatch(3f, 1f, 1f, false);

            int expected = Mathf.RoundToInt(GameConstants.BASE_MATCH_SCORE * 3f);
            Assert.AreEqual(expected, result,
                "Recipe match with 3x fire should award 300");
        }

        [Test]
        public void ScoringManager_ScoreRecipeMatch_WithAllMultipliers()
        {
            var scoring = new ScoringManager();
            // fire=3x, maggi=2x, piment=2x
            int result = scoring.ScoreRecipeMatch(3f, 2f, 2f, false);

            int expected = Mathf.RoundToInt(100 * 3f * 2f * 2f);
            Assert.AreEqual(expected, result,
                "Recipe match with all multipliers should combine multiplicatively");
        }

        [Test]
        public void ScoringManager_ScoreRecipeMatch_Cascade_AddsBonus()
        {
            var scoring = new ScoringManager();
            int result = scoring.ScoreRecipeMatch(1f, 1f, 1f, true);

            int expected = GameConstants.BASE_MATCH_SCORE + GameConstants.CASCADE_DISH_BONUS;
            Assert.AreEqual(expected, result,
                "Cascade recipe match should add CASCADE_DISH_BONUS (50)");
        }

        [Test]
        public void ScoringManager_MamieChallenge_AppliesMultiplier()
        {
            var scoring = new ScoringManager(isMamieChallenge: true);
            int result = scoring.ScoreRecipeMatch(1f, 1f, 1f, false);

            int expected = Mathf.RoundToInt(GameConstants.BASE_MATCH_SCORE * GameConstants.MAMIE_SCORE_MULTIPLIER);
            Assert.AreEqual(expected, result,
                "Mamie challenge should apply 1.5x multiplier");
        }

        [Test]
        public void ScoringManager_ScoreCascadeCombo_Depth3_Awards200()
        {
            var scoring = new ScoringManager();
            int bonus = scoring.ScoreCascadeCombo(3);

            Assert.AreEqual(GameConstants.COMBO_BONUS_3, bonus,
                "Cascade depth 3 should award COMBO_BONUS_3 (200)");
        }

        [Test]
        public void ScoringManager_ScoreCascadeCombo_Depth5_Awards500()
        {
            var scoring = new ScoringManager();
            int bonus = scoring.ScoreCascadeCombo(5);

            Assert.AreEqual(GameConstants.COMBO_BONUS_5, bonus,
                "Cascade depth 5+ should award COMBO_BONUS_5 (500) - DJAKOUADJO!");
        }

        [Test]
        public void ScoringManager_ScoreCascadeCombo_Depth2_Awards0()
        {
            var scoring = new ScoringManager();
            int bonus = scoring.ScoreCascadeCombo(2);

            Assert.AreEqual(0, bonus,
                "Cascade depth < 3 should award nothing");
        }

        [Test]
        public void ScoringManager_TotalScore_Accumulates()
        {
            var scoring = new ScoringManager();
            scoring.ScoreRecipeMatch(1f, 1f, 1f, false);  // +100
            scoring.ScoreRecipeMatch(2f, 1f, 1f, false);  // +200
            scoring.ScoreCascadeCombo(3);                   // +200

            Assert.AreEqual(500, scoring.TotalScore,
                "Total score should accumulate across all scoring events");
        }

        [Test]
        public void ScoringManager_ScoreFillerMatch_Charbon()
        {
            var scoring = new ScoringManager();
            int result = scoring.ScoreFillerMatch(FillerEffectType.Charbon, 1f);

            Assert.AreEqual(GameConstants.SCORE_CHARBON, result,
                "Charbon filler match should award SCORE_CHARBON (10)");
        }

        [Test]
        public void ScoringManager_ScoreFillerMatch_WithPiment()
        {
            var scoring = new ScoringManager();
            int result = scoring.ScoreFillerMatch(FillerEffectType.Maggi, 2f);

            int expected = Mathf.RoundToInt(GameConstants.SCORE_MAGGI * 2f);
            Assert.AreEqual(expected, result,
                "Filler match with Piment should double the filler score");
        }

        [Test]
        public void ScoringManager_Reset_ClearsScore()
        {
            var scoring = new ScoringManager();
            scoring.ScoreRecipeMatch(1f, 1f, 1f, false);
            scoring.Reset();

            Assert.AreEqual(0, scoring.TotalScore, "Reset should clear total score");
        }

        // =========================
        // StageStarTracker Tests
        // =========================

        [Test]
        public void StageStarTracker_NoObjective_Returns0Stars()
        {
            var tracker = new StageStarTracker("Kitchen");
            tracker.RecordFireSample(80f, 60f); // Excellent fire

            int stars = tracker.CalculateStars();
            Assert.AreEqual(0, stars, "Without objective, stars should be 0");
        }

        [Test]
        public void StageStarTracker_ObjectiveOnly_Returns1Star()
        {
            var tracker = new StageStarTracker("Kitchen");
            tracker.RecordFireSample(30f, 60f); // Low fire average
            tracker.MarkObjectiveAchieved();

            int stars = tracker.CalculateStars();
            Assert.AreEqual(1, stars, "With objective but low fire, should be 1 star");
        }

        [Test]
        public void StageStarTracker_GoodFireAverage_Returns2Stars()
        {
            var tracker = new StageStarTracker("Kitchen");
            tracker.RecordFireSample(55f, 60f); // Good zone average
            tracker.MarkObjectiveAchieved();

            int stars = tracker.CalculateStars();
            Assert.AreEqual(2, stars,
                "Objective + fire avg >= 50 should be 2 stars");
        }

        [Test]
        public void StageStarTracker_HotFireWithCascades_Returns3Stars()
        {
            var tracker = new StageStarTracker("Kitchen");
            tracker.RecordFireSample(70f, 60f); // Hot zone average
            tracker.RecordCascade(3);
            tracker.RecordCascade(4);
            tracker.MarkObjectiveAchieved();

            int stars = tracker.CalculateStars();
            Assert.AreEqual(3, stars,
                "Objective + fire avg >= 66 + 2 cascade x3+ should be 3 stars");
        }

        [Test]
        public void StageStarTracker_HotFireNoCascades_Returns2Stars()
        {
            var tracker = new StageStarTracker("Kitchen");
            tracker.RecordFireSample(70f, 60f); // Hot average
            tracker.RecordCascade(3); // Only 1 cascade
            tracker.MarkObjectiveAchieved();

            int stars = tracker.CalculateStars();
            Assert.AreEqual(2, stars,
                "Hot fire but only 1 cascade should be 2 stars");
        }

        [Test]
        public void StageStarTracker_AverageFireValue_WeightedCorrectly()
        {
            var tracker = new StageStarTracker("Kitchen");
            tracker.RecordFireSample(80f, 3f);  // 80 for 3 seconds
            tracker.RecordFireSample(40f, 1f);  // 40 for 1 second

            // Weighted avg: (80*3 + 40*1) / (3+1) = 280/4 = 70
            Assert.AreEqual(70f, tracker.AverageFireValue, 0.01f,
                "Weighted average should be (80*3 + 40*1)/(3+1) = 70");
        }

        [Test]
        public void StageStarTracker_CascadeX3Count_OnlyCountsDepth3Plus()
        {
            var tracker = new StageStarTracker("Kitchen");
            tracker.RecordCascade(2);
            tracker.RecordCascade(3);
            tracker.RecordCascade(1);
            tracker.RecordCascade(5);

            Assert.AreEqual(2, tracker.CascadeX3Count,
                "Only cascades with depth >= 3 should be counted");
        }

        // =========================
        // LevelScoreManager Tests
        // =========================

        [Test]
        public void LevelScoreManager_TotalScore_SumsStages()
        {
            var level = new LevelScoreManager();
            level.RecordStageResult("Kitchen", 500, 2);
            level.RecordStageResult("MamieChallenge", 300, 3);

            Assert.AreEqual(800, level.TotalScore,
                "Total score should be sum of all stage scores");
        }

        [Test]
        public void LevelScoreManager_LevelStars_WeakestLink()
        {
            var level = new LevelScoreManager();
            level.RecordStageResult("Kitchen", 500, 3);
            level.RecordStageResult("MamieChallenge", 300, 1);

            Assert.AreEqual(1, level.LevelStars,
                "Level stars should be minimum across stages (weakest link)");
        }

        [Test]
        public void LevelScoreManager_LevelStars_AllEqual()
        {
            var level = new LevelScoreManager();
            level.RecordStageResult("Kitchen", 500, 2);
            level.RecordStageResult("MamieChallenge", 300, 2);

            Assert.AreEqual(2, level.LevelStars,
                "Level stars should be 2 when all stages have 2 stars");
        }

        [Test]
        public void LevelScoreManager_NoStages_Returns0()
        {
            var level = new LevelScoreManager();

            Assert.AreEqual(0, level.TotalScore, "Total score should be 0 with no stages");
            Assert.AreEqual(0, level.LevelStars, "Level stars should be 0 with no stages");
        }

        [Test]
        public void LevelScoreManager_SingleStage_UsesStageStars()
        {
            var level = new LevelScoreManager();
            level.RecordStageResult("Kitchen", 1000, 3);

            Assert.AreEqual(3, level.LevelStars,
                "With single stage, level stars = stage stars");
        }

        [Test]
        public void LevelScoreManager_Reset_ClearsAll()
        {
            var level = new LevelScoreManager();
            level.RecordStageResult("Kitchen", 500, 3);
            level.Reset();

            Assert.AreEqual(0, level.StageCount, "Reset should clear all stage results");
            Assert.AreEqual(0, level.TotalScore, "Reset should clear total score");
        }

        // =========================
        // FireGaugeManager Progressive Decay Tests (Sprint 10)
        // =========================

        [Test]
        public void FireGauge_ProgressiveDecay_Phase1_Slow()
        {
            var gauge = new FireGaugeManager();
            gauge.Initialize(80f);
            gauge.StartFire();

            // Simulate 15 seconds (Phase 1: 0-30s, multiplier 0.6x)
            // First 2s: no decay (inactivity delay)
            // Next 13s: decay at 2.0 * 0.6 = 1.2/s
            gauge.UpdateFire(15f);

            float expectedDecay = 13f * GameConstants.FIRE_DECAY_BASE_RATE * 0.6f;
            float expectedValue = 80f - expectedDecay;

            Assert.AreEqual(expectedValue, gauge.CurrentValue, 0.5f,
                "Phase 1 decay should be slow (0.6x multiplier)");
        }

        [Test]
        public void FireGauge_ProgressiveDecay_Phase2_Normal()
        {
            var gauge = new FireGaugeManager();
            gauge.Initialize(90f);
            gauge.StartFire();

            // Simulate 45 seconds (Phase 2: 30-60s, multiplier 1.0x)
            // First 2s: no decay
            // 2-30s: Phase 1 decay (28s at 0.6x)
            // 30-45s: Phase 2 decay (15s at 1.0x)
            gauge.UpdateFire(45f);

            float phase1Decay = 28f * GameConstants.FIRE_DECAY_BASE_RATE * 0.6f;
            float phase2Decay = 15f * GameConstants.FIRE_DECAY_BASE_RATE * 1.0f;
            float expectedValue = 90f - phase1Decay - phase2Decay;
            expectedValue = Mathf.Max(0f, expectedValue);

            Assert.AreEqual(expectedValue, gauge.CurrentValue, 1f,
                "Phase 2 decay should be normal (1.0x multiplier)");
        }

        [Test]
        public void FireGauge_ElapsedTime_TracksCorrectly()
        {
            var gauge = new FireGaugeManager();
            gauge.Initialize(80f);
            gauge.StartFire();

            gauge.UpdateFire(10f);

            Assert.AreEqual(10f, gauge.ElapsedTime, 0.01f,
                "ElapsedTime should track total time since fire started");
        }

        [Test]
        public void FireGauge_DecayMultiplier_AffectsDecay()
        {
            var gauge1 = new FireGaugeManager();
            gauge1.Initialize(80f);
            gauge1.DecayMultiplier = 1f;
            gauge1.StartFire();
            gauge1.UpdateFire(10f);
            float normalDecayValue = gauge1.CurrentValue;

            var gauge2 = new FireGaugeManager();
            gauge2.Initialize(80f);
            gauge2.DecayMultiplier = 0.5f; // Half speed (tutorial)
            gauge2.StartFire();
            gauge2.UpdateFire(10f);
            float halfDecayValue = gauge2.CurrentValue;

            Assert.Greater(halfDecayValue, normalDecayValue,
                "Half decay multiplier should result in less decay");
        }

        [Test]
        public void FireGauge_ZoneDisplayLabel_Correct()
        {
            Assert.AreEqual("DANGER!", FireGaugeManager.GetZoneDisplayLabel("Cold"));
            Assert.AreEqual("TIEDE...", FireGaugeManager.GetZoneDisplayLabel("Tepid"));
            Assert.AreEqual("OK", FireGaugeManager.GetZoneDisplayLabel("Ok"));
            Assert.AreEqual("BON!", FireGaugeManager.GetZoneDisplayLabel("Good"));
            Assert.AreEqual("CHAUD!", FireGaugeManager.GetZoneDisplayLabel("Hot"));
        }
    }
}
