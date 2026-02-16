using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.Audio
{
    /// <summary>
    /// Maps gameplay events to haptic feedback using HapticsManager.
    /// Provides tactile responses for matches, combos, power-ups, and game state changes.
    /// </summary>
    public class HapticFeedbackController : MonoBehaviour
    {
        [Header("Haptic Durations (ms)")]
        [SerializeField] private int _hapticMegaDuration = 200;
        [SerializeField] private int _hapticExplosionDuration = 150;

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.MatchDetectedEvent>(OnMatchDetected);
            GameEvents.Subscribe<GameEvents.CascadeComboEvent>(OnCascadeCombo);
            GameEvents.Subscribe<GameEvents.PowerUpActivatedEvent>(OnPowerUpActivated);
            GameEvents.Subscribe<GameEvents.DishProducedEvent>(OnDishProduced);
            GameEvents.Subscribe<GameEvents.LevelCompletedEvent>(OnLevelCompleted);
            GameEvents.Subscribe<GameEvents.LevelFailedEvent>(OnLevelFailed);
            GameEvents.Subscribe<GameEvents.FireWarningEvent>(OnFireWarning);
            GameEvents.Subscribe<GameEvents.StageStarsCalculatedEvent>(OnStageStarsCalculated);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.MatchDetectedEvent>(OnMatchDetected);
            GameEvents.Unsubscribe<GameEvents.CascadeComboEvent>(OnCascadeCombo);
            GameEvents.Unsubscribe<GameEvents.PowerUpActivatedEvent>(OnPowerUpActivated);
            GameEvents.Unsubscribe<GameEvents.DishProducedEvent>(OnDishProduced);
            GameEvents.Unsubscribe<GameEvents.LevelCompletedEvent>(OnLevelCompleted);
            GameEvents.Unsubscribe<GameEvents.LevelFailedEvent>(OnLevelFailed);
            GameEvents.Unsubscribe<GameEvents.FireWarningEvent>(OnFireWarning);
            GameEvents.Unsubscribe<GameEvents.StageStarsCalculatedEvent>(OnStageStarsCalculated);
        }

        private void OnMatchDetected(GameEvents.MatchDetectedEvent evt)
        {
            if (evt.IsRecipeMatch)
            {
                // Recipe match - stronger feedback
                HapticsManager.Medium();
            }
            else
            {
                // Regular match - light feedback
                HapticsManager.Light();
            }
        }

        private void OnCascadeCombo(GameEvents.CascadeComboEvent evt)
        {
            if (evt.IsMegaCombo)
            {
                // Mega combo - custom long haptic
                HapticsManager.Custom(_hapticMegaDuration);
            }
            else if (evt.CascadeDepth >= 3)
            {
                // Regular cascade combo - medium haptic
                HapticsManager.Medium();
            }
        }

        private void OnPowerUpActivated(GameEvents.PowerUpActivatedEvent evt)
        {
            if (evt.IsMegaCombo)
            {
                // Mega combo activation (e.g., Tornade + Tornade)
                HapticsManager.Custom(_hapticMegaDuration);
            }
            else if (evt.PowerUpType == "Explosion")
            {
                // Explosion - heavy haptic
                HapticsManager.Heavy();
            }
            else
            {
                // Other power-ups - medium haptic
                HapticsManager.Medium();
            }
        }

        private void OnDishProduced(GameEvents.DishProducedEvent evt)
        {
            // Dish produced - success haptic
            HapticsManager.Success();
        }

        private void OnLevelCompleted(GameEvents.LevelCompletedEvent evt)
        {
            // Level completed - success haptic
            HapticsManager.Success();
        }

        private void OnLevelFailed(GameEvents.LevelFailedEvent evt)
        {
            // Level failed - warning haptic
            HapticsManager.Warning();
        }

        private void OnFireWarning(GameEvents.FireWarningEvent evt)
        {
            switch (evt.WarningLevel)
            {
                case 1:
                    // Low fire warning - light haptic
                    HapticsManager.Light();
                    break;
                case 2:
                    // Critical fire warning - warning haptic
                    HapticsManager.Warning();
                    break;
            }
        }

        private void OnStageStarsCalculated(GameEvents.StageStarsCalculatedEvent evt)
        {
            if (evt.Stars > 0)
            {
                // Star earned - light haptic per star
                for (int i = 0; i < evt.Stars; i++)
                {
                    HapticsManager.Light();
                }
            }
        }
    }
}
