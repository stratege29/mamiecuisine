using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Core;
using MamieCuisine.Gameplay;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Popup shown when tapping a level node on the map.
    /// Displays level info (dish, city, stars, score) and a Play button.
    /// </summary>
    public class LevelInfoPopupUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("UI References")]
        [SerializeField] private GameObject _popupPanel;
        [SerializeField] private Text _levelNumberText;
        [SerializeField] private Text _dishNameText;
        [SerializeField] private Text _cityNameText;
        [SerializeField] private Text _bestScoreText;
        [SerializeField] private Text _costText;
        [SerializeField] private Image[] _starImages = new Image[3];
        [SerializeField] private Button _playButton;
        [SerializeField] private Button _closeButton;

        [Header("Visual Settings")]
        [SerializeField] private Color _starActiveColor = new Color(1f, 0.84f, 0f, 1f);
        [SerializeField] private Color _starInactiveColor = new Color(0.3f, 0.3f, 0.3f, 1f);

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Private State

        private int _currentLevelNumber;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_playButton != null)
            {
                _playButton.onClick.AddListener(OnPlayButtonClicked);
            }

            if (_closeButton != null)
            {
                _closeButton.onClick.AddListener(OnCloseButtonClicked);
            }

            if (_popupPanel != null)
            {
                _popupPanel.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (_playButton != null)
            {
                _playButton.onClick.RemoveListener(OnPlayButtonClicked);
            }

            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveListener(OnCloseButtonClicked);
            }
        }

        #endregion

        #region Public API

        /// <summary>
        /// Wires all UI references without reflection (IL2CPP-safe).
        /// Call immediately after AddComponent, before BindButtons.
        /// </summary>
        public void Wire(GameObject popupPanel, Text levelNumberText, Text dishNameText,
            Text cityNameText, Text bestScoreText, Text costText, Button playButton, Button closeButton,
            Image[] starImages)
        {
            _popupPanel = popupPanel;
            _levelNumberText = levelNumberText;
            _dishNameText = dishNameText;
            _cityNameText = cityNameText;
            _bestScoreText = bestScoreText;
            _costText = costText;
            _playButton = playButton;
            _closeButton = closeButton;
            _starImages = starImages;
        }

        /// <summary>
        /// Registers button click listeners and hides popup. Call after Wire() when the
        /// component is created at runtime.
        /// </summary>
        public void BindButtons()
        {
            if (_playButton != null)
                _playButton.onClick.AddListener(OnPlayButtonClicked);

            if (_closeButton != null)
                _closeButton.onClick.AddListener(OnCloseButtonClicked);

            if (_popupPanel != null)
                _popupPanel.SetActive(false);
        }

        public void Show(int levelNumber, string dishName, string cityName, int bestStars, int bestScore)
        {
            _currentLevelNumber = levelNumber;

            if (_levelNumberText != null)
                _levelNumberText.text = $"Niveau {levelNumber}";

            if (_dishNameText != null)
                _dishNameText.text = dishName;

            if (_cityNameText != null)
                _cityNameText.text = cityName;

            if (_bestScoreText != null)
                _bestScoreText.text = bestScore > 0 ? $"Meilleur score: {bestScore}" : "Pas encore joue";

            UpdateStarDisplay(bestStars);

            // Check if player can afford this level
            UpdatePlayButtonState(levelNumber);

            if (_popupPanel != null)
                _popupPanel.SetActive(true);

            if (_enableDebugLogs)
            {
                Debug.Log($"[LevelInfoPopupUI] Showing level {levelNumber}: {dishName} ({cityName})");
            }
        }

        public void Hide()
        {
            if (_popupPanel != null)
            {
                _popupPanel.SetActive(false);
            }
        }

        #endregion

        #region Private Methods

        private void UpdateStarDisplay(int starCount)
        {
            if (_starImages == null) return;

            for (int i = 0; i < _starImages.Length; i++)
            {
                if (_starImages[i] != null)
                {
                    _starImages[i].gameObject.SetActive(true);
                    _starImages[i].color = (i < starCount) ? _starActiveColor : _starInactiveColor;
                }
            }
        }

        /// <summary>
        /// Checks if the player can afford the level and updates the Play button state.
        /// Disables the button and shows cost info if insufficient cauris.
        /// </summary>
        private void UpdatePlayButtonState(int levelNumber)
        {
            // Get level config to check cost
            if (!LevelManager.HasInstance)
            {
                Debug.LogWarning("[LevelInfoPopupUI] LevelManager not found. Cannot check cauris.");
                return;
            }

            var config = LevelManager.Instance.GetLevelConfig(levelNumber);
            if (config == null)
            {
                Debug.LogWarning($"[LevelInfoPopupUI] No config for level {levelNumber}");
                return;
            }

            int cost = Mathf.RoundToInt(config.marketBudget);
            int balance = GameSessionService.CaurisBalance;
            bool canAfford = GameSessionService.CanAffordLevel(cost);

            // Update cost text
            if (_costText != null)
            {
                if (canAfford)
                {
                    _costText.text = $"Cout: {cost} cauris";
                    _costText.color = Color.white;
                }
                else
                {
                    _costText.text = $"Cout: {cost} cauris (vous avez {balance})";
                    _costText.color = Color.red;
                }
            }

            // Enable/disable Play button
            // In dev builds, LevelFlowManager auto-resets cauris when insufficient,
            // so keep the button enabled to match that bypass.
            if (_playButton != null)
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                _playButton.interactable = true;
#else
                _playButton.interactable = canAfford;
#endif
            }

            if (_enableDebugLogs && !canAfford)
            {
                Debug.Log($"[LevelInfoPopupUI] Play button: cost={cost}, balance={balance}, canAfford={canAfford}");
            }
        }

        private void OnPlayButtonClicked()
        {
            Debug.Log($"[LevelInfoPopupUI] Play clicked for level {_currentLevelNumber}");

            // Set the selected level and trigger level flow via GameState transition.
            // LevelFlowManager listens for Loading state and calls ResolveAndStartLevel().
            LevelManager.SelectedLevelNumber = _currentLevelNumber;
            Hide();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.ChangeState(GameState.Loading);
            }
            else
            {
                Debug.LogError("[LevelInfoPopupUI] GameManager not found! Cannot start level.");
            }
        }

        private void OnCloseButtonClicked()
        {
            Hide();
        }

        #endregion
    }
}
