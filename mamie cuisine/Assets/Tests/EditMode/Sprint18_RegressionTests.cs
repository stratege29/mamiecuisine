using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using MamieCuisine.Data;
using MamieCuisine.Utils;
using MamieCuisine.Core;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// Task 18.5.2 - Comprehensive regression tests for Sprint 18.
    /// Validates data integrity, constant consistency, event bus coverage,
    /// and that removed features (Mamie boss) are correctly disabled.
    ///
    /// Run via: Window > General > Test Runner > EditMode.
    /// </summary>
    [TestFixture]
    public class Sprint18_RegressionTests
    {
        private SO_LevelConfig[] _allLevels;
        private SO_DishData[]    _allDishes;

        // ---------------------------------------------------------------
        // Setup
        // ---------------------------------------------------------------

        [OneTimeSetUp]
        public void LoadAllAssets()
        {
            // Load all level configs
            string[] levelGuids = AssetDatabase.FindAssets("t:SO_LevelConfig");
            _allLevels = new SO_LevelConfig[levelGuids.Length];
            for (int i = 0; i < levelGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(levelGuids[i]);
                _allLevels[i] = AssetDatabase.LoadAssetAtPath<SO_LevelConfig>(path);
            }

            // Load all dish data assets
            string[] dishGuids = AssetDatabase.FindAssets("t:SO_DishData");
            _allDishes = new SO_DishData[dishGuids.Length];
            for (int i = 0; i < dishGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(dishGuids[i]);
                _allDishes[i] = AssetDatabase.LoadAssetAtPath<SO_DishData>(path);
            }
        }

        [SetUp]
        public void SetupEventBus()
        {
            GameEvents.ClearAll();
        }

        [TearDown]
        public void TeardownEventBus()
        {
            GameEvents.ClearAll();
        }

        // ---------------------------------------------------------------
        // Test 1 — All level configs reference a non-null dish
        //          and that dish has exactly 3 required ingredients.
        // ---------------------------------------------------------------

        [Test]
        public void AllLevelConfigs_HaveValidDish()
        {
            var failures = new List<string>();

            foreach (SO_LevelConfig level in _allLevels)
            {
                if (level.dish == null)
                {
                    failures.Add($"Level {level.levelNumber} ({level.name}): dish is null.");
                    continue;
                }

                if (level.dish.requiredIngredients == null || level.dish.requiredIngredients.Count != 3)
                {
                    int count = level.dish.requiredIngredients?.Count ?? 0;
                    failures.Add(
                        $"Level {level.levelNumber} ({level.name}): dish '{level.dish.name}' has " +
                        $"{count} requiredIngredients (expected exactly 3).");
                }
            }

            Assert.IsEmpty(failures,
                $"{failures.Count} level(s) have invalid dish assignments:\n" +
                string.Join("\n", failures));
        }

        // ---------------------------------------------------------------
        // Test 2 — All level configs have fire parameters within valid ranges.
        //          fireStartValue: [20, 100], fireDecayMultiplier: [0.5, 3.0]
        // ---------------------------------------------------------------

        [Test]
        public void AllLevelConfigs_HaveValidFireParams()
        {
            var failures = new List<string>();

            foreach (SO_LevelConfig level in _allLevels)
            {
                if (level.fireStartValue < 20f || level.fireStartValue > 100f)
                {
                    failures.Add(
                        $"Level {level.levelNumber} ({level.name}): " +
                        $"fireStartValue={level.fireStartValue} is outside [20, 100].");
                }

                if (level.fireDecayMultiplier < 0.5f || level.fireDecayMultiplier > 3.0f)
                {
                    failures.Add(
                        $"Level {level.levelNumber} ({level.name}): " +
                        $"fireDecayMultiplier={level.fireDecayMultiplier} is outside [0.5, 3.0].");
                }
            }

            Assert.IsEmpty(failures,
                $"{failures.Count} level(s) have invalid fire parameters:\n" +
                string.Join("\n", failures));
        }

        // ---------------------------------------------------------------
        // Test 3 — All SO_DishData assets have exactly 3 required ingredients
        // ---------------------------------------------------------------

        [Test]
        public void AllDishes_Have3Ingredients()
        {
            var failures = new List<string>();

            foreach (SO_DishData dish in _allDishes)
            {
                if (dish == null) continue;

                int count = dish.requiredIngredients?.Count ?? 0;
                if (count != 3)
                {
                    failures.Add(
                        $"Dish '{dish.name}' (dishName='{dish.dishName}'): " +
                        $"requiredIngredients.Count={count} (expected 3).");
                }
            }

            Assert.IsEmpty(failures,
                $"{failures.Count} dish asset(s) do not have exactly 3 ingredients:\n" +
                string.Join("\n", failures));
        }

        // ---------------------------------------------------------------
        // Test 4 — GameConstants are internally consistent
        // ---------------------------------------------------------------

        [Test]
        public void GameConstants_AreConsistent()
        {
            // Grid cell counts must equal rows * cols
            Assert.AreEqual(
                GameConstants.KITCHEN_ROWS * GameConstants.KITCHEN_COLS,
                GameConstants.KITCHEN_TOTAL_CELLS,
                $"KITCHEN_TOTAL_CELLS ({GameConstants.KITCHEN_TOTAL_CELLS}) != " +
                $"KITCHEN_ROWS ({GameConstants.KITCHEN_ROWS}) * KITCHEN_COLS ({GameConstants.KITCHEN_COLS}).");

            Assert.AreEqual(
                GameConstants.MARKET_ROWS * GameConstants.MARKET_COLS,
                GameConstants.MARKET_TOTAL_CELLS,
                $"MARKET_TOTAL_CELLS ({GameConstants.MARKET_TOTAL_CELLS}) != " +
                $"MARKET_ROWS ({GameConstants.MARKET_ROWS}) * MARKET_COLS ({GameConstants.MARKET_COLS}).");

            // Star thresholds must be strictly ascending
            Assert.Less(
                GameConstants.STAR_1_THRESHOLD,
                GameConstants.STAR_2_THRESHOLD,
                $"STAR_1_THRESHOLD ({GameConstants.STAR_1_THRESHOLD}) must be < " +
                $"STAR_2_THRESHOLD ({GameConstants.STAR_2_THRESHOLD}).");

            Assert.Less(
                GameConstants.STAR_2_THRESHOLD,
                GameConstants.STAR_3_THRESHOLD,
                $"STAR_2_THRESHOLD ({GameConstants.STAR_2_THRESHOLD}) must be < " +
                $"STAR_3_THRESHOLD ({GameConstants.STAR_3_THRESHOLD}).");

            // Fire star thresholds: 2-star average must be lower than 3-star average
            Assert.Less(
                GameConstants.STAR_2_MIN_FIRE_AVERAGE,
                GameConstants.STAR_3_MIN_FIRE_AVERAGE,
                $"STAR_2_MIN_FIRE_AVERAGE ({GameConstants.STAR_2_MIN_FIRE_AVERAGE}) must be < " +
                $"STAR_3_MIN_FIRE_AVERAGE ({GameConstants.STAR_3_MIN_FIRE_AVERAGE}).");

            // Fire max must be positive and meaningful
            Assert.Greater(
                GameConstants.FIRE_MAX, 0f,
                "FIRE_MAX must be positive.");

            // Zone end boundaries must be in ascending order
            Assert.Less(GameConstants.ZONE_1_END, GameConstants.ZONE_2_END,
                "ZONE_1_END must be < ZONE_2_END.");
            Assert.Less(GameConstants.ZONE_2_END, GameConstants.ZONE_3_END,
                "ZONE_2_END must be < ZONE_3_END.");
            Assert.Less(GameConstants.ZONE_3_END, GameConstants.ZONE_4_END,
                "ZONE_3_END must be < ZONE_4_END.");
            Assert.Less(GameConstants.ZONE_4_END, GameConstants.ZONE_5_END,
                "ZONE_4_END must be < ZONE_5_END.");

            // Zone start/end pairs must be contiguous (each zone starts where the previous ends + 1)
            Assert.AreEqual(GameConstants.ZONE_1_END + 1, GameConstants.ZONE_2_START,
                "ZONE_2_START must immediately follow ZONE_1_END.");
            Assert.AreEqual(GameConstants.ZONE_2_END + 1, GameConstants.ZONE_3_START,
                "ZONE_3_START must immediately follow ZONE_2_END.");
            Assert.AreEqual(GameConstants.ZONE_3_END + 1, GameConstants.ZONE_4_START,
                "ZONE_4_START must immediately follow ZONE_3_END.");
            Assert.AreEqual(GameConstants.ZONE_4_END + 1, GameConstants.ZONE_5_START,
                "ZONE_5_START must immediately follow ZONE_4_END.");

            // Market budgets must be non-decreasing across zones
            Assert.GreaterOrEqual(GameConstants.MARKET_BUDGET_ZONE_2, GameConstants.MARKET_BUDGET_ZONE_1,
                "Zone 2 budget must be >= Zone 1 budget.");
            Assert.GreaterOrEqual(GameConstants.MARKET_BUDGET_ZONE_3, GameConstants.MARKET_BUDGET_ZONE_2,
                "Zone 3 budget must be >= Zone 2 budget.");
            Assert.GreaterOrEqual(GameConstants.MARKET_BUDGET_ZONE_4, GameConstants.MARKET_BUDGET_ZONE_3,
                "Zone 4 budget must be >= Zone 3 budget.");
            Assert.GreaterOrEqual(GameConstants.MARKET_BUDGET_ZONE_5, GameConstants.MARKET_BUDGET_ZONE_4,
                "Zone 5 budget must be >= Zone 4 budget.");
        }

        // ---------------------------------------------------------------
        // Test 5 — EventTemplates_CoverAllSeasons
        //          Verifies that GameEvents defines all three Sprint 18
        //          seasonal event types required by EventManager.
        // ---------------------------------------------------------------

        [Test]
        public void EventTemplates_CoverAllSeasons()
        {
            // Verify the three Sprint 18 seasonal event structs exist and are usable
            // by constructing instances and checking their fields.

            // EventsListUpdatedEvent
            var listEvt = new GameEvents.EventsListUpdatedEvent { ActiveEventCount = 3 };
            Assert.AreEqual(3, listEvt.ActiveEventCount,
                "EventsListUpdatedEvent.ActiveEventCount field is not functioning correctly.");

            // EventProgressUpdatedEvent
            var progressEvt = new GameEvents.EventProgressUpdatedEvent
            {
                EventKey        = "tabaski_2026",
                CurrentProgress = 7,
                TargetProgress  = 10,
                CanClaim        = false
            };
            Assert.AreEqual("tabaski_2026", progressEvt.EventKey,
                "EventProgressUpdatedEvent.EventKey field is not functioning correctly.");
            Assert.AreEqual(7,  progressEvt.CurrentProgress,
                "EventProgressUpdatedEvent.CurrentProgress field is not functioning correctly.");
            Assert.AreEqual(10, progressEvt.TargetProgress,
                "EventProgressUpdatedEvent.TargetProgress field is not functioning correctly.");
            Assert.IsFalse(progressEvt.CanClaim,
                "EventProgressUpdatedEvent.CanClaim field is not functioning correctly.");

            // EventRewardClaimedEvent
            var rewardEvt = new GameEvents.EventRewardClaimedEvent
            {
                EventKey      = "noel_2026",
                CaurisAwarded = 500,
                ItemAwarded   = "Melangeur"
            };
            Assert.AreEqual("noel_2026", rewardEvt.EventKey,
                "EventRewardClaimedEvent.EventKey field is not functioning correctly.");
            Assert.AreEqual(500, rewardEvt.CaurisAwarded,
                "EventRewardClaimedEvent.CaurisAwarded field is not functioning correctly.");
            Assert.AreEqual("Melangeur", rewardEvt.ItemAwarded,
                "EventRewardClaimedEvent.ItemAwarded field is not functioning correctly.");

            // Verify publish/subscribe round-trip for each event type
            int   receivedListCount    = -1;
            string receivedProgressKey = null;
            int   receivedRewardCauris = -1;

            void OnListUpdated(GameEvents.EventsListUpdatedEvent e)   { receivedListCount    = e.ActiveEventCount; }
            void OnProgress(GameEvents.EventProgressUpdatedEvent e)   { receivedProgressKey  = e.EventKey; }
            void OnRewardClaimed(GameEvents.EventRewardClaimedEvent e) { receivedRewardCauris = e.CaurisAwarded; }

            GameEvents.Subscribe<GameEvents.EventsListUpdatedEvent>(OnListUpdated);
            GameEvents.Subscribe<GameEvents.EventProgressUpdatedEvent>(OnProgress);
            GameEvents.Subscribe<GameEvents.EventRewardClaimedEvent>(OnRewardClaimed);

            GameEvents.Publish(new GameEvents.EventsListUpdatedEvent   { ActiveEventCount = 2 });
            GameEvents.Publish(new GameEvents.EventProgressUpdatedEvent { EventKey = "independence_day" });
            GameEvents.Publish(new GameEvents.EventRewardClaimedEvent  { CaurisAwarded = 300 });

            GameEvents.Unsubscribe<GameEvents.EventsListUpdatedEvent>(OnListUpdated);
            GameEvents.Unsubscribe<GameEvents.EventProgressUpdatedEvent>(OnProgress);
            GameEvents.Unsubscribe<GameEvents.EventRewardClaimedEvent>(OnRewardClaimed);

            Assert.AreEqual(2, receivedListCount,
                "EventsListUpdatedEvent was not received correctly via the event bus.");
            Assert.AreEqual("independence_day", receivedProgressKey,
                "EventProgressUpdatedEvent was not received correctly via the event bus.");
            Assert.AreEqual(300, receivedRewardCauris,
                "EventRewardClaimedEvent was not received correctly via the event bus.");
        }

        // ---------------------------------------------------------------
        // Test 6 — No Mamie challenge is enabled (all levels have skipMamieChallenge == true)
        //          The Mamie boss stage was removed after Sprint 11.
        // ---------------------------------------------------------------

        [Test]
        public void NoMamieChallenge_IsEnabled()
        {
            var failures = new List<string>();

            foreach (SO_LevelConfig level in _allLevels)
            {
                if (!level.skipMamieChallenge)
                {
                    failures.Add(
                        $"Level {level.levelNumber} ({level.name}): " +
                        $"skipMamieChallenge=false. Mamie boss stage has been removed; all levels must have skipMamieChallenge=true.");
                }
            }

            Assert.IsEmpty(failures,
                $"{failures.Count} level(s) still have the Mamie challenge enabled:\n" +
                string.Join("\n", failures));
        }
    }
}
