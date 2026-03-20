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

        [Header("Header Objective")]
        [SerializeField] [Tooltip("GameObject with TMP or Text showing dish name + dish count (e.g. 'GARBA  2/5')")]
        private GameObject _objectiveLabelGO;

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
        private string _dishName;
        private int _dishTarget;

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
            GameEvents.Subscribe<GameEvents.DishProducedEvent>(OnDishProduced);

            if (_enableDebugLogs)
                Debug.Log("[KitchenHudUI] Subscribed to events");
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);
            GameEvents.Unsubscribe<GameEvents.ScoreChangedEvent>(OnScoreChanged);
            GameEvents.Unsubscribe<GameEvents.FireGaugeChangedEvent>(OnFireGaugeChanged);
            GameEvents.Unsubscribe<GameEvents.DishProducedEvent>(OnDishProduced);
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
            UpdateObjectiveText(0);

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

        /// <summary>
        /// Sets the header objective text with dish name and target.
        /// Called by KitchenGameManager after initialization.
        /// </summary>
        public void SetObjective(string dishName, int targetCount)
        {
            _dishName = dishName;
            _dishTarget = targetCount;
            UpdateObjectiveText(0);
        }

        /// <summary>
        /// SendMessage-compatible entry point for SetObjective.
        /// Receives object[] { string dishName, int targetCount }.
        /// </summary>
        public void SetObjectiveFromManager(object[] args)
        {
            if (args == null || args.Length < 2) return;
            string dishName = args[0] as string;
            int targetCount = (int)args[1];
            SetObjective(dishName, targetCount);
        }

        #endregion

        #region Event Handlers

        private void OnDishProduced(GameEvents.DishProducedEvent evt)
        {
            UpdateObjectiveText(evt.TotalProduced);
        }

        private void OnGameStateChanged(GameEvents.GameStateChangedEvent evt)
        {
            if (evt.NewState == GameState.Kitchen)
            {
                Show();
            }
            else if (evt.PreviousState == GameState.Kitchen && evt.NewState != GameState.Kitchen)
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

        private void UpdateObjectiveText(int currentDishes)
        {
            if (string.IsNullOrEmpty(_dishName)) return;

            string text = $"{_dishName.ToUpper()}  {currentDishes}/{_dishTarget}";

            // Try assigned reference first
            if (_objectiveLabelGO != null)
            {
                SetTextOnGameObject(_objectiveLabelGO, text);
                return;
            }

            // Auto-find ObjectiveLabel in children
            var found = FindChildRecursive(transform, "ObjectiveLabel");
            if (found != null)
            {
                _objectiveLabelGO = found.gameObject;
                SetTextOnGameObject(_objectiveLabelGO, text);
            }
        }

        /// <summary>
        /// Sets text on a GameObject that may have either TMP or legacy Text.
        /// </summary>
        private static void SetTextOnGameObject(GameObject go, string text)
        {
            // Try legacy Text first
            var legacyText = go.GetComponent<Text>();
            if (legacyText != null)
            {
                legacyText.text = text;
                return;
            }

            // Try TMP via reflection (avoids assembly dependency)
            var components = go.GetComponents<Component>();
            foreach (var comp in components)
            {
                if (comp == null) continue;
                var type = comp.GetType();
                if (type.Name == "TextMeshProUGUI" || type.Name == "TMP_Text")
                {
                    var textProp = type.GetProperty("text");
                    if (textProp != null)
                    {
                        textProp.SetValue(comp, text);
                        return;
                    }
                }
            }
        }

        private static Transform FindChildRecursive(Transform parent, string name)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i);
                if (child.name == name) return child;
                var found = FindChildRecursive(child, name);
                if (found != null) return found;
            }
            return null;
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
