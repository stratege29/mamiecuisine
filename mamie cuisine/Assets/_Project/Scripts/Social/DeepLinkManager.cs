using System;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Network;

namespace MamieCuisine.Social
{
    /// <summary>
    /// Handles deep link reception (app opened via invitation link)
    /// and generates invite links for sharing.
    /// </summary>
    public static class DeepLinkManager
    {
        private static string _pendingInviteCode;

        /// <summary>
        /// Whether there is a pending invite code to process after login.
        /// </summary>
        public static bool HasPendingInvite => !string.IsNullOrEmpty(_pendingInviteCode);
        public static string PendingInviteCode => _pendingInviteCode;

        /// <summary>
        /// Initialize deep link listener. Call on app start.
        /// </summary>
        public static void Initialize()
        {
            Application.deepLinkActivated += OnDeepLinkActivated;

            // Check if app was launched via deep link
            if (!string.IsNullOrEmpty(Application.absoluteURL))
            {
                OnDeepLinkActivated(Application.absoluteURL);
            }
        }

        private static void OnDeepLinkActivated(string url)
        {
            Debug.Log($"[DeepLink] Received: {url}");

            string inviteCode = ExtractInviteCode(url);
            if (!string.IsNullOrEmpty(inviteCode))
            {
                _pendingInviteCode = inviteCode;
                Debug.Log($"[DeepLink] Invite code extracted: {inviteCode}");
            }
        }

        private static string ExtractInviteCode(string url)
        {
            // Parse ?invite=XXXXXX from URL
            try
            {
                int inviteIdx = url.IndexOf("invite=", StringComparison.Ordinal);
                if (inviteIdx < 0) return null;

                string afterInvite = url.Substring(inviteIdx + 7);
                int endIdx = afterInvite.IndexOfAny(new[] { '&', '#', ' ' });
                return endIdx >= 0 ? afterInvite.Substring(0, endIdx) : afterInvite;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Process the pending invite code (auto add friend after login).
        /// </summary>
        public static void ProcessPendingInvite(Action<bool, string> callback = null)
        {
            if (!HasPendingInvite)
            {
                callback?.Invoke(false, "No pending invite");
                return;
            }

            string code = _pendingInviteCode;
            _pendingInviteCode = null;

            FriendManager.AddFriend(code, (success, message) =>
            {
                Debug.Log($"[DeepLink] Auto add friend result: {success} - {message}");
                callback?.Invoke(success, message);
            });
        }

        /// <summary>
        /// Request a shareable invite link from the server.
        /// </summary>
        public static void GetInviteLink(Action<bool, string> callback)
        {
            NetworkManager.Instance.Get("social/invite-link", (success, response) =>
            {
                if (success)
                {
                    var data = JsonUtility.FromJson<DeepLinkInviteResponse>(response);
                    callback?.Invoke(true, data.invite_url);
                }
                else
                {
                    callback?.Invoke(false, null);
                }
            }, useAuth: true);
        }

        /// <summary>
        /// Share invite link via native share or WhatsApp.
        /// </summary>
        public static void ShareInviteLink()
        {
            GetInviteLink((success, url) =>
            {
                if (success && !string.IsNullOrEmpty(url))
                {
                    SharingManager.ShareText(
                        $"Rejoins-moi sur Mamie Cuisine ! \U0001F469\u200D\U0001F373\n{url}");
                }
                else
                {
                    // Fallback to friend code sharing
                    if (!string.IsNullOrEmpty(FriendManager.MyFriendCode))
                    {
                        SharingManager.ShareInvitationWhatsApp(FriendManager.MyFriendCode);
                    }
                }
            });
        }

#if UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticFields()
        {
            _pendingInviteCode = null;
        }
#endif
    }
}
