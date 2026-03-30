using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// Validates balance rules across every SO_LevelConfig asset on disk.
    /// These are EditMode tests backed by AssetDatabase — no scene required.
    /// Run via: Window > General > Test Runner > EditMode.
    /// </summary>
    [TestFixture]
    public class LevelBalancingValidationTests
    {
        private SO_LevelConfig[] _allLevels;

        // ---------------------------------------------------------------
        // Setup
        // ---------------------------------------------------------------

        [OneTimeSetUp]
        public void LoadAllLevels()
        {
            string[] guids = AssetDatabase.FindAssets("t:SO_LevelConfig");
            _allLevels = new SO_LevelConfig[guids.Length];
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                _allLevels[i] = AssetDatabase.LoadAssetAtPath<SO_LevelConfig>(path);
            }
        }

        // ---------------------------------------------------------------
        // Test 1 — Every level has a dish assigned
        // ---------------------------------------------------------------

        [Test]
        public void AllLevels_HaveDishAssigned()
        {
            foreach (SO_LevelConfig level in _allLevels)
            {
                Assert.IsNotNull(level.dish,
                    $"Level {level.levelNumber} ({level.name}) has no SO_DishData assigned.");
            }
        }

        // ---------------------------------------------------------------
        // Test 2 — targetDishes is at least 2
        // ---------------------------------------------------------------

        [Test]
        public void AllLevels_HaveTargetDishesAtLeast2()
        {
            foreach (SO_LevelConfig level in _allLevels)
            {
                Assert.GreaterOrEqual(level.targetDishes, 2,
                    $"Level {level.levelNumber} ({level.name}) has targetDishes={level.targetDishes}, minimum is 2.");
            }
        }

        // ---------------------------------------------------------------
        // Test 3 — fireStartValue is in the valid range [30, 80]
        // ---------------------------------------------------------------

        [Test]
        public void AllLevels_HaveFireStartValueBetween30And80()
        {
            foreach (SO_LevelConfig level in _allLevels)
            {
                Assert.GreaterOrEqual(level.fireStartValue, 30f,
                    $"Level {level.levelNumber} ({level.name}) fireStartValue={level.fireStartValue} is below minimum (30).");
                Assert.LessOrEqual(level.fireStartValue, 80f,
                    $"Level {level.levelNumber} ({level.name}) fireStartValue={level.fireStartValue} exceeds maximum (80).");
            }
        }

        // ---------------------------------------------------------------
        // Test 4 — levelNumber is positive (>0)
        // ---------------------------------------------------------------

        [Test]
        public void AllLevels_HavePositiveLevelNumber()
        {
            foreach (SO_LevelConfig level in _allLevels)
            {
                Assert.Greater(level.levelNumber, 0,
                    $"Asset {level.name} has levelNumber={level.levelNumber}, must be > 0.");
            }
        }

        // ---------------------------------------------------------------
        // Test 5 — No duplicate level numbers
        // ---------------------------------------------------------------

        [Test]
        public void AllLevels_HaveUniqueLevelNumbers()
        {
            var seen = new Dictionary<int, string>();
            foreach (SO_LevelConfig level in _allLevels)
            {
                if (seen.TryGetValue(level.levelNumber, out string existingAsset))
                {
                    Assert.Fail(
                        $"Duplicate levelNumber {level.levelNumber} found in '{level.name}' and '{existingAsset}'.");
                }
                seen[level.levelNumber] = level.name;
            }
        }

        // ---------------------------------------------------------------
        // Test 6 — targetDishes trend is non-decreasing across sorted levels
        //          (allows tolerance: each level may be at most 2 below its predecessor)
        // ---------------------------------------------------------------

        [Test]
        public void AllLevels_TargetDishesNonDecreasingWithTolerance()
        {
            SO_LevelConfig[] sorted = GetLevelsSortedByNumber();
            int tolerance = 2;

            for (int i = 1; i < sorted.Length; i++)
            {
                int prev = sorted[i - 1].targetDishes;
                int curr = sorted[i].targetDishes;
                Assert.GreaterOrEqual(curr, prev - tolerance,
                    $"Level {sorted[i].levelNumber} ({sorted[i].name}) targetDishes={curr} drops more than {tolerance} below level {sorted[i - 1].levelNumber} (targetDishes={prev}).");
            }
        }

        // ---------------------------------------------------------------
        // Test 7 — fireDecayMultiplier does not exceed 3.0
        // ---------------------------------------------------------------

        [Test]
        public void AllLevels_FireDecayMultiplierDoesNotExceed3()
        {
            foreach (SO_LevelConfig level in _allLevels)
            {
                Assert.LessOrEqual(level.fireDecayMultiplier, 3.0f,
                    $"Level {level.levelNumber} ({level.name}) fireDecayMultiplier={level.fireDecayMultiplier} exceeds maximum of 3.0.");
            }
        }

        // ---------------------------------------------------------------
        // Test 8 — marketMoves is either 0 (defaults to zone value) or > 0
        //          A negative value would be a data-entry error.
        // ---------------------------------------------------------------

        [Test]
        public void AllLevels_MarketMovesIsZeroOrPositive()
        {
            foreach (SO_LevelConfig level in _allLevels)
            {
                Assert.GreaterOrEqual(level.marketMoves, 0,
                    $"Level {level.levelNumber} ({level.name}) marketMoves={level.marketMoves} is negative. Use 0 to inherit zone default.");
            }
        }

        // ---------------------------------------------------------------
        // Test 9 — star thresholds (when set) are in ascending order 1★ < 2★ < 3★
        // ---------------------------------------------------------------

        [Test]
        public void AllLevels_StarThresholdsAreAscending_WhenSet()
        {
            foreach (SO_LevelConfig level in _allLevels)
            {
                // Skip levels that defer to GameConstants (all three are 0)
                bool anySet = level.star1Threshold > 0 || level.star2Threshold > 0 || level.star3Threshold > 0;
                if (!anySet) continue;

                // Resolve to GameConstants defaults for any threshold left at 0
                int t1 = level.star1Threshold > 0 ? level.star1Threshold : GameConstants.STAR_1_THRESHOLD;
                int t2 = level.star2Threshold > 0 ? level.star2Threshold : GameConstants.STAR_2_THRESHOLD;
                int t3 = level.star3Threshold > 0 ? level.star3Threshold : GameConstants.STAR_3_THRESHOLD;

                Assert.Less(t1, t2,
                    $"Level {level.levelNumber} ({level.name}): 1-star threshold ({t1}) must be < 2-star threshold ({t2}).");
                Assert.Less(t2, t3,
                    $"Level {level.levelNumber} ({level.name}): 2-star threshold ({t2}) must be < 3-star threshold ({t3}).");
            }
        }

        // ---------------------------------------------------------------
        // Test 10 — Tutorial levels (1-3) must have isTutorialLevel = true
        // ---------------------------------------------------------------

        [Test]
        public void TutorialLevels_1Through3_HaveIsTutorialLevelTrue()
        {
            var tutorialLevels = new[] { 1, 2, 3 };
            var levelLookup = BuildLevelLookup();

            foreach (int n in tutorialLevels)
            {
                if (!levelLookup.TryGetValue(n, out SO_LevelConfig level))
                {
                    Assert.Inconclusive($"Level {n} asset not found — skipping tutorial check.");
                    continue;
                }

                Assert.IsTrue(level.isTutorialLevel,
                    $"Level {n} ({level.name}) must have isTutorialLevel=true (levels 1-3 are tutorial levels).");
            }
        }

        // ---------------------------------------------------------------
        // Test 11 — marketBudget corresponds to the zone budget constant
        //           (allows a ±10 cauris tolerance for per-level tuning)
        // ---------------------------------------------------------------

        [Test]
        public void AllLevels_MarketBudgetMatchesZoneConstant_WithTolerance()
        {
            const float tolerance = 10f;

            foreach (SO_LevelConfig level in _allLevels)
            {
                float expected = GetZoneBudget(level.levelNumber);
                Assert.AreEqual(expected, level.marketBudget, tolerance,
                    $"Level {level.levelNumber} ({level.name}) marketBudget={level.marketBudget} differs from zone constant ({expected}) by more than {tolerance}.");
            }
        }

        // ---------------------------------------------------------------
        // Test 12 — At least 40 level configs are present on disk
        // ---------------------------------------------------------------

        [Test]
        public void AtLeast40LevelsAreConfigured()
        {
            Assert.GreaterOrEqual(_allLevels.Length, 40,
                $"Expected at least 40 SO_LevelConfig assets, found only {_allLevels.Length}. Check Assets/_Project/Data/Levels/.");
        }

        // ---------------------------------------------------------------
        // Helpers
        // ---------------------------------------------------------------

        /// <summary>
        /// Returns a copy of _allLevels sorted ascending by levelNumber.
        /// </summary>
        private SO_LevelConfig[] GetLevelsSortedByNumber()
        {
            var copy = new SO_LevelConfig[_allLevels.Length];
            System.Array.Copy(_allLevels, copy, _allLevels.Length);
            System.Array.Sort(copy, (a, b) => a.levelNumber.CompareTo(b.levelNumber));
            return copy;
        }

        /// <summary>
        /// Returns a dictionary keyed by levelNumber for O(1) look-up.
        /// </summary>
        private Dictionary<int, SO_LevelConfig> BuildLevelLookup()
        {
            var dict = new Dictionary<int, SO_LevelConfig>(_allLevels.Length);
            foreach (SO_LevelConfig level in _allLevels)
            {
                if (!dict.ContainsKey(level.levelNumber))
                    dict[level.levelNumber] = level;
            }
            return dict;
        }

        /// <summary>
        /// Returns the expected market budget constant for a given level number,
        /// derived from the zone boundaries in GameConstants.
        /// </summary>
        private static float GetZoneBudget(int levelNumber)
        {
            if (levelNumber <= GameConstants.ZONE_1_END) return GameConstants.MARKET_BUDGET_ZONE_1;
            if (levelNumber <= GameConstants.ZONE_2_END) return GameConstants.MARKET_BUDGET_ZONE_2;
            if (levelNumber <= GameConstants.ZONE_3_END) return GameConstants.MARKET_BUDGET_ZONE_3;
            if (levelNumber <= GameConstants.ZONE_4_END) return GameConstants.MARKET_BUDGET_ZONE_4;
            return GameConstants.MARKET_BUDGET_ZONE_5;
        }
    }
}
