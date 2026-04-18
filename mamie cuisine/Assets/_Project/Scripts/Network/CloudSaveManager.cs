using System;
using System.Collections;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Economy;

namespace MamieCuisine.Network
{
    /// <summary>
    /// Singleton MonoBehaviour that orchestrates all client-server synchronization.
    /// Handles connectivity checking, offline queue replay, server state fetching,
    /// and conflict resolution (server-authoritative for economy, max for stars).
    ///
    /// Sprint 15: Cloud Save integration.
    /// </summary>
    public class CloudSaveManager : MonoBehaviour
    {
        #region Singleton

        private static CloudSaveManager _instance;
        public static CloudSaveManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject go = new GameObject("CloudSaveManager");
                    _instance = go.AddComponent<CloudSaveManager>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        #endregion

        #region Configuration

        [Header("Configuration")]
        [SerializeField] private float _connectivityCheckInterval = 10f;
        [SerializeField] private int _maxRetryCount = 5;
        [SerializeField] private float _replayDelayBetweenActions = 0.5f;

        #endregion

        #region State

        /// <summary>
        /// Whether the server is currently reachable.
        /// </summary>
        public bool IsOnline { get; private set; }

        /// <summary>
        /// Whether a sync operation is currently in progress.
        /// </summary>
        public bool IsSyncing { get; private set; }

        private OfflineActionQueue _offlineQueue;
        private bool _wasOnline;
        private Coroutine _connectivityCoroutine;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);

