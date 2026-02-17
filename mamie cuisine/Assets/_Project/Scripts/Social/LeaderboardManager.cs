using System;
using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Network;

namespace MamieCuisine.Social
{
    /// <summary>
    /// Manages leaderboard data (global, friends, weekly).
    /// Caches results for 60 seconds to reduce server requests.
    /// </summary>
    public static class LeaderboardManager
    {
        private static readonly Dictionary<string, CachedLeaderboard> _cache =
            new Dictionary<string, CachedLeaderboard>();

        private static readonly float CACHE_DURATION = 60f;

        public static LeaderboardResponse LastGlobal { get; private set; }
        public static LeaderboardResponse LastFriends { get; private set; }
        public static LeaderboardResponse LastWeekly { get; private set; }

        /// <summary>
        /// Fetch a leaderboard by type. Uses cache if fresh.
        /// </summary>
        public static void GetLeaderboard(string type, Action<bool, LeaderboardResponse> callback)
        {
            // Check cache
            if (_cache.TryGetValue(type, out var cached) &&
                Time.realtimeSinceStartup - cached.Timestamp < CACHE_DURATION)
            {
                callback?.Invoke(true, cached.Data);
                return;
            }

            NetworkManager.Instance.Get($"social/leaderboard?type={type}", (success, response) =>
            {
                if (success)
                {
                    var data = JsonUtility.FromJson<LeaderboardResponse>(response);
                    _cache[type] = new CachedLeaderboard
                    {
                        Data = data,
                        Timestamp = Time.realtimeSinceStartup,
                    };

                    switch (type)
                    {
                        case "global": LastGlobal = data; break;
                        case "friends": LastFriends = data; break;
                        case "weekly": LastWeekly = data; break;
                    }

                    GameEvents.Publish(new GameEvents.LeaderboardUpdatedEvent
                    {
                        LeaderboardType = type,
                    });

                    callback?.Invoke(true, data);
                }
                else
                {
                    callback?.Invoke(false, null);
                }
            }, useAuth: true);
        }

        /// <summary>
        /// Force refresh all leaderboards (ignores cache).
        /// </summary>
        public static void RefreshAll(Action<bool> callback = null)
        {
            _cache.Clear();
            int remaining = 3;
            bool anySuccess = false;

            Action checkDone = () =>
            {
                remaining--;
                if (remaining <= 0) callback?.Invoke(anySuccess);
            };

            GetLeaderboard("global", (s, _) => { if (s) anySuccess = true; checkDone(); });
            GetLeaderboard("friends", (s, _) => { if (s) anySuccess = true; checkDone(); });
            GetLeaderboard("weekly", (s, _) => { if (s) anySuccess = true; checkDone(); });
        }

        /// <summary>
        /// Invalidate cache for a specific type.
        /// </summary>
        public static void InvalidateCache(string type = null)
        {
            if (type != null)
                _cache.Remove(type);
            else
                _cache.Clear();
        }

        private struct CachedLeaderboard
        {
            public LeaderboardResponse Data;
            public float Timestamp;
        }

#if UNITY_EDITOR
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticFields()
        {
            _cache.Clear();
            LastGlobal = null;
            LastFriends = null;
            LastWeekly = null;
        }
#endif
    }
}
