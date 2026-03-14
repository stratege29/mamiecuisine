using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Kankankan legendary effect: locks fire at max and triples dish production for 20 seconds.
    /// Timed effect (Duration=20s).
    ///
    /// While active:
    /// - Fire gauge decay is paused (PauseFire), keeping the current heat zone locked.
    /// - DishMultiplier is set to 3, so every recipe match produces 3 dishes.
    ///
    /// When the timer expires or stage ends:
    /// - Fire gauge decay resumes (ResumeFire).
    /// - DishMultiplier is reset to 1.
    /// </summary>
    public class KankankanEffect : ILegendaryEffect
    {
        private float _timer;
        private bool _isActive;
        private FireGaugeManager _fireGauge;
        private DishProductionTracker _dishTracker;

        public LegendaryIngredientType LegendaryType => LegendaryIngredientType.Kankankan;
        public string DisplayName => PowerUpTypeHelper.GetDisplayName(LegendaryIngredientType.Kankankan);
        public float Duration => GameConstants.KANKANKAN_DURATION;
        public bool IsActive => _isActive;

        /// <summary>
        /// Pauses fire decay and sets dish multiplier to KANKANKAN_DISH_MULTIPLIER (3).
        /// Starts the 20-second countdown timer.
        /// </summary>
        public void Activate(PowerUpContext context)
        {
            if (context.FireGauge == null)
            {
                Debug.LogWarning("[KankankanEffect] FireGaugeManager is null, cannot activate.");
                return;
            }

            _fireGauge = context.FireGauge;
            _dishTracker = context.DishTracker;
            _timer = GameConstants.KANKANKAN_DURATION;
            _isActive = true;

            // Pause fire decay to lock the current zone
            _fireGauge.PauseFire();

            // Set dish production multiplier (stacking-safe)
            if (_dishTracker != null)
            {
                _dishTracker.AddMultiplier("kankankan", GameConstants.KANKANKAN_DISH_MULTIPLIER);
            }

            GameEvents.Publish(new GameEvents.LegendaryActivatedEvent
            {
                LegendaryType = "Kankankan",
                Duration = GameConstants.KANKANKAN_DURATION
            });

            Debug.Log($"[KankankanEffect] Activated: fire paused, dishes x{GameConstants.KANKANKAN_DISH_MULTIPLIER} for {GameConstants.KANKANKAN_DURATION}s");
        }

        /// <summary>
        /// Decrements the timer. When it reaches 0, deactivates the effect.
        /// </summary>
        public void Update(float deltaTime)
        {
            if (!_isActive) return;

            _timer -= deltaTime;

            if (_timer <= 0f)
            {
                Deactivate();
            }
        }

        /// <summary>
        /// Resumes fire decay and resets dish multiplier to 1.
        /// </summary>
        public void Deactivate()
        {
            if (!_isActive) return;

            _isActive = false;

            // Resume fire decay
            if (_fireGauge != null)
            {
                _fireGauge.ResumeFire();
            }

            // Remove dish multiplier (stacking-safe)
            if (_dishTracker != null)
            {
                _dishTracker.RemoveMultiplier("kankankan");
            }

            Debug.Log("[KankankanEffect] Deactivated: fire resumed, kankankan multiplier removed");
        }
    }
}
