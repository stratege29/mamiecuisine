using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Core;
using MamieCuisine.Utils;
using MamieCuisine.Gameplay;

namespace MamieCuisine.UI
{
    /// <summary>
    /// HUD orchestrator for the Kitchen and MamieChallenge phases.
    /// Uses CanvasGroup for visibility (NOT SetActive) so events stay subscribed
    /// even when the HUD is hidden. The GameObject must remain active.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class KitchenHudUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Sub-Components")]
        [SerializeField] private RecipeTrackerUI _recipeTrackerUI;
        [SerializeField] private FireGaugeUI _fireGaugeUI;
        [SerializeField] private ActiveBonusUI _activeBonusUI;
        [SerializeField] private PowerUpSlotsHUD _powerUpSlotsHUD;

        [Header("Score Display")]
        [SerializeField] private Text _scoreText;
        [SerializeField] private Text _multiplierText;

        [Header("Controls")]
        [SerializeField] private Button _pauseButton;

        [Header("Animation Settings")]
        [SerializeField] private float _scoreCounterSpeed = 500f;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Private State

        private CanvasGroup _canvasGroup;
        private int _displayedScore;
        private int _targetScore;
        private float _currentMultiplier = 1f;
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

            // Ensure the GO is active so OnEnable fires and events get subscribed.
            // Visibility is controlled via CanvasGroup, not SetActive.
            gameObject.SetActive(true);
            Hide();
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);
            GameEvents.Subscribe<GameEvents.ScoreChangedEvent>(OnScoreChanged);
            GameEvents.Subscribe<GameEvents.FireGaugeChangedEvent>(OnFireGaugeChanged);

            if (_enableDebugLogs)
                Debug.Log("[KitchenHudUI] Subscribed to events");
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);
            GameEvents.Unsubscribe<GameEvents.ScoreChangedEvent>(OnScoreChanged);
            GameEvents.Unsubscribe<GameEvents.FireGaugeChangedEvent>(OnFireGaugeChanged);
        }

        private void Update()
        {
            if (!_isVisible) return;

            if (_displayedScore != _targetScore)
            {
                float previousDisplayed = _displayedScore;
                _displayedScore = (int)Mathf.MoveTowards(_displayedScore, _targetScore, _scoreCounterSpeed * Time.deltaTime);

                if (_displayedScore != (int)previousDisplayed)
                    UpdateScoreDisplay();
            }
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

            // Ensure GO is active (in case it was deactivated externally)
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);

            // Show via CanvasGroup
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

            // Reset score display
            _displayedScore = 0;
            _targetScore = 0;
            UpdateScoreDisplay();
            UpdateMultiplierDisplay();

            if (_enableDebugLogs)
                Debug.Log("[KitchenHudUI] Kitchen HUD shown");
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
                Debug.Log("[KitchenHudUI] Kitchen HUD hidden");
        }

        #endregion

        #region Event Handlers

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

        private void OnScoreChanged(GameEvents.ScoreChangedEvent evt)
        {
            _targetScore = evt.NewScore;

            if (_displayedScore == 0 && evt.PreviousScore == 0)
            {
                _displayedScore = _targetScore;
                UpdateScoreDisplay();
            }

            if (_enableDebugLogs)
                Debug.Log($"[KitchenHudUI] Score changed: {evt.PreviousScore} -> {evt.NewScore} (Delta: {evt.Delta:+#;-#;0})");
        }

        private void OnFireGaugeChanged(GameEvents.FireGaugeChangedEvent evt)
        {
            _currentMultiplier = evt.ScoreMultiplier;
            UpdateMultiplierDisplay();

            if (_enableDebugLogs)
                Debug.Log($"[KitchenHudUI] Fire gauge changed: {evt.FireZone} zone, x{evt.ScoreMultiplier} multiplier");
        }

        private void OnPauseButtonClicked()
        {
            GameEvents.Publish(new GameEvents.PauseStateChangedEvent { IsPaused = true });

            if (_enableDebugLogs)
                Debug.Log("[KitchenHudUI] Pause button clicked - game paused");
        }

        #endregion

        #region Helper Methods

        private void UpdateScoreDisplay()
        {
            if (_scoreText != null)
                _scoreText.text = _displayedScore.ToString();
        }

        private void UpdateMultiplierDisplay()
        {
            if (_multiplierText != null)
            {
                string multiplierStr = _currentMultiplier == Mathf.Floor(_currentMultiplier)
                    ? $"x{_currentMultiplier:F0}"
                    : $"x{_currentMultiplier:F1}";
                _multiplierText.text = multiplierStr;
            }
        }

        private void EnsurePowerUpSlotsHUD()
        {
            if (_powerUpSlotsHUD != null) return;

            _powerUpSlotsHUD = GetComponentInChildren<PowerUpSlotsHUD>(true);
            if (_powerUpSlotsHUD != null)
            {
                if (_enableDebugLogs)
                    Debug.Log("[KitchenHudUI] Found existing PowerUpSlotsHUD in children");
                return;
            }

            // Create at runtime as fallback
            _powerUpSlotsHUD = PowerUpSlotsHUDFactory.Create(transform);
            Debug.Log("[KitchenHudUI] Created PowerUpSlotsHUD at runtime");
        }

        #endregion
    }
}
