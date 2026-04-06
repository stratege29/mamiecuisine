#if UNITY_ADS
using UnityEngine;
using UnityEngine.Advertisements;
using MamieCuisine.Core;

namespace MamieCuisine.Economy
{
    /// <summary>
    /// Reward type granted after watching a rewarded ad.
    /// </summary>
    public enum AdRewardType { Cauris, Life, Ingredients }

    /// <summary>
    /// Static manager for Unity Ads integration.
    /// Handles rewarded ads (cauris/life rewards) and interstitials (with VIP skip and cooldown).
    /// Uses a hidden MonoBehaviour helper for Unity Ads callbacks.
    ///
    /// Usage:
    ///   AdManager.Initialize();                              // Call once at boot
    ///   AdManager.ShowRewardedAd(AdRewardType.Cauris);       // Watch ad for 50 cauris
    ///   AdManager.ShowInterstitial();                        // Between levels (respects VIP + cooldown)
    /// </summary>
    public static class AdManager
    {
        #region Constants

        private const string ANDROID_GAME_ID = "5678901"; // Replace with real ID
        private const string IOS_GAME_ID = "5678902";
        private const string REWARDED_PLACEMENT = "Rewarded_Android";
        private const string INTERSTITIAL_PLACEMENT = "Interstitial_Android";
        private const int AD_REWARD_CAURIS = 50;
        private const int AD_REWARD_LIFE = 1;
        private const float INTERSTITIAL_COOLDOWN = 180f; // 3 minutes

        #endregion

        #region State

        private static float _lastInterstitialTime = -999f;
        private static bool _isVip;
        private static bool _isInitialized;
        private static AdHelper _helper;
        private static AdRewardType _pendingRewardType;

        #endregion

        #region Public API

        /// <summary>
        /// Initializes Unity Ads with a hidden MonoBehaviour helper.
        /// Creates a DontDestroyOnLoad GameObject for ad callbacks.
        /// Call once at boot (e.g., from GameManager.Awake).
        /// </summary>
        public static void Initialize()
        {
            if (_isInitialized)
            {
                Debug.LogWarning("[AdManager] Already initialized.");
                return;
            }

            var go = new GameObject("AdManager");
            go.hideFlags = HideFlags.HideInHierarchy;
            Object.DontDestroyOnLoad(go);
            _helper = go.AddComponent<AdHelper>();

            string gameId;
#if UNITY_IOS
            gameId = IOS_GAME_ID;
#else
            gameId = ANDROID_GAME_ID;
#endif

            Advertisement.Initialize(gameId, testMode: true, _helper);

            GameEvents.Subscribe<GameEvents.VIPStatusChangedEvent>(OnVIPStatusChanged);

            Debug.Log($"[AdManager] Initializing Unity Ads with game ID: {gameId}");
        }

        /// <summary>
        /// Shows a rewarded ad. On completion, grants cauris directly or publishes
        /// a RewardedAdCompletedEvent for life grants (handled by Gameplay layer).
        /// </summary>
        /// <param name="rewardType">Type of reward to grant on completion.</param>
        public static void ShowRewardedAd(AdRewardType rewardType)
        {
            _pendingRewardType = rewardType;

            if (!Advertisement.IsReady(REWARDED_PLACEMENT))
            {
                Debug.LogWarning("[AdManager] Rewarded ad not ready.");
                return;
            }

            Advertisement.Show(REWARDED_PLACEMENT, _helper);
        }

        /// <summary>
        /// Shows an interstitial ad, respecting VIP status and cooldown timer.
        /// VIP players never see interstitials. Non-VIP players see them at most
        /// once every 3 minutes.
        /// </summary>
        public static void ShowInterstitial()
        {
            if (_isVip)
                return;

            if (Time.realtimeSinceStartup - _lastInterstitialTime < INTERSTITIAL_COOLDOWN)
                return;

            if (!Advertisement.IsReady(INTERSTITIAL_PLACEMENT))
                return;

            Advertisement.Show(INTERSTITIAL_PLACEMENT, _helper);
        }

        /// <summary>
        /// Whether a rewarded ad is loaded and ready to show.
        /// </summary>
        public static bool IsRewardedAdReady =>
            _isInitialized && Advertisement.IsReady(REWARDED_PLACEMENT);

        /// <summary>
        /// Whether an interstitial can be shown (initialized, not VIP, cooldown elapsed).
        /// </summary>
        public static bool CanShowInterstitial =>
            _isInitialized && !_isVip &&
            Time.realtimeSinceStartup - _lastInterstitialTime >= INTERSTITIAL_COOLDOWN;

        /// <summary>
        /// Manually sets VIP status (e.g., from VIPManager at boot).
        /// </summary>
        public static void SetVipStatus(bool isVip)
        {
            _isVip = isVip;
        }

        #endregion

        #region Event Handlers

