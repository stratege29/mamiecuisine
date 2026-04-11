using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Utils;
using MamieCuisine.Core;
using MamieCuisine.Network;
using MamieCuisine.Social;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Friends screen showing friend list, pending requests, and life gifting.
    /// Supports sending lives, accepting/rejecting requests, and adding friends.
    /// </summary>
    public class FriendsScreenUI : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject _root;
        [SerializeField] private GameObject _friendsTab;
        [SerializeField] private GameObject _requestsTab;

        [Header("Friends List")]
        [SerializeField] private ScrollRect _friendsScrollRect;
        [SerializeField] private Transform _friendsContent;
        [SerializeField] private GameObject _friendEntryPrefab;
        [SerializeField] private GameObject _emptyFriendsMessage;

        [Header("Requests List")]
        [SerializeField] private ScrollRect _requestsScrollRect;
        [SerializeField] private Transform _requestsContent;
        [SerializeField] private GameObject _requestEntryPrefab;
        [SerializeField] private GameObject _emptyRequestsMessage;

        [Header("Buttons")]
        [SerializeField] private Button _friendsTabButton;
        [SerializeField] private Button _requestsTabButton;
        [SerializeField] private Button _addFriendButton;
        [SerializeField] private Button _sendLifeAllButton;
        [SerializeField] private Button _closeButton;

        [Header("Badges")]
        [SerializeField] private GameObject _requestsBadge;
        [SerializeField] private TextMeshProUGUI _requestsBadgeText;

        [Header("Info")]
        [SerializeField] private TextMeshProUGUI _friendCountText;

        private readonly List<GameObject> _friendEntries = new List<GameObject>();
        private readonly List<GameObject> _requestEntries = new List<GameObject>();

        private void Awake()
        {
            _closeButton.onClick.AddListener(Hide);
            _addFriendButton.onClick.AddListener(OnAddFriendClicked);
            _sendLifeAllButton.onClick.AddListener(OnSendLifeAllClicked);
            _friendsTabButton.onClick.AddListener(() => ShowTab(true));
            _requestsTabButton.onClick.AddListener(() => ShowTab(false));
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.FriendsListChangedEvent>(OnFriendsChanged);
            GameEvents.Subscribe<GameEvents.LifeSentEvent>(OnLifeSent);
            FriendManager.RefreshFriends();
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.FriendsListChangedEvent>(OnFriendsChanged);
            GameEvents.Unsubscribe<GameEvents.LifeSentEvent>(OnLifeSent);
        }

        public void Show()
        {
            _root.SetActive(true);
            ShowTab(true);
            FriendManager.RefreshFriends();
        }

        public void Hide()
        {
            _root.SetActive(false);
        }

        private void ShowTab(bool showFriends)
        {
            _friendsTab.SetActive(showFriends);
            _requestsTab.SetActive(!showFriends);
        }

        private void OnFriendsChanged(GameEvents.FriendsListChangedEvent evt)
        {
            PopulateFriendsList();
            PopulateRequestsList();
            UpdateBadge(evt.PendingRequestCount);
            _friendCountText.text = $"{evt.FriendCount} ami(s)";
        }

        private void OnLifeSent(GameEvents.LifeSentEvent evt)
        {
            // Refresh to update button states
            PopulateFriendsList();
        }

        private void PopulateFriendsList()
        {
            // Clear existing entries
            foreach (var entry in _friendEntries) Destroy(entry);
            _friendEntries.Clear();

            var friends = FriendManager.Friends;
            _emptyFriendsMessage.SetActive(friends.Count == 0);

            foreach (var friend in friends)
            {
                var entry = Instantiate(_friendEntryPrefab, _friendsContent);
                entry.SetActive(true);

                // Set friend info
                var texts = entry.GetComponentsInChildren<TextMeshProUGUI>();
                if (texts.Length > 0) texts[0].text = friend.display_name ?? "Joueur";
                if (texts.Length > 1) texts[1].text = $"Niveau {friend.current_level}";
                if (texts.Length > 2) texts[2].text = $"Score: {friend.total_score}";

                // Send life button
                var sendLifeBtn = entry.GetComponentInChildren<Button>();
                if (sendLifeBtn != null)
                {
                    string friendId = friend.player_id;
                    sendLifeBtn.onClick.AddListener(() => OnSendLifeClicked(friendId));
                }

                _friendEntries.Add(entry);
            }
        }

        private void PopulateRequestsList()
        {
            foreach (var entry in _requestEntries) Destroy(entry);
            _requestEntries.Clear();

            var requests = FriendManager.PendingRequests;
            _emptyRequestsMessage.SetActive(requests.Count == 0);

            foreach (var request in requests)
            {
                var entry = Instantiate(_requestEntryPrefab, _requestsContent);
                entry.SetActive(true);

                var texts = entry.GetComponentsInChildren<TextMeshProUGUI>();
                if (texts.Length > 0) texts[0].text = request.display_name ?? "Joueur";
                if (texts.Length > 1) texts[1].text = $"Niveau {request.current_level}";

                // Accept and reject buttons
                var buttons = entry.GetComponentsInChildren<Button>();
                string requesterId = request.requester_id;
                string friendshipId = request.friendship_id;

                if (buttons.Length > 0) // Accept
                    buttons[0].onClick.AddListener(() => FriendManager.AcceptFriend(requesterId));
                if (buttons.Length > 1) // Reject
                    buttons[1].onClick.AddListener(() => FriendManager.RemoveFriend(requesterId));

                _requestEntries.Add(entry);
            }
        }

        private void UpdateBadge(int count)
        {
            _requestsBadge.SetActive(count > 0);
            _requestsBadgeText.text = count.ToString();
        }

        private void OnAddFriendClicked()
        {
            // Find and show AddFriendPopupUI
            var popup = FindFirstObjectByType<AddFriendPopupUI>(FindObjectsInactive.Include);
            if (popup != null) popup.Show();
        }

        private void OnSendLifeClicked(string friendId)
        {
            LifeGiftManager.SendLife(friendId);
        }

        private void OnSendLifeAllClicked()
        {
            _sendLifeAllButton.interactable = false;
            LifeGiftManager.SendLifeToAll((success, count) =>
            {
                _sendLifeAllButton.interactable = true;
                Debug.Log($"[FriendsScreen] Sent lives to {count} friends");
            });
        }
    }
}
