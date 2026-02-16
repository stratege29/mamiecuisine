using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.Audio
{
    /// <summary>
    /// Orchestrates multi-sensory feedback by coordinating visual (screen shake),
    /// audio (via SFXController), and haptic (via HapticFeedbackController) responses.
    /// Publishes ScreenShakeEvent for cross-assembly visual feedback integration.
    /// </summary>
    public class FeedbackOrchestrator : MonoBehaviour
    {
        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.CascadeComboEvent>(OnCascadeCombo);
            GameEvents.Subscribe<GameEvents.PowerUpActivatedEvent>(OnPowerUpActivated);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.CascadeComboEvent>(OnCascadeCombo);
            GameEvents.Unsubscribe<GameEvents.PowerUpActivatedEvent>(OnPowerUpActivated);
        }

        private void OnCascadeCombo(GameEvents.CascadeComboEvent evt)
        {
            if (evt.IsMegaCombo)
            {
                // Mega combo - intense screen shake
                GameEvents.Publish(new GameEvents.ScreenShakeEvent
                {
                    Intensity = GameConstants.SCREEN_SHAKE_MEGA,
                    Duration = 0.8f
                });
            }
        }

        private void OnPowerUpActivated(GameEvents.PowerUpActivatedEvent evt)
        {
            bool shouldShake = false;

            // Determine if screen shake is needed
            if (evt.IsMegaCombo)
            {
                // Mega combo activation always shakes
                shouldShake = true;
            }
            else if (evt.PowerUpType == "Explosion" || evt.PowerUpType == "Tornade")
            {
                // Explosion and Tornade power-ups shake
                shouldShake = true;
            }

            if (shouldShake)
            {
                float intensity = evt.IsMegaCombo
                    ? GameConstants.SCREEN_SHAKE_MEGA
                    : GameConstants.SCREEN_SHAKE_SPECIAL;

                GameEvents.Publish(new GameEvents.ScreenShakeEvent
                {
                    Intensity = intensity,
                    Duration = GameConstants.SCREEN_SHAKE_DURATION
                });
            }
        }
    }
}
