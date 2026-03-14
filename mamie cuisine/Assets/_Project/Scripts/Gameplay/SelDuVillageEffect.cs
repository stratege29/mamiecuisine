using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Sel du Village legendary effect: doubles dish production for 15 seconds.
    /// Timed effect (Duration=15s).
    ///
    /// While active:
    /// - DishMultiplier is set to 2, so every recipe match produces 2 dishes.
    ///
    /// When the timer expires or stage ends:
    /// - DishMultiplier is reset to 1.
    ///
    /// Note: Sel du Village does NOT affect the fire gauge, unlike Kankankan.
    /// If Kankankan is also active, DishMultiplier will be overwritten by whichever
    /// deactivates last (both reset to 1 on deactivate).
    /// </summary>
    public class SelDuVillageEffect : ILegendaryEffect
    {
        private float _timer;
        private bool _isActive;
        private DishProductionTracker _dishTracker;

        public LegendaryIngredientType LegendaryType => LegendaryIngredientType.SelDuVillage;
        public string DisplayName => PowerUpTypeHelper.GetDisplayName(LegendaryIngredientType.SelDuVillage);
        public float Duration => GameConstants.SEL_DU_VILLAGE_DURATION;
        public bool IsActive => _isActive;

        /// <summary>
        /// Sets dish multiplier to SEL_DU_VILLAGE_DISH_MULTIPLIER (2).
        /// Starts the 15-second countdown timer.
        /// </summary>
        public void Activate(PowerUpContext context)
        {
            _dishTracker = context.DishTracker;
            _timer = GameConstants.SEL_DU_VILLAGE_DURATION;
            _isActive = true;

            if (_dishTracker != null)
            {
                _dishTracker.AddMultiplier("sel_du_village", GameConstants.SEL_DU_VILLAGE_DISH_MULTIPLIER);
            }

            GameEvents.Publish(new GameEvents.LegendaryActivatedEvent
            {
                LegendaryType = "SelDuVillage",
                Duration = GameConstants.SEL_DU_VILLAGE_DURATION
            });

            Debug.Log($"[SelDuVillageEffect] Activated: dishes x{GameConstants.SEL_DU_VILLAGE_DISH_MULTIPLIER} for {GameConstants.SEL_DU_VILLAGE_DURATION}s");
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
        /// Resets dish multiplier to 1.
        /// </summary>
        public void Deactivate()
        {
            if (!_isActive) return;

            _isActive = false;

            if (_dishTracker != null)
            {
                _dishTracker.RemoveMultiplier("sel_du_village");
            }

            Debug.Log("[SelDuVillageEffect] Deactivated: sel_du_village multiplier removed");
        }
    }
}
