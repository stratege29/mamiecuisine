using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Economy;

namespace MamieCuisine.Tests.EditMode
{
    /// <summary>
    /// Task 18.5.5 - Offline sync readiness tests.
    /// Verifies that the event bus has the necessary offline/save event types,
    /// and that CaurisManager records transactions locally for later sync.
    ///
    /// These are structural/behavioural tests — no network calls are made.
    /// Run via: Window > General > Test Runner > EditMode.
    /// </summary>
    [TestFixture]
    public class Sprint18_OfflineSyncTests
    {
        // ---------------------------------------------------------------
        // Setup and teardown
        // ---------------------------------------------------------------

        [SetUp]
        public void SetUp()
        {
            GameEvents.ClearAll();
            // Reset cauris and transaction log to a clean state before each test
            CaurisManager.ResetToDefault();
            TransactionLog.ResetToDefault();
        }

        [TearDown]
        public void TearDown()
        {
            GameEvents.ClearAll();
            CaurisManager.ResetToDefault();
            TransactionLog.ResetToDefault();
        }

        // ---------------------------------------------------------------
        // Test 1 — OfflineActionQueue proxy: GameEvents has CloudSyncStartedEvent
        //          and CloudSyncCompletedEvent with a QueuedActionsRemaining field.
        //
        //          These events represent the offline action queue lifecycle:
        //          the queue fills while offline and drains on reconnect.
        // ---------------------------------------------------------------

        [Test]
        public void OfflineActionQueue_EventClass_Exists()
        {
            // Verify CloudSyncStartedEvent is a usable type
            var startedEvt = new GameEvents.CloudSyncStartedEvent();
            Assert.IsNotNull(startedEvt,
                "GameEvents.CloudSyncStartedEvent must exist to represent offline queue drain start.");

            // Verify CloudSyncCompletedEvent carries the queue depth field
            var completedEvt = new GameEvents.CloudSyncCompletedEvent
            {
                Success                = true,
                QueuedActionsRemaining = 0
            };
            Assert.IsTrue(completedEvt.Success,
                "CloudSyncCompletedEvent.Success field must be settable.");
            Assert.AreEqual(0, completedEvt.QueuedActionsRemaining,
                "CloudSyncCompletedEvent.QueuedActionsRemaining must be settable to 0 (queue empty).");

            // Verify non-zero QueuedActionsRemaining represents a partial sync (still offline)
            var partialEvt = new GameEvents.CloudSyncCompletedEvent
            {
                Success                = false,
                QueuedActionsRemaining = 3
            };
            Assert.IsFalse(partialEvt.Success,
                "CloudSyncCompletedEvent with partial sync should have Success=false.");
            Assert.AreEqual(3, partialEvt.QueuedActionsRemaining,
                "CloudSyncCompletedEvent.QueuedActionsRemaining must carry the residual queue count.");

            // Verify ConnectionStateChangedEvent for online/offline detection
            var connectionEvt = new GameEvents.ConnectionStateChangedEvent { IsOnline = false };
            Assert.IsFalse(connectionEvt.IsOnline,
                "ConnectionStateChangedEvent.IsOnline must be settable to false (offline mode).");

            // Verify EconomySyncRequestEvent carries action type and JSON payload
            var syncReqEvt = new GameEvents.EconomySyncRequestEvent
            {
                ActionType = 0, // LevelEnd
                Payload    = "{\"level\":5,\"stars\":3}"
            };
            Assert.AreEqual(0, syncReqEvt.ActionType,
                "EconomySyncRequestEvent.ActionType must be settable to 0 (LevelEnd).");
            Assert.IsFalse(string.IsNullOrEmpty(syncReqEvt.Payload),
                "EconomySyncRequestEvent.Payload must accept a non-empty JSON string.");
        }

        // ---------------------------------------------------------------
        // Test 2 — CloudSaveManager proxy: GameEvents has save-related events.
        //          Verifies the event bus has the full Sprint 15 cloud save surface.
        // ---------------------------------------------------------------

