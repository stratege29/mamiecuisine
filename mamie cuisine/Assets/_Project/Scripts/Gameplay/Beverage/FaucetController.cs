using UnityEngine;
using MamieCuisine.Core;

namespace MamieCuisine.Gameplay.Beverage
{
    public class FaucetController
    {
        private readonly float _baseSpeed;
        private readonly float _acceleration;
        private readonly float _maxSpeed;
        private float _freezeTimer;

        public bool IsFrozen => _freezeTimer > 0f;

        public FaucetController(float baseSpeed, float acceleration, float maxSpeed)
        {
            _baseSpeed = baseSpeed;
            _acceleration = acceleration;
            _maxSpeed = maxSpeed;
            _freezeTimer = 0f;
        }

        public float GetCurrentSpeed(float elapsedTime)
        {
            if (IsFrozen) return 0f;
            float speed = _baseSpeed + elapsedTime * _acceleration;
            return Mathf.Min(speed, _maxSpeed);
        }

        public void Freeze(float duration)
        {
            _freezeTimer = Mathf.Max(_freezeTimer, duration);
            GameEvents.Publish(new GameEvents.FaucetFrozenEvent
            {
                IsFrozen = true,
                Duration = duration
            });
        }

        public void Update(float deltaTime, float elapsedTime, LiquidLevelManager liquidLevel)
        {
            if (IsFrozen)
            {
                _freezeTimer -= deltaTime;
                if (_freezeTimer <= 0f)
                {
                    _freezeTimer = 0f;
                    GameEvents.Publish(new GameEvents.FaucetFrozenEvent
                    {
                        IsFrozen = false,
                        Duration = 0f
                    });
                }
                return;
            }

            float speed = GetCurrentSpeed(elapsedTime);
            liquidLevel.RaiseLevel(speed * deltaTime);
        }
    }
}