        private static void OnVIPStatusChanged(GameEvents.VIPStatusChangedEvent e)
        {
            _isVip = e.IsVip;
        }

        #endregion

        #region Editor Support

#if UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticFields()
        {
            _lastInterstitialTime = -999f;
            _isVip = false;
            _isInitialized = false;
            _helper = null;
        }
#endif

        #endregion

        #region AdHelper (MonoBehaviour for Unity Ads Callbacks)

        /// <summary>
        /// Hidden MonoBehaviour that implements Unity Ads callback interfaces.
        /// Auto-created by AdManager.Initialize() on a DontDestroyOnLoad GameObject.
        /// </summary>
        private class AdHelper : MonoBehaviour,
            IUnityAdsInitializationListener,
            IUnityAdsLoadListener,
            IUnityAdsShowListener
        {
            #region IUnityAdsInitializationListener

            public void OnInitializationComplete()
            {
                _isInitialized = true;
                Debug.Log("[AdManager] Unity Ads initialized successfully.");

                // Pre-load both placements
                Advertisement.Load(REWARDED_PLACEMENT, this);
                Advertisement.Load(INTERSTITIAL_PLACEMENT, this);
            }

            public void OnInitializationFailed(UnityAdsInitializationError error, string message)
            {
                Debug.LogError($"[AdManager] Initialization failed: {error} - {message}");
            }

            #endregion

            #region IUnityAdsLoadListener

            public void OnUnityAdsAdLoaded(string placementId)
            {
                Debug.Log($"[AdManager] Ad loaded: {placementId}");
            }

            public void OnUnityAdsFailedToLoad(string placementId, UnityAdsLoadError error, string message)
            {
                Debug.LogError($"[AdManager] Failed to load {placementId}: {error} - {message}");
            }

            #endregion

            #region IUnityAdsShowListener

            public void OnUnityAdsShowStart(string placementId)
            {
                Debug.Log($"[AdManager] Ad show started: {placementId}");
            }

            public void OnUnityAdsShowClick(string placementId)
            {
                Debug.Log($"[AdManager] Ad clicked: {placementId}");
            }

            public void OnUnityAdsShowComplete(string placementId, UnityAdsShowCompletionState showCompletionState)
            {
                if (placementId == REWARDED_PLACEMENT)
                {
                    if (showCompletionState == UnityAdsShowCompletionState.COMPLETED)
                    {
                        int rewardAmount;
                        string rewardTypeStr;

                        if (_pendingRewardType == AdRewardType.Cauris)
                        {
                            // Cauris reward: grant directly (same assembly)
                            CaurisManager.Earn(AD_REWARD_CAURIS, "AdReward");
                            rewardAmount = AD_REWARD_CAURIS;
                            rewardTypeStr = "Cauris";
                        }
                        else if (_pendingRewardType == AdRewardType.Ingredients)
                        {
                            // Ingredients reward: publish event for KitchenGameManager to inject tiles
                            rewardAmount = 0; // No currency reward
                            rewardTypeStr = "Ingredients";
                            GameEvents.Publish(new GameEvents.AdRewardIngredientsEvent());
                        }
                        else
                        {
                            // Life reward: publish event for Gameplay layer to handle
                            // (Economy assembly cannot reference Gameplay directly)
                            rewardAmount = AD_REWARD_LIFE;
                            rewardTypeStr = "Life";
                        }

                        // Notify UI layer
                        GameEvents.Publish(new GameEvents.RewardedAdCompletedEvent
                        {
                            RewardType = rewardTypeStr,
                            Amount = rewardAmount
                        });

                        // Queue server sync for ad reward
                        string payload = $"{{\"reward_type\":\"{rewardTypeStr}\",\"amount\":{rewardAmount}}}";
                        GameEvents.Publish(new GameEvents.EconomySyncRequestEvent
                        {
                            ActionType = 4, // SyncActionType.AdReward
                            Payload = payload
                        });

                        Debug.Log($"[AdManager] Rewarded ad completed. Granted: {rewardAmount} {rewardTypeStr}");
                    }
                    else
                    {
                        Debug.Log($"[AdManager] Rewarded ad not completed. State: {showCompletionState}");
                    }

                    // Reload rewarded placement
                    Advertisement.Load(REWARDED_PLACEMENT, this);
                }
                else if (placementId == INTERSTITIAL_PLACEMENT)
                {
                    _lastInterstitialTime = Time.realtimeSinceStartup;

                    GameEvents.Publish(new GameEvents.InterstitialShownEvent());

                    Debug.Log("[AdManager] Interstitial shown.");

                    // Reload interstitial placement
                    Advertisement.Load(INTERSTITIAL_PLACEMENT, this);
                }
            }

            public void OnUnityAdsShowFailure(string placementId, UnityAdsShowError error, string message)
            {
                Debug.LogError($"[AdManager] Show failed for {placementId}: {error} - {message}");
            }

            #endregion
        }

        #endregion
    }
}
#endif
