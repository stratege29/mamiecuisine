using NUnit.Framework;
using UnityEngine;
using MamieCuisine.Economy;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// Unit tests for TransactionLog.
    /// Tests transaction recording, retrieval, capping at 100 entries, and timestamp injection.
    /// </summary>
    [TestFixture]
    public class TransactionLogTests
    {
        private System.Func<long> _originalGetTimestamp;

        [SetUp]
        public void SetUp()
        {
            TransactionLog.ResetToDefault();
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();

            // Store original timestamp func
            _originalGetTimestamp = TransactionLog._getTimestamp;
        }

        [TearDown]
        public void TearDown()
        {
            // Restore original timestamp func
            TransactionLog._getTimestamp = _originalGetTimestamp;
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
        }

        // =========================
        // Record and Retrieve Tests
        // =========================

        [Test]
        public void Record_AddsEntry_GetRecentReturnsIt()
        {
            TransactionLog.Record("Earn", 100, 600, "test_source");

            var recent = TransactionLog.GetRecent(1);

            Assert.AreEqual(1, recent.Count, "Should have 1 transaction");
            Assert.AreEqual("Earn", recent[0].Type, "Type should be Earn");
            Assert.AreEqual(100, recent[0].Amount, "Amount should be 100");
            Assert.AreEqual(600, recent[0].BalanceAfter, "Balance after should be 600");
            Assert.AreEqual("test_source", recent[0].Source, "Source should match");
        }

        [Test]
        public void GetRecent_ReturnsLastN()
        {
            // Record 5 transactions
            for (int i = 1; i <= 5; i++)
            {
                TransactionLog.Record("Earn", i * 10, 500 + (i * 10), $"source_{i}");
            }

            var recent = TransactionLog.GetRecent(3);

            Assert.AreEqual(3, recent.Count, "Should return last 3 transactions");
            // Most recent should be last (GetRecent returns newest last)
            Assert.AreEqual("source_5", recent[2].Source, "Last should be most recent (source_5)");
            Assert.AreEqual("source_4", recent[1].Source, "Second should be source_4");
            Assert.AreEqual("source_3", recent[0].Source, "First should be source_3");
        }

        [Test]
        public void Record_CapsAt100Entries()
        {
            // Record 120 transactions
            for (int i = 1; i <= 120; i++)
            {
                TransactionLog.Record("Earn", i, 500 + i, $"source_{i}");
            }

            int totalRecords = TransactionLog.GetTotalRecords();

            Assert.AreEqual(100, totalRecords, "Transaction log should cap at 100 entries");

            var recent = TransactionLog.GetRecent(1);
            Assert.AreEqual("source_120", recent[0].Source, "Most recent should be source_120");
        }

        [Test]
        public void Clear_EmptiesLog()
        {
            TransactionLog.Record("Earn", 100, 600, "test");
            TransactionLog.Record("Spend", -50, 550, "test2");

            TransactionLog.Clear();

            Assert.AreEqual(0, TransactionLog.GetTotalRecords(), "Log should be empty after clear");
            var recent = TransactionLog.GetRecent(10);
            Assert.AreEqual(0, recent.Count, "GetRecent should return empty list");
        }

        [Test]
        public void Record_UsesCorrectTimestamp()
        {
            long fakeTimestamp = 1234567890L;
            TransactionLog._getTimestamp = () => fakeTimestamp;

            TransactionLog.Record("Earn", 100, 600, "test");

            var recent = TransactionLog.GetRecent(1);
            Assert.AreEqual(fakeTimestamp, recent[0].Timestamp,
                "Transaction should use injected timestamp");
        }
    }
}
