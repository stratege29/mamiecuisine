using System;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Economy
{
    /// <summary>
    /// Result data for a daily reward claim.
    /// </summary>
    public struct DailyRewardResult
    {
        /// <summary>Day index (0-6) that was claimed.</summary>
        public int DayIndex;

        /// <summary>Cauris amount awarded.</summary>
        public int CaurisAmount;

        /// <summary>Bonus power-up or legendary granted (null if none).</summary>
        public string BonusItem;

        /// <summary>Whether the streak was broken and reset.</summary>
        public bool StreakReset;
    }

    /// <summary>
    /// Preview data for a specific daily reward day (for UI display).
    /// </summary>
    public struct DailyRewardInfo
    {
        /// <summary>Day index (0-6).</summary>
        public int DayIndex;

        /// <summary>Cauris amount for this day.</summary>
        public int CaurisAmount;

        /// <summary>Bonus item name (e.g., "OeilDeMamie", "Melangeur", "RandomLegendary", or empty).</summary>
        public string BonusItem;

        /// <summary>Display label for the day (e.g., "Jour 1", "Jour 7").</summary>
        public string DisplayLabel;
    }

    /// <summary>
    /// Manages the 7-day streak daily login reward system.
    /// Stores streak and last claim date in PlayerPrefs.
    /// Day 4 (index 3): grants 1x OeilDeMamie power-up.
    /// Day 6 (index 5): grants 1x Melangeur power-up.
    /// Day 7 (index 6): grants 1x random legendary ingredient.
    /// Streak resets if more than 1 day gap occurs.
    /// </summary>
    public static class DailyRewardManager
    {
        private const string STREAK_KEY = "DailyReward_Streak";
        private const string LAST_CLAIM_DATE_KEY = "DailyReward_LastClaimDate";

        /// <summary>
        /// Date provider for testing. Defaults to UTC today.
        /// Override in tests to simulate different dates.
        /// </summary>
        internal static Func<DateTime> _getToday = () => DateTime.UtcNow.Date;

        /// <summary>
        /// Returns true if the player has already claimed today's reward.
        /// </summary>
        public static bool HasClaimedToday
        {
            get
            {
                string lastClaimStr = PlayerPrefs.GetString(LAST_CLAIM_DATE_KEY, "");
                if (string.IsNullOrEmpty(lastClaimStr)) return false;

                if (DateTime.TryParse(lastClaimStr, out DateTime lastClaim))
                {
                    return lastClaim.Date == _getToday().Date;
                }
                return false;
            }
        }

        /// <summary>
        /// Returns the current streak day (0-6).
        /// Returns -1 if the player has never claimed a reward.
        /// </summary>
        public static int CurrentStreakDay
        {
            get
            {
                if (!PlayerPrefs.HasKey(STREAK_KEY))
                    return -1;
                return PlayerPrefs.GetInt(STREAK_KEY, 0);
            }
        }

        /// <summary>
        /// Attempts to claim today's daily reward.
        /// Returns null if already claimed today.
        /// Increments streak if last claim was yesterday, resets if more than 1 day gap.
        /// Grants cauris and bonus items based on the streak day.
        /// Publishes DailyRewardClaimedEvent on success.
        /// </summary>
        /// <returns>DailyRewardResult if claimed, null if already claimed today.</returns>
        public static DailyRewardResult? TryClaimToday()
        {
            if (HasClaimedToday)
            {
                Debug.LogWarning("[DailyRewardManager] Already claimed today");
                return null;
            }

            DateTime today = _getToday();
            string lastClaimStr = PlayerPrefs.GetString(LAST_CLAIM_DATE_KEY, "");
            int currentStreak = PlayerPrefs.GetInt(STREAK_KEY, -1);
            bool streakReset = false;

            // Determine new streak day
            int newStreakDay = 0;
            if (!string.IsNullOrEmpty(lastClaimStr) && DateTime.TryParse(lastClaimStr, out DateTime lastClaim))
            {
                int daysDiff = (today - lastClaim.Date).Days;
                if (daysDiff == 1)
                {
                    // Consecutive day: increment streak
                    newStreakDay = (currentStreak + 1) % 7;
                }
                else if (daysDiff > 1)
                {
                    // Streak broken: reset to day 0
                    newStreakDay = 0;
                    streakReset = true;
                    Debug.Log($"[DailyRewardManager] Streak broken (gap: {daysDiff} days). Resetting to Day 1.");
                }
            }
            else
            {
                // First-time claim
                newStreakDay = 0;
            }

            // Get rewards for this day
            int caurisAmount = GameConstants.DAILY_LOGIN_CAURIS[newStreakDay];
            string bonusItem = GetBonusItemForDay(newStreakDay);

            // Grant cauris
            CaurisManager.Earn(caurisAmount, $"DailyLogin:Day{newStreakDay + 1}");

            // Grant bonus items
            if (!string.IsNullOrEmpty(bonusItem))
            {
                GrantBonusItem(bonusItem);
            }

            // Update streak and last claim date
            PlayerPrefs.SetInt(STREAK_KEY, newStreakDay);
            PlayerPrefs.SetString(LAST_CLAIM_DATE_KEY, today.ToString("yyyy-MM-dd"));
            PlayerPrefs.Save();

            // Publish event
            GameEvents.Publish(new GameEvents.DailyRewardClaimedEvent
            {
                DayIndex = newStreakDay,
                CaurisAmount = caurisAmount,
                BonusItem = bonusItem
            });

            // Sprint 15: Sync to server via GameEvents bridge
            string payload = $"{{\"day\":{newStreakDay},\"cauris_earned\":{caurisAmount}}}";
            GameEvents.Publish(new GameEvents.EconomySyncRequestEvent
            {
                ActionType = 2, // SyncActionType.DailyReward
                Payload = payload
            });

            Debug.Log($"[DailyRewardManager] Claimed Day {newStreakDay + 1}: {caurisAmount} cauris + {bonusItem}");

            return new DailyRewardResult
            {
                DayIndex = newStreakDay,
                CaurisAmount = caurisAmount,
                BonusItem = bonusItem,
                StreakReset = streakReset
            };
        }

        /// <summary>
        /// Returns reward info for a specific day (for UI preview).
        /// Does not grant any rewards or modify state.
        /// </summary>
        /// <param name="dayIndex">Day index (0-6).</param>
        /// <returns>Reward info for the specified day.</returns>
        public static DailyRewardInfo GetRewardForDay(int dayIndex)
        {
            if (dayIndex < 0 || dayIndex >= GameConstants.DAILY_LOGIN_CAURIS.Length)
            {
                Debug.LogError($"[DailyRewardManager] Invalid day index: {dayIndex}");
                return default;
            }

            return new DailyRewardInfo
            {
                DayIndex = dayIndex,
                CaurisAmount = GameConstants.DAILY_LOGIN_CAURIS[dayIndex],
                BonusItem = GetBonusItemForDay(dayIndex),
                DisplayLabel = $"Jour {dayIndex + 1}"
            };
        }

        /// <summary>
        /// Resets daily reward state to default (for testing).
        /// </summary>
        public static void ResetToDefault()
        {
            PlayerPrefs.DeleteKey(STREAK_KEY);
            PlayerPrefs.DeleteKey(LAST_CLAIM_DATE_KEY);
            PlayerPrefs.Save();
            Debug.Log("[DailyRewardManager] Reset to default");
        }

        #region Internal Helpers

        private static string GetBonusItemForDay(int dayIndex)
        {
            return dayIndex switch
            {
                3 => "OeilDeMamie",      // Day 4
                5 => "LoucheDeMamie",    // Day 6
                6 => "RandomRare",       // Day 7
                _ => ""
            };
        }

        private static void GrantBonusItem(string bonusItem)
        {
            switch (bonusItem)
            {
                case "OeilDeMamie":
                    InventoryManager.GrantPowerUp(PowerUpType.OeilDeMamie, 1);
                    break;

                case "LoucheDeMamie":
                    InventoryManager.GrantPowerUp(PowerUpType.LoucheDeMamie, 1);
                    break;

                case "RandomRare":
                    // Grant a random Rare+ power-up
                    var rarePool = new[] {
                        PowerUpType.PilonDestructeur,
                        PowerUpType.PimentAtomique,
                        PowerUpType.CoupDePouceDeMamie,
                        PowerUpType.MaggiSecret,
                        PowerUpType.CanariDeGrandMere
                    };
                    int randomIndex = UnityEngine.Random.Range(0, rarePool.Length);
                    InventoryManager.GrantPowerUp(rarePool[randomIndex], 1);
                    Debug.Log($"[DailyRewardManager] Granted random rare+: {rarePool[randomIndex]}");
                    break;
            }
        }

        #endregion
    }
}
