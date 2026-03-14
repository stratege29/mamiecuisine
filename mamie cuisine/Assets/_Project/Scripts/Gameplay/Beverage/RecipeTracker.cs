using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;

namespace MamieCuisine.Gameplay.Beverage
{
    public class RecipeTracker
    {
        private readonly Dictionary<TileType, int> _currentCounts = new();
        private readonly Dictionary<TileType, int> _targetCounts = new();
        private int _totalTarget;

        public bool IsRecipeComplete { get; private set; }

        public void Initialize(SO_BeverageData.BeverageIngredient[] ingredients)
        {
            _currentCounts.Clear();
            _targetCounts.Clear();
            _totalTarget = 0;
            IsRecipeComplete = false;

            foreach (var ingredient in ingredients)
            {
                var type = (TileType)ingredient.tileType;
                _currentCounts[type] = 0;
                _targetCounts[type] = ingredient.targetCount;
                _totalTarget += ingredient.targetCount;
            }
        }

        public void OnIngredientMatched(TileType type, int count)
        {
            if (!_targetCounts.ContainsKey(type)) return;

            int current = _currentCounts[type];
            int target = _targetCounts[type];
            _currentCounts[type] = Mathf.Min(current + count, target);

            GameEvents.Publish(new GameEvents.RecipeProgressEvent
            {
                IngredientName = TileTypeHelper.ToDisplayName(type),
                CurrentCount = _currentCounts[type],
                TargetCount = target,
                OverallProgress = GetOverallProgress()
            });

            CheckCompletion();
        }

        public float GetProgress(TileType type)
        {
            if (!_targetCounts.ContainsKey(type)) return 0f;
            return (float)_currentCounts[type] / _targetCounts[type];
        }

        public float GetOverallProgress()
        {
            if (_totalTarget == 0) return 1f;
            int totalCurrent = 0;
            foreach (var kvp in _currentCounts)
                totalCurrent += kvp.Value;
            return (float)totalCurrent / _totalTarget;
        }

        public int GetCurrentCount(TileType type)
        {
            return _currentCounts.TryGetValue(type, out int count) ? count : 0;
        }

        public int GetTargetCount(TileType type)
        {
            return _targetCounts.TryGetValue(type, out int target) ? target : 0;
        }

        private void CheckCompletion()
        {
            foreach (var kvp in _targetCounts)
            {
                if (_currentCounts[kvp.Key] < kvp.Value) return;
            }
            IsRecipeComplete = true;
        }
    }
}
