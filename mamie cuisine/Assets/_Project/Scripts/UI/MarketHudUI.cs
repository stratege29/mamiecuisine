using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// HUD orchestrator for the Market phase.
    /// Manages visibility and layout of all market-related UI components:
    ///   - BasketUI (ingredient collection progress)
    ///   - PowerUpActivationUI (power-up selection)
    ///   - Budget display
    ///   - Pause button
    ///
    /// Shows when GameState is Market, hides otherwise.
    /// Subscribes to GameStateChangedEvent for reactive visibility.
    /// Calculates responsive layout based on Screen.width.
    /// </summary>
    public class MarketHudUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Sub-Components")]
        [SerializeField] [Tooltip("Basket UI showing ingredient collection progress")]
        private BasketUI _basketUI;

        [SerializeField] [Tooltip("Power-up activation panel")]
        private PowerUpActivationUI _powerUpActivationUI;

        [Header("Budget Display")]
        [SerializeField] [Tooltip("Text showing remaining budget in cauris")]
        private Text _budgetText;

        [Header("Controls")]
        [SerializeField] [Tooltip("Pause button")]
        private Button _pauseButton;

        [Header("Layout Settings")]
        [SerializeField] [Tooltip("Minimum screen width for responsive layout")]
        private float _minScreenWidth = 720f;

        [SerializeField] [Tooltip("Maximum screen width for responsive layout")]
        private float _maxScreenWidth = 1440f;

        [SerializeField] [Tooltip("Base font size at min width")]
        private int _minFontSize = 24;

        [SerializeField] [Tooltip("Max font size at max width")]
        private int _maxFontSize = 36;

        [Header("Debug")]
        [SerializeField] [Tooltip("Enable debug logging for this component")]
        private bool _enableDebugLogs;

        #endregion

        #region Private State

        private int _currentBudget;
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
            GameEvents.Subscribe<GameEvents.MarketBudgetChangedEvent>(OnMarketBudgetChanged);

            if (_enableDebugLogs)
                Debug.Log("[MarketHudUI] Subscribed to GameStateChangedEvent and MarketBudgetChangedEvent");
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);
            GameEvents.Unsubscribe<GameEvents.MarketBudgetChangedEvent>(OnMarketBudgetChanged);

            if (_enableDebugLogs)
                Debug.Log("[MarketHudUI] Unsubscribed from events");
        }

        private void Start()
        {
            // Calculate initial layout
            CalculateLayout();
        }

        private void OnDestroy()
        {
            if (_pauseButton != null)
                _pauseButton.onClick.RemoveListener(OnPauseButtonClicked);
        }

        #endregion

        #region Public API

        /// <summary>
        /// Shows the market HUD and all sub-components.
        /// </summary>
        public void Show()
        {
            if (_isVisible) return;

            _isVisible = true;
            gameObject.SetActive(true);

            // Recalculate layout on show
            CalculateLayout();

            if (_enableDebugLogs)
                Debug.Log("[MarketHudUI] Market HUD shown");
        }

        /// <summary>
        /// Hides the market HUD and all sub-components.
        /// </summary>
        public void Hide()
        {
            if (!_isVisible) return;

            _isVisible = false;
            gameObject.SetActive(false);

            if (_enableDebugLogs)
                Debug.Log("[MarketHudUI] Market HUD hidden");
        }

        #endregion

        #region Event Handlers

        /// <summary>
        /// Handles game state changes. Shows HUD during Market state, hides otherwise.
        /// </summary>
        private void OnGameStateChanged(GameEvents.GameStateChangedEvent evt)
        {
            if (evt.NewState == GameState.Market)
            {
                Show();
            }
            else if (evt.PreviousState == GameState.Market)
            {
                Hide();
            }

            if (_enableDebugLogs)
                Debug.Log($"[MarketHudUI] GameState changed: {evt.PreviousState} -> {evt.NewState}");
        }

        /// <summary>
        /// Handles market budget changes. Updates the budget display text.
        /// </summary>
        private void OnMarketBudgetChanged(GameEvents.MarketBudgetChangedEvent evt)
        {
            _currentBudget = evt.RemainingBudget;
            UpdateBudgetDisplay();

            if (_enableDebugLogs)
                Debug.Log($"[MarketHudUI] Budget updated: {evt.RemainingBudget}/{evt.StartingBudget} ({evt.NormalizedRemaining:P0})");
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
                Debug.Log("[MarketHudUI] Pause button clicked - game paused");
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// Calculates responsive layout based on screen width.
        /// Adjusts font sizes and element spacing to fit various screen sizes.
        /// </summary>
        private void CalculateLayout()
        {
            float screenWidth = Screen.width;

            // Clamp screen width to responsive range
            float clampedWidth = Mathf.Clamp(screenWidth, _minScreenWidth, _maxScreenWidth);

            // Calculate normalized width (0 to 1)
            float normalizedWidth = (clampedWidth - _minScreenWidth) / (_maxScreenWidth - _minScreenWidth);

            // Calculate responsive font size for budget text
            if (_budgetText != null)
            {
                int fontSize = Mathf.RoundToInt(Mathf.Lerp(_minFontSize, _maxFontSize, normalizedWidth));
                _budgetText.fontSize = fontSize;
            }

            if (_enableDebugLogs)
                Debug.Log($"[MarketHudUI] Layout calculated for screen width {screenWidth}px (normalized: {normalizedWidth:F2})");
        }

        /// <summary>
        /// Updates the budget text display with current budget value.
        /// </summary>
        private void UpdateBudgetDisplay()
        {
            if (_budgetText != null)
            {
                _budgetText.text = $"Budget: {_currentBudget}";
            }
        }

        #endregion
    }
}
