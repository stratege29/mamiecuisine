using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Core;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Aggregates scores across all stages of a level (Sprint 10).
    ///
    /// Level score = sum of all stage scores.
    /// Level stars = minimum stars across all stages (weakest link rule).
    ///
    /// Tracks per-stage results and provides final level result.
    /// </summary>
    public class LevelScoreManager
    {
        /// <summary>
        /// Result of a single stage.
        /// </summary>
        public struct StageResult
        {
            public string StageType;
            public int Score;
            public int Stars;
            public float AverageFireValue;
            public int CascadeX3Count;
        }

        private readonly List<StageResult> _stageResults = new List<StageResult>();

        /// <summary>Total score across all stages.</summary>
        public int TotalScore
        {
            get
            {
                int total = 0;
                for (int i = 0; i < _stageResults.Count; i++)
                    total += _stageResults[i].Score;
                return total;
            }
        }

        /// <summary>Level stars = minimum stars across all stages.</summary>
        public int LevelStars
        {
            get
            {
                if (_stageResults.Count == 0) return 0;

                int minStars = int.MaxValue;
                for (int i = 0; i < _stageResults.Count; i++)
                {
                    if (_stageResults[i].Stars < minStars)
                        minStars = _stageResults[i].Stars;
                }
                return minStars == int.MaxValue ? 0 : minStars;
            }
        }

        /// <summary>Number of stages recorded.</summary>
        public int StageCount => _stageResults.Count;

        /// <summary>
        /// Removes every recorded result for the given stage type. Called when a
        /// stage is REPLAYED (kitchen retry): keeping the failed attempt made
        /// LevelStars (minimum rule) permanently 0 and TotalScore the sum of
        /// both attempts — a victorious retry paid zero cauris forever.
        /// </summary>
        public void RemoveStageResult(string stageType)
        {
            for (int i = _stageResults.Count - 1; i >= 0; i--)
            {
                if (_stageResults[i].StageType == stageType)
                    _stageResults.RemoveAt(i);
            }
        }

        /// <summary>All recorded stage results.</summary>
        public IReadOnlyList<StageResult> StageResults => _stageResults;

        /// <summary>
        /// Records the result of a completed stage.
        /// </summary>
        public void RecordStageResult(string stageType, int score, int stars,
            float avgFireValue = 0f, int cascadeX3Count = 0)
        {
            _stageResults.Add(new StageResult
            {
                StageType = stageType,
                Score = score,
                Stars = stars,
                AverageFireValue = avgFireValue,
                CascadeX3Count = cascadeX3Count
            });

            Debug.Log($"[LevelScoreManager] Recorded {stageType}: score={score}, stars={stars}. " +
                      $"Running total: {TotalScore}, level stars: {LevelStars}");
        }

        /// <summary>
        /// Records a stage result from a StageStarTracker.
        /// </summary>
        public void RecordFromTracker(StageStarTracker tracker)
        {
            int stars = tracker.FinalizeAndPublish();
            RecordStageResult(
                tracker.StageType,
                tracker.StageScore,
                stars,
                tracker.AverageFireValue,
                tracker.CascadeX3Count
            );
        }

        /// <summary>
        /// Resets all stage results for a new level attempt.
        /// </summary>
        public void Reset()
        {
            _stageResults.Clear();
        }
    }
}
