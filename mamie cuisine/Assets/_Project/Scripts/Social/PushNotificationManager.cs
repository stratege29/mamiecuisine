using System;
using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Network;
using MamieCuisine.Utils;

namespace MamieCuisine.Social
{
    /// <summary>
    /// Manages FCM push notification token registration and
    /// handles incoming notifications while the app is open.
    ///
    /// Requires Firebase Unity SDK (com.google.firebase.messaging).
    /// The FIREBASE_MESSAGING define is auto-set via MamieCuisine.Social.asmdef
    /// versionDefines when the package is imported.
    /// Without the define, the manager uses a no-op stub that compiles cleanly.
    ///
    /// Auto-initializes when Firebase is ready via FirebaseInitializer.OnFirebaseReady.
    /// </summary>
    public static class PushNotificationManager
    {
        private static string _cachedToken;
        private static bool _isRegistered;

        /// <summary>
        /// Register for Firebase ready event. Call once at app startup.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoRegister()
        {
            if (FirebaseInitializer.IsReady)
                Initialize();
            else
                FirebaseInitializer.OnFirebaseReady += Initialize;
        }

        /// <summary>
        /// Initialize push notification system.
        /// Called automatically when Firebase is ready.
        /// </summary>
        public static void Initialize()
        {
            FirebaseInitializer.OnFirebaseReady -= Initialize;

#if UNITY_EDITOR
            Debug.Log("[PushNotification] Skipped in Editor");
#elif FIREBASE_MESSAGING
            SubscribeFirebaseEvents();
#else
            Debug.Log("[PushNotification] Firebase Messaging SDK not available.");
#endif
        }

#if FIREBASE_MESSAGING && !UNITY_EDITOR
        private static void SubscribeFirebaseEvents()
        {
            try
            {
                Firebase.Messaging.FirebaseMessaging.TokenReceived += OnTokenReceived;
                Firebase.Messaging.FirebaseMessaging.MessageReceived += OnMessageReceived;
                Debug.Log("[PushNotification] Listening for FCM token");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[PushNotification] Firebase Messaging init failed: {e.Message}");
            }
        }

        private static void OnTokenReceived(object sender, Firebase.Messaging.TokenReceivedEventArgs args)
        {
            string token = args.Token;
            if (string.IsNullOrEmpty(token) || token == _cachedToken) return;

            _cachedToken = token;
            RegisterTokenWithServer(token);
        }

        private static void OnMessageReceived(object sender, Firebase.Messaging.MessageReceivedEventArgs args)
        {
            var notification = args.Message.Notification;
            string title = notification?.Title ?? "";
            string body = notification?.Body ?? "";

            string type = "";
            string screen = "";
            if (args.Message.Data != null)
            {
                args.Message.Data.TryGetValue("type", out type);
                args.Message.Data.TryGetValue("screen", out screen);
            }

            HandleNotification(type ?? "", title, body, screen ?? "", args.Message.Data);
        }
#endif

        /// <summary>
        /// Process a received notification (dispatches events and refreshes managers).
        /// Can be called from native plugin callbacks if not using Firebase Unity SDK.
        /// </summary>
        public static void HandleNotification(
            string type, string title, string body, string screen,
            IDictionary<string, string> data = null)
        {
            Debug.Log($"[PushNotification] Received: {type} - {title}");

            GameEvents.Publish(new GameEvents.PushNotificationReceivedEvent
            {
                Type = type,
                Title = title,
                Body = body,
                Screen = screen,
            });

            switch (type)
            {
                case "life_received":
                    LifeGiftManager.RefreshPendingLives();
                    break;
                case "challenge_received":
                    break;
                case "friend_request":
                    FriendManager.RefreshFriends();
                    break;
                case "rank_surpassed":
                    if (data != null &&
                        data.TryGetValue("new_rank", out string rankStr) &&
                        int.TryParse(rankStr, out int newRank))
                    {
                        data.TryGetValue("surpasser_name", out string surpasserName);
                        GameEvents.Publish(new GameEvents.RankSurpassedEvent
                        {
                            SurpasserName = surpasserName ?? "",
                            NewRank = newRank,
                        });
                    }
                    LeaderboardManager.InvalidateCache();
                    break;
            }
        }

        private static void RegisterTokenWithServer(string token)
        {
            string platform;
#if UNITY_ANDROID
            platform = "android";
#elif UNITY_IOS
            platform = "ios";
#else
            platform = "android";
#endif

            var request = new DeviceTokenRequest
            {
                device_token = token,
                platform = platform,
            };

            NetworkManager.Instance.Post("notifications/register-token", request, (success, response) =>
            {
                if (success)
                {
                    _isRegistered = true;
                    Debug.Log("[PushNotification] Token registered with server");
                }
                else
                {
                    Debug.LogWarning("[PushNotification] Failed to register token");
                }
            }, useAuth: true);
        }

        /// <summary>
        /// Unregister token when user logs out.
        /// </summary>
        public static void Unregister()
        {
            if (!_isRegistered || string.IsNullOrEmpty(_cachedToken)) return;

            var request = new RemoveTokenRequest { device_token = _cachedToken };
            NetworkManager.Instance.Post("notifications/remove-token", request, (success, _) =>
            {
                if (success)
                {
                    _isRegistered = false;
                    Debug.Log("[PushNotification] Token unregistered");
                }
            }, useAuth: true);
        }

        /// <summary>
        /// Manually set a device token (for use with native plugins instead of Firebase SDK).
        /// </summary>
        public static void SetToken(string token)
        {
            if (string.IsNullOrEmpty(token) || token == _cachedToken) return;
            _cachedToken = token;
            RegisterTokenWithServer(token);
        }

#if UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticFields()
        {
            _cachedToken = null;
            _isRegistered = false;
        }
#endif
    }

    [Serializable]
    internal class RemoveTokenRequest
    {
        public string device_token;
    }
}
