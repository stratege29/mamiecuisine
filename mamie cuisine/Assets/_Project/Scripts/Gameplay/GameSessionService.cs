using UnityEngine;
using MamieCuisine.Economy;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Offline stub for backend game session API.
    /// Delegates cauris operations to CaurisManager (Sprint 9 refactor).
    /// Will be replaced by real NetworkManager calls when backend is integrated.
    /// </summary>
    public static class GameSessionService
    {
        /// <summary>
        /// Current cauris balance (delegated to CaurisManager).
        /// Setter is deprecated - use CaurisManager.Earn/Spend instead.
        /// </summary>
        public static int CaurisBalance
        {
            get => CaurisManager.Balance;
            set
            {
                Debug.LogWarning("[GameSessionService] CaurisBalance setter is deprecated. Use CaurisManager.Earn/Spend instead.");
                // For backward compatibility, set via PlayerPrefs directly
                // This maintains old behavior but logs a warning
                int current = CaurisManager.Balance;
                if (value > current)
                {
                    CaurisManager.Earn(value - current, "LegacySet");
                }
                else if (value < current)
                {
                    CaurisManager.Spend(current - value, "LegacySet");
                }
            }
        }

        /// <summary>
        /// Starts a game session: validates and debits cauris for market budget.
        /// Returns true if the player has sufficient cauris.
        /// </summary>
        public static bool StartSession(int levelNumber, int marketBudget)
        {
            if (!CaurisManager.Spend(marketBudget, $"MarketBudget:Level{levelNumber}"))
            {
                Debug.LogWarning($"[GameSessionService] Insufficient cauris: {CaurisManager.Balance} < {marketBudget}");
                return false;
            }

            Debug.Log($"[GameSessionService] Level {levelNumber} started. Debited {marketBudget} cauris. Balance: {CaurisManager.Balance}");
            return true;
        }

        /// <summary>
        /// Ends a game session: credits cauris reward on success.
        /// Returns the number of cauris earned.
        /// </summary>
        public static int EndSession(int levelNumber, int score, int stars, bool success)
        {
            int caurisReward = 0;

            if (success && stars > 0)
            {
                caurisReward = CalculateCaurisReward(stars);
                CaurisManager.Earn(caurisReward, $"LevelReward:Level{levelNumber}:Stars{stars}");
                Debug.Log($"[GameSessionService] Level {levelNumber} completed. +{caurisReward} cauris ({stars} stars). Balance: {CaurisManager.Balance}");
            }
            else
            {
                Debug.Log($"[GameSessionService] Level {levelNumber} failed. No reward. Balance: {CaurisManager.Balance}");
            }

            return caurisReward;
        }

        /// <summary>
        /// Calculates cauris reward based on stars earned.
        /// Matches backend formula: stars * 50 (capped at base amounts).
        /// 1 star = 20, 2 stars = 35, 3 stars = 50
        /// </summary>
        public static int CalculateCaurisReward(int stars)
        {
            return stars switch
            {
                1 => 20,
                2 => 35,
                3 => 50,
                _ => 0
            };
        }

        /// <summary>
        /// Checks if the player can afford to play a level with the given market budget.
        /// </summary>
        public static bool CanAffordLevel(int marketBudget)
        {
            return CaurisManager.CanAfford(marketBudget);
        }

        /// <summary>
        /// Resets cauris to default (for testing).
        /// </summary>
        public static void ResetToDefault()
        {
            CaurisManager.ResetToDefault();
            Debug.Log($"[GameSessionService] Reset to default. Balance: {CaurisManager.Balance}");
        }
    }
}
