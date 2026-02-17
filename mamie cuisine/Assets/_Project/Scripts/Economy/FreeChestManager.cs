using System;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Economy
{
    /// <summary>
    /// Timer-based free chest that grants a random unlocked power-up every 4 hours.
    /// Uses PlayerPrefs to store next available time as UTC ticks.
    /// Publishes FreeChestReadyEvent when the timer completes.
    /// </summary>
    public static class FreeChestManager
    {
        private const string CHEST_TIMER_KEY = "FreeChestNextTime";

        /// <summary>
        /// Returns true if the free chest is ready to open.
        /// </summary>
        public static bool IsChestReady()
        {
            long nextTimeTicks = long.Parse(
                PlayerPrefs.GetString(CHEST_TIMER_KEY, "0"));
            return DateTime.UtcNow.Ticks >= nextTimeTicks;
        }

        /// <summary>
        /// Returns the time remaining until the chest is ready.
        /// Returns TimeSpan.Zero if already ready.
        /// </summary>
        public static TimeSpan GetTimeRemaining()
        {
            long nextTimeTicks = long.Parse(
                PlayerPrefs.GetString(CHEST_TIMER_KEY, "0"));
            var remaining = new DateTime(nextTimeTicks) - DateTime.UtcNow;
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }

        /// <summary>
        /// Opens the free chest: grants a random unlocked power-up and resets the timer.
        /// Returns the granted power-up type, or None if chest wasn't ready.
        /// </summary>
        public static PowerUpType OpenChest()
        {
            if (!IsChestReady())
            {
                Debug.LogWarning("[FreeChestManager] Chest not ready yet.");
                return PowerUpType.None;
            }

            // Pick a random power-up from all unlocked types
            var progression = PowerUpRewardManager.Instance != null
                ? PowerUpRewardManager.Instance.Progression : null;

            var unlockedTypes = new System.Collections.Generic.List<PowerUpType>();
            foreach (PowerUpType type in Enum.GetValues(typeof(PowerUpType)))
            {
                if (type == PowerUpType.None) continue;
                if (PlayerProgressionTracker.IsPowerUpUnlocked(type, progression))
                    unlockedTypes.Add(type);
            }

            if (unlockedTypes.Count == 0)
            {
                // Fallback: grant OeilDeMamie (starter power-up)
                unlockedTypes.Add(PowerUpType.OeilDeMamie);
            }

            var granted = unlockedTypes[UnityEngine.Random.Range(0, unlockedTypes.Count)];
            InventoryManager.GrantPowerUp(granted);

            // Reset timer
            var nextTime = DateTime.UtcNow.AddHours(GameConstants.FREE_CHEST_COOLDOWN_HOURS);
            PlayerPrefs.SetString(CHEST_TIMER_KEY, nextTime.Ticks.ToString());
            PlayerPrefs.Save();

            Debug.Log($"[FreeChestManager] Chest opened! Granted: {granted}. Next in {GameConstants.FREE_CHEST_COOLDOWN_HOURS}h.");
            return granted;
        }

        /// <summary>
        /// Initializes the chest timer on first launch (sets it to ready immediately).
        /// Call once during game initialization.
        /// </summary>
        public static void EnsureInitialized()
        {
            if (!PlayerPrefs.HasKey(CHEST_TIMER_KEY))
            {
                // First launch: chest is ready immediately
                PlayerPrefs.SetString(CHEST_TIMER_KEY, "0");
                PlayerPrefs.Save();
            }
        }

        /// <summary>
        /// Checks if the chest became ready and publishes FreeChestReadyEvent.
        /// Call periodically (e.g., from a MonoBehaviour Update or on app resume).
        /// </summary>
        public static void CheckAndNotify()
        {
            if (IsChestReady())
            {
                GameEvents.Publish(new GameEvents.FreeChestReadyEvent());
            }
        }

        /// <summary>Resets chest timer (for testing).</summary>
        public static void ResetToDefault()
        {
            PlayerPrefs.DeleteKey(CHEST_TIMER_KEY);
            PlayerPrefs.Save();
            Debug.Log("[FreeChestManager] Reset to default.");
        }
    }
}
