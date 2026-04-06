using System;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEngine.Profiling;
using MamieCuisine.Data;
using MamieCuisine.Editor;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// Task 18.5.3 - Memory profile tests for the LevelSimulator.
    /// Verifies that repeated simulations do not produce unbounded GC allocations
    /// and that SimulationResult's running-average arithmetic stays correct.
    ///
    /// Run via: Window > General > Test Runner > EditMode.
    /// Note: GC allocation measurements have a ~1 KB tolerance to account for
    ///       NUnit and Unity internal bookkeeping that runs during test execution.
    /// </summary>
    [TestFixture]
    public class Sprint18_MemoryProfileTests
    {
        private const int SIMULATION_RUNS = 100;

        // Per-run allocation budget in bytes.
        // The simulator uses a pre-allocated GridState and List<float>.
        // We allow 512 bytes/run for incidental boxing/closures (generous).
        private const long MAX_BYTES_PER_RUN = 512L;

        // Warm-up run count: these runs prime JIT and caches so we don't
        // measure first-call overhead.
        private const int WARMUP_RUNS = 5;

        private SO_LevelConfig _testLevel;
        private LevelSimulator _simulator;

        // ---------------------------------------------------------------
        // Setup: load the first available level config for testing
        // ---------------------------------------------------------------

        [OneTimeSetUp]
        public void LoadTestAsset()
        {
            string[] guids = AssetDatabase.FindAssets("t:SO_LevelConfig");
            if (guids.Length == 0)
            {
                Assert.Inconclusive("No SO_LevelConfig assets found on disk. " +
                                    "Run LevelDataBatchCreator first.");
                return;
            }

            // Prefer level 1 as it is the simplest and most deterministic
            _testLevel = null;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var candidate = AssetDatabase.LoadAssetAtPath<SO_LevelConfig>(path);
                if (candidate != null && candidate.dish != null)
                {
                    if (_testLevel == null || candidate.levelNumber < _testLevel.levelNumber)
                        _testLevel = candidate;
                }
            }

            if (_testLevel == null)
            {
                Assert.Inconclusive("No SO_LevelConfig with a valid dish found. " +
                                    "Assign SO_DishData to at least one level.");
                return;
            }

            _simulator = new LevelSimulator();

            // Warm up to eliminate JIT allocation noise from measurements
            for (int i = 0; i < WARMUP_RUNS; i++)
                _simulator.RunSimulation(_testLevel, 1, AIStrategy.Greedy);
        }

        // ---------------------------------------------------------------
        // Test 1 — 100 simulation runs do not leak memory unboundedly.
        //
        // Strategy: measure GC-allocated bytes before and after 100 runs.
        // The delta divided by run count must stay below MAX_BYTES_PER_RUN.
        // This catches accidental per-run allocations such as new List<T>
        // or string concatenation inside the hot path.
        // ---------------------------------------------------------------

        [Test]
        public void LevelSimulator_100Runs_DoesNotLeakMemory()
        {
            if (_testLevel == null || _simulator == null)
            {
                Assert.Inconclusive("No valid test level available for memory profiling.");
                return;
            }

            // Force a GC collection before measuring to establish a clean baseline
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            long allocatedBefore = Profiler.GetTotalAllocatedMemoryLong();

            // Run the actual measured block
            for (int i = 0; i < SIMULATION_RUNS; i++)
                _simulator.RunSimulation(_testLevel, 1, AIStrategy.Greedy);

            long allocatedAfter = Profiler.GetTotalAllocatedMemoryLong();
            long totalAllocated = allocatedAfter - allocatedBefore;
            long perRunAlloc   = totalAllocated / SIMULATION_RUNS;

            Assert.LessOrEqual(perRunAlloc, MAX_BYTES_PER_RUN,
                $"LevelSimulator is allocating ~{perRunAlloc} bytes/run " +
                $"(total: {totalAllocated} bytes over {SIMULATION_RUNS} runs). " +
                $"Maximum allowed: {MAX_BYTES_PER_RUN} bytes/run. " +
                $"Check for per-frame List<T>/string allocations inside SimulateSingleRun or ProcessMatches.");
        }

        // ---------------------------------------------------------------
        // Test 2 — SimulationResult.RecordRun maintains correct running averages.
        //
        // Validates the Welford-style incremental mean formula:
        //   AvgScore = (AvgScore * (n-1) + newScore) / n
        //
        // Tests exact values after a deterministic sequence of RecordRun calls
        // so regressions in the formula are caught immediately.
        // ---------------------------------------------------------------

        [Test]
        public void SimulationResult_RecordRun_StaysConsistent()
        {
            var result = new SimulationResult();

            // --- Run 1: won, score=100, avgFire=60, stars=2 ---
            result.RecordRun(won: true, score: 100, avgFire: 60f, stars: 2);

            Assert.AreEqual(1, result.TotalRuns,
                "TotalRuns should be 1 after first RecordRun.");
            Assert.AreEqual(1, result.Wins,
                "Wins should be 1 after a winning run.");
            Assert.AreEqual(1f, result.WinRate, 0.001f,
                "WinRate should be 1.0 (100%) after 1 win in 1 run.");
            Assert.AreEqual(100f, result.AvgScore, 0.1f,
                "AvgScore should be 100 after one run with score=100.");
            Assert.AreEqual(60f, result.AvgFireValue, 0.1f,
                "AvgFireValue should be 60.0 after one run with avgFire=60.");
            Assert.AreEqual(100, result.MinScore,
                "MinScore should be 100 after one run.");
            Assert.AreEqual(100, result.MaxScore,
                "MaxScore should be 100 after one run.");
            Assert.AreEqual(1, result.StarDistribution[2],
                "StarDistribution[2] should be 1 after one 2-star run.");

            // --- Run 2: lost, score=50, avgFire=30, stars=0 ---
            result.RecordRun(won: false, score: 50, avgFire: 30f, stars: 0);

            Assert.AreEqual(2, result.TotalRuns,
                "TotalRuns should be 2 after two RecordRun calls.");
            Assert.AreEqual(1, result.Wins,
                "Wins should still be 1 (run 2 was a loss).");
            Assert.AreEqual(0.5f, result.WinRate, 0.001f,
                "WinRate should be 0.5 (50%) after 1 win in 2 runs.");
            Assert.AreEqual(75f, result.AvgScore, 0.1f,
                "AvgScore should be (100+50)/2 = 75.0 after two runs.");
            Assert.AreEqual(45f, result.AvgFireValue, 0.1f,
                "AvgFireValue should be (60+30)/2 = 45.0 after two runs.");
            Assert.AreEqual(50, result.MinScore,
                "MinScore should update to 50 after a run with score=50.");
            Assert.AreEqual(100, result.MaxScore,
                "MaxScore should remain 100 (run 2 score was lower).");
            Assert.AreEqual(1, result.StarDistribution[0],
                "StarDistribution[0] should be 1 after one 0-star (loss) run.");

            // --- Run 3: won, score=200, avgFire=80, stars=3 ---
            result.RecordRun(won: true, score: 200, avgFire: 80f, stars: 3);

            Assert.AreEqual(3, result.TotalRuns,
                "TotalRuns should be 3 after three RecordRun calls.");
            Assert.AreEqual(2, result.Wins,
                "Wins should be 2 after two winning runs.");

            float expectedWinRate = 2f / 3f;
            Assert.AreEqual(expectedWinRate, result.WinRate, 0.001f,
                $"WinRate should be {expectedWinRate:F3} after 2 wins in 3 runs.");

            float expectedAvgScore = (100f + 50f + 200f) / 3f;
            Assert.AreEqual(expectedAvgScore, result.AvgScore, 0.1f,
                $"AvgScore should be {expectedAvgScore:F1} after scores [100, 50, 200].");

            float expectedAvgFire = (60f + 30f + 80f) / 3f;
            Assert.AreEqual(expectedAvgFire, result.AvgFireValue, 0.1f,
                $"AvgFireValue should be {expectedAvgFire:F1} after fire values [60, 30, 80].");

            Assert.AreEqual(50,  result.MinScore, "MinScore should be 50 (lowest score seen).");
            Assert.AreEqual(200, result.MaxScore, "MaxScore should be 200 (highest score seen).");

            Assert.AreEqual(1, result.StarDistribution[3],
                "StarDistribution[3] should be 1 after one 3-star run.");

            // --- Verify full star distribution sums to TotalRuns ---
            int distributionSum = 0;
            for (int i = 0; i < result.StarDistribution.Length; i++)
                distributionSum += result.StarDistribution[i];

            Assert.AreEqual(result.TotalRuns, distributionSum,
                $"StarDistribution total ({distributionSum}) must equal TotalRuns ({result.TotalRuns}). " +
                $"Distribution: [{string.Join(", ", result.StarDistribution)}]");
        }

        // ---------------------------------------------------------------
        // Test 3 — AvgScore remains accurate after many runs (floating-point drift)
        //
        // Runs 50 identical simulations and checks that the running average
        // converges to the hand-computed exact mean, within float precision.
        // This guards against accumulated rounding error in the Welford formula.
        // ---------------------------------------------------------------

        [Test]
        public void SimulationResult_AvgScore_ConvergesCorrectly_AfterManyRuns()
        {
            var result      = new SimulationResult();
            const int RUNS  = 50;
            const int SCORE = 150;
            const float FIRE = 55f;

            for (int i = 0; i < RUNS; i++)
                result.RecordRun(won: true, score: SCORE, avgFire: FIRE, stars: 2);

            Assert.AreEqual(RUNS,   result.TotalRuns,
                $"TotalRuns must be {RUNS} after {RUNS} RecordRun calls.");
            Assert.AreEqual(RUNS,   result.Wins,
                $"Wins must be {RUNS} (all runs won).");
            Assert.AreEqual(1f,     result.WinRate, 0.001f,
                "WinRate must be 1.0 when all runs are wins.");
            Assert.AreEqual(SCORE,  result.AvgScore, 0.5f,
                $"AvgScore must converge to {SCORE} when all runs have the same score. " +
                $"Actual: {result.AvgScore:F3}. Floating-point drift may indicate a formula bug.");
            Assert.AreEqual(FIRE,   result.AvgFireValue, 0.5f,
                $"AvgFireValue must converge to {FIRE} when all runs have the same avgFire. " +
                $"Actual: {result.AvgFireValue:F3}.");
            Assert.AreEqual(SCORE,  result.MinScore,
                "MinScore must equal SCORE when all scores are identical.");
            Assert.AreEqual(SCORE,  result.MaxScore,
                "MaxScore must equal SCORE when all scores are identical.");
            Assert.AreEqual(RUNS,   result.StarDistribution[2],
                $"StarDistribution[2] must be {RUNS} when all runs give 2 stars.");
        }
    }
}
