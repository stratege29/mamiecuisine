using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Core;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Festive popup displayed when a new level is unlocked.
    /// Shows the dish name, city name, and optional dish icon with celebration animations.
    ///
    /// Features:
    /// - Panel scale animation with overshoot easing (0 -> 1.2 -> 1.0)
    /// - Staggered activation of celebration stars
    /// - Displays level number, dish name, and city
    /// - Continue button to dismiss the popup
    /// </summary>
    public class LevelUnlockedPopupUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("UI Elements")]
        [SerializeField] [Tooltip("Title text (e.g., 'Nouveau niveau deverrouille!')")]
        private Text _titleText;

        [SerializeField] [Tooltip("Dish name text (e.g., 'Alloco')")]
        private Text _dishNameText;

        [SerializeField] [Tooltip("City name text (e.g., 'Abidjan')")]
        private Text _cityNameText;

        [SerializeField] [Tooltip("Dish icon placeholder image")]
        private Image _dishIconPlaceholder;

        [Header("Animation")]
        [SerializeField] [Tooltip("Panel transform to animate")]
        private RectTransform _panelTransform;

        [SerializeField] [Tooltip("Array of celebration star images to animate")]
        private Image[] _celebrationStars;

        [Header("Button")]
        [SerializeField] [Tooltip("Continue button to dismiss popup")]
        private Button _continueButton;

        [Header("Debug")]
        [SerializeField] [Tooltip("Enable debug logging for this component")]
        private bool _enableDebugLogs;

        #endregion

        #region Private State

        private Coroutine _animationCoroutine;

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
                _titleText.text = "Nouveau niveau deverrouille!";
            }

            // Hide all celebration stars initially
            if (_celebrationStars != null)
            {
                foreach (var star in _celebrationStars)
                {
                    if (star != null)
                    {
                        star.gameObject.SetActive(false);
                    }
                }
            }

            // Hide popup initially
            gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            // Subscribe to level unlocked event
            GameEvents.Subscribe<GameEvents.LevelUnlockedEvent>(OnLevelUnlocked);
        }

        private void OnDisable()
        {
            // Unsubscribe from level unlocked event
            GameEvents.Unsubscribe<GameEvents.LevelUnlockedEvent>(OnLevelUnlocked);
        }

        private void OnDestroy()
        {
            // Clean up button listener
            if (_continueButton != null)
            {
                _continueButton.onClick.RemoveListener(OnContinueClicked);
            }
        }

        #endregion

        #region Event Handlers

        /// <summary>
        /// Called when a level is unlocked.
        /// </summary>
        private void OnLevelUnlocked(GameEvents.LevelUnlockedEvent evt)
        {
            Show(evt.DishName, evt.CityName, evt.LevelNumber);
        }

        #endregion

        #region Public API

        /// <summary>
        /// Shows the level unlocked popup with celebration animation.
        /// </summary>
        /// <param name="dishName">Name of the dish unlocked.</param>
        /// <param name="cityName">Name of the city.</param>
        /// <param name="levelNumber">Level number unlocked.</param>
        public void Show(string dishName, string cityName, int levelNumber)
        {
            // Set text content
            if (_dishNameText != null)
            {
                _dishNameText.text = dishName;
            }

            if (_cityNameText != null)
            {
                _cityNameText.text = cityName;
            }

            // Activate popup
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }

            // Start celebration animation
            if (_animationCoroutine != null)
            {
                StopCoroutine(_animationCoroutine);
            }
            _animationCoroutine = StartCoroutine(CelebrationAnimation());

            if (_enableDebugLogs)
            {
                Debug.Log($"[LevelUnlockedPopupUI] Showing popup for Level {levelNumber}: {dishName} ({cityName})");
            }
        }

        /// <summary>
        /// Hides the level unlocked popup.
        /// </summary>
        public void Hide()
        {
            if (_animationCoroutine != null)
            {
                StopCoroutine(_animationCoroutine);
                _animationCoroutine = null;
            }

            gameObject.SetActive(false);

            if (_enableDebugLogs)
            {
                Debug.Log("[LevelUnlockedPopupUI] Popup hidden");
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
                Debug.Log("[LevelUnlockedPopupUI] Continue button clicked");
            }

            Hide();
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// Celebration animation coroutine.
        /// Scales panel from 0 to 1.2 to 1.0 with overshoot easing,
        /// then stagger-activates celebration stars with 0.1s delay.
        /// </summary>
        private IEnumerator CelebrationAnimation()
        {
            if (_panelTransform == null)
            {
                yield break;
            }

            // Reset panel scale to 0
            _panelTransform.localScale = Vector3.zero;

            // Phase 1: Scale from 0 to 1.2 (overshoot)
            float overshootDuration = 0.3f;
            float timer = 0f;

            while (timer < overshootDuration)
            {
                timer += Time.deltaTime;
                float t = timer / overshootDuration;
                float scale = Mathf.Lerp(0f, 1.2f, t);
                _panelTransform.localScale = Vector3.one * scale;
                yield return null;
            }

            // Phase 2: Scale from 1.2 to 1.0 (settle)
            float settleDuration = 0.15f;
            timer = 0f;

            while (timer < settleDuration)
            {
                timer += Time.deltaTime;
                float t = timer / settleDuration;
                float scale = Mathf.Lerp(1.2f, 1.0f, t);
                _panelTransform.localScale = Vector3.one * scale;
                yield return null;
            }

            // Final scale
            _panelTransform.localScale = Vector3.one;

            // Phase 3: Stagger-activate celebration stars
            if (_celebrationStars != null)
            {
                foreach (var star in _celebrationStars)
                {
                    if (star != null)
                    {
                        star.gameObject.SetActive(true);
                        yield return new WaitForSeconds(0.1f);
                    }
                }
            }

            _animationCoroutine = null;
        }

        #endregion
    }
}
