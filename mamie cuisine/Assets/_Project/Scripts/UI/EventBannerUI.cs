using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Utils;
using MamieCuisine.Core;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Displays a banner for the currently active seasonal event in the main menu.
    /// Shows event title, progress, countdown timer, and a "See Details" button.
    /// </summary>
    public class EventBannerUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Banner Panel")]
        [SerializeField] private GameObject _bannerPanel;

        [Header("Text Elements")]
        [SerializeField] private TextMeshProUGUI _eventTitleText;
        [SerializeField] private TextMeshProUGUI _progressText;
        [SerializeField] private TextMeshProUGUI _rewardText;
        [SerializeField] private TextMeshProUGUI _timeRemainingText;

        [Header("Progress Bar")]
        [SerializeField] private Image _progressBarFill;

        [Header("Buttons")]
        [SerializeField] private Button _detailsButton;
        [SerializeField] private Button _claimButton;

        #endregion

        #region Private State

        private string _currentEventKey;
        private string _endDateIso;
        private int _currentProgress;
        private int _targetProgress;
        private bool _canClaim;
        private Coroutine _countdownCoroutine;

        #endregion

        #region Unity Lifecycle

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.EventsListUpdatedEvent>(OnEventsListUpdated);
            GameEvents.Subscribe<GameEvents.EventProgressUpdatedEvent>(OnEventProgressUpdated);
            GameEvents.Subscribe<GameEvents.EventRewardClaimedEvent>(OnEventRewardClaimed);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.EventsListUpdatedEvent>(OnEventsListUpdated);
            GameEvents.Unsubscribe<GameEvents.EventProgressUpdatedEvent>(OnEventProgressUpdated);
            GameEvents.Unsubscribe<GameEvents.EventRewardClaimedEvent>(OnEventRewardClaimed);
        }

        #endregion

        #region Public API

        /// <summary>
        /// Shows the event banner with the given event data.
        /// </summary>
        public void Show(string eventKey, string title, string endDate, int progress, int target, string rewardDescription)
        {
            _currentEventKey = eventKey;
            _endDateIso = endDate;
            _currentProgress = progress;
            _targetProgress = target;
            _canClaim = false;

            if (_bannerPanel != null)
                _bannerPanel.SetActive(true);

            if (_eventTitleText != null)
                _eventTitleText.text = title;

            if (_rewardText != null)
                _rewardText.text = rewardDescription;

            UpdateProgressDisplay();
            UpdateCountdown();

            // Start coroutine-based countdown - wakes only when the display needs to change
            if (_countdownCoroutine != null)
                StopCoroutine(_countdownCoroutine);
            _countdownCoroutine = StartCoroutine(CountdownRoutine());

            if (_claimButton != null)
                _claimButton.gameObject.SetActive(false);

            Debug.Log($"[EventBannerUI] Showing event: {title} ({progress}/{target})");
        }

        /// <summary>
        /// Hides the event banner.
        /// </summary>
        public void Hide()
        {
            if (_countdownCoroutine != null)
            {
                StopCoroutine(_countdownCoroutine);
                _countdownCoroutine = null;
            }

            if (_bannerPanel != null)
                _bannerPanel.SetActive(false);

            _currentEventKey = null;
        }

        #endregion

        #region Event Handlers

        private void OnEventsListUpdated(GameEvents.EventsListUpdatedEvent evt)
        {
            if (evt.ActiveEventCount == 0)
            {
                Hide();
            }
        }

        private void OnEventProgressUpdated(GameEvents.EventProgressUpdatedEvent evt)
        {
            if (evt.EventKey != _currentEventKey) return;

            _currentProgress = evt.CurrentProgress;
            _targetProgress = evt.TargetProgress;
            _canClaim = evt.CanClaim;

            UpdateProgressDisplay();

            if (_claimButton != null)
                _claimButton.gameObject.SetActive(_canClaim);
        }

        private void OnEventRewardClaimed(GameEvents.EventRewardClaimedEvent evt)
        {
            if (evt.EventKey != _currentEventKey) return;

            _canClaim = false;
            if (_claimButton != null)
                _claimButton.gameObject.SetActive(false);
        }

        #endregion

        #region Private Helpers

        private void UpdateProgressDisplay()
        {
            if (_progressText != null)
                _progressText.text = $"Progression: {_currentProgress}/{_targetProgress}";

            if (_progressBarFill != null && _targetProgress > 0)
                _progressBarFill.fillAmount = Mathf.Clamp01((float)_currentProgress / _targetProgress);
        }

        private void UpdateCountdown()
        {
            if (_timeRemainingText == null || string.IsNullOrEmpty(_endDateIso)) return;

            if (DateTime.TryParse(_endDateIso, null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime endDate))
            {
                TimeSpan remaining = endDate - DateTime.UtcNow;

                if (remaining.TotalSeconds <= 0)
                {
                    _timeRemainingText.text = "Termine !";
                    return;
                }

                if (remaining.TotalDays >= 1)
                    _timeRemainingText.text = $"{(int)remaining.TotalDays}j {remaining.Hours}h";
                else if (remaining.TotalHours >= 1)
                    _timeRemainingText.text = $"{(int)remaining.TotalHours}h {remaining.Minutes}min";
                else
                    _timeRemainingText.text = $"{remaining.Minutes}min";
            }
        }

        /// <summary>
        /// Coroutine that updates the countdown display at a meaningful interval.
        /// Sleeps for 60 seconds when days/hours remain, 10 seconds in the last hour.
        /// This eliminates the per-frame Update() call for a value that only changes once per minute.
        /// </summary>
        private IEnumerator CountdownRoutine()
        {
            while (!string.IsNullOrEmpty(_endDateIso))
            {
                UpdateCountdown();

                // Determine sleep duration based on how much time remains
                float sleepSeconds = 60f; // default: update once per minute
                if (DateTime.TryParse(_endDateIso, null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime endDate))
                {
                    TimeSpan remaining = endDate - DateTime.UtcNow;
                    if (remaining.TotalSeconds <= 0)
                        yield break; // expired - stop the coroutine
                    else if (remaining.TotalHours < 1)
                        sleepSeconds = 10f; // last hour: update every 10s for minute precision
                }

                yield return new WaitForSeconds(sleepSeconds);
            }
        }

        #endregion
    }
}
