using System;
using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Network;

namespace MamieCuisine.Social
{
    /// <summary>
    /// Manages sending and receiving life gifts between friends.
    /// </summary>
    public static class LifeGiftManager
    {
        private static List<LifeGiftData> _pendingGifts = new List<LifeGiftData>();

        public static IReadOnlyList<LifeGiftData> PendingGifts => _pendingGifts;
        public static int PendingCount => _pendingGifts.Count;

        /// <summary>
        /// Send a life to a specific friend.
        /// </summary>
        public static void SendLife(string friendId, Action<bool, string> callback = null)
        {
            var body = new SendLifeRequest { friend_id = friendId };
            NetworkManager.Instance.Post("social/send-life", body, (success, response) =>
            {
                if (success)
                {
                    var friend = FriendManager.GetFriend(friendId);
                    GameEvents.Publish(new GameEvents.LifeSentEvent
                    {
                        FriendName = friend?.display_name ?? "Ami",
                        Success = true,
                    });
                    callback?.Invoke(true, "Vie envoyee !");
                }
                else
                {
                    GameEvents.Publish(new GameEvents.LifeSentEvent
                    {
                        FriendName = "",
                        Success = false,
                    });
                    callback?.Invoke(false, "Deja envoye aujourd'hui");
                }
            }, useAuth: true);
        }

        /// <summary>
        /// Send a life to all friends at once.
        /// </summary>
        public static void SendLifeToAll(Action<bool, int> callback = null)
        {
            NetworkManager.Instance.Post("social/send-life-all", null, (success, response) =>
            {
                if (success)
                {
                    var data = JsonUtility.FromJson<SendLifeAllResponse>(response);
                    callback?.Invoke(true, data.sent_count);
                }
                else
                {
                    callback?.Invoke(false, 0);
                }
            }, useAuth: true);
        }

        /// <summary>
        /// Fetch unclaimed life gifts from server.
        /// </summary>
        public static void RefreshPendingLives(Action<bool> callback = null)
        {
            NetworkManager.Instance.Get("social/pending-lives", (success, response) =>
            {
                if (success)
                {
                    _pendingGifts = new List<LifeGiftData>(
                        JsonHelper.FromJsonArray<LifeGiftData>(response));

                    GameEvents.Publish(new GameEvents.PendingLivesCountChangedEvent
                    {
                        Count = _pendingGifts.Count,
                    });

                    if (_pendingGifts.Count > 0)
                    {
                        GameEvents.Publish(new GameEvents.LivesReceivedEvent
                        {
                            Count = _pendingGifts.Count,
                        });
                    }
                }
                callback?.Invoke(success);
            }, useAuth: true);
        }

        /// <summary>
        /// Claim a specific life gift.
        /// </summary>
        public static void ClaimLife(string giftId, Action<bool, int> callback = null)
        {
            var body = new ClaimLifeRequest { gift_id = giftId };
            NetworkManager.Instance.Post("social/claim-life", body, (success, response) =>
            {
                if (success)
                {
                    var data = JsonUtility.FromJson<ClaimLifeResponse>(response);
                    _pendingGifts.RemoveAll(g => g.gift_id == giftId);

                    GameEvents.Publish(new GameEvents.PendingLivesCountChangedEvent
                    {
                        Count = _pendingGifts.Count,
                    });

                    callback?.Invoke(true, data.lives);
                }
                else
                {
                    callback?.Invoke(false, 0);
                }
            }, useAuth: true);
        }

        /// <summary>
        /// Claim all pending life gifts.
        /// </summary>
        public static void ClaimAllLives(Action<bool, int> callback = null)
        {
            int totalLives = 0;
            int remaining = _pendingGifts.Count;

            if (remaining == 0)
            {
                callback?.Invoke(true, 0);
                return;
            }

            var giftsCopy = new List<LifeGiftData>(_pendingGifts);
            foreach (var gift in giftsCopy)
            {
                ClaimLife(gift.gift_id, (success, lives) =>
                {
                    if (success) totalLives = lives;
                    remaining--;
                    if (remaining <= 0)
                    {
                        callback?.Invoke(true, totalLives);
                    }
                });
            }
        }

#if UNITY_EDITOR
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticFields()
        {
            _pendingGifts = new List<LifeGiftData>();
        }
#endif
    }

    [Serializable]
    internal class SendLifeRequest
    {
        public string friend_id;
    }

    [Serializable]
    internal class ClaimLifeRequest
    {
        public string gift_id;
    }
}
