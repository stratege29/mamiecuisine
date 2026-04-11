using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Utils;
using MamieCuisine.Core;
using MamieCuisine.Network;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Popup for receiving and viewing friend challenges.
    /// Shows challenger name, level, and accept/decline options.
    /// Also shows post-game score comparison after completing a challenge.
    /// </summary>
    public class ChallengePopupUI : MonoBehaviour
    {
        [Header("Root")]
        [SerializeField] private GameObject _root;

        [Header("Challenge Received")]
        [SerializeField] private GameObject _receivedPanel;
        [SerializeField] private TextMeshProUGUI _challengerNameText;
        [SerializeField] private TextMeshProUGUI _challengeLevelText;
        [SerializeField] private TextMeshProUGUI _challengeMessageText;
        [SerializeField] private Button _acceptButton;
        [SerializeField] private Button _declineButton;

        [Header("Challenge Result")]
        [SerializeField] private GameObject _resultPanel;
        [SerializeField] private TextMeshProUGUI _yourScoreText;
        [SerializeField] private TextMeshProUGUI _friendScoreText;
        [SerializeField] private TextMeshProUGUI _resultMessageText;
        [SerializeField] private TextMeshProUGUI _rewardText;
        [SerializeField] private Button _resultCloseButton;

        [Header("Challenge Sent")]
        [SerializeField] private GameObject _sentPanel;
        [SerializeField] private TextMeshProUGUI _sentMessageText;
        [SerializeField] private Button _sentCloseButton;

        private ChallengeData _currentChallenge;
        private int _challengeLevelNumber;

        private void Awake()
        {
            _declineButton.onClick.AddListener(Hide);
            _acceptButton.onClick.AddListener(OnAcceptChallenge);
            _resultCloseButton.onClick.AddListener(Hide);
            _sentCloseButton.onClick.AddListener(Hide);
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.ChallengeReceivedEvent>(OnChallengeReceived);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.ChallengeReceivedEvent>(OnChallengeReceived);
        }

        /// <summary>
        /// Show an incoming challenge.
        /// </summary>
        public void ShowChallenge(ChallengeData challenge)
        {
            _currentChallenge = challenge;
            _challengeLevelNumber = challenge.level_number;

            _challengerNameText.text = challenge.challenger_name ?? "Un ami";
            _challengeLevelText.text = $"Niveau {challenge.level_number}";
            _challengeMessageText.text =
                $"Mamie te defie : bats le score de {challenge.challenger_name} !";

            _receivedPanel.SetActive(true);
            _resultPanel.SetActive(false);
            _sentPanel.SetActive(false);
            _root.SetActive(true);
        }

        /// <summary>
        /// Show confirmation that a challenge was sent.
        /// </summary>
        public void ShowChallengeSent(string friendName, int levelNumber)
        {
            _sentMessageText.text =
                $"Defi envoye a {friendName} sur le niveau {levelNumber} !";

            _receivedPanel.SetActive(false);
            _resultPanel.SetActive(false);
            _sentPanel.SetActive(true);
            _root.SetActive(true);
        }

        /// <summary>
        /// Show post-game score comparison.
        /// </summary>
        public void ShowResult(int yourScore, int friendScore, string friendName, int rewardCauris = 0)
        {
            _yourScoreText.text = yourScore.ToString("N0");
            _friendScoreText.text = friendScore.ToString("N0");

            bool won = yourScore > friendScore;
            _resultMessageText.text = won
                ? $"Bravo ! Tu as battu {friendName} !"
                : $"{friendName} a ete meilleur(e) cette fois...";
            _resultMessageText.color = won ? Color.green : new Color(1f, 0.5f, 0.3f);

            if (_rewardText != null)
            {
                _rewardText.gameObject.SetActive(won && rewardCauris > 0);
                if (won && rewardCauris > 0)
                    _rewardText.text = $"+{rewardCauris} cauris";
            }

            _receivedPanel.SetActive(false);
            _resultPanel.SetActive(true);
            _sentPanel.SetActive(false);
            _root.SetActive(true);
        }

        public void Hide()
        {
            _root.SetActive(false);
            _currentChallenge = null;
        }

        private void OnAcceptChallenge()
        {
            if (_currentChallenge == null) return;

            // Navigate to the challenged level
            // This hooks into the existing LevelFlowManager
            Debug.Log($"[ChallengePopup] Accepting challenge on level {_challengeLevelNumber}");
            Hide();

            // Publish event or call LevelFlowManager to start the challenged level
            // The actual navigation depends on the game's scene/flow management
        }

        private void OnChallengeReceived(GameEvents.ChallengeReceivedEvent evt)
        {
            var challenge = new ChallengeData
            {
                challenger_name = evt.ChallengerName,
                level_number = evt.LevelNumber,
            };
            ShowChallenge(challenge);
        }
    }
}
