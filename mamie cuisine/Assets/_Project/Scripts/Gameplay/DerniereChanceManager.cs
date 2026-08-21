using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Manages the "Derniere Chance" rescue mechanic.
    /// Standalone mechanic (not a power-up). Triggers at defeat if player has items.
    /// Uses its own PlayerPrefs key for inventory count.
    /// </summary>
    public static class DerniereChanceManager
    {
        private const string PREFS_KEY = "DerniereChanceCount";

        public static bool IsAvailable => Count > 0;

        public static int Count => PlayerPrefs.GetInt(PREFS_KEY, 0);

        private static bool _isProcessingRescue = false;

        /// <summary>Grants items (e.g. from rewards, purchases).</summary>
        public static void Grant(int amount)
        {
            int current = Count;
            PlayerPrefs.SetInt(PREFS_KEY, current + amount);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Consumes one Derniere Chance and boosts the fire gauge.
        /// </summary>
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
                int current = Count;
                PlayerPrefs.SetInt(PREFS_KEY, current - 1);
                PlayerPrefs.Save();

                // Boost fire gauge, then RE-ARM it: UpdateFire set _isActive to
                // false when the gauge hit 0, and ResumeFire alone left the
                // timer dead — the rescued kitchen had unlimited time and could
                // never lose by fire again.
                fireGauge.AddBoost(GameConstants.DERNIERE_CHANCE_FIRE_BOOST);
                fireGauge.Reignite();

                int remaining = Count;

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
