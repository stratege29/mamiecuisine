using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Popup displayed when the player beats their previous high score on a level.
    /// Shows old vs new score with animated score climb effect.
    ///
    /// Features:
    /// - Trophy icon
    /// - Old score display
    /// - New score display with animated climb from old to new
    /// - Panel scale animation
    /// - Continue button to dismiss
    /// </summary>
    public class NewRecordPopupUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("UI Elements")]
        [SerializeField] [Tooltip("Title text (e.g., 'Nouveau record!')")]
        private Text _titleText;

        [SerializeField] [Tooltip("Old score label and value (e.g., 'Ancien: 1250')")]
        private Text _oldScoreText;

        [SerializeField] [Tooltip("New score label and animated value (e.g., 'Nouveau: 1800')")]
        private Text _newScoreText;

        [SerializeField] [Tooltip("Trophy or star icon image")]
        private Image _trophyImage;

        [Header("Animation")]
        [SerializeField] [Tooltip("Panel transform to animate")]
        private RectTransform _panelTransform;

        [Header("Button")]
        [SerializeField] [Tooltip("Continue button to dismiss popup")]
        private Button _continueButton;

        [Header("Debug")]
        [SerializeField] [Tooltip("Enable debug logging for this component")]
        private bool _enableDebugLogs;

        #endregion

        #region Private State

        private int _displayedScore;
        private int _targetScore;
        private float _climbTimer;
        private bool _isClimbing;
        private Coroutine _showCoroutine;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            // Set up button listener
            if (_continueButton != null)
            {
                _continueButton.onClick.AddListener(OnContinueClicked);
            }

            // Set default title text if empty
            if (_titleText != null && string.IsNullOrEmpty(_titleText.text))
            {
                _titleText.text = "Nouveau record!";
            }

            // Hide popup initially
            gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            // Subscribe to new record event
            GameEvents.Subscribe<GameEvents.NewRecordEvent>(OnNewRecord);
        }

        private void OnDisable()
        {
            // Unsubscribe from new record event
            GameEvents.Unsubscribe<GameEvents.NewRecordEvent>(OnNewRecord);
        }

        private void OnDestroy()
        {
            // Clean up button listener
            if (_continueButton != null)
            {
                _continueButton.onClick.RemoveListener(OnContinueClicked);
            }
        }

        private void Update()
        {
            if (!_isClimbing)
            {
                return;
            }

            // Lerp displayed score toward target score
            _climbTimer += Time.deltaTime;
            float normalizedTime = Mathf.Clamp01(_climbTimer / GameConstants.NEW_RECORD_CLIMB_DURATION);

            _displayedScore = Mathf.RoundToInt(Mathf.Lerp(_displayedScore, _targetScore, normalizedTime));

            // Update new score text
            if (_newScoreText != null)
            {
                _newScoreText.text = _displayedScore.ToString();
            }

            // Stop climbing when complete
            if (normalizedTime >= 1f)
            {
                _isClimbing = false;
                _displayedScore = _targetScore;

                if (_newScoreText != null)
                {
                    _newScoreText.text = _targetScore.ToString();
                }

                if (_enableDebugLogs)
                {
                    Debug.Log($"[NewRecordPopupUI] Score climb complete: {_targetScore}");
                }
            }
        }

        #endregion

        #region Event Handlers

        /// <summary>
        /// Called when a new record is set.
        /// </summary>
        private void OnNewRecord(GameEvents.NewRecordEvent evt)
        {
            Show(evt.OldScore, evt.NewScore);
        }

        #endregion

        #region Public API

        /// <summary>
        /// Shows the new record popup with score climb animation.
        /// </summary>
        /// <param name="oldScore">Previous high score.</param>
        /// <param name="newScore">New high score.</param>
        public void Show(int oldScore, int newScore)
        {
            // Set old score text
            if (_oldScoreText != null)
            {
                _oldScoreText.text = $"Ancien: {oldScore}";
            }

            // Initialize climb animation
            _displayedScore = oldScore;
            _targetScore = newScore;
            _climbTimer = 0f;
            _isClimbing = true;

            // Activate popup
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }

            // Start panel scale animation
            if (_showCoroutine != null)
            {
                StopCoroutine(_showCoroutine);
            }
            _showCoroutine = StartCoroutine(PanelScaleAnimation());

            if (_enableDebugLogs)
            {
                Debug.Log($"[NewRecordPopupUI] Showing popup: Old={oldScore}, New={newScore}");
            }
        }

        /// <summary>
        /// Hides the new record popup.
        /// </summary>
        public void Hide()
        {
            _isClimbing = false;

            if (_showCoroutine != null)
            {
                StopCoroutine(_showCoroutine);
                _showCoroutine = null;
            }

            gameObject.SetActive(false);

            if (_enableDebugLogs)
            {
                Debug.Log("[NewRecordPopupUI] Popup hidden");
            }
        }

        #endregion

        #region Button Handlers

        /// <summary>
        /// Called when continue button is clicked.
        /// </summary>
        private void OnContinueClicked()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[NewRecordPopupUI] Continue button clicked");
            }

            Hide();
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// Panel scale animation coroutine.
        /// Scales panel from 0 to 1.
        /// </summary>
        private IEnumerator PanelScaleAnimation()
        {
            if (_panelTransform == null)
            {
                yield break;
            }

            // Reset panel scale to 0
            _panelTransform.localScale = Vector3.zero;

            // Scale from 0 to 1
            float duration = GameConstants.POPUP_APPEAR_DURATION;
            float timer = 0f;

            while (timer < duration)
            {
                timer += Time.deltaTime;
                float t = timer / duration;
                float scale = Mathf.Lerp(0f, 1f, t);
                _panelTransform.localScale = Vector3.one * scale;
                yield return null;
            }

            // Final scale
            _panelTransform.localScale = Vector3.one;

            _showCoroutine = null;
        }

        #endregion
    }
}
