using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay.Beverage
{
    public class LiquidLevelManager : IGamePressure
    {
        private float _currentLevel;
        private readonly int _totalRows;

        public float CurrentLevel => _currentLevel;
        public int TotalRows => _totalRows;
        public bool IsOverflowing => _currentLevel >= 1.0f;
        public int SubmergedRowCount => Mathf.FloorToInt(_currentLevel * _totalRows);

        // IGamePressure implementation
        public float NormalizedLevel => Mathf.Clamp01(_currentLevel);
        public bool IsGameOver => IsOverflowing;

        public LiquidLevelManager(int totalRows)
        {
            _totalRows = totalRows;
            _currentLevel = 0f;
        }

        public void RaiseLevel(float amount)
        {
            _currentLevel = Mathf.Clamp(_currentLevel + amount, 0f, 1f);
            PublishLevelChanged();
        }

        public void LowerLevel(float amount)
        {
            _currentLevel = Mathf.Max(0f, _currentLevel - amount);
            PublishLevelChanged();
        }

        // IGamePressure: matches lower liquid level
        public void OnMatchOccurred(int matchCount, int cascadeDepth)
        {
            LowerLevel(GameConstants.BEVERAGE_LIQUID_DROP_PER_MATCH);
        }

        // IGamePressure: time-based updates handled by FaucetController externally
        public void Tick(float deltaTime)
        {
            // Faucet raises level — handled by FaucetController.Update()
        }

        private void PublishLevelChanged()
        {
            GameEvents.Publish(new GameEvents.LiquidLevelChangedEvent
            {
                CurrentLevel = _currentLevel,
                SubmergedRows = SubmergedRowCount,
                TotalRows = _totalRows
            });
        }
    }
}
