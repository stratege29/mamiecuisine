using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Utils;
using MamieCuisine.Gameplay;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Modal popup displayed when the player has 0 lives (cooking energy).
    ///
    /// Shows:
    ///   - "Plus d'energie de cuisine !" message
    ///   - Countdown timer showing MM:SS until next life regenerates
    ///   - "Regarder une pub" button (placeholder - grants +1 life)
    ///   - "Retour" button (returns to previous screen)
    ///
    /// This popup blocks gameplay until the player either waits for a life,
    /// watches an ad, or returns to the main menu.
    /// </summary>
    public class NoLivesPopupUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Text Elements")]
        [SerializeField] [Tooltip("Main message: 'Plus d'energie de cuisine !'")]
        private TextMeshProUGUI _messageText;

        [SerializeField] [Tooltip("Countdown to next life (MM:SS)")]
        private TextMeshProUGUI _timerText;

        [Header("Buttons")]
        [SerializeField] [Tooltip("'Regarder une pub' button")]
        private Button _watchAdButton;

        [SerializeField] [Tooltip("'Retour' button")]
        private Button _returnButton;

        [Header("Buy Lives")]
        [SerializeField] [Tooltip("Button to purchase lives with cauris")]
        private Button _buyLivesButton;

        [Header("Debug")]
        [SerializeField] [Tooltip("Enable debug logging for this component")]
        private bool _enableDebugLogs;

        #endregion

        #region Private State

        private Action _onReturn;
        private Coroutine _timerCoroutine;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            // Set up button listeners
            if (_watchAdButton != null)
            {
                _watchAdButton.onClick.AddListener(OnWatchAdClicked);
            }

            if (_returnButton != null)
            {
                _returnButton.onClick.AddListener(OnReturnClicked);
            }

            if (_buyLivesButton != null)
            {
                _buyLivesButton.onClick.AddListener(OnBuyLivesClicked);
            }

            // Set default message text
            if (_messageText != null && string.IsNullOrEmpty(_messageText.text))
            {
                _messageText.text = "Plus d'energie de cuisine !";
            }

            // Hide popup on awake
            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            // Clean up button listeners
            if (_watchAdButton != null)
            {
                _watchAdButton.onClick.RemoveListener(OnWatchAdClicked);
            }

            if (_returnButton != null)
            {
                _returnButton.onClick.RemoveListener(OnReturnClicked);
            }

            if (_buyLivesButton != null)
            {
                _buyLivesButton.onClick.RemoveListener(OnBuyLivesClicked);
            }
        }

        #endregion

        #region Public API

        /// <summary>
        /// Shows the popup and starts the countdown timer.
        /// </summary>
        /// <param name="onReturn">Callback invoked when the return button is pressed.</param>
        public void Show(Action onReturn)
        {
            _onReturn = onReturn;

            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }

            // Start timer countdown
            if (_timerCoroutine != null)
            {
                StopCoroutine(_timerCoroutine);
            }
            _timerCoroutine = StartCoroutine(UpdateTimerCoroutine());

            if (_enableDebugLogs)
            {
                Debug.Log("[NoLivesPopupUI] Popup shown.");
            }
        }

        /// <summary>
        /// Hides the popup and stops the timer coroutine.
        /// </summary>
        public void Hide()
        {
            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }

            if (_timerCoroutine != null)
            {
                StopCoroutine(_timerCoroutine);
                _timerCoroutine = null;
            }

            if (_enableDebugLogs)
            {
                Debug.Log("[NoLivesPopupUI] Popup hidden.");
            }
        }

        /// <summary>
        /// SendMessage-compatible entry point for configuring the popup.
        /// </summary>
        /// <param name="onReturn">Callback invoked when the return button is pressed.</param>
        public void Configure(Action onReturn)
        {
            _onReturn = onReturn;

            if (_enableDebugLogs)
            {
                Debug.Log("[NoLivesPopupUI] Configured with callback.");
            }
        }

        #endregion

        #region Button Handlers

        /// <summary>
        /// Handles the "Regarder une pub" button click.
        /// Placeholder: grants +1 life and hides the popup.
        /// TODO: Integrate with ad network when ready.
        /// </summary>
        private void OnWatchAdClicked()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[NoLivesPopupUI] Watch ad button clicked (placeholder).");
            }

            // Placeholder: grant +1 life
            LivesManager.AddLife(1);

            // Hide popup
            Hide();
        }

        /// <summary>
        /// Handles the "Retour" button click.
        /// Invokes the return callback and hides the popup.
        /// </summary>
        private void OnReturnClicked()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[NoLivesPopupUI] Return button clicked.");
            }

            // Invoke callback
            _onReturn?.Invoke();

            // Hide popup
            Hide();
        }

        /// <summary>
        /// Handles the "Buy Lives" button click.
        /// Placeholder: will implement cauris-based purchase flow.
        /// </summary>
        private void OnBuyLivesClicked()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[NoLivesPopupUI] Buy lives - coming soon");
            }

            // TODO: Integrate with cauris purchase system when ready
            // For now, just hide the popup
            Hide();
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Coroutine that updates the timer text every second.
        /// Shows the countdown to the next life regeneration in MM:SS format.
        /// </summary>
        private System.Collections.IEnumerator UpdateTimerCoroutine()
        {
            while (true)
            {
                float secondsUntilNext = LivesManager.GetSecondsUntilNextLife();

                if (secondsUntilNext < 0f)
                {
                    // A life has regenerated - hide popup
                    if (_enableDebugLogs)
                    {
                        Debug.Log("[NoLivesPopupUI] Life regenerated, hiding popup.");
                    }

                    Hide();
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
