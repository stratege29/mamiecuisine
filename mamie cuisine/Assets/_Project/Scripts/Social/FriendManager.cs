using System;
using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Network;

namespace MamieCuisine.Social
{
    /// <summary>
    /// Manages friend list, friend requests, and friend codes.
    /// Uses NetworkManager for server communication and publishes
    /// events via GameEvents for UI consumption.
    /// </summary>
    public static class FriendManager
    {
        private static List<FriendData> _friends = new List<FriendData>();
        private static List<PendingRequestData> _pendingRequests = new List<PendingRequestData>();
        private static string _myFriendCode;
        private static bool _isRefreshing;

        public static IReadOnlyList<FriendData> Friends => _friends;
        public static IReadOnlyList<PendingRequestData> PendingRequests => _pendingRequests;
        public static string MyFriendCode => _myFriendCode;
        public static int FriendCount => _friends.Count;
        public static int PendingRequestCount => _pendingRequests.Count;

        /// <summary>
        /// Fetch own friend code from server (generates if needed).
        /// </summary>
        public static void FetchMyFriendCode(Action<bool> callback = null)
        {
            NetworkManager.Instance.Get("social/my-code", (success, response) =>
            {
                if (success)
                {
                    var data = JsonUtility.FromJson<FriendCodeResponse>(response);
                    _myFriendCode = data.friend_code;
                }
                callback?.Invoke(success);
            }, useAuth: true);
        }

        /// <summary>
        /// Refresh the full friends list and pending requests from server.
        /// </summary>
        public static void RefreshFriends(Action<bool> callback = null)
        {
            if (_isRefreshing)
            {
                callback?.Invoke(false);
                return;
            }
            _isRefreshing = true;

            NetworkManager.Instance.Get("social/friends", (success, response) =>
            {
                if (success)
                {
                    _friends = new List<FriendData>(
                        JsonHelper.FromJsonArray<FriendData>(response));
                }

                // Also fetch pending requests
                NetworkManager.Instance.Get("social/pending-requests", (reqSuccess, reqResponse) =>
                {
                    if (reqSuccess)
                    {
                        _pendingRequests = new List<PendingRequestData>(
                            JsonHelper.FromJsonArray<PendingRequestData>(reqResponse));
                    }

                    _isRefreshing = false;

                    GameEvents.Publish(new GameEvents.FriendsListChangedEvent
                    {
                        FriendCount = _friends.Count,
                        PendingRequestCount = _pendingRequests.Count,
                    });

                    callback?.Invoke(success);
                }, useAuth: true);
            }, useAuth: true);
        }

        /// <summary>
        /// Send a friend request by friend code.
        /// </summary>
        public static void AddFriend(string friendCode, Action<bool, string> callback = null)
        {
            var body = new AddFriendRequest { friend_code = friendCode.ToUpper() };
            NetworkManager.Instance.Post("social/add-friend", body, (success, response) =>
            {
                if (success)
                {
                    var data = JsonUtility.FromJson<AddFriendResponse>(response);
                    if (data.status == "accepted")
                    {
                        RefreshFriends();
                    }
                    callback?.Invoke(true, data.message);
                }
                else
                {
                    callback?.Invoke(false, "Failed to send friend request");
                }
            }, useAuth: true);
        }

        /// <summary>
        /// Accept a pending friend request.
        /// </summary>
        public static void AcceptFriend(string requesterId, Action<bool> callback = null)
        {
            var body = new AcceptFriendRequest { requester_id = requesterId };
            NetworkManager.Instance.Post("social/accept-friend", body, (success, response) =>
            {
                if (success)
                {
                    RefreshFriends();
                }
                callback?.Invoke(success);
            }, useAuth: true);
        }

        /// <summary>
        /// Remove a friend or reject a pending request.
        /// </summary>
        public static void RemoveFriend(string friendId, Action<bool> callback = null)
        {
            NetworkManager.Instance.Get($"social/remove-friend/{friendId}", (success, response) =>
            {
                if (success)
                {
                    RefreshFriends();
                }
                callback?.Invoke(success);
            }, useAuth: true);
        }

        /// <summary>
        /// Get a friend's data by player ID.
        /// </summary>
        public static FriendData GetFriend(string playerId)
        {
            return _friends.Find(f => f.player_id == playerId);
        }

#if UNITY_EDITOR
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticFields()
        {
            _friends = new List<FriendData>();
            _pendingRequests = new List<PendingRequestData>();
            _myFriendCode = null;
            _isRefreshing = false;
        }
#endif
    }

    // Request DTOs for JSON serialization
    [Serializable]
    internal class AddFriendRequest
    {
        public string friend_code;
    }

    [Serializable]
    internal class AcceptFriendRequest
    {
        public string requester_id;
    }

    /// <summary>
    /// Helper for deserializing JSON arrays (Unity's JsonUtility doesn't support root arrays).
    /// </summary>
    internal static class JsonHelper
    {
        public static T[] FromJsonArray<T>(string json)
        {
            // Wrap array in object for JsonUtility
            string wrapped = "{\"items\":" + json + "}";
            var wrapper = JsonUtility.FromJson<JsonArrayWrapper<T>>(wrapped);
            return wrapper.items;
        }

        [Serializable]
        private class JsonArrayWrapper<T>
        {
            public T[] items;
        }
    }
}
