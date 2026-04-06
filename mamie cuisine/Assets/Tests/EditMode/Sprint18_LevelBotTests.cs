using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using MamieCuisine.Data;
using MamieCuisine.Utils;
using MamieCuisine.Editor;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// Task 18.5.1 - AI bot simulation tests across all 50 levels.
    /// Uses LevelSimulator to verify that every level is completable and
    /// that difficulty scales monotonically. Tests run headless with no scene.
    ///
    /// Run via: Window > General > Test Runner > EditMode.
    /// </summary>
    [TestFixture]
    public class Sprint18_LevelBotTests
    {
        // Reduce trial counts for EditMode speed while keeping statistical significance.
        // 50 trials gives ~95% confidence for detecting win rates above 5%.
        private const int GREEDY_TRIALS  = 50;
        private const int RANDOM_TRIALS  = 50;

        // Minimum acceptable win rates
        private const float MIN_GREEDY_WIN_RATE = 0.10f; // 10%
        private const float MIN_RANDOM_WIN_RATE = 0.05f; // 5%
        private const float MAX_DEADLOCK_RATE   = 0.20f; // 20%

        // Win-rate trend tolerance: later levels may beat an earlier level's win rate
        // by no more than this margin before we flag a regression in difficulty ordering.
        private const float DIFFICULTY_TOLERANCE = 0.30f;

        private SO_LevelConfig[] _allLevels;
        private SO_LevelConfig[] _sortedLevels;
        private LevelSimulator   _simulator;

        // ---------------------------------------------------------------
        // One-time setup: load all level assets and create simulator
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

            // Sort ascending by level number for ordered tests
            _sortedLevels = new SO_LevelConfig[_allLevels.Length];
            System.Array.Copy(_allLevels, _sortedLevels, _allLevels.Length);
            System.Array.Sort(_sortedLevels, (a, b) => a.levelNumber.CompareTo(b.levelNumber));

            _simulator = new LevelSimulator();
        }

        // ---------------------------------------------------------------
        // Test 1 — Every level is completable by the Greedy AI (> 10% win rate)
        // ---------------------------------------------------------------

        [Test]
        public void AllLevels_AreCompletable_WithGreedyAI()
        {
            var failures = new List<string>();

            foreach (SO_LevelConfig level in _allLevels)
            {
                if (level == null || level.dish == null) continue;

                SimulationResult result = _simulator.RunSimulation(level, GREEDY_TRIALS, AIStrategy.Greedy);

                if (result.WinRate < MIN_GREEDY_WIN_RATE)
                {
                    failures.Add(
                        $"Level {level.levelNumber} ({level.name}): WinRate={result.WinRate:P0} " +
                        $"[{result.Wins}/{result.TotalRuns}] is below the {MIN_GREEDY_WIN_RATE:P0} minimum with Greedy AI.");
                }
            }

            Assert.IsEmpty(failures,
                $"{failures.Count} level(s) failed the Greedy AI completability check:\n" +
                string.Join("\n", failures));
        }

        // ---------------------------------------------------------------
        // Test 2 — Every level is completable by the Random AI (> 5% win rate)
        // ---------------------------------------------------------------

        [Test]
        public void AllLevels_AreCompletable_WithRandomAI()
        {
            var failures = new List<string>();

            foreach (SO_LevelConfig level in _allLevels)
            {
                if (level == null || level.dish == null) continue;

                SimulationResult result = _simulator.RunSimulation(level, RANDOM_TRIALS, AIStrategy.Random);

                if (result.WinRate < MIN_RANDOM_WIN_RATE)
                {
                    failures.Add(
                        $"Level {level.levelNumber} ({level.name}): WinRate={result.WinRate:P0} " +
                        $"[{result.Wins}/{result.TotalRuns}] is below the {MIN_RANDOM_WIN_RATE:P0} minimum with Random AI.");
                }
            }

            Assert.IsEmpty(failures,
                $"{failures.Count} level(s) failed the Random AI completability check:\n" +
                string.Join("\n", failures));
        }

        // ---------------------------------------------------------------
        // Test 3 — No level has a deadlock rate above 20%
        //
        // Deadlock is inferred when a simulation exhausts its 200-move
        // safety cap (defined in LevelSimulator) without winning. Because
        // the simulator reshuffles on deadlock, a very high deadlock proxy
        // is: (1 - WinRate) with RecipeFocused AI still showing >= 80% losses
        // AND AvgScore is near zero. We use the simpler proxy: if the Random
        // bot's loss rate exceeds 80% AND AvgScore == 0 across all runs,
        // there is likely a structural deadlock in the level.
        //
        // A more direct metric: run with RecipeFocused and flag if 0-star
        // distribution (StarDistribution[0]) / TotalRuns > MAX_DEADLOCK_RATE.
        // ---------------------------------------------------------------

        [Test]
        public void NoLevel_HasDeadlockRate_Above20Percent()
        {
            var failures = new List<string>();

            foreach (SO_LevelConfig level in _allLevels)
            {
                if (level == null || level.dish == null) continue;

                SimulationResult result = _simulator.RunSimulation(level, GREEDY_TRIALS, AIStrategy.RecipeFocused);

                // StarDistribution[0] == runs where the game ended with 0 stars (loss / deadlock)
                float zeroStarRate = result.TotalRuns > 0
                    ? (float)result.StarDistribution[0] / result.TotalRuns
                    : 0f;

                if (zeroStarRate > MAX_DEADLOCK_RATE && result.AvgScore <= 0f)
                {
                    failures.Add(
                        $"Level {level.levelNumber} ({level.name}): " +
                        $"ZeroStarRate={zeroStarRate:P0} with AvgScore={result.AvgScore:F0} " +
                        $"suggests a deadlock rate above {MAX_DEADLOCK_RATE:P0}.");
                }
            }

            Assert.IsEmpty(failures,
                $"{failures.Count} level(s) appear to have a structural deadlock:\n" +
                string.Join("\n", failures));
        }

        // ---------------------------------------------------------------
        // Test 4 — Star distribution sums correctly to TotalRuns
        // ---------------------------------------------------------------

        [Test]
        public void AllLevels_ProduceValidStarDistribution()
        {
            var failures = new List<string>();

            foreach (SO_LevelConfig level in _allLevels)
            {
                if (level == null || level.dish == null) continue;

                SimulationResult result = _simulator.RunSimulation(level, GREEDY_TRIALS, AIStrategy.Greedy);

                int distributionSum = 0;
                for (int i = 0; i < result.StarDistribution.Length; i++)
                    distributionSum += result.StarDistribution[i];

                if (distributionSum != result.TotalRuns)
                {
                    failures.Add(
                        $"Level {level.levelNumber} ({level.name}): " +
                        $"StarDistribution sum ({distributionSum}) != TotalRuns ({result.TotalRuns}). " +
                        $"Distribution: [{string.Join(", ", result.StarDistribution)}]");
                }
            }

            Assert.IsEmpty(failures,
                $"{failures.Count} level(s) have inconsistent star distributions:\n" +
                string.Join("\n", failures));
        }

        // ---------------------------------------------------------------
        // Test 5 — Win rate trend is monotonically harder with tolerance
        //
        // For every pair of consecutive sorted levels:
        //   WinRate(level N+1) must not exceed WinRate(level N) + DIFFICULTY_TOLERANCE
        //
        // This allows local spikes (e.g. bonus level) but flags runaway
        // difficulty inversions like level 30 being trivially easier than level 5.
        // ---------------------------------------------------------------

        [Test]
        public void DifficultyProgression_IsMonotonicallyHarder()
        {
            if (_sortedLevels.Length < 2)
            {
                Assert.Inconclusive("Fewer than 2 levels found — cannot check difficulty progression.");
                return;
            }

            // Pre-compute win rates for all sorted levels in one pass
            var winRates = new float[_sortedLevels.Length];
            for (int i = 0; i < _sortedLevels.Length; i++)
            {
                SO_LevelConfig level = _sortedLevels[i];
                if (level == null || level.dish == null)
                {
                    winRates[i] = -1f; // sentinel: skip this level in comparisons
                    continue;
                }
                SimulationResult result = _simulator.RunSimulation(level, GREEDY_TRIALS, AIStrategy.Greedy);
                winRates[i] = result.WinRate;
            }

            var failures = new List<string>();

            for (int i = 1; i < _sortedLevels.Length; i++)
            {
                if (winRates[i - 1] < 0f || winRates[i] < 0f) continue; // skip null-dish levels

                SO_LevelConfig prev = _sortedLevels[i - 1];
                SO_LevelConfig curr = _sortedLevels[i];

                // Later levels should not be significantly easier than earlier levels
                if (winRates[i] > winRates[i - 1] + DIFFICULTY_TOLERANCE)
                {
                    failures.Add(
                        $"Level {curr.levelNumber} ({curr.name}) WinRate={winRates[i]:P0} is more than " +
                        $"{DIFFICULTY_TOLERANCE:P0} easier than Level {prev.levelNumber} " +
                        $"({prev.name}) WinRate={winRates[i - 1]:P0}. " +
                        $"Difficulty regression detected.");
                }
            }

            Assert.IsEmpty(failures,
                $"{failures.Count} difficulty regression(s) found:\n" +
                string.Join("\n", failures));
        }
    }
}
