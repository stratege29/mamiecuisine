using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.VFX
{
    /// <summary>
    /// Subscribes to PowerUpActivatedEvent and plays the Explosion VFX when
    /// PowerUpType == "Explosion" (3x3 area clear).
    ///
    /// After playing the particle effect, publishes:
    ///   - ScreenFlashEvent  : white impact flash, alpha 0.3, duration 0.1s
    ///   - ScreenShakeEvent  : intensity from GameConstants.SCREEN_SHAKE_SPECIAL,
    ///                         duration from GameConstants.SCREEN_SHAKE_DURATION
    ///
    /// Attach to a persistent gameplay GameObject in the kitchen scene.
    /// </summary>
    public class ExplosionVFX : MonoBehaviour
    {
        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.PowerUpActivatedEvent>(OnPowerUpActivated);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.PowerUpActivatedEvent>(OnPowerUpActivated);
        }

        private void OnPowerUpActivated(GameEvents.PowerUpActivatedEvent evt)
        {
            if (evt.PowerUpType != GameConstants.EXPLOSION_3X3)
                return;

            var worldPos = GridPositionToWorld(evt.Position);
            VFXPoolManager.Instance.Play(VFXType.Explosion, worldPos);

            GameEvents.Publish(new GameEvents.ScreenFlashEvent
            {
                FlashColor = Color.white,
                Alpha      = GameConstants.VFX_SCREEN_FLASH_ALPHA,
                Duration   = GameConstants.VFX_SCREEN_FLASH_DURATION
            });

            GameEvents.Publish(new GameEvents.ScreenShakeEvent
            {
                Intensity = GameConstants.SCREEN_SHAKE_SPECIAL,
                Duration  = GameConstants.SCREEN_SHAKE_DURATION
            });
        }

        private static Vector3 GridPositionToWorld(Vector2Int gridPos)
        {
            return new Vector3(gridPos.x * 0.85f, gridPos.y * 0.85f, 0f);
        }
    }
}
