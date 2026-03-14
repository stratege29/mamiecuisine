using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Tracks the number of dishes produced during the kitchen phase.
    /// Each recipe match (3 different recipe ingredients aligned) produces one dish.
    /// The kitchen stage ends successfully when CurrentCount reaches TargetCount.
    ///
    /// Publishes GameEvents.DishProducedEvent for UI updates and scoring.
    /// </summary>
    public class DishProductionTracker
    {
        private readonly string _dishName;
        private readonly int _targetCount;
        private int _currentCount;

        /// <summary>Name of the dish being produced (e.g. "Garba").</summary>
        public string DishName => _dishName;

        /// <summary>Number of dishes required to complete the kitchen stage.</summary>
        public int TargetCount => _targetCount;

        /// <summary>Number of dishes produced so far.</summary>
        public int CurrentCount => _currentCount;

        /// <summary>True when the target dish count has been reached.</summary>
        public bool IsComplete => _currentCount >= _targetCount;

        /// <summary>
        /// Dish production multiplier. When greater than 1, each ProduceDish call
        /// produces multiple dishes. Computed from all active multiplier sources.
        /// Use AddMultiplier/RemoveMultiplier for stacking support.
        /// </summary>
        public int DishMultiplier { get; private set; } = 1;

        private readonly Dictionary<string, float> _activeMultipliers = new();

        public void AddMultiplier(string source, float value)
        {
            _activeMultipliers[source] = value;
            RecalculateMultiplier();
        }

        public void RemoveMultiplier(string source)
        {
            _activeMultipliers.Remove(source);
            RecalculateMultiplier();
        }

        private void RecalculateMultiplier()
        {
            float total = 1f;
            foreach (var mult in _activeMultipliers.Values)
                total *= mult;
            DishMultiplier = Mathf.Max(1, Mathf.RoundToInt(total));
        }

        /// <summary>
        /// Fired each time a dish is produced.
        /// Parameters: (currentCount, targetCount)
        /// </summary>
        public System.Action<int, int> OnDishProduced;

        /// <summary>
        /// Fired when the target dish count is reached (kitchen success).
        /// </summary>
        public System.Action OnTargetReached;

        /// <summary>
        /// Creates a new DishProductionTracker.
        /// </summary>
        /// <param name="dishName">Name of the dish (e.g. "Garba").</param>
        /// <param name="targetCount">Number of dishes to produce to complete the stage.</param>
        public DishProductionTracker(string dishName, int targetCount)
        {
            _dishName = dishName;
            _targetCount = Mathf.Max(1, targetCount);
            _currentCount = 0;

            Debug.Log($"[DishProductionTracker] Tracking: {_dishName}, target: {_targetCount}");
        }

        /// <summary>
        /// Records the production of dishes. Produces DishMultiplier dishes per call.
        /// Increments the counter, fires local events, and publishes the global DishProducedEvent
        /// for each dish produced.
        /// </summary>
        /// <param name="fromCascade">True if the dish was produced by a cascade (not player input).</param>
        public void ProduceDish(bool fromCascade)
        {
            if (IsComplete)
            {
                Debug.Log("[DishProductionTracker] Target already reached, ignoring extra dish.");
                return;
            }

            int dishesToProduce = Mathf.Max(1, DishMultiplier);

            for (int i = 0; i < dishesToProduce; i++)
            {
                if (IsComplete) break;

                _currentCount++;

                Debug.Log($"[DishProductionTracker] Dish produced! {_currentCount}/{_targetCount}" +
                          (fromCascade ? " (cascade)" : "") +
                          (dishesToProduce > 1 ? $" (multiplier {i + 1}/{dishesToProduce})" : ""));

                // Fire local event
                OnDishProduced?.Invoke(_currentCount, _targetCount);

                // Publish global event for UI, audio, scoring, etc.
                GameEvents.Publish(new GameEvents.DishProducedEvent
                {
                    DishName = _dishName,
                    TotalProduced = _currentCount,
                    TargetCount = _targetCount,
                    FromCascade = fromCascade
                });

                // Check if target reached
                if (IsComplete)
                {
                    Debug.Log($"[DishProductionTracker] Target reached! {_dishName} complete.");
                    OnTargetReached?.Invoke();
                    break;
                }
            }
        }
    }
}
