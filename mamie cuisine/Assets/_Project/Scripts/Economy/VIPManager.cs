using System;
using System.Globalization;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;

namespace MamieCuisine.Economy
{
    /// <summary>
    /// VIP subscription status manager.
    /// Handles VIP activation, expiry checking, daily bonus, and weekly legendary claims.
    /// Publishes VIPStatusChangedEvent on all status changes.
    /// Uses PlayerPrefs for local persistence, syncs with server via GameEvents bridge.
    /// </summary>
    public static class VIPManager
    {
        private const string VIP_STATUS_KEY = "VIPStatus";
        private const string VIP_EXPIRY_KEY = "VIPExpiry";
        private const string VIP_DAILY_CLAIM_KEY = "VIPDailyClaim";
        private const string VIP_WEEKLY_CLAIM_KEY = "VIPWeeklyClaim";
        private const int VIP_DAILY_BONUS_CAURIS = 100;

        /// <summary>
        /// Whether the player currently has an active VIP subscription.
        /// </summary>
        public static bool IsVip { get; private set; }

        /// <summary>
        /// UTC expiration date/time of the current VIP subscription.
        /// </summary>
        public static DateTime ExpiresAt { get; private set; }

        /// <summary>
        /// Initializes VIP state from PlayerPrefs.
        /// Call at boot time (e.g., from GameManager.Awake).
        /// Automatically deactivates if subscription has expired.
        /// </summary>
        public static void Initialize()
        {
            IsVip = PlayerPrefs.GetInt(VIP_STATUS_KEY, 0) == 1;

            string expiryStr = PlayerPrefs.GetString(VIP_EXPIRY_KEY, "");
            if (!string.IsNullOrEmpty(expiryStr) &&
                DateTime.TryParse(expiryStr, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime parsed))
            {
                ExpiresAt = parsed;
            }
            else
            {
                ExpiresAt = DateTime.MinValue;
            }

            if (IsVip && ExpiresAt < DateTime.UtcNow)
            {
                Deactivate();
                return;
            }

            Debug.Log($"[VIPManager] Initialized. IsVip: {IsVip}, ExpiresAt: {ExpiresAt:o}");
        }

        /// <summary>
        /// Activates or extends VIP subscription by the given number of days.
        /// If already VIP and not expired, extends from current expiry date.
        /// Otherwise starts from now.
        /// </summary>
        /// <param name="days">Number of days to activate/extend.</param>
        public static void ActivateVip(int days)
        {
            if (IsVip && ExpiresAt > DateTime.UtcNow)
            {
                ExpiresAt = ExpiresAt.AddDays(days);
            }
            else
            {
                ExpiresAt = DateTime.UtcNow.AddDays(days);
            }

            IsVip = true;
            SaveToPrefs();
            PublishStatusChanged();

            Debug.Log($"[VIPManager] VIP activated for {days} days. ExpiresAt: {ExpiresAt:o}");
        }

        /// <summary>
        /// Sets VIP status from server data (e.g., after login or purchase validation).
        /// </summary>
        /// <param name="isVip">Whether the player has an active VIP subscription on server.</param>
        /// <param name="expiresAt">ISO 8601 expiry date string from server.</param>
        public static void SetFromServer(bool isVip, string expiresAt)
        {
            bool wasVip = IsVip;

            if (DateTime.TryParse(expiresAt, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime parsed))
            {
                ExpiresAt = parsed;
            }
            else
            {
                ExpiresAt = DateTime.MinValue;
            }

            IsVip = isVip;
            SaveToPrefs();

            if (!isVip && wasVip)
            {
                Debug.Log("[VIPManager] VIP expired (server confirmed).");
            }

            PublishStatusChanged();
        }

        /// <summary>
        /// Checks if the VIP daily bonus can be claimed today.
        /// </summary>
        /// <returns>True if VIP is active and bonus has not been claimed today.</returns>
        public static bool CanClaimDailyBonus()
        {
            if (!IsVip) return false;

            string today = DateTime.UtcNow.ToString("yyyy-MM-dd");
            string lastClaim = PlayerPrefs.GetString(VIP_DAILY_CLAIM_KEY, "");
            return lastClaim != today;
        }

        /// <summary>
        /// Claims the VIP daily cauris bonus.
        /// Grants VIP_DAILY_BONUS_CAURIS via CaurisManager and syncs to server.
        /// </summary>
        public static void ClaimDailyBonus()
        {
            if (!CanClaimDailyBonus())
            {
                Debug.LogWarning("[VIPManager] Cannot claim daily bonus: not VIP or already claimed today.");
                return;
            }

            CaurisManager.Earn(VIP_DAILY_BONUS_CAURIS, "VIPDailyBonus");

            string today = DateTime.UtcNow.ToString("yyyy-MM-dd");
            PlayerPrefs.SetString(VIP_DAILY_CLAIM_KEY, today);
            PlayerPrefs.Save();

            string payload = $"{{\"source\":\"VIPDailyBonus\",\"amount\":{VIP_DAILY_BONUS_CAURIS},\"date\":\"{today}\"}}";
            GameEvents.Publish(new GameEvents.EconomySyncRequestEvent
            {
                ActionType = 6, // SyncActionType.VipDailyBonus
                Payload = payload
            });

            Debug.Log($"[VIPManager] Daily bonus claimed: {VIP_DAILY_BONUS_CAURIS} cauris.");
        }

