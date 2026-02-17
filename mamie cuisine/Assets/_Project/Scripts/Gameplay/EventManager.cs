using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Economy;
using MamieCuisine.Network;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Manages seasonal events fetched from the backend.
    /// Tracks player progress on active events, handles reward claiming,
    /// and auto-refreshes event data periodically.
    ///
    /// Published events:
    ///   - EventsListUpdatedEvent (when active events refresh)
    ///   - EventProgressUpdatedEvent (when local progress changes)
    ///   - EventRewardClaimedEvent (when a reward is claimed)
    ///
    /// Listens to:
    ///   - LevelCompletedEvent (to increment levels_completed progress)
    /// </summary>
    public class EventManager : Singleton<EventManager>
    {
        #region Data Classes

        [Serializable]
        public class ActiveEventData
        {
            public string id;
            public string event_key;
            public string title;
            public string description;
            public string start_date;
            public string end_date;
            public bool is_active;
            public EventReward[] rewards;
            public int player_progress;
            public int[] claimed_rewards;
        }

        [Serializable]
        public class EventReward
        {
            public int day;
            public int cauris;
            public string item;
        }

        [Serializable]
        public class ActiveEventsResponse
        {
            public ActiveEventEntry[] events;
        }

        [Serializable]
        public class ActiveEventEntry
        {
            public EventData @event;
            public ProgressData progress;
        }

        [Serializable]
        public class EventData
        {
            public string id;
            public string event_key;
            public string title;
            public string description;
            public string start_date;
            public string end_date;
            public EventReward[] rewards;
        }

        [Serializable]
        public class ProgressData
        {
            public int progress_value;
            public int[] claimed_rewards;
        }

        [Serializable]
        public class ClaimResponse
        {
            public bool success;
            public int cauris_earned;
            public string item;
            public int new_balance;
        }

        [Serializable]
        private class ClaimRequestBody
        {
            public string event_id;
            public int reward_index;
        }

        #endregion

        #region Fields

        private List<ActiveEventData> _activeEvents = new();
        private float _refreshInterval = 300f; // 5 minutes
        private float _lastRefreshTime = -999f;
        private bool _isFetching;

        #endregion

        #region Singleton Lifecycle

        protected override void OnSingletonInitialized()
        {
            StartCoroutine(InitializeCoroutine());
        }

        private IEnumerator InitializeCoroutine()
        {
            // Wait a frame for NetworkManager to be ready
            yield return null;
            FetchActiveEvents();
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.LevelCompletedEvent>(OnLevelCompleted);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.LevelCompletedEvent>(OnLevelCompleted);
        }

        #endregion

        #region Update (Auto-Refresh)

        private void Update()
        {
            if (Time.time - _lastRefreshTime >= _refreshInterval)
            {
                FetchActiveEvents();
            }
        }

        #endregion

        #region Public API

        /// <summary>
        /// Returns all currently active events with player progress.
        /// </summary>
        public List<ActiveEventData> GetActiveEvents()
        {
            return _activeEvents;
        }

        /// <summary>
        /// Returns the player's progress for a specific event key.
        /// Returns -1 if event not found.
        /// </summary>
        public int GetProgress(string eventKey)
        {
            var evt = _activeEvents.FirstOrDefault(e => e.event_key == eventKey);
            return evt?.player_progress ?? -1;
        }

        /// <summary>
        /// Checks if any active event has a claimable reward.
        /// </summary>
        public bool HasClaimableReward()
        {
            foreach (var evt in _activeEvents)
            {
                if (evt.rewards == null) continue;
                for (int i = 0; i < evt.rewards.Length; i++)
                {
                    if (evt.claimed_rewards != null && evt.claimed_rewards.Contains(i))
                        continue;
                    if (evt.player_progress >= evt.rewards[i].day)
                        return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Checks if a specific event has a claimable reward at the given index.
        /// </summary>
        public bool CanClaimReward(string eventKey, int rewardIndex)
        {
            var evt = _activeEvents.FirstOrDefault(e => e.event_key == eventKey);
            if (evt == null || evt.rewards == null) return false;
            if (rewardIndex < 0 || rewardIndex >= evt.rewards.Length) return false;
            if (evt.claimed_rewards != null && evt.claimed_rewards.Contains(rewardIndex)) return false;
            return evt.player_progress >= evt.rewards[rewardIndex].day;
        }

        /// <summary>
        /// Forces a refresh of active events from the server.
        /// </summary>
        public void ForceRefresh()
        {
            FetchActiveEvents();
        }

        /// <summary>
        /// Claims a reward for a specific event at the given reward index.
        /// </summary>
        public void ClaimReward(string eventId, int rewardIndex)
        {
            var requestBody = new ClaimRequestBody
            {
                event_id = eventId,
                reward_index = rewardIndex
            };

            NetworkManager.Instance.Post("/events/claim", requestBody, (success, response) =>
            {
                if (success)
                {
                    try
                    {
                        var claimResult = JsonUtility.FromJson<ClaimResponse>(response);

                        if (claimResult.success)
                        {
                            // Grant cauris locally via CaurisManager
                            if (claimResult.cauris_earned > 0)
                            {
                                CaurisManager.Earn(claimResult.cauris_earned, "EventReward");
                            }

                            // Update server balance if provided
                            if (claimResult.new_balance > 0)
                            {
                                CaurisManager.SetServerBalance(claimResult.new_balance);
                            }

                            // Find the event and update local claimed_rewards
                            var evt = _activeEvents.FirstOrDefault(e => e.id == eventId);
                            if (evt != null)
                            {
                                var claimedList = evt.claimed_rewards != null
                                    ? new List<int>(evt.claimed_rewards)
                                    : new List<int>();
                                if (!claimedList.Contains(rewardIndex))
                                {
                                    claimedList.Add(rewardIndex);
                                    evt.claimed_rewards = claimedList.ToArray();
                                }

                                // Publish reward claimed event
                                GameEvents.Publish(new GameEvents.EventRewardClaimedEvent
                                {
                                    EventKey = evt.event_key,
                                    CaurisAwarded = claimResult.cauris_earned,
                                    ItemAwarded = claimResult.item ?? ""
                                });

                                Debug.Log($"[EventManager] Claimed reward {rewardIndex} for event '{evt.event_key}': " +
                                          $"{claimResult.cauris_earned} cauris" +
                                          (string.IsNullOrEmpty(claimResult.item) ? "" : $" + {claimResult.item}"));
                            }
                        }
                        else
                        {
                            Debug.LogWarning("[EventManager] Claim response success=false");
                        }
                    }
                    catch (Exception e)
                    {
                        Debug.LogError($"[EventManager] Failed to parse claim response: {e.Message}");
                    }
                }
                else
                {
                    Debug.LogError($"[EventManager] Failed to claim reward: {response}");
                }
            }, useAuth: true);
        }

        #endregion

        #region Event Handlers

        private void OnLevelCompleted(GameEvents.LevelCompletedEvent evt)
        {
            // Increment local progress for all active events
            // The server handles actual progress tracking; this is optimistic local update
            bool anyUpdated = false;

            foreach (var activeEvent in _activeEvents)
            {
                activeEvent.player_progress++;
                anyUpdated = true;

                // Publish progress update for each event
                int nextRewardTarget = GetNextRewardTarget(activeEvent);
                GameEvents.Publish(new GameEvents.EventProgressUpdatedEvent
                {
                    EventKey = activeEvent.event_key,
                    CurrentProgress = activeEvent.player_progress,
                    TargetProgress = nextRewardTarget,
                    CanClaim = CanClaimReward(activeEvent.event_key, GetNextUnclaimedRewardIndex(activeEvent))
                });
            }

            if (anyUpdated)
            {
                Debug.Log($"[EventManager] Level {evt.LevelNumber} completed. " +
                          $"Updated progress for {_activeEvents.Count} active events.");
            }

            // Refresh from server to sync actual progress
            FetchActiveEvents();
        }

        #endregion

        #region Network

        private void FetchActiveEvents()
        {
            if (_isFetching) return;
            _isFetching = true;
            _lastRefreshTime = Time.time;

            NetworkManager.Instance.Get("/events/active", (success, response) =>
            {
                _isFetching = false;

                if (success)
                {
                    try
                    {
                        var parsed = JsonUtility.FromJson<ActiveEventsResponse>(response);
                        _activeEvents.Clear();

                        if (parsed?.events != null)
                        {
                            foreach (var entry in parsed.events)
                            {
                                var eventData = new ActiveEventData
                                {
                                    id = entry.@event.id,
                                    event_key = entry.@event.event_key,
                                    title = entry.@event.title,
                                    description = entry.@event.description,
                                    start_date = entry.@event.start_date,
                                    end_date = entry.@event.end_date,
                                    rewards = entry.@event.rewards,
                                    is_active = true,
                                    player_progress = entry.progress.progress_value,
                                    claimed_rewards = entry.progress.claimed_rewards ?? new int[0]
                                };
                                _activeEvents.Add(eventData);
                            }
                        }

                        // Publish events list updated
                        GameEvents.Publish(new GameEvents.EventsListUpdatedEvent
                        {
                            ActiveEventCount = _activeEvents.Count
                        });

                        Debug.Log($"[EventManager] Fetched {_activeEvents.Count} active events.");
                    }
                    catch (Exception e)
                    {
                        Debug.LogError($"[EventManager] Failed to parse events response: {e.Message}");
                    }
                }
                else
                {
                    Debug.LogWarning($"[EventManager] Failed to fetch active events: {response}");
                }
            }, useAuth: true);
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Gets the next reward target (day threshold) for an event.
        /// Returns the day value of the first unclaimed reward, or the last reward's day if all claimed.
        /// </summary>
        private int GetNextRewardTarget(ActiveEventData evt)
        {
            if (evt.rewards == null || evt.rewards.Length == 0) return 0;

            int nextIndex = GetNextUnclaimedRewardIndex(evt);
            if (nextIndex >= 0 && nextIndex < evt.rewards.Length)
            {
                return evt.rewards[nextIndex].day;
            }

            // All rewards claimed, return last reward's day
            return evt.rewards[evt.rewards.Length - 1].day;
        }

        /// <summary>
        /// Gets the index of the next unclaimed reward for an event.
        /// Returns -1 if all rewards are claimed.
        /// </summary>
        private int GetNextUnclaimedRewardIndex(ActiveEventData evt)
        {
            if (evt.rewards == null) return -1;

            for (int i = 0; i < evt.rewards.Length; i++)
            {
                if (evt.claimed_rewards == null || !evt.claimed_rewards.Contains(i))
                {
                    return i;
                }
            }
            return -1;
        }

        #endregion
    }
}
