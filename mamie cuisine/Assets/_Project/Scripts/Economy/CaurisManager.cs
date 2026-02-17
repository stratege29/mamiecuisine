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
        /// Server-authoritative balance. -1 means no server data received yet.
        /// When >= 0, this value takes precedence over PlayerPrefs.
        /// </summary>
        private static int _serverBalance = -1;

        /// <summary>
        /// Current cauris balance.
        /// If server balance is set (>= 0), returns server balance.
        /// Otherwise returns PlayerPrefs value (CAURIS_WELCOME_GIFT on first access).
        /// </summary>
        public static int Balance
        {
            get
            {
                if (_serverBalance >= 0)
                    return _serverBalance;
                return PlayerPrefs.GetInt(CAURIS_KEY, GameConstants.CAURIS_WELCOME_GIFT);
            }
            private set
            {
                PlayerPrefs.SetInt(CAURIS_KEY, value);
                PlayerPrefs.Save();
                // Also update server balance cache if it was previously set
                if (_serverBalance >= 0)
                    _serverBalance = value;
            }
        }

        /// <summary>
        /// Sets the server-authoritative balance and also caches to PlayerPrefs.
        /// Called by CloudSaveManager after fetching server state or receiving server responses.
        /// </summary>
        /// <param name="balance">The authoritative balance from the server.</param>
        public static void SetServerBalance(int balance)
        {
            _serverBalance = balance;
            PlayerPrefs.SetInt(CAURIS_KEY, balance);
            PlayerPrefs.Save();
            Debug.Log($"[CaurisManager] Server balance set: {balance}");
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

            // Queue sync if the source isn't already handled by a specific sync flow
            // (LevelReward is synced via GameSessionService, DailyLogin via DailyRewardManager, etc.)
            // Generic earn sources get queued here
            if (!source.StartsWith("LevelReward") && !source.StartsWith("DailyLogin") &&
                !source.StartsWith("CreditMamie") && source != "LegacySet")
            {
                PublishSyncRequest(source, amount, newBalance);
            }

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

            // Queue sync for purchase-type spending
            if (source.StartsWith("PowerUpPurchase"))
            {
                PublishSyncRequest(source, -amount, newBalance);
            }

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
            _serverBalance = -1;
            PlayerPrefs.DeleteKey(CAURIS_KEY);
            PlayerPrefs.Save();
            TransactionLog.ResetToDefault();
            Debug.Log($"[CaurisManager] Reset to default. Balance: {Balance}");
        }

        /// <summary>
        /// Publishes an economy sync request event for CloudSaveManager to pick up.
        /// Uses GameEvents as a bridge to avoid Economy -> Network assembly dependency.
        /// </summary>
        private static void PublishSyncRequest(string source, int amount, int newBalance)
        {
            // SyncActionType.Purchase = 1 (generic economy action)
            string payload = $"{{\"source\":\"{source}\",\"amount\":{amount},\"new_balance\":{newBalance}}}";
            GameEvents.Publish(new GameEvents.EconomySyncRequestEvent
            {
                ActionType = 1, // SyncActionType.Purchase
                Payload = payload
            });
        }
    }
}
