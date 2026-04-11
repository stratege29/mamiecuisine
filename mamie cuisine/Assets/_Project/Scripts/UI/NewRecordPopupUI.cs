using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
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
        private TextMeshProUGUI _titleText;

        [SerializeField] [Tooltip("Old score label and value (e.g., 'Ancien: 1250')")]
        private TextMeshProUGUI _oldScoreText;

        [SerializeField] [Tooltip("New score label and animated value (e.g., 'Nouveau: 1800')")]
        private TextMeshProUGUI _newScoreText;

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

        private Sequence _showSequence;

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
            _showSequence?.Kill();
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
                _oldScoreText.text = $"Ancien: {oldScore}";

            // Activate popup
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);

            // Kill any running sequence
            _showSequence?.Kill();
            _showSequence = DOTween.Sequence();

            // Panel scale-in (0 -> 1 with OutBack for bouncy feel)
            if (_panelTransform != null)
            {
                _panelTransform.localScale = Vector3.zero;
                _showSequence.Append(
                    _panelTransform.DOScale(Vector3.one, GameConstants.POPUP_APPEAR_DURATION)
                                   .SetEase(Ease.OutBack));
            }

            // Animated score counter: count up from oldScore to newScore
            if (_newScoreText != null)
            {
                int displayed = oldScore;
                _newScoreText.text = oldScore.ToString();
                _showSequence.Append(
                    DOTween.To(
                            () => displayed,
                            x =>
                            {
                                displayed = x;
                                if (_newScoreText != null)
                                    _newScoreText.text = x.ToString();
                            },
                            newScore,
                            GameConstants.NEW_RECORD_CLIMB_DURATION)
                           .SetEase(Ease.OutQuad));
            }

            _showSequence.SetAutoKill(true);

            if (_enableDebugLogs)
                Debug.Log($"[NewRecordPopupUI] Showing popup: Old={oldScore}, New={newScore}");
        }

        /// <summary>
        /// Hides the new record popup.
        /// </summary>
        public void Hide()
        {
            _showSequence?.Kill();
            _showSequence = null;

            gameObject.SetActive(false);

            if (_enableDebugLogs)
                Debug.Log("[NewRecordPopupUI] Popup hidden");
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
    }
}
