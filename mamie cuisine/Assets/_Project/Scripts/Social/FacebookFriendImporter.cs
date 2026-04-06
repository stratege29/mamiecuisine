using System;
using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Network;

namespace MamieCuisine.Social
{
    /// <summary>
    /// Imports friends from Facebook Graph API and auto-adds
    /// those who already play Mamie Cuisine.
    /// Requires Facebook Unity SDK (Facebook.Unity).
    /// </summary>
    public static class FacebookFriendImporter
    {
        private static bool _isImporting;

        /// <summary>
        /// Start Facebook friend import flow.
        /// Requires user to be logged in with Facebook.
        /// </summary>
        public static void ImportFriends(Action<bool, int> callback = null)
        {
            if (_isImporting)
            {
                callback?.Invoke(false, 0);
                return;
            }
            _isImporting = true;

#if FACEBOOK_SDK && !UNITY_EDITOR
            FetchFacebookFriends(callback);
#else
            Debug.Log("[FacebookImport] Facebook SDK not available. Add FACEBOOK_SDK to Scripting Define Symbols after importing the package.");
            _isImporting = false;
            callback?.Invoke(false, 0);
#endif
        }

#if FACEBOOK_SDK && !UNITY_EDITOR
        private static void FetchFacebookFriends(Action<bool, int> callback)
        {
            try
            {
                Facebook.Unity.FB.API("/me/friends", Facebook.Unity.HttpMethod.GET, (result) =>
                {
                    if (result.Error != null)
                    {
                        Debug.LogWarning($"[FacebookImport] Graph API error: {result.Error}");
                        _isImporting = false;
                        callback?.Invoke(false, 0);
                        return;
                    }

                    var facebookIds = ParseFriendIds(result.RawResult);
                    if (facebookIds.Count == 0)
                    {
                        Debug.Log("[FacebookImport] No Facebook friends found");
                        _isImporting = false;
                        callback?.Invoke(true, 0);
                        return;
                    }

                    SendToServer(facebookIds, callback);
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[FacebookImport] Facebook SDK error: {e.Message}");
                _isImporting = false;
                callback?.Invoke(false, 0);
            }
        }
#endif

        private static List<string> ParseFriendIds(string json)
        {
            var ids = new List<string>();
            try
            {
                // Simple parser for { "data": [ { "id": "xxx" }, ... ] }
                // Avoids dependency on third-party JSON library
                int dataIdx = json.IndexOf("\"data\"", StringComparison.Ordinal);
                if (dataIdx < 0) return ids;

                int arrayStart = json.IndexOf('[', dataIdx);
                int arrayEnd = json.IndexOf(']', arrayStart);
                if (arrayStart < 0 || arrayEnd < 0) return ids;

                string arrayContent = json.Substring(arrayStart, arrayEnd - arrayStart + 1);

                int searchFrom = 0;
                while (true)
                {
                    int idIdx = arrayContent.IndexOf("\"id\"", searchFrom, StringComparison.Ordinal);
                    if (idIdx < 0) break;

                    int colonIdx = arrayContent.IndexOf(':', idIdx);
                    int quoteStart = arrayContent.IndexOf('"', colonIdx + 1);
                    int quoteEnd = arrayContent.IndexOf('"', quoteStart + 1);

                    if (quoteStart >= 0 && quoteEnd > quoteStart)
                    {
                        ids.Add(arrayContent.Substring(quoteStart + 1, quoteEnd - quoteStart - 1));
                    }

                    searchFrom = quoteEnd + 1;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[FacebookImport] Parse error: {e.Message}");
            }
            return ids;
        }

        private static void SendToServer(List<string> facebookIds, Action<bool, int> callback)
        {
            var body = new FacebookImportRequest { facebook_ids = facebookIds.ToArray() };
            NetworkManager.Instance.Post("social/import-facebook-friends", body, (success, response) =>
            {
                _isImporting = false;
                if (success)
                {
                    var data = JsonUtility.FromJson<FacebookFriendsResponse>(response);
                    int addedCount = data.auto_added_count;

                    if (addedCount > 0)
                    {
                        FriendManager.RefreshFriends();
                        Debug.Log($"[FacebookImport] Auto-added {addedCount} friends");
                    }

                    callback?.Invoke(true, addedCount);
                }
                else
                {
                    callback?.Invoke(false, 0);
                }
            }, useAuth: true);
        }

#if UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticFields()
        {
            _isImporting = false;
        }
#endif
    }

    [Serializable]
    internal class FacebookImportRequest
    {
        public string[] facebook_ids;
    }
}
