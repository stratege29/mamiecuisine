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
    /// Leaderboard screen with 3 tabs: Global, Friends, Weekly.
    /// Shows ranked entries with player highlight and position text.
    /// </summary>
    public class LeaderboardScreenUI : MonoBehaviour
    {
        [Header("Root")]
        [SerializeField] private GameObject _root;

        [Header("Tabs")]
        [SerializeField] private Button _globalTabButton;
        [SerializeField] private Button _friendsTabButton;
        [SerializeField] private Button _weeklyTabButton;

        [Header("List")]
        [SerializeField] private ScrollRect _scrollRect;
        [SerializeField] private Transform _content;
        [SerializeField] private GameObject _entryPrefab;
        [SerializeField] private GameObject _loadingIndicator;
        [SerializeField] private GameObject _emptyMessage;

        [Header("Player Info")]
        [SerializeField] private TextMeshProUGUI _playerRankText;
        [SerializeField] private TextMeshProUGUI _playerScoreText;
        [SerializeField] private TextMeshProUGUI _totalPlayersText;

        [Header("Tab Highlights")]
        [SerializeField] private Image _globalTabHighlight;
        [SerializeField] private Image _friendsTabHighlight;
        [SerializeField] private Image _weeklyTabHighlight;

        [Header("Navigation")]
        [SerializeField] private Button _closeButton;

        private string _currentType = "global";
        private readonly List<GameObject> _entries = new List<GameObject>();
        private readonly Color _selfHighlightColor = new Color(1f, 0.85f, 0.3f, 0.3f);

        private void Awake()
        {
            _closeButton.onClick.AddListener(Hide);
            _globalTabButton.onClick.AddListener(() => SwitchTab("global"));
            _friendsTabButton.onClick.AddListener(() => SwitchTab("friends"));
            _weeklyTabButton.onClick.AddListener(() => SwitchTab("weekly"));
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.LeaderboardUpdatedEvent>(OnLeaderboardUpdated);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.LeaderboardUpdatedEvent>(OnLeaderboardUpdated);
        }

        public void Show(string initialType = "global")
        {
            _root.SetActive(true);
            SwitchTab(initialType);
        }

        public void Hide()
        {
            _root.SetActive(false);
        }

        private void SwitchTab(string type)
        {
            _currentType = type;
            UpdateTabHighlights();
            FetchLeaderboard();
        }

        private void UpdateTabHighlights()
        {
            Color active = Color.white;
            Color inactive = new Color(1f, 1f, 1f, 0.4f);

            _globalTabHighlight.color = _currentType == "global" ? active : inactive;
            _friendsTabHighlight.color = _currentType == "friends" ? active : inactive;
            _weeklyTabHighlight.color = _currentType == "weekly" ? active : inactive;
        }

        private void FetchLeaderboard()
        {
            _loadingIndicator.SetActive(true);
            _emptyMessage.SetActive(false);
            ClearEntries();

            LeaderboardManager.GetLeaderboard(_currentType, (success, data) =>
            {
                _loadingIndicator.SetActive(false);

                if (success && data != null)
                {
                    PopulateLeaderboard(data);
                }
                else
                {
                    _emptyMessage.SetActive(true);
                    _playerRankText.text = "--";
                    _playerScoreText.text = "0";
                    _totalPlayersText.text = "0 joueurs";
                }
            });
        }

        private void PopulateLeaderboard(LeaderboardResponse data)
        {
            ClearEntries();

            _emptyMessage.SetActive(data.entries == null || data.entries.Length == 0);

            // Player position info
            _playerRankText.text = data.player_rank > 0
                ? $"#{data.player_rank}"
                : "--";
            _playerScoreText.text = data.player_score.ToString("N0");
            _totalPlayersText.text = $"sur {data.total_players} joueurs";

            if (data.entries == null) return;

            foreach (var entry in data.entries)
            {
                var go = Instantiate(_entryPrefab, _content);
                go.SetActive(true);

                var texts = go.GetComponentsInChildren<TextMeshProUGUI>();
                if (texts.Length > 0) texts[0].text = $"#{entry.rank}";
                if (texts.Length > 1) texts[1].text = entry.display_name ?? "Joueur";
                if (texts.Length > 2) texts[2].text = entry.score.ToString("N0");
                if (texts.Length > 3) texts[3].text = $"Niv. {entry.current_level}";

                // Highlight self
                if (entry.is_self)
                {
                    var bg = go.GetComponent<Image>();
                    if (bg != null) bg.color = _selfHighlightColor;
                }

                _entries.Add(go);
            }

            // Scroll to top
            _scrollRect.verticalNormalizedPosition = 1f;
        }

        private void ClearEntries()
        {
            foreach (var entry in _entries) Destroy(entry);
            _entries.Clear();
        }

        private void OnLeaderboardUpdated(GameEvents.LeaderboardUpdatedEvent evt)
        {
            if (evt.LeaderboardType == _currentType && _root.activeSelf)
            {
                FetchLeaderboard();
            }
        }
    }
}
