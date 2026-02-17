using System;
using UnityEngine;
using UnityEngine.UI;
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
        [SerializeField] private Text _eventTitleText;
        [SerializeField] private Text _progressText;
        [SerializeField] private Text _rewardText;
        [SerializeField] private Text _timeRemainingText;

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

        private void Update()
        {
            if (_bannerPanel != null && _bannerPanel.activeSelf && !string.IsNullOrEmpty(_endDateIso))
            {
                UpdateCountdown();
            }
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

            if (_claimButton != null)
                _claimButton.gameObject.SetActive(false);

            Debug.Log($"[EventBannerUI] Showing event: {title} ({progress}/{target})");
        }

        /// <summary>
        /// Hides the event banner.
        /// </summary>
        public void Hide()
        {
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

        #endregion
    }
}
