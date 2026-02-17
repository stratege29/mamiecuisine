using System;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.Economy
{
    /// <summary>
    /// Manages the "Credit Mamie" safety net feature.
    /// When the player's cauris balance falls below CAURIS_SAFETY_NET_THRESHOLD (100),
    /// they can claim a free credit of CAURIS_CREDIT_MAMIE (200) once per calendar day.
    /// Stores last claim date in PlayerPrefs.
    /// </summary>
    public static class CreditMamieManager
    {
        private const string LAST_CLAIM_DATE_KEY = "CreditMamie_LastClaimDate";

        /// <summary>
        /// Date provider for testing. Defaults to UTC today.
        /// Override in tests to simulate different dates.
        /// </summary>
        internal static Func<DateTime> _getToday = () => DateTime.UtcNow.Date;

        /// <summary>
        /// Returns true if the player is eligible to claim Credit Mamie.
        /// Eligible when:
        /// - Cauris balance is below CAURIS_SAFETY_NET_THRESHOLD (100)
        /// - AND last claim date is not today
        /// </summary>
        public static bool IsEligible
        {
            get
            {
                // Check balance threshold
                if (CaurisManager.Balance >= GameConstants.CAURIS_SAFETY_NET_THRESHOLD)
                    return false;

                // Check if already claimed today
                string lastClaimStr = PlayerPrefs.GetString(LAST_CLAIM_DATE_KEY, "");
                if (string.IsNullOrEmpty(lastClaimStr))
                    return true;

                if (DateTime.TryParse(lastClaimStr, out DateTime lastClaim))
                {
                    return lastClaim.Date != _getToday().Date;
                }

                return true;
            }
        }

        /// <summary>
        /// Attempts to claim the Credit Mamie bonus.
        /// Returns false if not eligible (already claimed today or balance too high).
        /// Grants CAURIS_CREDIT_MAMIE (200) cauris and publishes CreditMamieClaimedEvent on success.
        /// </summary>
        /// <returns>True if claimed successfully, false if not eligible.</returns>
        public static bool ClaimCredit()
        {
            if (!IsEligible)
            {
                Debug.LogWarning("[CreditMamieManager] Not eligible to claim Credit Mamie");
                return false;
            }

            // Grant cauris
            int newBalance = CaurisManager.Earn(GameConstants.CAURIS_CREDIT_MAMIE, "CreditMamie");

            // Update last claim date
            DateTime today = _getToday();
            PlayerPrefs.SetString(LAST_CLAIM_DATE_KEY, today.ToString("yyyy-MM-dd"));
            PlayerPrefs.Save();

            // Publish event
            GameEvents.Publish(new GameEvents.CreditMamieClaimedEvent
            {
                AmountGiven = GameConstants.CAURIS_CREDIT_MAMIE,
                NewBalance = newBalance
            });

            // Sprint 15: Sync to server via GameEvents bridge
            string payload = $"{{\"cauris_earned\":{GameConstants.CAURIS_CREDIT_MAMIE},\"new_balance\":{newBalance}}}";
            GameEvents.Publish(new GameEvents.EconomySyncRequestEvent
            {
                ActionType = 3, // SyncActionType.CreditMamie
                Payload = payload
            });

            Debug.Log($"[CreditMamieManager] Credit Mamie claimed: +{GameConstants.CAURIS_CREDIT_MAMIE} cauris. New balance: {newBalance}");
            return true;
        }

        /// <summary>
        /// Resets Credit Mamie state to default (for testing).
        /// </summary>
        public static void ResetToDefault()
        {
            PlayerPrefs.DeleteKey(LAST_CLAIM_DATE_KEY);
            PlayerPrefs.Save();
            Debug.Log("[CreditMamieManager] Reset to default");
        }
    }
}
