using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Core;
using MamieCuisine.Utils;
using MamieCuisine.Gameplay;

namespace MamieCuisine.UI
{
    /// <summary>
    /// HUD orchestrator for the Market phase.
    /// Uses CanvasGroup for visibility (NOT SetActive) so events stay subscribed
    /// even when the HUD is hidden. The GameObject must remain active.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class MarketHudUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Sub-Components")]
        [SerializeField] private BasketUI _basketUI;
        [SerializeField] private PowerUpSlotsHUD _powerUpSlotsHUD;

        [Header("Moves Display")]
        [SerializeField] private Text _budgetText;
        [SerializeField] private Text _movesLabel;

        [Header("Controls")]
        [SerializeField] private Button _pauseButton;

        [Header("Layout Settings")]
        [SerializeField] private float _minScreenWidth = 720f;
        [SerializeField] private float _maxScreenWidth = 1440f;
        [SerializeField] private int _minFontSize = 24;
        [SerializeField] private int _maxFontSize = 36;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Private State

        private CanvasGroup _canvasGroup;
        private int _currentMoves;
        private int _startingMoves;
        private bool _isVisible;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null)
                _canvasGroup = gameObject.AddComponent<CanvasGroup>();

            if (_pauseButton != null)
                _pauseButton.onClick.AddListener(OnPauseButtonClicked);

            // Ensure GO stays active so OnEnable fires and events get subscribed.
            gameObject.SetActive(true);
            Hide();
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);
            GameEvents.Subscribe<GameEvents.MarketBudgetChangedEvent>(OnMarketBudgetChanged);

            if (_enableDebugLogs)
                Debug.Log("[MarketHudUI] Subscribed to events");
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);
            GameEvents.Unsubscribe<GameEvents.MarketBudgetChangedEvent>(OnMarketBudgetChanged);
        }

        private void Start()
        {
            CalculateLayout();
        }

        private void OnDestroy()
        {
            if (_pauseButton != null)
                _pauseButton.onClick.RemoveListener(OnPauseButtonClicked);
        }

        #endregion

        #region Public API

        public void Show()
        {
            if (_isVisible) return;
            _isVisible = true;

            if (!gameObject.activeSelf)
                gameObject.SetActive(true);

            if (_canvasGroup == null)
                _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 1f;
                _canvasGroup.interactable = true;
                _canvasGroup.blocksRaycasts = true;
            }

            // Auto-discover or create PowerUpSlotsHUD
            EnsurePowerUpSlotsHUD();
            if (_powerUpSlotsHUD != null)
                _powerUpSlotsHUD.gameObject.SetActive(true);

            CalculateLayout();

            if (_enableDebugLogs)
                Debug.Log("[MarketHudUI] Market HUD shown");
        }

        public void Hide()
        {
            _isVisible = false;

            if (_canvasGroup == null)
                _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 0f;
                _canvasGroup.interactable = false;
                _canvasGroup.blocksRaycasts = false;
            }

            if (_enableDebugLogs)
                Debug.Log("[MarketHudUI] Market HUD hidden");
        }

        #endregion

        #region Event Handlers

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

        private void OnMarketBudgetChanged(GameEvents.MarketBudgetChangedEvent evt)
        {
            _currentMoves = evt.RemainingBudget;
            _startingMoves = evt.StartingBudget;
            UpdateMovesDisplay();

            if (_enableDebugLogs)
                Debug.Log($"[MarketHudUI] Moves updated: {evt.RemainingBudget}/{evt.StartingBudget} ({evt.NormalizedRemaining:P0})");
        }

        private void OnPauseButtonClicked()
        {
            GameEvents.Publish(new GameEvents.PauseStateChangedEvent { IsPaused = true });

            if (_enableDebugLogs)
                Debug.Log("[MarketHudUI] Pause button clicked - game paused");
        }

        #endregion

        #region Helper Methods

        private void CalculateLayout()
        {
            float screenWidth = Screen.width;
            float clampedWidth = Mathf.Clamp(screenWidth, _minScreenWidth, _maxScreenWidth);
            float normalizedWidth = (clampedWidth - _minScreenWidth) / (_maxScreenWidth - _minScreenWidth);

            if (_budgetText != null)
            {
                int fontSize = Mathf.RoundToInt(Mathf.Lerp(_minFontSize, _maxFontSize, normalizedWidth));
                _budgetText.fontSize = fontSize;
            }
        }

        private void UpdateMovesDisplay()
        {
            if (_budgetText != null)
                _budgetText.text = $"Coups: {_currentMoves}/{_startingMoves}";
        }

        private void EnsurePowerUpSlotsHUD()
        {
            if (_powerUpSlotsHUD != null) return;

            _powerUpSlotsHUD = GetComponentInChildren<PowerUpSlotsHUD>(true);
            if (_powerUpSlotsHUD != null)
            {
                if (_enableDebugLogs)
                    Debug.Log("[MarketHudUI] Found existing PowerUpSlotsHUD in children");
                return;
            }

            _powerUpSlotsHUD = PowerUpSlotsHUDFactory.Create(transform);
            Debug.Log("[MarketHudUI] Created PowerUpSlotsHUD at runtime");
        }

        #endregion
    }
}
