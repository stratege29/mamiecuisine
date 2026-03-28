using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Tracks per-stage metrics for star calculation (Sprint 10).
    ///
    /// Star criteria:
    ///   1 star: Stage objective achieved (dishes produced / market completed)
    ///   2 stars: 1 star + average fire zone >= Good (50+)
    ///   3 stars: 2 stars + average fire zone >= Hot (66+) + at least 2 cascade x3+ chains
    ///
    /// Level stars = minimum across all stages (weakest link rule).
    ///
    /// Tracks:
    ///   - Weighted average fire gauge value over time
    ///   - Number of cascade chains with depth >= 3
    ///   - Stage completion status
    /// </summary>
    public class StageStarTracker
    {
        private readonly string _stageType;
        private float _fireValueAccumulator;
        private float _fireTimeAccumulator;
        private int _cascadeX3Count;
        private bool _objectiveAchieved;
        private int _stageScore;

        /// <summary>Stage type identifier ("Market", "Kitchen", "MamieChallenge").</summary>
        public string StageType => _stageType;

        /// <summary>Time-weighted average fire gauge value (0-100).</summary>
        public float AverageFireValue => _fireTimeAccumulator > 0f
            ? _fireValueAccumulator / _fireTimeAccumulator
            : 0f;

        /// <summary>Number of cascade chains with depth >= 3.</summary>
        public int CascadeX3Count => _cascadeX3Count;

        /// <summary>Whether the stage objective was achieved.</summary>
        public bool ObjectiveAchieved => _objectiveAchieved;

        /// <summary>Total score for this stage.</summary>
        public int StageScore
        {
            get => _stageScore;
            set => _stageScore = value;
        }

        public StageStarTracker(string stageType)
        {
            _stageType = stageType;
            _fireValueAccumulator = 0f;
            _fireTimeAccumulator = 0f;
            _cascadeX3Count = 0;
            _objectiveAchieved = false;
            _stageScore = 0;
        }

        /// <summary>
        /// Records a fire gauge sample for weighted average calculation.
        /// Call this every frame with the current fire value and deltaTime.
        /// </summary>
        /// <param name="fireValue">Current fire gauge value (0-100).</param>
        /// <param name="deltaTime">Time elapsed since last sample.</param>
        public void RecordFireSample(float fireValue, float deltaTime)
        {
            _fireValueAccumulator += fireValue * deltaTime;
            _fireTimeAccumulator += deltaTime;
        }

        /// <summary>
        /// Records a cascade chain completion. Increments cascade x3+ count
        /// if the depth meets the threshold.
        /// </summary>
        /// <param name="cascadeDepth">Depth of the cascade chain.</param>
        public void RecordCascade(int cascadeDepth)
        {
            if (cascadeDepth >= 3)
            {
                _cascadeX3Count++;
            }
        }

        /// <summary>
        /// Marks the stage objective as achieved (dishes produced, market completed, etc.).
        /// </summary>
        public void MarkObjectiveAchieved()
        {
            _objectiveAchieved = true;
        }

        /// <summary>
        /// Calculates the star rating for this stage based on tracked metrics.
        ///   1 star: objective achieved
        ///   2 stars: + average fire >= Good zone (50+)
        ///   3 stars: + average fire >= Hot zone (66+) + 2+ cascade x3 chains
        /// </summary>
        /// <returns>Star rating (0-3).</returns>
        public int CalculateStars()
        {
            if (!_objectiveAchieved) return 0;

            float avgFire = AverageFireValue;

            // 3 stars: Hot average + enough cascades
            if (avgFire >= GameConstants.STAR_3_MIN_FIRE_AVERAGE
                && _cascadeX3Count >= GameConstants.STAR_3_MIN_CASCADE_X3)
            {
                return 3;
            }

            // 2 stars: Good average
            if (avgFire >= GameConstants.STAR_2_MIN_FIRE_AVERAGE)
            {
                return 2;
            }

            // 1 star: objective met
            return 1;
        }

        /// <summary>
        /// Calculates stars and publishes a StageStarsCalculatedEvent.
        /// </summary>
        /// <returns>Star rating (0-3).</returns>
        public int FinalizeAndPublish()
        {
            int stars = CalculateStars();

            GameEvents.Publish(new GameEvents.StageStarsCalculatedEvent
            {
                StageType = _stageType,
                Stars = stars,
                Score = _stageScore,
                AverageFireValue = AverageFireValue,
                CascadeX3Count = _cascadeX3Count
            });

            Debug.Log($"[StageStarTracker] {_stageType}: {stars} stars " +
                      $"(avgFire={AverageFireValue:F1}, cascadeX3={_cascadeX3Count}, " +
                      $"score={_stageScore}, objective={_objectiveAchieved})");

            return stars;
        }
    }
}
