using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Core;
using MamieCuisine.Social;
using MamieCuisine.Network;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Displays small friend avatar icons on map level nodes.
    /// Shows which friends are currently on each level.
    /// Attach to the CoteIvoireMapUI or call RefreshAll() after friends list loads.
    /// </summary>
    public class FriendAvatarOverlayUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MapNodeUI[] _levelNodes;
        [SerializeField] private GameObject _avatarPrefab;

        [Header("Layout")]
        [SerializeField] private float _avatarSize = 28f;
        [SerializeField] private float _avatarSpacing = 4f;
        [SerializeField] private float _offsetY = -20f;
        [SerializeField] private int _maxAvatarsPerNode = 3;

        private readonly Dictionary<int, List<GameObject>> _spawnedAvatars =
            new Dictionary<int, List<GameObject>>();

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.FriendsListChangedEvent>(OnFriendsChanged);
            RefreshAll();
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.FriendsListChangedEvent>(OnFriendsChanged);
        }

        private void OnFriendsChanged(GameEvents.FriendsListChangedEvent evt)
        {
            RefreshAll();
        }

        /// <summary>
        /// Rebuild all friend avatars on the map based on current friend data.
        /// </summary>
        public void RefreshAll()
        {
            ClearAll();

            if (_avatarPrefab == null || _levelNodes == null) return;

            var friends = FriendManager.Friends;
            if (friends == null || friends.Count == 0) return;

            // Group friends by their current level
            var friendsByLevel = new Dictionary<int, List<FriendData>>();
            foreach (var friend in friends)
            {
                int level = friend.current_level;
                if (level <= 0 || level > _levelNodes.Length) continue;

                if (!friendsByLevel.ContainsKey(level))
                    friendsByLevel[level] = new List<FriendData>();
                friendsByLevel[level].Add(friend);
            }

            // Spawn avatar icons on each level node
            foreach (var kvp in friendsByLevel)
            {
                int levelIndex = kvp.Key - 1; // 0-based
                if (levelIndex < 0 || levelIndex >= _levelNodes.Length) continue;

                var node = _levelNodes[levelIndex];
                if (node == null) continue;

                var friendsOnLevel = kvp.Value;
                int count = Mathf.Min(friendsOnLevel.Count, _maxAvatarsPerNode);

                var avatarList = new List<GameObject>();
                float totalWidth = count * _avatarSize + (count - 1) * _avatarSpacing;
                float startX = -totalWidth / 2f + _avatarSize / 2f;

                for (int i = 0; i < count; i++)
                {
                    var avatarGO = Instantiate(_avatarPrefab, node.transform);
                    var rt = avatarGO.GetComponent<RectTransform>();
                    if (rt != null)
                    {
                        rt.anchoredPosition = new Vector2(
                            startX + i * (_avatarSize + _avatarSpacing),
                            _offsetY);
                        rt.sizeDelta = new Vector2(_avatarSize, _avatarSize);
                    }

                    // Set initials or avatar
                    var text = avatarGO.GetComponentInChildren<TMPro.TextMeshProUGUI>();
                    if (text != null)
                    {
                        string name = friendsOnLevel[i].display_name ?? "?";
                        text.text = name.Length > 0 ? name.Substring(0, 1).ToUpper() : "?";
                    }

                    avatarList.Add(avatarGO);
                }

                // Show "+N" indicator if more friends than max
                if (friendsOnLevel.Count > _maxAvatarsPerNode)
                {
                    var extraGO = Instantiate(_avatarPrefab, node.transform);
                    var rt = extraGO.GetComponent<RectTransform>();
                    if (rt != null)
                    {
                        rt.anchoredPosition = new Vector2(
                            startX + count * (_avatarSize + _avatarSpacing),
                            _offsetY);
                        rt.sizeDelta = new Vector2(_avatarSize, _avatarSize);
                    }

                    var text = extraGO.GetComponentInChildren<TMPro.TextMeshProUGUI>();
                    if (text != null)
                    {
                        text.text = $"+{friendsOnLevel.Count - _maxAvatarsPerNode}";
                    }

                    avatarList.Add(extraGO);
                }

                _spawnedAvatars[kvp.Key] = avatarList;
            }
        }

        private void ClearAll()
        {
            foreach (var kvp in _spawnedAvatars)
            {
                foreach (var go in kvp.Value)
                {
                    if (go != null) Destroy(go);
                }
            }
            _spawnedAvatars.Clear();
        }

        private void OnDestroy()
        {
            ClearAll();
        }
    }
}