        /// <summary>
        /// Checks if the VIP weekly legendary ingredient can be claimed this week.
        /// </summary>
        /// <returns>True if VIP is active and legendary has not been claimed this ISO week.</returns>
        public static bool CanClaimWeeklyLegendary()
        {
            if (!IsVip) return false;

            string currentWeek = GetISOWeek();
            string lastClaim = PlayerPrefs.GetString(VIP_WEEKLY_CLAIM_KEY, "");
            return lastClaim != currentWeek;
        }

        /// <summary>
        /// Claims the VIP weekly legendary ingredient reward.
        /// Picks a random legendary (Adjovan, Kankankan, or SelDuVillage) and grants it.
        /// </summary>
        public static void ClaimWeeklyLegendary()
        {
            if (!CanClaimWeeklyLegendary())
            {
                Debug.LogWarning("[VIPManager] Cannot claim weekly legendary: not VIP or already claimed this week.");
                return;
            }

            LegendaryIngredientType[] legendaries = new[]
            {
                LegendaryIngredientType.Adjovan,
                LegendaryIngredientType.Kankankan,
                LegendaryIngredientType.SelDuVillage
            };

            LegendaryIngredientType chosen = legendaries[UnityEngine.Random.Range(0, legendaries.Length)];
            InventoryManager.GrantLegendary(chosen, 1);

            string currentWeek = GetISOWeek();
            PlayerPrefs.SetString(VIP_WEEKLY_CLAIM_KEY, currentWeek);
            PlayerPrefs.Save();

            string payload = $"{{\"source\":\"VIPWeeklyLegendary\",\"legendary_type\":\"{chosen}\",\"week\":\"{currentWeek}\"}}";
            GameEvents.Publish(new GameEvents.EconomySyncRequestEvent
            {
                ActionType = 7, // SyncActionType.VipWeeklyLegendary
                Payload = payload
            });

            Debug.Log($"[VIPManager] Weekly legendary claimed: {chosen}.");
        }

        /// <summary>
        /// Checks if VIP has expired and deactivates if so.
        /// Should be called on app resume (OnApplicationPause(false)).
        /// </summary>
        public static void CheckExpiry()
        {
            if (IsVip && ExpiresAt < DateTime.UtcNow)
            {
                Deactivate();
            }
        }

        /// <summary>
        /// Resets all VIP data to defaults (for testing).
        /// Clears all VIP-related PlayerPrefs keys.
        /// </summary>
        public static void ResetToDefault()
        {
            IsVip = false;
            ExpiresAt = DateTime.MinValue;
            PlayerPrefs.DeleteKey(VIP_STATUS_KEY);
            PlayerPrefs.DeleteKey(VIP_EXPIRY_KEY);
            PlayerPrefs.DeleteKey(VIP_DAILY_CLAIM_KEY);
            PlayerPrefs.DeleteKey(VIP_WEEKLY_CLAIM_KEY);
            PlayerPrefs.Save();

            Debug.Log("[VIPManager] Reset to default.");
        }

        #region Internal Helpers

        /// <summary>
        /// Deactivates VIP status locally and publishes status change event.
        /// </summary>
        private static void Deactivate()
        {
            IsVip = false;
            SaveToPrefs();
            PublishStatusChanged();

            Debug.Log("[VIPManager] VIP deactivated (expired).");
        }

        /// <summary>
        /// Persists current VIP state to PlayerPrefs.
        /// </summary>
        private static void SaveToPrefs()
        {
            PlayerPrefs.SetInt(VIP_STATUS_KEY, IsVip ? 1 : 0);
            PlayerPrefs.SetString(VIP_EXPIRY_KEY, ExpiresAt.ToString("o"));
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Publishes VIPStatusChangedEvent via the GameEvents bus.
        /// </summary>
        private static void PublishStatusChanged()
        {
            GameEvents.Publish(new GameEvents.VIPStatusChangedEvent
            {
                IsVip = IsVip,
                ExpiresAt = ExpiresAt.ToString("o")
            });
        }

        /// <summary>
        /// Calculates the current ISO 8601 week string (e.g., "2026-W07").
        /// </summary>
        /// <returns>ISO week string in "yyyy-Www" format.</returns>
        private static string GetISOWeek()
        {
            DateTime now = DateTime.UtcNow;
            // ISO 8601: week starts on Monday, week 1 contains Jan 4th
            DayOfWeek day = CultureInfo.InvariantCulture.Calendar.GetDayOfWeek(now);
            if (day >= DayOfWeek.Monday && day <= DayOfWeek.Wednesday)
            {
                now = now.AddDays(3);
            }

            int weekNumber = CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(
                now, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);

            int year = now.Year;
            return $"{year}-W{weekNumber:D2}";
        }

        #endregion
    }
}
