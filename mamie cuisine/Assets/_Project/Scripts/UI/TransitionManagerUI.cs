using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Central transition manager handling all screen transitions in the game.
    /// Supports multiple transition types: fade, wipe, loading screen, and score climb.
    ///
    /// Transition types:
    /// - "Loading": Full loading screen with progress bar
    /// - "MapToLevel": Quick fade for map to level intro
    /// - "MarketToKitchen": Horizontal wipe transition
    /// - "KitchenToResult": Fade with pause for result screen
    /// </summary>
    public class TransitionManagerUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Fade")]
        [SerializeField] [Tooltip("Full-screen black overlay image for fade transitions")]
        private Image _fadeOverlay;

        [SerializeField] [Tooltip("Canvas group for fade overlay (optional alternative to image alpha)")]
        private CanvasGroup _fadeCanvasGroup;

        [Header("Wipe")]
        [SerializeField] [Tooltip("Panel for horizontal wipe transitions")]
        private RectTransform _wipePanel;

        [Header("Loading")]
        [SerializeField] [Tooltip("Loading screen component")]
        private LoadingScreenUI _loadingScreen;

        [Header("Score Climb")]
        [SerializeField] [Tooltip("Text for score climb transition display")]
        private TextMeshProUGUI _transitionScoreText;

        [Header("Timing")]
        [SerializeField] [Tooltip("Duration of fade transitions in seconds")]
        private float _fadeDuration = 0.6f;

        [SerializeField] [Tooltip("Duration of wipe transitions in seconds")]
        private float _wipeDuration = 0.5f;

        [Header("Debug")]
        [SerializeField] [Tooltip("Enable debug logging for this component")]
        private bool _enableDebugLogs;

        #endregion

        #region Private State

        private Coroutine _currentTransition;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            // Hide all transition panels initially
            if (_fadeOverlay != null)
            {
                Color color = _fadeOverlay.color;
                color.a = 0f;
                _fadeOverlay.color = color;
            }

            if (_fadeCanvasGroup != null)
            {
                _fadeCanvasGroup.alpha = 0f;
            }

            if (_wipePanel != null)
            {
                _wipePanel.gameObject.SetActive(false);
            }

            if (_transitionScoreText != null)
            {
                _transitionScoreText.gameObject.SetActive(false);
            }

            if (_loadingScreen != null)
            {
                _loadingScreen.gameObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            // Subscribe to transition requested event
            GameEvents.Subscribe<GameEvents.TransitionRequestedEvent>(OnTransitionRequested);
        }

        private void OnDisable()
        {
            // Unsubscribe from transition requested event
            GameEvents.Unsubscribe<GameEvents.TransitionRequestedEvent>(OnTransitionRequested);
        }

        #endregion

        #region Event Handlers

        /// <summary>
        /// Called when a transition is requested.
        /// </summary>
        private void OnTransitionRequested(GameEvents.TransitionRequestedEvent evt)
        {
            // Cancel current transition if any
            CancelCurrentTransition();

            // Start appropriate transition based on type
            switch (evt.TransitionType)
            {
                case "Loading":
                    _currentTransition = StartCoroutine(LoadingTransition());
                    break;

                case "MapToLevel":
                    _currentTransition = StartCoroutine(MapToLevelTransition(evt.Context));
                    break;

                case "MarketToKitchen":
                    _currentTransition = StartCoroutine(MarketToKitchenTransition());
                    break;

                case "KitchenToResult":
                    _currentTransition = StartCoroutine(KitchenToResultTransition());
                    break;

                default:
                    if (_enableDebugLogs)
                    {
                        Debug.LogWarning($"[TransitionManagerUI] Unknown transition type: {evt.TransitionType}");
                    }
                    break;
            }

            if (_enableDebugLogs)
            {
                Debug.Log($"[TransitionManagerUI] Transition requested: {evt.TransitionType} (context: {evt.Context})");
            }
        }

        #endregion

        #region Transition Coroutines

        /// <summary>
        /// Loading screen transition with fake progress bar.
        /// </summary>
        private IEnumerator LoadingTransition()
        {
            // Fade in
            yield return StartCoroutine(FadeIn(0.3f));

            // Show loading screen
            if (_loadingScreen != null)
            {
                _loadingScreen.Show();

                // Fake progress from 0 to 1
                float elapsed = 0f;
                float duration = GameConstants.LOADING_SCREEN_MIN_DURATION;

                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    float progress = Mathf.Clamp01(elapsed / duration);
                    _loadingScreen.SetProgress(progress);
                    yield return null;
                }

                _loadingScreen.SetProgress(1f);

                // Hide loading screen
                _loadingScreen.Hide();
            }

            // Fade out
            yield return StartCoroutine(FadeOut(0.3f));

            _currentTransition = null;
        }

        /// <summary>
        /// Map to level transition (quick fade).
        /// </summary>
        private IEnumerator MapToLevelTransition(string context)
        {
            // Fade in (half duration)
            yield return StartCoroutine(FadeIn(_fadeDuration * 0.5f));

            // Wait a bit
            yield return new WaitForSeconds(0.1f);

            // Fade out (half duration)
            yield return StartCoroutine(FadeOut(_fadeDuration * 0.5f));

            _currentTransition = null;
        }

        /// <summary>
        /// Market to kitchen transition (horizontal wipe).
        /// </summary>
        private IEnumerator MarketToKitchenTransition()
        {
            if (_wipePanel == null)
            {
                if (_enableDebugLogs)
                {
                    Debug.LogWarning("[TransitionManagerUI] Wipe panel not assigned, skipping transition");
                }
                yield break;
            }

            // Activate wipe panel
            _wipePanel.gameObject.SetActive(true);

            // Get screen width for off-screen positioning
            float screenWidth = Screen.width;

            // Position wipe panel off-screen left
            Vector2 anchoredPosition = _wipePanel.anchoredPosition;
            anchoredPosition.x = -screenWidth;
            _wipePanel.anchoredPosition = anchoredPosition;

            // Slide wipe panel to center over wipeDuration/2
            float elapsed = 0f;
            float halfDuration = _wipeDuration * 0.5f;

            while (elapsed < halfDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / halfDuration;
                anchoredPosition.x = Mathf.Lerp(-screenWidth, 0f, t);
                _wipePanel.anchoredPosition = anchoredPosition;
                yield return null;
            }

            // Set to center
            anchoredPosition.x = 0f;
            _wipePanel.anchoredPosition = anchoredPosition;

            // Wait a bit
            yield return new WaitForSeconds(0.1f);

            // Slide wipe panel off-screen right over wipeDuration/2
            elapsed = 0f;

            while (elapsed < halfDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / halfDuration;
                anchoredPosition.x = Mathf.Lerp(0f, screenWidth, t);
                _wipePanel.anchoredPosition = anchoredPosition;
                yield return null;
            }

            // Set to off-screen right
            anchoredPosition.x = screenWidth;
            _wipePanel.anchoredPosition = anchoredPosition;

            // Deactivate wipe panel
            _wipePanel.gameObject.SetActive(false);

            _currentTransition = null;
        }

        /// <summary>
        /// Kitchen to result transition (fade with pause).
        /// </summary>
        private IEnumerator KitchenToResultTransition()
        {
            // Fade in
            yield return StartCoroutine(FadeIn(_fadeDuration));

            // Wait a bit
            yield return new WaitForSeconds(0.2f);

            // Fade out
            yield return StartCoroutine(FadeOut(_fadeDuration));

            _currentTransition = null;
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// Fades in the fade overlay (from transparent to opaque).
        /// </summary>
        /// <param name="duration">Duration of the fade in seconds.</param>
        private IEnumerator FadeIn(float duration)
        {
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                float alpha = Mathf.Lerp(0f, 1f, t);

                // Update fade overlay alpha
                if (_fadeOverlay != null)
                {
                    Color color = _fadeOverlay.color;
                    color.a = alpha;
                    _fadeOverlay.color = color;
                }

                // Update canvas group alpha (if available)
                if (_fadeCanvasGroup != null)
                {
                    _fadeCanvasGroup.alpha = alpha;
                }

                yield return null;
            }

            // Final alpha
            if (_fadeOverlay != null)
            {
                Color color = _fadeOverlay.color;
                color.a = 1f;
                _fadeOverlay.color = color;
            }

            if (_fadeCanvasGroup != null)
            {
                _fadeCanvasGroup.alpha = 1f;
            }
        }

        /// <summary>
        /// Fades out the fade overlay (from opaque to transparent).
        /// </summary>
        /// <param name="duration">Duration of the fade in seconds.</param>
        private IEnumerator FadeOut(float duration)
        {
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                float alpha = Mathf.Lerp(1f, 0f, t);

                // Update fade overlay alpha
                if (_fadeOverlay != null)
                {
                    Color color = _fadeOverlay.color;
                    color.a = alpha;
                    _fadeOverlay.color = color;
                }

                // Update canvas group alpha (if available)
                if (_fadeCanvasGroup != null)
                {
                    _fadeCanvasGroup.alpha = alpha;
                }

                yield return null;
            }

            // Final alpha
            if (_fadeOverlay != null)
            {
                Color color = _fadeOverlay.color;
                color.a = 0f;
                _fadeOverlay.color = color;
            }

            if (_fadeCanvasGroup != null)
            {
                _fadeCanvasGroup.alpha = 0f;
            }
        }

        /// <summary>
        /// Cancels the current running transition coroutine.
        /// </summary>
        private void CancelCurrentTransition()
        {
            if (_currentTransition != null)
            {
                StopCoroutine(_currentTransition);
                _currentTransition = null;

                if (_enableDebugLogs)
                {
                    Debug.Log("[TransitionManagerUI] Current transition cancelled");
                }
            }
        }

        #endregion
    }
}
