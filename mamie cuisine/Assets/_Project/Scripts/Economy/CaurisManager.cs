using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.Economy
{
    /// <summary>
    /// Central manager for the cauris (currency) wallet.
    /// Handles earning, spending, balance tracking, and transaction logging.
    /// Publishes CaurisChangedEvent on all balance changes.
    /// Uses the same PlayerPrefs key as GameSessionService for data continuity.
    /// </summary>
    public static class CaurisManager
    {
        private const string CAURIS_KEY = "PlayerCauris";

        /// <summary>
        /// Current cauris balance.
        /// Returns CAURIS_WELCOME_GIFT (500) on first access if key doesn't exist.
        /// </summary>
        public static int Balance
        {
            get => PlayerPrefs.GetInt(CAURIS_KEY, GameConstants.CAURIS_WELCOME_GIFT);
            private set
            {
                PlayerPrefs.SetInt(CAURIS_KEY, value);
                PlayerPrefs.Save();
            }
        }

        /// <summary>
        /// Initializes the cauris wallet on first run.
        /// Call this at boot time (e.g., from GameManager.Awake).
        /// Grants welcome gift if the player has never played before.
        /// </summary>
        public static void Initialize()
        {
            if (!PlayerPrefs.HasKey(CAURIS_KEY))
            {
                Balance = GameConstants.CAURIS_WELCOME_GIFT;
                TransactionLog.Record("WelcomeGift", GameConstants.CAURIS_WELCOME_GIFT, Balance, "FirstLaunch");
                Debug.Log($"[CaurisManager] Welcome gift granted: {GameConstants.CAURIS_WELCOME_GIFT} cauris");
            }
            else
            {
                Debug.Log($"[CaurisManager] Initialized. Current balance: {Balance}");
            }
        }

        /// <summary>
        /// Adds cauris to the player's balance.
        /// Publishes CaurisChangedEvent and logs transaction.
        /// </summary>
        /// <param name="amount">Amount to add (must be positive).</param>
        /// <param name="source">Source of earnings (e.g., "LevelReward", "DailyLogin").</param>
        /// <returns>New balance after earning.</returns>
        public static int Earn(int amount, string source)
        {
            if (amount <= 0)
            {
                Debug.LogWarning($"[CaurisManager] Earn called with non-positive amount: {amount}. Ignoring.");
                return Balance;
            }

            int previousBalance = Balance;
            Balance += amount;
            int newBalance = Balance;

            // Publish event
            GameEvents.Publish(new GameEvents.CaurisChangedEvent
            {
                PreviousBalance = previousBalance,
                NewBalance = newBalance,
                Delta = amount,
                Source = source
            });

            // Log transaction
            TransactionLog.Record(source, amount, newBalance, source);

            Debug.Log($"[CaurisManager] Earned {amount} cauris from {source}. Balance: {previousBalance} -> {newBalance}");
            return newBalance;
        }

        /// <summary>
        /// Spends cauris from the player's balance.
        /// Returns false if insufficient funds (balance is NOT modified in this case).
        /// Publishes CaurisChangedEvent and logs transaction on success.
        /// </summary>
        /// <param name="amount">Amount to spend (must be positive).</param>
        /// <param name="source">Reason for spending (e.g., "MarketBudget", "PowerUpPurchase").</param>
        /// <returns>True if spent successfully, false if insufficient funds.</returns>
        public static bool Spend(int amount, string source)
        {
            if (amount <= 0)
            {
                Debug.LogWarning($"[CaurisManager] Spend called with non-positive amount: {amount}. Ignoring.");
                return false;
            }

            if (Balance < amount)
            {
                Debug.LogWarning($"[CaurisManager] Insufficient cauris. Need {amount}, have {Balance}. Source: {source}");
                return false;
            }

            int previousBalance = Balance;
            Balance -= amount;
            int newBalance = Balance;

            // Publish event
            GameEvents.Publish(new GameEvents.CaurisChangedEvent
            {
                PreviousBalance = previousBalance,
                NewBalance = newBalance,
                Delta = -amount,
                Source = source
            });

            // Log transaction
            TransactionLog.Record(source, -amount, newBalance, source);

            Debug.Log($"[CaurisManager] Spent {amount} cauris on {source}. Balance: {previousBalance} -> {newBalance}");
            return true;
        }

        /// <summary>
        /// Checks if the player can afford a given cost.
        /// </summary>
        /// <param name="cost">Cost in cauris.</param>
        /// <returns>True if balance >= cost.</returns>
        public static bool CanAfford(int cost)
        {
            return Balance >= cost;
        }

        /// <summary>
        /// Resets cauris to welcome gift amount (for testing).
        /// Clears both PlayerPrefs and transaction log.
        /// </summary>
        public static void ResetToDefault()
        {
            PlayerPrefs.DeleteKey(CAURIS_KEY);
            PlayerPrefs.Save();
            TransactionLog.ResetToDefault();
            Debug.Log($"[CaurisManager] Reset to default. Balance: {Balance}");
        }
    }
}
