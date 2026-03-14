using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Economy;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Manages the "Derniere Chance" rescue mechanic.
    /// When the kitchen fire extinguishes, this system intercepts the defeat flow
    /// and offers the player a chance to continue by consuming a Derniere Chance item.
    ///
    /// Unlike regular power-ups, Derniere Chance is NOT equipped pre-stage.
    /// It triggers automatically at defeat if the player has any in inventory.
    /// Similar to Candy Crush's "+5 moves" continue popup.
    ///
    /// Integration: KitchenGameManager calls TryRescue() before entering defeat.
    /// If a rescue is available, the game pauses and a popup appears.
    /// </summary>
    public static class DerniereChanceManager
    {
        /// <summary>
        /// Returns true if the player has at least one Derniere Chance in inventory.
        /// </summary>
        public static bool IsAvailable
        {
            get
            {
                return InventoryManager.GetPowerUpCount(PowerUpType.DerniereChance) > 0;
            }
        }

        /// <summary>
        /// Returns the current count of Derniere Chance items in inventory.
        /// </summary>
        public static int Count => InventoryManager.GetPowerUpCount(PowerUpType.DerniereChance);

        private static bool _isProcessingRescue = false;

        /// <summary>
        /// Consumes one Derniere Chance and boosts the fire gauge.
        /// Call this when the player accepts the rescue popup.
        /// Guarded against concurrent calls in the same frame.
        /// </summary>
        /// <param name="fireGauge">The fire gauge to boost.</param>
        /// <returns>True if rescue was applied, false if no items available.</returns>
        public static bool UseRescue(FireGaugeManager fireGauge)
        {
            if (_isProcessingRescue) return false;
            _isProcessingRescue = true;

            try
            {
                if (!IsAvailable)
                {
                    Debug.LogWarning("[DerniereChanceManager] No Derniere Chance available.");
                    return false;
                }

                if (fireGauge == null)
                {
                    Debug.LogWarning("[DerniereChanceManager] FireGaugeManager is null.");
                    return false;
                }

                // Consume from inventory
                bool consumed = InventoryManager.ConsumePowerUp(PowerUpType.DerniereChance);
                if (!consumed)
                {
                    Debug.LogWarning("[DerniereChanceManager] Failed to consume Derniere Chance.");
                    return false;
                }

                // Boost fire gauge
                fireGauge.AddBoost(GameConstants.DERNIERE_CHANCE_FIRE_BOOST);

                // Restart fire decay
                fireGauge.ResumeFire();

                int remaining = Count;

                // Publish event
                GameEvents.Publish(new GameEvents.DerniereChanceUsedEvent
                {
                    RemainingCount = remaining
                });

                Debug.Log($"[DerniereChanceManager] Rescue applied! Fire boosted by {GameConstants.DERNIERE_CHANCE_FIRE_BOOST}. Remaining: {remaining}");
                return true;
            }
            finally
            {
                _isProcessingRescue = false;
            }
        }
    }
}
