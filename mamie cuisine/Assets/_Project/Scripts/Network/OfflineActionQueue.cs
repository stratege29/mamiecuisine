using System;
using System.Collections.Generic;
using UnityEngine;

namespace MamieCuisine.Network
{
    /// <summary>
    /// Types of actions that can be queued for offline sync.
    /// </summary>
    [Serializable]
    public enum SyncActionType
    {
        LevelEnd,
        Purchase,
        DailyReward,
        CreditMamie,
        AdReward,
        IAPReceipt,
        VipDailyBonus,
        VipWeeklyLegendary,
        CinetPayInitiate
    }

    /// <summary>
    /// A single sync action to be replayed when connectivity is restored.
    /// Stores the action type, JSON payload, timestamp, and retry count.
    /// </summary>
    [Serializable]
    public class SyncAction
    {
        /// <summary>The type of sync action.</summary>
        public SyncActionType Type;

        /// <summary>JSON-serialized payload for the action.</summary>
        public string Payload;

        /// <summary>Unix timestamp (seconds) when the action was created.</summary>
        public long Timestamp;

        /// <summary>Number of times this action has been retried.</summary>
        public int RetryCount;
    }

    /// <summary>
    /// Wrapper class for JSON serialization of the action list.
    /// Required because JsonUtility cannot serialize List directly at the root level.
    /// </summary>
    [Serializable]
    internal class ActionList
    {
        public List<SyncAction> actions = new List<SyncAction>();
    }

    /// <summary>
    /// Persistent queue of sync actions that survive app kill.
    /// Stored encrypted via EncryptedPrefs to protect player data.
    /// Actions are replayed in FIFO order when connectivity is restored.
    /// </summary>
    public class OfflineActionQueue
    {
        private const string QUEUE_KEY = "OfflineQueue";
        private List<SyncAction> _actions = new List<SyncAction>();

        /// <summary>
        /// Creates a new OfflineActionQueue and loads any persisted actions.
        /// </summary>
        public OfflineActionQueue()
        {
            Load();
        }

        /// <summary>
        /// Adds a sync action to the end of the queue and persists.
        /// </summary>
        /// <param name="action">The sync action to enqueue.</param>
        public void Enqueue(SyncAction action)
        {
            _actions.Add(action);
            Save();
            Debug.Log($"[OfflineActionQueue] Enqueued {action.Type}. Queue size: {_actions.Count}");
        }

        /// <summary>
        /// Returns the first action in the queue without removing it.
        /// Returns null if the queue is empty.
        /// </summary>
        public SyncAction Peek()
        {
            return _actions.Count > 0 ? _actions[0] : null;
        }

        /// <summary>
        /// Removes the first action from the queue and persists.
        /// </summary>
        public void Dequeue()
        {
            if (_actions.Count > 0)
            {
                var removed = _actions[0];
                _actions.RemoveAt(0);
                Save();
                Debug.Log($"[OfflineActionQueue] Dequeued {removed.Type}. Queue size: {_actions.Count}");
            }
        }

        /// <summary>
        /// Returns true if the queue has pending actions.
        /// </summary>
        public bool HasPending()
        {
            return _actions.Count > 0;
        }

        /// <summary>
        /// Returns the number of pending actions in the queue.
        /// </summary>
        public int Count => _actions.Count;

        #region Persistence

        /// <summary>
        /// Saves the action queue to EncryptedPrefs as JSON.
        /// </summary>
        private void Save()
        {
            var wrapper = new ActionList { actions = _actions };
            string json = JsonUtility.ToJson(wrapper);
            EncryptedPrefs.SetString(QUEUE_KEY, json);
        }

        /// <summary>
        /// Loads the action queue from EncryptedPrefs.
        /// Creates an empty list if no data exists or deserialization fails.
        /// </summary>
        private void Load()
        {
            string json = EncryptedPrefs.GetString(QUEUE_KEY, "");
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    var wrapper = JsonUtility.FromJson<ActionList>(json);
                    if (wrapper != null && wrapper.actions != null)
                    {
                        _actions = wrapper.actions;
                        Debug.Log($"[OfflineActionQueue] Loaded {_actions.Count} pending actions from storage");
                    }
                    else
                    {
                        _actions = new List<SyncAction>();
                    }
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[OfflineActionQueue] Failed to load queue: {e.Message}. Starting fresh.");
                    _actions = new List<SyncAction>();
                }
            }
            else
            {
                _actions = new List<SyncAction>();
            }
        }

        #endregion
    }
}
