using System;
using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Main menu screen with navigation and background animations.
    /// Shows title, player profile, and entry points to gameplay and features.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Title")]
        [SerializeField] private Text _titleText;
        [Tooltip("Logo image for the game")]
        [SerializeField] private Image _logoImage;

        [Header("Background Animation")]
        [Tooltip("Steam/smoke image that animates vertically")]
        [SerializeField] private Image _steamImage;
        [SerializeField] private float _steamSpeed = 0.5f;
        [SerializeField] private float _steamAmplitude = 10f;

        [Header("Navigation Buttons")]
        [SerializeField] private Button _playButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _recipeBookButton;
        [SerializeField] private Button _shopButton;

        [Header("Header Display")]
        [SerializeField] private GameObject _caurisDisplay;
        [SerializeField] private GameObject _livesDisplay;

        [Header("Player Profile")]
        [SerializeField] private Image _avatarImage;
        [SerializeField] private Text _playerNameText;
        [SerializeField] private Text _playerLevelText;

        [Header("Sub-screens")]
        [Tooltip("Map of Cote d'Ivoire with level progression.")]
        [SerializeField] private CoteIvoireMapUI _mapScreen;
        [Tooltip("Recipe book collection screen.")]
        [SerializeField] private CahierRecettesUI _recipeBookScreen;

        [Header("Placeholders")]
        [Tooltip("Generic popup for 'Coming soon' messages")]
        [SerializeField] private GenericPopupUI _genericPopup;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Private State

        private Vector3 _steamInitialPosition;
        private float _steamAnimationTime;
        private SettingsScreenUI _settingsScreen;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_steamImage != null)
            {
                _steamInitialPosition = _steamImage.transform.localPosition;
            }

            // Subscribe to button clicks
            if (_playButton != null)
            {
                _playButton.onClick.AddListener(OnPlayClicked);
            }

            if (_settingsButton != null)
            {
                _settingsButton.onClick.AddListener(OnSettingsClicked);
            }

            if (_recipeBookButton != null)
            {
                _recipeBookButton.onClick.AddListener(OnRecipeBookClicked);
            }

            if (_shopButton != null)
            {
                _shopButton.onClick.AddListener(OnShopClicked);
            }

            // Find or cache settings screen reference
            _settingsScreen = FindObjectOfType<SettingsScreenUI>(true);

            if (_enableDebugLogs)
            {
                Debug.Log("[MainMenuUI] Awake complete");
            }
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);

            if (_enableDebugLogs)
            {
                Debug.Log("[MainMenuUI] Subscribed to GameStateChangedEvent");
            }
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);

            if (_enableDebugLogs)
            {
                Debug.Log("[MainMenuUI] Unsubscribed from GameStateChangedEvent");
            }
        }

        private void OnDestroy()
        {
            // Clean up button listeners
            if (_playButton != null)
            {
                _playButton.onClick.RemoveListener(OnPlayClicked);
            }

            if (_settingsButton != null)
            {
                _settingsButton.onClick.RemoveListener(OnSettingsClicked);
            }

            if (_recipeBookButton != null)
            {
                _recipeBookButton.onClick.RemoveListener(OnRecipeBookClicked);
            }

            if (_shopButton != null)
            {
                _shopButton.onClick.RemoveListener(OnShopClicked);
            }

            if (_enableDebugLogs)
            {
                Debug.Log("[MainMenuUI] OnDestroy complete");
            }
        }

        private void Update()
        {
            AnimateSteam();
        }

        #endregion

        #region Public API

        /// <summary>
        /// Shows the main menu UI.
        /// </summary>
        public void Show()
        {
            gameObject.SetActive(true);
            RefreshPlayerProfile();

            if (_enableDebugLogs)
            {
                Debug.Log("[MainMenuUI] Main menu shown");
            }
        }

        /// <summary>
        /// Hides the main menu UI.
        /// </summary>
        public void Hide()
        {
            gameObject.SetActive(false);

            if (_enableDebugLogs)
            {
                Debug.Log("[MainMenuUI] Main menu hidden");
            }
        }

        #endregion

        #region Event Handlers

        private void OnGameStateChanged(GameEvents.GameStateChangedEvent evt)
        {
            if (evt.NewState == GameState.MainMenu)
            {
                Show();
            }
            else
            {
                Hide();
            }

            if (_enableDebugLogs)
            {
                Debug.Log($"[MainMenuUI] GameState changed: {evt.PreviousState} -> {evt.NewState}");
            }
        }

        private void OnPlayClicked()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[MainMenuUI] Play button clicked");
            }

            // Open the map screen for level selection
            if (_mapScreen != null)
            {
                _mapScreen.Show();
            }
            else
            {
                // Fallback: start highest unlocked level directly
                if (GameManager.Instance == null)
                {
                    Debug.LogError("[MainMenuUI] GameManager instance not found!");
                    return;
                }

                if (LevelManager.HasInstance)
                {
                    LevelManager.SelectedLevelNumber = LevelManager.Instance.HighestUnlockedLevel;
                }

                GameManager.Instance.ChangeState(GameState.Loading);
            }
        }

        private void OnSettingsClicked()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[MainMenuUI] Settings button clicked");
            }

            if (_settingsScreen != null)
            {
                _settingsScreen.Show();
            }
            else
            {
                Debug.LogError("[MainMenuUI] SettingsScreenUI not found!");
            }
        }

        private void OnRecipeBookClicked()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[MainMenuUI] Recipe book button clicked");
            }

            if (_recipeBookScreen != null)
            {
                _recipeBookScreen.Show();
            }
            else if (_genericPopup != null)
            {
                _genericPopup.Show(
                    "Cahier de Recettes",
                    "Bientot disponible !",
                    "OK",
                    null
                );
            }
        }

        private void OnShopClicked()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[MainMenuUI] Shop button clicked");
            }

            if (_genericPopup != null)
            {
                _genericPopup.Show(
                    "Boutique",
                    "Bientot disponible !",
                    "OK",
                    null
                );
            }
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// Animates the steam image with a vertical sine wave motion.
        /// </summary>
        private void AnimateSteam()
        {
            if (_steamImage == null)
            {
                return;
            }

            _steamAnimationTime += Time.deltaTime * _steamSpeed;
            float offsetY = Mathf.Sin(_steamAnimationTime) * _steamAmplitude;

            Vector3 newPosition = _steamInitialPosition;
            newPosition.y += offsetY;
            _steamImage.transform.localPosition = newPosition;
        }

        /// <summary>
        /// Refreshes player profile display with current data.
        /// </summary>
        private void RefreshPlayerProfile()
        {
            // Load player data from PlayerPrefs
            string playerName = PlayerPrefs.GetString("PlayerName", "Mamie");
            int playerLevel = PlayerPrefs.GetInt("PlayerLevel", 1);

            if (_playerNameText != null)
            {
                _playerNameText.text = playerName;
            }

            if (_playerLevelText != null)
            {
                _playerLevelText.text = $"Niveau {playerLevel}";
            }

            if (_enableDebugLogs)
            {
                Debug.Log($"[MainMenuUI] Player profile refreshed: {playerName}, Level {playerLevel}");
            }
        }

        #endregion
    }
}