        [Test]
        public void CloudSaveManager_EventClass_Exists()
        {
            // --- CloudSyncStartedEvent publish/subscribe round-trip ---
            bool syncStartedReceived = false;
            void OnSyncStarted(GameEvents.CloudSyncStartedEvent e) { syncStartedReceived = true; }

            GameEvents.Subscribe<GameEvents.CloudSyncStartedEvent>(OnSyncStarted);
            GameEvents.Publish(new GameEvents.CloudSyncStartedEvent());
            GameEvents.Unsubscribe<GameEvents.CloudSyncStartedEvent>(OnSyncStarted);

            Assert.IsTrue(syncStartedReceived,
                "CloudSyncStartedEvent must be publishable and receivable via GameEvents.");

            // --- CloudSyncCompletedEvent round-trip with data integrity ---
            GameEvents.CloudSyncCompletedEvent receivedCompleted = default;
            void OnSyncCompleted(GameEvents.CloudSyncCompletedEvent e) { receivedCompleted = e; }

            GameEvents.Subscribe<GameEvents.CloudSyncCompletedEvent>(OnSyncCompleted);
            GameEvents.Publish(new GameEvents.CloudSyncCompletedEvent
            {
                Success                = true,
                QueuedActionsRemaining = 2
            });
            GameEvents.Unsubscribe<GameEvents.CloudSyncCompletedEvent>(OnSyncCompleted);

            Assert.IsTrue(receivedCompleted.Success,
                "CloudSyncCompletedEvent.Success must survive the publish/subscribe round-trip.");
            Assert.AreEqual(2, receivedCompleted.QueuedActionsRemaining,
                "CloudSyncCompletedEvent.QueuedActionsRemaining must survive the round-trip.");

            // --- ConnectionStateChangedEvent round-trip ---
            bool wasOnline = true;
            void OnConnectionChanged(GameEvents.ConnectionStateChangedEvent e) { wasOnline = e.IsOnline; }

            GameEvents.Subscribe<GameEvents.ConnectionStateChangedEvent>(OnConnectionChanged);
            GameEvents.Publish(new GameEvents.ConnectionStateChangedEvent { IsOnline = false });
            GameEvents.Unsubscribe<GameEvents.ConnectionStateChangedEvent>(OnConnectionChanged);

            Assert.IsFalse(wasOnline,
                "ConnectionStateChangedEvent must correctly signal offline state (IsOnline=false).");

            // --- AccountLinkPromptEvent round-trip ---
            int receivedPlayerLevel = -1;
            void OnAccountLink(GameEvents.AccountLinkPromptEvent e) { receivedPlayerLevel = e.PlayerLevel; }

            GameEvents.Subscribe<GameEvents.AccountLinkPromptEvent>(OnAccountLink);
            GameEvents.Publish(new GameEvents.AccountLinkPromptEvent { PlayerLevel = 5 });
            GameEvents.Unsubscribe<GameEvents.AccountLinkPromptEvent>(OnAccountLink);

            Assert.AreEqual(5, receivedPlayerLevel,
                "AccountLinkPromptEvent.PlayerLevel must survive the publish/subscribe round-trip.");
        }

        // ---------------------------------------------------------------
        // Test 3 — CaurisManager records transactions locally in TransactionLog
        //          so they can be replayed to the server after reconnect.
        // ---------------------------------------------------------------

