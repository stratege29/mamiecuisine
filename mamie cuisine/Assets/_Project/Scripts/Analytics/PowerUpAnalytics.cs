using UnityEngine;
using MamieCuisine.Core;

namespace MamieCuisine.Analytics
{
    /// <summary>
    /// Subscribes to power-up related GameEvents and logs analytics data.
    /// In production, replace Debug.Log with your analytics SDK.
    /// </summary>
    public class PowerUpAnalytics : MonoBehaviour
    {
        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.PowerUpActivatedEvent>(OnPowerUpActivated);
            GameEvents.Subscribe<GameEvents.PowerUpInventoryChangedEvent>(OnInventoryChanged);
            GameEvents.Subscribe<GameEvents.DerniereChanceUsedEvent>(OnDerniereChanceUsed);
            GameEvents.Subscribe<GameEvents.PowerUpActivationFailedEvent>(OnActivationFailed);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.PowerUpActivatedEvent>(OnPowerUpActivated);
            GameEvents.Unsubscribe<GameEvents.PowerUpInventoryChangedEvent>(OnInventoryChanged);
            GameEvents.Unsubscribe<GameEvents.DerniereChanceUsedEvent>(OnDerniereChanceUsed);
            GameEvents.Unsubscribe<GameEvents.PowerUpActivationFailedEvent>(OnActivationFailed);
        }

        private void OnPowerUpActivated(GameEvents.PowerUpActivatedEvent evt)
        {
            Debug.Log($"[Analytics] PowerUp activated: {evt.PowerUpType} at {evt.Position}, mega={evt.IsMegaCombo}");
        }

        private void OnInventoryChanged(GameEvents.PowerUpInventoryChangedEvent evt)
        {
            Debug.Log($"[Analytics] Inventory {evt.Action}: {evt.PowerUpType}, count={evt.NewCount}");
        }

        private void OnDerniereChanceUsed(GameEvents.DerniereChanceUsedEvent evt)
        {
            Debug.Log($"[Analytics] Derniere Chance used, remaining={evt.RemainingCount}");
        }

        private void OnActivationFailed(GameEvents.PowerUpActivationFailedEvent evt)
        {
            Debug.Log($"[Analytics] PowerUp activation failed: {evt.PowerUpType}, reason={evt.Reason}");
        }
    }
}
