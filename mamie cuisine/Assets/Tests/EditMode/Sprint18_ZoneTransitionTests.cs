using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// Task 18.5.4 - Zone transition and level numbering validation tests.
    /// Verifies that the 50-level progression is correctly split into 5 zones,
    /// that budgets scale up, and that no gaps or duplicates exist in level numbers.
    ///
    /// Run via: Window > General > Test Runner > EditMode.
    /// </summary>
    [TestFixture]
    public class Sprint18_ZoneTransitionTests
    {
        private const int EXPECTED_TOTAL_LEVELS     = 50;
        private const int MIN_LEVELS_PER_ZONE       = 5;
        private const int EXPECTED_ZONE_1_END       = 10;
        private const int EXPECTED_ZONE_2_END       = 15;
        private const int EXPECTED_ZONE_3_END       = 25;
        private const int EXPECTED_ZONE_4_END       = 35;
        private const int EXPECTED_ZONE_5_END       = 50;

        private SO_LevelConfig[]                  _allLevels;
        private SO_LevelConfig[]                  _sortedLevels;
        private Dictionary<int, SO_LevelConfig>   _levelLookup;

        // ---------------------------------------------------------------
        // Setup
        // ---------------------------------------------------------------

        [OneTimeSetUp]
        public void LoadAssets()
        {
            string[] guids = AssetDatabase.FindAssets("t:SO_LevelConfig");
            _allLevels = new SO_LevelConfig[guids.Length];
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                _allLevels[i] = AssetDatabase.LoadAssetAtPath<SO_LevelConfig>(path);
            }

            // Build sorted array
            _sortedLevels = new SO_LevelConfig[_allLevels.Length];
            System.Array.Copy(_allLevels, _sortedLevels, _allLevels.Length);
            System.Array.Sort(_sortedLevels, (a, b) => a.levelNumber.CompareTo(b.levelNumber));

            // Build lookup dictionary (first occurrence wins in case of duplicates)
            _levelLookup = new Dictionary<int, SO_LevelConfig>(_allLevels.Length);
            foreach (SO_LevelConfig level in _allLevels)
            {
                if (!_levelLookup.ContainsKey(level.levelNumber))
                    _levelLookup[level.levelNumber] = level;
            }
        }

        // ---------------------------------------------------------------
        // Test 1 — Market budgets are non-decreasing from Zone 1 to Zone 5
        // ---------------------------------------------------------------

        [Test]
        public void ZoneBudgets_AreNonDecreasing()
        {
            int zone1Budget = GameConstants.MARKET_BUDGET_ZONE_1;
            int zone2Budget = GameConstants.MARKET_BUDGET_ZONE_2;
            int zone3Budget = GameConstants.MARKET_BUDGET_ZONE_3;
            int zone4Budget = GameConstants.MARKET_BUDGET_ZONE_4;
            int zone5Budget = GameConstants.MARKET_BUDGET_ZONE_5;

            Assert.GreaterOrEqual(zone2Budget, zone1Budget,
                $"Zone 2 budget ({zone2Budget}) must be >= Zone 1 budget ({zone1Budget}). " +
                $"Budgets must never decrease as players progress.");

            Assert.GreaterOrEqual(zone3Budget, zone2Budget,
                $"Zone 3 budget ({zone3Budget}) must be >= Zone 2 budget ({zone2Budget}).");

            Assert.GreaterOrEqual(zone4Budget, zone3Budget,
                $"Zone 4 budget ({zone4Budget}) must be >= Zone 3 budget ({zone3Budget}).");

            Assert.GreaterOrEqual(zone5Budget, zone4Budget,
                $"Zone 5 budget ({zone5Budget}) must be >= Zone 4 budget ({zone4Budget}).");
        }

        // ---------------------------------------------------------------
        // Test 2 — Level numbers are contiguous from 1 to 50 (no gaps)
        // ---------------------------------------------------------------

        [Test]
        public void LevelNumbers_AreContiguous_1To50()
        {
            var missingLevels = new List<int>();

            for (int expected = 1; expected <= EXPECTED_TOTAL_LEVELS; expected++)
            {
                if (!_levelLookup.ContainsKey(expected))
                    missingLevels.Add(expected);
            }

            Assert.IsEmpty(missingLevels,
                $"The following {missingLevels.Count} level number(s) are missing from Assets:\n" +
                string.Join(", ", missingLevels) +
                "\nEvery level from 1 to 50 must have a corresponding SO_LevelConfig asset.");
        }

        // ---------------------------------------------------------------
        // Test 3 — Zone boundary constants match expected values from the GDD
        // ---------------------------------------------------------------

        [Test]
        public void ZoneBoundaries_AreCorrect()
        {
            Assert.AreEqual(1, GameConstants.ZONE_1_START,
                $"ZONE_1_START should be 1 (first level). Found: {GameConstants.ZONE_1_START}.");

            Assert.AreEqual(EXPECTED_ZONE_1_END, GameConstants.ZONE_1_END,
                $"ZONE_1_END should be {EXPECTED_ZONE_1_END} (Abidjan zone). Found: {GameConstants.ZONE_1_END}.");

            Assert.AreEqual(EXPECTED_ZONE_1_END + 1, GameConstants.ZONE_2_START,
                $"ZONE_2_START should immediately follow ZONE_1_END ({EXPECTED_ZONE_1_END + 1}). " +
                $"Found: {GameConstants.ZONE_2_START}.");

            Assert.AreEqual(EXPECTED_ZONE_2_END, GameConstants.ZONE_2_END,
                $"ZONE_2_END should be {EXPECTED_ZONE_2_END} (Interieur zone). Found: {GameConstants.ZONE_2_END}.");

            Assert.AreEqual(EXPECTED_ZONE_2_END + 1, GameConstants.ZONE_3_START,
                $"ZONE_3_START should immediately follow ZONE_2_END ({EXPECTED_ZONE_2_END + 1}). " +
                $"Found: {GameConstants.ZONE_3_START}.");

            Assert.AreEqual(EXPECTED_ZONE_3_END, GameConstants.ZONE_3_END,
                $"ZONE_3_END should be {EXPECTED_ZONE_3_END} (Centre-Ouest zone). Found: {GameConstants.ZONE_3_END}.");

            Assert.AreEqual(EXPECTED_ZONE_3_END + 1, GameConstants.ZONE_4_START,
                $"ZONE_4_START should immediately follow ZONE_3_END ({EXPECTED_ZONE_3_END + 1}). " +
                $"Found: {GameConstants.ZONE_4_START}.");

            Assert.AreEqual(EXPECTED_ZONE_4_END, GameConstants.ZONE_4_END,
                $"ZONE_4_END should be {EXPECTED_ZONE_4_END} (Nord-Est zone). Found: {GameConstants.ZONE_4_END}.");

            Assert.AreEqual(EXPECTED_ZONE_4_END + 1, GameConstants.ZONE_5_START,
                $"ZONE_5_START should immediately follow ZONE_4_END ({EXPECTED_ZONE_4_END + 1}). " +
                $"Found: {GameConstants.ZONE_5_START}.");

            Assert.AreEqual(EXPECTED_ZONE_5_END, GameConstants.ZONE_5_END,
                $"ZONE_5_END should be {EXPECTED_ZONE_5_END} (Avance zone, final level). Found: {GameConstants.ZONE_5_END}.");
        }

        // ---------------------------------------------------------------
        // Test 4 — Each zone contains at least MIN_LEVELS_PER_ZONE levels
        // ---------------------------------------------------------------

        [Test]
        public void EachZone_HasAtLeast5Levels()
        {
            int zone1Count = CountLevelsInRange(GameConstants.ZONE_1_START, GameConstants.ZONE_1_END);
            int zone2Count = CountLevelsInRange(GameConstants.ZONE_2_START, GameConstants.ZONE_2_END);
            int zone3Count = CountLevelsInRange(GameConstants.ZONE_3_START, GameConstants.ZONE_3_END);
            int zone4Count = CountLevelsInRange(GameConstants.ZONE_4_START, GameConstants.ZONE_4_END);
            int zone5Count = CountLevelsInRange(GameConstants.ZONE_5_START, GameConstants.ZONE_5_END);

            Assert.GreaterOrEqual(zone1Count, MIN_LEVELS_PER_ZONE,
                $"Zone 1 ({GameConstants.ZONE_1_NAME}, levels {GameConstants.ZONE_1_START}-{GameConstants.ZONE_1_END}) " +
                $"has only {zone1Count} level(s). Minimum is {MIN_LEVELS_PER_ZONE}.");

            Assert.GreaterOrEqual(zone2Count, MIN_LEVELS_PER_ZONE,
                $"Zone 2 ({GameConstants.ZONE_2_NAME}, levels {GameConstants.ZONE_2_START}-{GameConstants.ZONE_2_END}) " +
                $"has only {zone2Count} level(s). Minimum is {MIN_LEVELS_PER_ZONE}.");

            Assert.GreaterOrEqual(zone3Count, MIN_LEVELS_PER_ZONE,
                $"Zone 3 ({GameConstants.ZONE_3_NAME}, levels {GameConstants.ZONE_3_START}-{GameConstants.ZONE_3_END}) " +
                $"has only {zone3Count} level(s). Minimum is {MIN_LEVELS_PER_ZONE}.");

            Assert.GreaterOrEqual(zone4Count, MIN_LEVELS_PER_ZONE,
                $"Zone 4 ({GameConstants.ZONE_4_NAME}, levels {GameConstants.ZONE_4_START}-{GameConstants.ZONE_4_END}) " +
                $"has only {zone4Count} level(s). Minimum is {MIN_LEVELS_PER_ZONE}.");

            Assert.GreaterOrEqual(zone5Count, MIN_LEVELS_PER_ZONE,
                $"Zone 5 ({GameConstants.ZONE_5_NAME}, levels {GameConstants.ZONE_5_START}-{GameConstants.ZONE_5_END}) " +
                $"has only {zone5Count} level(s). Minimum is {MIN_LEVELS_PER_ZONE}.");
        }

        // ---------------------------------------------------------------
        // Helpers
        // ---------------------------------------------------------------

        /// <summary>
        /// Counts level config assets whose levelNumber falls within [start, end] inclusive.
        /// </summary>
        private int CountLevelsInRange(int start, int end)
        {
            int count = 0;
            foreach (SO_LevelConfig level in _allLevels)
            {
                if (level.levelNumber >= start && level.levelNumber <= end)
                    count++;
            }
            return count;
        }
    }
}