        [Test]
        public void CaurisManager_TracksTransactionsLocally()
        {
            // Verify the log starts empty after reset
            int initialCount = TransactionLog.GetTotalRecords();
            Assert.AreEqual(0, initialCount,
                "TransactionLog should be empty after ResetToDefault(). " +
                $"Found {initialCount} record(s).");

            // Earn operation should produce one transaction record
            CaurisManager.Earn(100, "TestEarn");
            int afterEarn = TransactionLog.GetTotalRecords();
            Assert.AreEqual(1, afterEarn,
                $"TransactionLog should have 1 record after CaurisManager.Earn. Found {afterEarn}.");

            // Spend operation should produce another record
            CaurisManager.Spend(50, "TestSpend");
            int afterSpend = TransactionLog.GetTotalRecords();
            Assert.AreEqual(2, afterSpend,
                $"TransactionLog should have 2 records after CaurisManager.Spend. Found {afterSpend}.");

            // Verify the transaction records have correct sign convention
            var records = TransactionLog.GetRecent(2);

            Assert.AreEqual(2, records.Count,
                "GetRecent(2) should return exactly 2 records.");

            // First record: earn (positive delta)
            TransactionRecord earnRecord = records[0];
            Assert.Greater(earnRecord.Amount, 0,
                $"Earn transaction should have a positive Amount. Found: {earnRecord.Amount}.");
            Assert.AreEqual("TestEarn", earnRecord.Source,
                "Earn transaction Source should match the source string passed to CaurisManager.Earn.");

            // Second record: spend (negative delta)
            TransactionRecord spendRecord = records[1];
            Assert.Less(spendRecord.Amount, 0,
                $"Spend transaction should have a negative Amount. Found: {spendRecord.Amount}.");
            Assert.AreEqual("TestSpend", spendRecord.Source,
                "Spend transaction Source should match the source string passed to CaurisManager.Spend.");

            // Verify balances are monotonically consistent
            Assert.Greater(earnRecord.BalanceAfter, 0,
                "Balance after Earn must be positive.");
            Assert.Less(spendRecord.BalanceAfter, earnRecord.BalanceAfter,
                "Balance after Spend must be less than balance after Earn.");

            // Verify timestamps are non-zero (records have a real UTC timestamp)
            Assert.Greater(earnRecord.Timestamp, 0L,
                "Earn transaction Timestamp must be a positive Unix epoch value.");
            Assert.Greater(spendRecord.Timestamp, 0L,
                "Spend transaction Timestamp must be a positive Unix epoch value.");
        }

        // ---------------------------------------------------------------
        // Test 4 — TransactionLog enforces MAX_RECORDS cap (100 entries)
        //          to prevent unbounded PlayerPrefs growth on budget phones.
        // ---------------------------------------------------------------

        [Test]
        public void TransactionLog_IsCapped_At100Records()
        {
            const int OVER_CAP = 110;

            for (int i = 0; i < OVER_CAP; i++)
                TransactionLog.Record($"Type_{i}", i, i * 10, $"Source_{i}");

            int totalRecords = TransactionLog.GetTotalRecords();

            Assert.LessOrEqual(totalRecords, 100,
                $"TransactionLog should cap at 100 records to protect PlayerPrefs on budget phones. " +
                $"Found {totalRecords} records after {OVER_CAP} inserts.");

            // GetRecent returns at most what is stored
            var recent = TransactionLog.GetRecent(20);
            Assert.LessOrEqual(recent.Count, 20,
                "GetRecent(20) should return no more than 20 records.");
        }

        // ---------------------------------------------------------------
        // Test 5 — EconomySyncRequestEvent is published on generic earn
        //          so CloudSaveManager can queue it for server replay.
        // ---------------------------------------------------------------

        [Test]
        public void CaurisManager_Earn_PublishesSyncRequest_ForGenericSources()
        {
            int syncEventsReceived = 0;
            string lastPayload = null;

            void OnSyncRequest(GameEvents.EconomySyncRequestEvent e)
            {
                syncEventsReceived++;
                lastPayload = e.Payload;
            }

            GameEvents.Subscribe<GameEvents.EconomySyncRequestEvent>(OnSyncRequest);

            // "AdReward" is a generic source — should trigger EconomySyncRequestEvent
            CaurisManager.Earn(50, "AdReward");

            GameEvents.Unsubscribe<GameEvents.EconomySyncRequestEvent>(OnSyncRequest);

            Assert.AreEqual(1, syncEventsReceived,
                "CaurisManager.Earn with a generic source must publish exactly one EconomySyncRequestEvent.");

            Assert.IsFalse(string.IsNullOrEmpty(lastPayload),
                "EconomySyncRequestEvent.Payload must not be empty — it is required for server replay.");
        }
    }
}