            _offlineQueue = new OfflineActionQueue();
        }

        private void Start()
        {
            _connectivityCoroutine = StartCoroutine(ConnectivityCheckLoop());

            // Subscribe to economy sync request events
            GameEvents.Subscribe<GameEvents.EconomySyncRequestEvent>(OnEconomySyncRequest);
        }

        private void OnDestroy()
        {
            GameEvents.Unsubscribe<GameEvents.EconomySyncRequestEvent>(OnEconomySyncRequest);

            if (_connectivityCoroutine != null)
            {
                StopCoroutine(_connectivityCoroutine);
            }
        }

        #endregion

        #region Public API

        /// <summary>
        /// Syncs a level result to the server. Called from LevelFlowManager on victory/defeat.
        /// If online, sends immediately; if offline, queues for later replay.
        /// </summary>
        /// <param name="levelNumber">The level number completed.</param>
        /// <param name="score">Total score achieved.</param>
        /// <param name="stars">Stars earned (0-3).</param>
        /// <param name="success">Whether the level was completed successfully.</param>
        /// <param name="sessionId">The game session ID.</param>
        public void SyncLevelResult(int levelNumber, int score, int stars, bool success, string sessionId)
        {
            var payload = new LevelEndPayload
            {
                session_id = sessionId ?? "",
                status = success ? "victory" : "defeat",
                kitchen_score = score,
                stars_earned = stars,
                dishes_produced = 0,
                market_budget_spent = 0,
                duration_seconds = 0
            };

            var action = new SyncAction
            {
                Type = SyncActionType.LevelEnd,
                Payload = JsonUtility.ToJson(payload),
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            };

            if (IsOnline)
            {
                StartCoroutine(SendLevelEnd(action));
            }
            else
            {
                _offlineQueue.Enqueue(action);
                Debug.Log($"[CloudSaveManager] Level result queued offline: Level {levelNumber}, Stars {stars}");
            }
        }

        /// <summary>
        /// Queues an economy action for sync. If online, sends immediately;
        /// if offline, queues for later replay.
        /// Called via GameEvents from economy managers.
        /// </summary>
        /// <param name="type">The type of sync action.</param>
        /// <param name="payload">JSON-serialized payload.</param>
        public void QueueEconomyAction(SyncActionType type, string payload)
        {
            var action = new SyncAction
            {
                Type = type,
                Payload = payload,
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            };

            if (IsOnline)
            {
                StartCoroutine(SendEconomyAction(action));
            }
            else
            {
                _offlineQueue.Enqueue(action);
                Debug.Log($"[CloudSaveManager] Economy action queued offline: {type}");
            }
        }

        #endregion

        #region Event Handlers

        /// <summary>
        /// Handles economy sync request events published by economy managers.
        /// This allows Economy assembly to communicate with Network assembly
        /// without a direct assembly reference (uses Core events as bridge).
        /// </summary>
        private void OnEconomySyncRequest(GameEvents.EconomySyncRequestEvent evt)
        {
            QueueEconomyAction((SyncActionType)evt.ActionType, evt.Payload);
        }

        #endregion

        #region Connectivity

        /// <summary>
        /// Periodically checks server connectivity by pinging the health endpoint.
        /// On reconnect, triggers offline queue replay and server state fetch.
        /// </summary>
        private IEnumerator ConnectivityCheckLoop()
        {
            // Initial delay to let the app finish bootstrapping
            yield return new WaitForSeconds(2f);

            while (true)
            {
                bool previousOnline = IsOnline;

                // Use a callback-based health check
                bool healthCheckComplete = false;
                bool healthCheckResult = false;

                NetworkManager.Instance.HealthCheck((success) =>
                {
                    healthCheckResult = success;
                    healthCheckComplete = true;
                });

                // Wait for health check to complete (with timeout)
                float timeout = 5f;
                float elapsed = 0f;
                while (!healthCheckComplete && elapsed < timeout)
                {
                    elapsed += Time.deltaTime;
                    yield return null;
                }

                IsOnline = healthCheckResult;

                // Detect state change
                if (IsOnline != _wasOnline)
                {
                    Debug.Log($"[CloudSaveManager] Connection state changed: {(_wasOnline ? "Online" : "Offline")} -> {(IsOnline ? "Online" : "Offline")}");

                    GameEvents.Publish(new GameEvents.ConnectionStateChangedEvent
                    {
                        IsOnline = IsOnline
                    });

                    // On reconnect: replay queued actions then fetch server state
                    if (IsOnline && !_wasOnline)
                    {
                        StartCoroutine(OnReconnected());
                    }
                }

                _wasOnline = IsOnline;

                yield return new WaitForSeconds(_connectivityCheckInterval);
            }
        }

        /// <summary>
        /// Called when connectivity is restored after being offline.
        /// Replays queued actions in order, then fetches authoritative server state.
        /// </summary>
        private IEnumerator OnReconnected()
        {
            Debug.Log("[CloudSaveManager] Reconnected! Starting sync...");

            // Replay offline queue first
            yield return ReplayOfflineQueue();

            // Then fetch server state to reconcile
            yield return FetchServerState();
        }

        #endregion

        #region Offline Queue Replay

        /// <summary>
        /// Replays all queued offline actions in FIFO order.
        /// Each action is sent to the appropriate server endpoint.
        /// Failed actions are re-queued with incremented retry count.
        /// </summary>
        private IEnumerator ReplayOfflineQueue()
        {
            if (!_offlineQueue.HasPending())
            {
                Debug.Log("[CloudSaveManager] No offline actions to replay");
                yield break;
            }

            IsSyncing = true;
            GameEvents.Publish(new GameEvents.CloudSyncStartedEvent());

            int totalActions = _offlineQueue.Count;
            int replayed = 0;
            Debug.Log($"[CloudSaveManager] Replaying {totalActions} offline actions...");

            while (_offlineQueue.HasPending())
            {
                SyncAction action = _offlineQueue.Peek();

                if (action.RetryCount >= _maxRetryCount)
                {
                    Debug.LogWarning($"[CloudSaveManager] Action {action.Type} exceeded max retries ({_maxRetryCount}). Discarding.");
                    _offlineQueue.Dequeue();
                    continue;
                }

                bool success = false;
                bool requestComplete = false;

                // Route action to appropriate handler
                switch (action.Type)
                {
                    case SyncActionType.LevelEnd:
                        StartCoroutine(SendLevelEndAndWait(action, (result) =>
                        {
                            success = result;
                            requestComplete = true;
                        }));
                        break;

                    case SyncActionType.DailyReward:
                    case SyncActionType.CreditMamie:
                    case SyncActionType.Purchase:
                    case SyncActionType.AdReward:
                    case SyncActionType.IAPReceipt:
                    case SyncActionType.VipDailyBonus:
                    case SyncActionType.VipWeeklyLegendary:
                    case SyncActionType.CinetPayInitiate:
                        StartCoroutine(SendEconomyActionAndWait(action, (result) =>
                        {
                            success = result;
                            requestComplete = true;
                        }));
                        break;

                    default:
                        Debug.LogWarning($"[CloudSaveManager] Unknown action type: {action.Type}. Discarding.");
                        _offlineQueue.Dequeue();
                        continue;
                }

                // Wait for request to complete
                float timeout = 15f;
                float elapsed = 0f;
                while (!requestComplete && elapsed < timeout)
                {
                    elapsed += Time.deltaTime;
                    yield return null;
                }

                if (success)
                {
                    _offlineQueue.Dequeue();
                    replayed++;
                    Debug.Log($"[CloudSaveManager] Replayed action {replayed}/{totalActions}: {action.Type}");
                }
                else
                {
                    // Increment retry count and stop replay (will retry on next connectivity check)
                    action.RetryCount++;
                    Debug.LogWarning($"[CloudSaveManager] Failed to replay {action.Type}. Retry {action.RetryCount}/{_maxRetryCount}");
                    break;
                }

                yield return new WaitForSeconds(_replayDelayBetweenActions);
            }

            IsSyncing = false;
            GameEvents.Publish(new GameEvents.CloudSyncCompletedEvent
            {
                Success = !_offlineQueue.HasPending(),
                QueuedActionsRemaining = _offlineQueue.Count
            });

            Debug.Log($"[CloudSaveManager] Replay complete. {replayed} actions replayed. {_offlineQueue.Count} remaining.");
        }

        #endregion

        #region Server State Fetch

        /// <summary>
        /// Fetches the authoritative player state from GET /player/me.
        /// Reconciles with local state: economy uses server values, stars use max(local, server).
        /// </summary>
        private IEnumerator FetchServerState()
        {
            Debug.Log("[CloudSaveManager] Fetching server state...");

            bool requestComplete = false;
            bool requestSuccess = false;
            string responseBody = null;

            NetworkManager.Instance.Get("/player/me", (success, response) =>
            {
                requestSuccess = success;
                responseBody = response;
                requestComplete = true;
            }, useAuth: true);

            // Wait for request
            float timeout = 10f;
            float elapsed = 0f;
            while (!requestComplete && elapsed < timeout)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            if (requestSuccess && !string.IsNullOrEmpty(responseBody))
            {
                try
                {
                    var playerData = JsonUtility.FromJson<PlayerData>(responseBody);

                    if (string.IsNullOrEmpty(playerData?.id))
                    {
                        // Try as LoginResponse envelope ({"player": {...}})
                        var envelope = JsonUtility.FromJson<LoginResponse>(responseBody);
                        if (envelope?.player != null && !string.IsNullOrEmpty(envelope.player.id))
                            playerData = envelope.player;
                    }

                    ReconcileWithServerState(playerData);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[CloudSaveManager] Failed to parse server state: {e.Message}");
                }
            }
            else
            {
                Debug.LogWarning("[CloudSaveManager] Failed to fetch server state");
            }
        }

        /// <summary>
        /// Reconciles local state with server state.
        /// Economy: server wins (overwrite local CaurisManager).
        /// Stars: max(local, server) per level.
        /// </summary>
        /// <param name="serverData">Player data from the server.</param>
        private void ReconcileWithServerState(PlayerData serverData)
        {
            if (serverData == null)
            {
                Debug.LogWarning("[CloudSaveManager] Server data is null, skipping reconciliation");
                return;
            }

            // Economy: server is authoritative
            CaurisManager.SetServerBalance(serverData.cauris_balance);
            Debug.Log($"[CloudSaveManager] Server balance applied: {serverData.cauris_balance} cauris");

            // Stars/progression: use max(local, server)
            if (LevelManager.HasInstance)
            {
                int localLevel = LevelManager.Instance.HighestUnlockedLevel;
                int serverLevel = serverData.current_level;
                if (serverLevel > localLevel)
                {
                    // Server has more progress - record a result to advance progression
                    // RecordLevelResult with 1 star unlocks the next level
                    for (int lvl = localLevel; lvl < serverLevel; lvl++)
                    {
                        int existingStars = LevelManager.Instance.GetBestStars(lvl);
                        if (existingStars == 0)
                        {
                            LevelManager.Instance.RecordLevelResult(lvl, 0, 1);
                        }
                    }
                    Debug.Log($"[CloudSaveManager] Server progression applied: level {serverLevel} (local was {localLevel})");
                }
            }

            Debug.Log("[CloudSaveManager] State reconciliation complete");
        }

        #endregion

        #region Send Actions

        /// <summary>
        /// Sends a level end action to POST /game/end.
        /// </summary>
        private IEnumerator SendLevelEnd(SyncAction action)
        {
            var payload = JsonUtility.FromJson<LevelEndPayload>(action.Payload);

            bool requestComplete = false;

            NetworkManager.Instance.Post("/game/end", payload, (success, response) =>
            {
                if (success)
                {
                    try
                    {
                        var endResponse = JsonUtility.FromJson<EndGameResponse>(response);
                        // Update local balance from server response
                        CaurisManager.SetServerBalance(endResponse.new_balance);
                        Debug.Log($"[CloudSaveManager] Level end synced. New balance: {endResponse.new_balance}");
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning($"[CloudSaveManager] Failed to parse EndGameResponse: {e.Message}");
                    }
                }
                else
                {
                    Debug.LogWarning($"[CloudSaveManager] Failed to sync level end: {response}");
                }
                requestComplete = true;
            }, useAuth: true);

            while (!requestComplete) yield return null;
        }

        /// <summary>
        /// Sends a level end action and reports success/failure via callback.
        /// Used during offline queue replay.
        /// </summary>
        private IEnumerator SendLevelEndAndWait(SyncAction action, Action<bool> callback)
        {
            var payload = JsonUtility.FromJson<LevelEndPayload>(action.Payload);

            bool requestComplete = false;
            bool requestSuccess = false;

            NetworkManager.Instance.Post("/game/end", payload, (success, response) =>
            {
                requestSuccess = success;
                if (success)
                {
                    try
                    {
                        var endResponse = JsonUtility.FromJson<EndGameResponse>(response);
                        CaurisManager.SetServerBalance(endResponse.new_balance);
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning($"[CloudSaveManager] Failed to parse EndGameResponse: {e.Message}");
                    }
                }
                requestComplete = true;
            }, useAuth: true);

            while (!requestComplete) yield return null;
            callback?.Invoke(requestSuccess);
        }

        /// <summary>
        /// Sends an economy action to the appropriate endpoint.
        /// </summary>
        private IEnumerator SendEconomyAction(SyncAction action)
        {
            bool requestComplete = false;

            string endpoint = GetEndpointForActionType(action.Type);
            if (string.IsNullOrEmpty(endpoint))
            {
                Debug.LogWarning($"[CloudSaveManager] No endpoint for action type: {action.Type}");
                yield break;
            }

            // Parse payload based on type
            object payloadObj = ParsePayloadForType(action);

            NetworkManager.Instance.Post(endpoint, payloadObj, (success, response) =>
            {
                if (success)
                {
                    HandleEconomyResponse(action.Type, response);
                    Debug.Log($"[CloudSaveManager] Economy action synced: {action.Type}");
                }
                else
                {
                    Debug.LogWarning($"[CloudSaveManager] Failed to sync economy action {action.Type}: {response}");
                }
                requestComplete = true;
            }, useAuth: true);

            while (!requestComplete) yield return null;
        }

        /// <summary>
        /// Sends an economy action and reports success/failure via callback.
        /// Used during offline queue replay.
        /// </summary>
        private IEnumerator SendEconomyActionAndWait(SyncAction action, Action<bool> callback)
        {
            bool requestComplete = false;
            bool requestSuccess = false;

            string endpoint = GetEndpointForActionType(action.Type);
            if (string.IsNullOrEmpty(endpoint))
            {
                callback?.Invoke(false);
                yield break;
            }

            object payloadObj = ParsePayloadForType(action);

            NetworkManager.Instance.Post(endpoint, payloadObj, (success, response) =>
            {
                requestSuccess = success;
                if (success)
                {
                    HandleEconomyResponse(action.Type, response);
                }
                requestComplete = true;
            }, useAuth: true);

            while (!requestComplete) yield return null;
            callback?.Invoke(requestSuccess);
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Returns the API endpoint for a given sync action type.
        /// </summary>
        private string GetEndpointForActionType(SyncActionType type)
        {
            return type switch
            {
                SyncActionType.LevelEnd => "/game/end",
                SyncActionType.Purchase => "/economy/purchase",
                SyncActionType.DailyReward => "/economy/daily-reward/claim",
                SyncActionType.CreditMamie => "/economy/credit-mamie",
                SyncActionType.AdReward => "/economy/ad-reward",
                SyncActionType.IAPReceipt => "/iap/validate",
                SyncActionType.VipDailyBonus => "/vip/claim-daily",
                SyncActionType.VipWeeklyLegendary => "/vip/claim-legendary",
                SyncActionType.CinetPayInitiate => "/cinetpay/initiate",
                _ => null
            };
        }

        /// <summary>
        /// Parses the JSON payload string back into an object for NetworkManager.
        /// Since NetworkManager re-serializes with JsonUtility.ToJson, we wrap it
        /// in a helper that preserves the original JSON.
        /// </summary>
        private object ParsePayloadForType(SyncAction action)
        {
            switch (action.Type)
            {
                case SyncActionType.LevelEnd:
                    return JsonUtility.FromJson<LevelEndPayload>(action.Payload);
                case SyncActionType.Purchase:
                    return JsonUtility.FromJson<PurchasePayload>(action.Payload);
                case SyncActionType.IAPReceipt:
                    return JsonUtility.FromJson<IAPReceiptPayload>(action.Payload);
                case SyncActionType.CinetPayInitiate:
                    return JsonUtility.FromJson<CinetPayInitiatePayload>(action.Payload);
                default:
                    // For types without a specific payload class, use a generic wrapper
                    return JsonUtility.FromJson<GenericPayload>(action.Payload);
            }
        }

        /// <summary>
        /// Handles economy response from server, updating local state.
        /// </summary>
        private void HandleEconomyResponse(SyncActionType type, string response)
        {
            try
            {
                switch (type)
                {
                    case SyncActionType.DailyReward:
                        var dailyReward = JsonUtility.FromJson<DailyRewardResponse>(response);
                        if (dailyReward.success)
                        {
                            CaurisManager.SetServerBalance(dailyReward.new_balance);
                        }
                        break;

                    case SyncActionType.CreditMamie:
                        var creditMamie = JsonUtility.FromJson<CreditMamieResponse>(response);
                        if (creditMamie.success)
                        {
                            CaurisManager.SetServerBalance(creditMamie.new_balance);
                        }
                        break;

                    case SyncActionType.Purchase:
                        var purchase = JsonUtility.FromJson<PurchaseResponse>(response);
                        if (purchase.success)
                        {
                            CaurisManager.SetServerBalance(purchase.new_balance);
                        }
                        break;

                    case SyncActionType.AdReward:
                        // Parse balance from response if available
                        var balance = JsonUtility.FromJson<BalanceResponse>(response);
                        if (balance != null && balance.cauris_balance > 0)
                        {
                            CaurisManager.SetServerBalance(balance.cauris_balance);
                        }
                        break;

                    case SyncActionType.IAPReceipt:
                        var iapResponse = JsonUtility.FromJson<IAPValidationResponse>(response);
                        if (iapResponse.success && iapResponse.is_valid)
                        {
                            CaurisManager.SetServerBalance(iapResponse.new_balance);
#if UNITY_PURCHASING
                            IAPManager.ConfirmPendingPurchase(iapResponse.product_id);
#endif
                            if (iapResponse.is_vip_activated)
                            {
                                VIPManager.SetFromServer(true, "");
                            }
                        }
                        break;

                    case SyncActionType.VipDailyBonus:
                        var vipDaily = JsonUtility.FromJson<VIPClaimResponse>(response);
                        if (vipDaily.success)
                        {
                            CaurisManager.SetServerBalance(vipDaily.new_balance);
                        }
                        break;

                    case SyncActionType.VipWeeklyLegendary:
                        var vipWeekly = JsonUtility.FromJson<VIPClaimResponse>(response);
                        if (vipWeekly.success)
                        {
                            Debug.Log($"[CloudSaveManager] VIP weekly legendary granted: {vipWeekly.legendary_granted}");
                        }
                        break;

                    case SyncActionType.CinetPayInitiate:
                        var cinetpayResponse = JsonUtility.FromJson<CinetPayInitiateResponse>(response);
                        GameEvents.Publish(new GameEvents.MobileMoneyPaymentStatusEvent
                        {
                            TransactionId = cinetpayResponse.transaction_id,
                            Status = cinetpayResponse.status,
                            CaurisGranted = 0
                        });
                        break;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[CloudSaveManager] Failed to handle economy response for {type}: {e.Message}");
            }
        }

        #endregion
    }

    /// <summary>
    /// Generic payload wrapper for action types without specific payload classes.
    /// Used as a fallback for JSON round-tripping.
    /// </summary>
    [System.Serializable]
    internal class GenericPayload
    {
        public string data;
    }
}
