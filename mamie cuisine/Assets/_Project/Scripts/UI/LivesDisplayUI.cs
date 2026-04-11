using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Core;
using MamieCuisine.Utils;
using MamieCuisine.Gameplay;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Displays the current lives (cooking energy) as a row of flame icons,
    /// with a regeneration timer showing the countdown to the next life.
    ///
    /// Subscribes to <see cref="GameEvents.LivesChangedEvent"/> for reactive updates.
    /// Updates the flame icon colors based on current lives count.
    /// Shows a "MM:SS" countdown timer when lives are below maximum.
    /// </summary>
    public class LivesDisplayUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Flame Icons")]
        [SerializeField] [Tooltip("Array of 5 flame icons (set in inspector)")]
        private Image[] _flameIcons = new Image[5];

        [Header("Colors")]
        [SerializeField] [Tooltip("Color for active (has life) flames")]
        private Color _activeColor = Color.red;

        [SerializeField] [Tooltip("Color for empty flames")]
        private Color _inactiveColor = Color.gray;

        [Header("Timer")]
        [SerializeField] [Tooltip("Text showing MM:SS until next life")]
        private TextMeshProUGUI _timerText;

        [Header("Debug")]
        [SerializeField] [Tooltip("Enable debug logging for this component")]
        private bool _enableDebugLogs;

        #endregion

        #region Private State

        private Coroutine _timerCoroutine;

        #endregion

        #region Unity Lifecycle

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.LivesChangedEvent>(OnLivesChanged);

            // Immediately refresh display on enable
            RefreshDisplay();
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.LivesChangedEvent>(OnLivesChanged);

            // Stop timer coroutine when disabled
            if (_timerCoroutine != null)
            {
                StopCoroutine(_timerCoroutine);
                _timerCoroutine = null;
            }
        }

        #endregion

        #region Event Handlers

        /// <summary>
        /// Handles LivesChangedEvent: updates flame icons and timer display.
        /// </summary>
        private void OnLivesChanged(GameEvents.LivesChangedEvent evt)
        {
            // Update flame icons
            for (int i = 0; i < _flameIcons.Length; i++)
            {
                if (_flameIcons[i] == null) continue;

                // Active if this index is less than current lives
                bool isActive = i < evt.CurrentLives;
                _flameIcons[i].color = isActive ? _activeColor : _inactiveColor;
            }

            // Update timer display
            if (evt.CurrentLives < evt.MaxLives)
            {
                // Lives regenerating - show timer
                if (_timerText != null)
                {
                    _timerText.gameObject.SetActive(true);
                }

                // Start timer coroutine
                if (_timerCoroutine != null)
                {
                    StopCoroutine(_timerCoroutine);
                }
                _timerCoroutine = StartCoroutine(UpdateTimerCoroutine());
            }
            else
            {
                // Lives are full - hide timer
                if (_timerText != null)
                {
                    _timerText.gameObject.SetActive(false);
                }

                // Stop timer coroutine
                if (_timerCoroutine != null)
                {
                    StopCoroutine(_timerCoroutine);
                    _timerCoroutine = null;
                }
            }

            if (_enableDebugLogs)
            {
                Debug.Log($"[LivesDisplayUI] Lives changed: {evt.CurrentLives}/{evt.MaxLives}");
            }
        }

        #endregion

        #region Public API

        /// <summary>
        /// Forces a UI refresh by reading from LivesManager directly.
        /// Useful for initialization when no event is fired.
        /// </summary>
        public void RefreshDisplay()
        {
            int currentLives = LivesManager.CurrentLives;
            int maxLives = GameConstants.MAX_LIVES;
            float secondsUntilNext = LivesManager.GetSecondsUntilNextLife();

            // Update flame icons
            for (int i = 0; i < _flameIcons.Length; i++)
            {
                if (_flameIcons[i] == null) continue;

                bool isActive = i < currentLives;
                _flameIcons[i].color = isActive ? _activeColor : _inactiveColor;
            }

            // Update timer display
            if (currentLives < maxLives)
            {
                if (_timerText != null)
                {
                    _timerText.gameObject.SetActive(true);
                }

                if (_timerCoroutine != null)
                {
                    StopCoroutine(_timerCoroutine);
                }
                _timerCoroutine = StartCoroutine(UpdateTimerCoroutine());
            }
            else
            {
                if (_timerText != null)
                {
                    _timerText.gameObject.SetActive(false);
                }

                if (_timerCoroutine != null)
                {
                    StopCoroutine(_timerCoroutine);
                    _timerCoroutine = null;
                }
            }

            if (_enableDebugLogs)
            {
                Debug.Log($"[LivesDisplayUI] RefreshDisplay: {currentLives}/{maxLives}");
            }
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Coroutine that updates the timer text every second.
        /// Runs while lives are regenerating.
        /// </summary>
        private System.Collections.IEnumerator UpdateTimerCoroutine()
        {
            while (true)
            {
                float secondsUntilNext = LivesManager.GetSecondsUntilNextLife();

                if (secondsUntilNext < 0f)
                {
                    // Lives are now full, stop timer
                    if (_timerText != null)
                    {
                        _timerText.gameObject.SetActive(false);
                    }
                    yield break;
                }

                // Format as MM:SS
                int minutes = Mathf.FloorToInt(secondsUntilNext / 60f);
                int seconds = Mathf.FloorToInt(secondsUntilNext % 60f);

                if (_timerText != null)
                {
                    _timerText.text = $"{minutes:D2}:{seconds:D2}";
                }

                yield return new WaitForSeconds(1f);
            }
        }

        #endregion
    }
}
