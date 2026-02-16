using System;
using System.Collections.Generic;
using UnityEngine;

namespace MamieCuisine.Economy
{
    /// <summary>
    /// Represents a single cauris transaction record.
    /// Used for economy debugging, analytics, and player support.
    /// </summary>
    [Serializable]
    public class TransactionRecord
    {
        /// <summary>Transaction type: "LevelReward", "MarketBudget", "PowerUpPurchase", "DailyLogin", "CreditMamie", etc.</summary>
        public string Type;

        /// <summary>Amount of cauris (positive = earn, negative = spend).</summary>
        public int Amount;

        /// <summary>Cauris balance after this transaction was applied.</summary>
        public int BalanceAfter;

        /// <summary>Additional context (e.g., power-up name, level number).</summary>
        public string Source;

        /// <summary>UTC timestamp when transaction occurred (Unix epoch seconds).</summary>
        public long Timestamp;
    }

    /// <summary>
    /// Persistent transaction log for all cauris operations.
    /// Stores the most recent 100 transactions in PlayerPrefs.
    /// Useful for debugging economy issues and generating analytics events.
    /// </summary>
    public static class TransactionLog
    {
        private const string LOG_KEY = "CaurisTransactionLog";
        private const int MAX_RECORDS = 100;

        [Serializable]
        private class TransactionData
        {
            public List<TransactionRecord> records = new List<TransactionRecord>();
        }

        private static TransactionData _data;

        /// <summary>
        /// Timestamp provider for testing. Defaults to UTC now.
        /// Override in tests to control time-based behavior.
        /// </summary>
        internal static Func<long> _getTimestamp = () => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        /// <summary>
        /// Records a new transaction to the log.
        /// Automatically trims to MAX_RECORDS to prevent unbounded growth.
        /// </summary>
        /// <param name="type">Transaction type (e.g., "LevelReward", "PowerUpPurchase").</param>
        /// <param name="amount">Cauris amount (positive = earn, negative = spend).</param>
        /// <param name="balanceAfter">Cauris balance after this transaction.</param>
        /// <param name="source">Additional context (e.g., power-up name, level number).</param>
        public static void Record(string type, int amount, int balanceAfter, string source)
        {
            EnsureLoaded();
            var record = new TransactionRecord
            {
                Type = type,
                Amount = amount,
                BalanceAfter = balanceAfter,
                Source = source,
                Timestamp = _getTimestamp()
            };
            _data.records.Add(record);

            // Trim to max to prevent unbounded growth
            while (_data.records.Count > MAX_RECORDS)
                _data.records.RemoveAt(0);

            Save();
        }

        /// <summary>
        /// Returns the most recent N transactions (newest last).
        /// </summary>
        /// <param name="count">Number of records to retrieve (default 20).</param>
        /// <returns>List of recent transactions (newest last).</returns>
        public static List<TransactionRecord> GetRecent(int count = 20)
        {
            EnsureLoaded();
            int start = Mathf.Max(0, _data.records.Count - count);
            return _data.records.GetRange(start, _data.records.Count - start);
        }

        /// <summary>
        /// Returns the total number of transactions currently stored.
        /// </summary>
        public static int GetTotalRecords()
        {
            EnsureLoaded();
            return _data.records.Count;
        }

        /// <summary>
        /// Clears all transaction records from memory.
        /// Use ResetToDefault() to also clear persistent storage.
        /// </summary>
        public static void Clear()
        {
            _data = new TransactionData();
            Save();
        }

        /// <summary>
        /// Resets the transaction log to empty state (for testing).
        /// Clears both memory and PlayerPrefs storage.
        /// </summary>
        public static void ResetToDefault()
        {
            PlayerPrefs.DeleteKey(LOG_KEY);
            PlayerPrefs.Save();
            _data = null;
        }

        private static void EnsureLoaded()
        {
            if (_data != null) return;

            string json = PlayerPrefs.GetString(LOG_KEY, "");
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    _data = JsonUtility.FromJson<TransactionData>(json);
                }
                catch
                {
                    Debug.LogWarning("[TransactionLog] Failed to parse log data, resetting to empty.");
                    _data = new TransactionData();
                }
            }
            else
            {
                _data = new TransactionData();
            }
        }

        private static void Save()
        {
            if (_data == null) return;
            string json = JsonUtility.ToJson(_data);
            PlayerPrefs.SetString(LOG_KEY, json);
            PlayerPrefs.Save();
        }
    }
}
