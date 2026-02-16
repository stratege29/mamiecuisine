using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// HUD orchestrator for the Kitchen and MamieChallenge phases.
    /// Manages visibility and layout of all kitchen-related UI components:
    ///   - RecipeTrackerUI (dish production progress)
    ///   - FireGaugeUI (fire gauge and multiplier)
    ///   - ActiveBonusUI (Maggi/Piment/Legendary bonuses)
    ///   - PowerUpActivationUI (power-up selection)
    ///   - Score display with animated counter
    ///   - Multiplier display
    ///   - Pause button
    ///
    /// Shows when GameState is Kitchen or MamieChallenge, hides otherwise.
    /// Subscribes to GameStateChangedEvent and ScoreChangedEvent for reactive updates.
    /// Features animated score counter that smoothly lerps to target value.
    /// </summary>
    public class KitchenHudUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Sub-Components")]
        [SerializeField] [Tooltip("Recipe tracker showing dish production progress")]
        private RecipeTrackerUI _recipeTrackerUI;

        [SerializeField] [Tooltip("Fire gauge visual display")]
        private FireGaugeUI _fireGaugeUI;

        [SerializeField] [Tooltip("Active bonus indicators (Maggi/Piment/Legendary)")]
        private ActiveBonusUI _activeBonusUI;

        [SerializeField] [Tooltip("Power-up activation panel")]
        private PowerUpActivationUI _powerUpActivationUI;

        [Header("Score Display")]
        [SerializeField] [Tooltip("Text showing current score")]
        private Text _scoreText;

        [SerializeField] [Tooltip("Text showing score multiplier")]
        private Text _multiplierText;

        [Header("Controls")]
        [SerializeField] [Tooltip("Pause button")]
        private Button _pauseButton;

        [Header("Animation Settings")]
        [SerializeField] [Tooltip("Speed at which displayed score moves toward target")]
        private float _scoreCounterSpeed = 500f;

        [Header("Debug")]
        [SerializeField] [Tooltip("Enable debug logging for this component")]
        private bool _enableDebugLogs;

        #endregion

        #region Private State

        private int _displayedScore;
        private int _targetScore;
        private float _currentMultiplier = 1f;
        private bool _isVisible;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            // Cache references
            if (_pauseButton != null)
                _pauseButton.onClick.AddListener(OnPauseButtonClicked);

            // Hide by default
            Hide();
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);
            GameEvents.Subscribe<GameEvents.ScoreChangedEvent>(OnScoreChanged);
            GameEvents.Subscribe<GameEvents.FireGaugeChangedEvent>(OnFireGaugeChanged);

            if (_enableDebugLogs)
                Debug.Log("[KitchenHudUI] Subscribed to GameStateChangedEvent, ScoreChangedEvent, and FireGaugeChangedEvent");
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);
            GameEvents.Unsubscribe<GameEvents.ScoreChangedEvent>(OnScoreChanged);
            GameEvents.Unsubscribe<GameEvents.FireGaugeChangedEvent>(OnFireGaugeChanged);

            if (_enableDebugLogs)
                Debug.Log("[KitchenHudUI] Unsubscribed from events");
        }

        private void Update()
        {
            // Animated score counter - lerp displayed score toward target
            if (_displayedScore != _targetScore)
            {
                float previousDisplayed = _displayedScore;
                _displayedScore = (int)Mathf.MoveTowards(_displayedScore, _targetScore, _scoreCounterSpeed * Time.deltaTime);

                // Update text only when value changes (avoid constant string allocations)
                if (_displayedScore != (int)previousDisplayed)
                {
                    UpdateScoreDisplay();
                }
            }
        }

        private void OnDestroy()
        {
            if (_pauseButton != null)
                _pauseButton.onClick.RemoveListener(OnPauseButtonClicked);
        }

        #endregion

        #region Public API

        /// <summary>
        /// Shows the kitchen HUD and all sub-components.
        /// </summary>
        public void Show()
        {
            if (_isVisible) return;

            _isVisible = true;
            gameObject.SetActive(true);

            // Reset score display
            _displayedScore = 0;
            _targetScore = 0;
            UpdateScoreDisplay();
            UpdateMultiplierDisplay();

            if (_enableDebugLogs)
                Debug.Log("[KitchenHudUI] Kitchen HUD shown");
        }

        /// <summary>
        /// Hides the kitchen HUD and all sub-components.
        /// </summary>
        public void Hide()
        {
            if (!_isVisible) return;

            _isVisible = false;
            gameObject.SetActive(false);

            if (_enableDebugLogs)
                Debug.Log("[KitchenHudUI] Kitchen HUD hidden");
        }

        #endregion

        #region Event Handlers

        /// <summary>
        /// Handles game state changes. Shows HUD during Kitchen and MamieChallenge states, hides otherwise.
        /// </summary>
        private void OnGameStateChanged(GameEvents.GameStateChangedEvent evt)
        {
            if (evt.NewState == GameState.Kitchen || evt.NewState == GameState.MamieChallenge)
            {
                Show();
            }
            else if (evt.PreviousState == GameState.Kitchen || evt.PreviousState == GameState.MamieChallenge)
            {
                Hide();
            }

            if (_enableDebugLogs)
                Debug.Log($"[KitchenHudUI] GameState changed: {evt.PreviousState} -> {evt.NewState}");
        }

        /// <summary>
        /// Handles score changes. Updates target score for animated counter.
        /// </summary>
        private void OnScoreChanged(GameEvents.ScoreChangedEvent evt)
        {
            _targetScore = evt.NewScore;

            // If this is the first score update, snap to target immediately
            if (_displayedScore == 0 && evt.PreviousScore == 0)
            {
                _displayedScore = _targetScore;
                UpdateScoreDisplay();
            }

            if (_enableDebugLogs)
                Debug.Log($"[KitchenHudUI] Score changed: {evt.PreviousScore} -> {evt.NewScore} (Delta: {evt.Delta:+#;-#;0})");
        }

        /// <summary>
        /// Handles fire gauge changes. Updates multiplier display.
        /// </summary>
        private void OnFireGaugeChanged(GameEvents.FireGaugeChangedEvent evt)
        {
            _currentMultiplier = evt.ScoreMultiplier;
            UpdateMultiplierDisplay();

            if (_enableDebugLogs)
                Debug.Log($"[KitchenHudUI] Fire gauge changed: {evt.FireZone} zone, x{evt.ScoreMultiplier} multiplier");
        }

        /// <summary>
        /// Handles pause button click. Publishes PauseStateChangedEvent.
        /// </summary>
        private void OnPauseButtonClicked()
        {
            GameEvents.Publish(new GameEvents.PauseStateChangedEvent
            {
                IsPaused = true
            });

            if (_enableDebugLogs)
                Debug.Log("[KitchenHudUI] Pause button clicked - game paused");
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// Updates the score text display with current displayed value.
        /// </summary>
        private void UpdateScoreDisplay()
        {
            if (_scoreText != null)
            {
                _scoreText.text = _displayedScore.ToString();
            }
        }

        /// <summary>
        /// Updates the multiplier text display with current multiplier value.
        /// </summary>
        private void UpdateMultiplierDisplay()
        {
            if (_multiplierText != null)
            {
                // Format multiplier as whole number if it's an integer, otherwise show 1 decimal
                string multiplierStr = _currentMultiplier == Mathf.Floor(_currentMultiplier)
                    ? $"x{_currentMultiplier:F0}"
                    : $"x{_currentMultiplier:F1}";

                _multiplierText.text = multiplierStr;
            }
        }

        #endregion
    }
}
