using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Core;
using MamieCuisine.Economy;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Daily reward popup showing a 7-day reward grid.
    /// Displayed at game start if the player hasn't claimed today's reward.
    ///
    /// Setup:
    /// - 7 slot UI elements (one per day)
    /// - Each slot shows: day number, cauris amount, bonus item icon
    /// - Current day is highlighted
    /// - Past days show checkmark (claimed)
    /// - Future days show lock icon
    /// - "Recevoir" button to claim today's reward
    /// - Auto-closes after 2s on successful claim, or shows "Fermer" button
    ///
    /// Rewards:
    /// - Day 1: 25 cauris
    /// - Day 2: 35 cauris
    /// - Day 3: 50 cauris
    /// - Day 4: 50 cauris + Oeil de Mamie
    /// - Day 5: 75 cauris
    /// - Day 6: 75 cauris + Melangeur
    /// - Day 7: 100 cauris + Random legendary
    /// </summary>
    public class DailyRewardPopupUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Day Slot UI Elements (7 total)")]
        [SerializeField] [Tooltip("Day 1 slot container")]
        private GameObject _day1Slot;
        [SerializeField] private GameObject _day2Slot;
        [SerializeField] private GameObject _day3Slot;
        [SerializeField] private GameObject _day4Slot;
        [SerializeField] private GameObject _day5Slot;
        [SerializeField] private GameObject _day6Slot;
        [SerializeField] private GameObject _day7Slot;

        [Header("Day Labels")]
        [SerializeField] private TextMeshProUGUI _day1Label;
        [SerializeField] private TextMeshProUGUI _day2Label;
        [SerializeField] private TextMeshProUGUI _day3Label;
        [SerializeField] private TextMeshProUGUI _day4Label;
        [SerializeField] private TextMeshProUGUI _day5Label;
        [SerializeField] private TextMeshProUGUI _day6Label;
        [SerializeField] private TextMeshProUGUI _day7Label;

        [Header("Highlight Indicators (optional)")]
        [SerializeField] [Tooltip("Highlight border for current day")]
        private GameObject _currentDayHighlight;

        [Header("Buttons")]
        [SerializeField] [Tooltip("'Recevoir' button to claim today's reward")]
        private Button _claimButton;

        [SerializeField] [Tooltip("'Fermer' button to close popup")]
        private Button _closeButton;

        [Header("Auto-Close Settings")]
        [SerializeField] [Tooltip("Delay in seconds before auto-closing after claim")]
        private float _autoCloseDelay = 2f;

        [Header("Claim Animation")]
        [SerializeField] [Tooltip("Feedback text showing cauris gained")]
        private TextMeshProUGUI _claimFeedbackText;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_claimButton != null)
            {
                _claimButton.onClick.AddListener(OnClaimClicked);
            }

            if (_closeButton != null)
            {
                _closeButton.onClick.AddListener(OnCloseClicked);
            }

            // Hide claim feedback text initially
            if (_claimFeedbackText != null)
            {
                _claimFeedbackText.gameObject.SetActive(false);
            }

            // Initially hide
            gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            // Subscribe to daily reward claimed event
            GameEvents.Subscribe<GameEvents.DailyRewardClaimedEvent>(OnDailyRewardClaimed);
        }

        private void OnDisable()
        {
            // Unsubscribe from daily reward claimed event
            GameEvents.Unsubscribe<GameEvents.DailyRewardClaimedEvent>(OnDailyRewardClaimed);
        }

        private void OnDestroy()
        {
            if (_claimButton != null)
            {
                _claimButton.onClick.RemoveListener(OnClaimClicked);
            }

            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveListener(OnCloseClicked);
            }
        }

        #endregion

        #region Public API

        /// <summary>
        /// Shows the daily reward popup.
        /// Refreshes the grid to show current streak day and claim status.
        /// </summary>
        public void Show()
        {
            RefreshDisplay();

            gameObject.SetActive(true);

            if (_enableDebugLogs)
            {
                Debug.Log($"[DailyRewardPopupUI] Shown. Current streak day: {DailyRewardManager.CurrentStreakDay + 1}");
            }
        }

        /// <summary>
        /// Hides the daily reward popup.
        /// </summary>
        public void Hide()
        {
            gameObject.SetActive(false);

            if (_enableDebugLogs)
            {
                Debug.Log("[DailyRewardPopupUI] Hidden");
            }
        }

        #endregion

        #region Button Handlers

        /// <summary>
        /// Called when "Recevoir" button is clicked.
        /// Attempts to claim today's reward via DailyRewardManager.
        /// </summary>
        private void OnClaimClicked()
        {
            var result = DailyRewardManager.TryClaimToday();

            if (result.HasValue)
            {
                if (_enableDebugLogs)
                {
                    Debug.Log($"[DailyRewardPopupUI] Reward claimed for day {DailyRewardManager.CurrentStreakDay}");
                }

                // Refresh display to show claimed state
                RefreshDisplay();

                // Hide claim button
                if (_claimButton != null)
                {
                    _claimButton.gameObject.SetActive(false);
                }

                // Show close button
                if (_closeButton != null)
                {
                    _closeButton.gameObject.SetActive(true);
                }

                // Auto-close after delay
                StartCoroutine(AutoCloseAfterDelay());
            }
            else
            {
                if (_enableDebugLogs)
                {
                    Debug.LogWarning("[DailyRewardPopupUI] Claim failed. Already claimed today.");
                }
            }
        }

        /// <summary>
        /// Called when "Fermer" button is clicked.
        /// Closes the popup.
        /// </summary>
        private void OnCloseClicked()
        {
            Hide();
        }

        #endregion

        #region Display Refresh

        /// <summary>
        /// Refreshes the entire 7-day grid to show current streak, claimed status, and highlights.
        /// </summary>
        private void RefreshDisplay()
        {
            int currentDay = DailyRewardManager.CurrentStreakDay; // 0-based (0 = Day 1, 6 = Day 7)
            bool hasClaimedToday = DailyRewardManager.HasClaimedToday;

            // Refresh each day slot
            RefreshDaySlot(0, _day1Label, _day1Slot, currentDay, hasClaimedToday);
            RefreshDaySlot(1, _day2Label, _day2Slot, currentDay, hasClaimedToday);
            RefreshDaySlot(2, _day3Label, _day3Slot, currentDay, hasClaimedToday);
            RefreshDaySlot(3, _day4Label, _day4Slot, currentDay, hasClaimedToday);
            RefreshDaySlot(4, _day5Label, _day5Slot, currentDay, hasClaimedToday);
            RefreshDaySlot(5, _day6Label, _day6Slot, currentDay, hasClaimedToday);
            RefreshDaySlot(6, _day7Label, _day7Slot, currentDay, hasClaimedToday);

            // Position highlight on current day (if available)
            if (_currentDayHighlight != null && currentDay >= 0 && currentDay < 7)
            {
                _currentDayHighlight.SetActive(true);
                // TODO: Position highlight at currentDay slot (requires slot position references)
            }

            // Show/hide claim button based on claim status
            if (_claimButton != null)
            {
                _claimButton.gameObject.SetActive(!hasClaimedToday);
            }

            // Show/hide close button
            if (_closeButton != null)
            {
                _closeButton.gameObject.SetActive(hasClaimedToday);
            }
        }

        /// <summary>
        /// Refreshes a single day slot.
        /// </summary>
        /// <param name="dayIndex">Day index (0-based, 0=Day1, 6=Day7)</param>
        /// <param name="label">Text label for this slot</param>
        /// <param name="slotObject">Slot container GameObject</param>
        /// <param name="currentDay">Current streak day index</param>
        /// <param name="hasClaimedToday">Whether today's reward has been claimed</param>
        private void RefreshDaySlot(int dayIndex, TextMeshProUGUI label, GameObject slotObject, int currentDay, bool hasClaimedToday)
        {
            if (label == null || slotObject == null)
                return;

            var reward = DailyRewardManager.GetRewardForDay(dayIndex);
            string dayText = $"Jour {dayIndex + 1}\n{reward.CaurisAmount} Cauris";

            if (!string.IsNullOrEmpty(reward.BonusItem))
            {
                dayText += $"\n+{reward.BonusItem}";
            }

            // Add status indicator
            if (dayIndex < currentDay)
            {
                // Past day (already claimed)
                dayText += "\nCLAIMED";
            }
            else if (dayIndex == currentDay)
            {
                // Current day
                if (hasClaimedToday)
                {
                    dayText += "\nCLAIMED";
                }
                else
                {
                    dayText += "\nAVAILABLE";
                }
            }
            else
            {
                // Future day (locked)
                dayText += "\nLOCKED";
            }

            label.text = dayText;
        }

        #endregion

        #region Event Handlers

        /// <summary>
        /// Called when a daily reward is claimed.
        /// </summary>
        private void OnDailyRewardClaimed(GameEvents.DailyRewardClaimedEvent evt)
        {
            StartCoroutine(ClaimAnimation(evt.DayIndex, evt.CaurisAmount));
        }

        #endregion

        #region Auto-Close

        /// <summary>
        /// Coroutine that auto-closes the popup after a delay.
        /// </summary>
        private IEnumerator AutoCloseAfterDelay()
        {
            yield return new WaitForSeconds(_autoCloseDelay);

            if (_enableDebugLogs)
            {
                Debug.Log("[DailyRewardPopupUI] Auto-closing popup");
            }

            Hide();
        }

        /// <summary>
        /// Claim animation coroutine.
        /// Shows feedback text with scale punch and fade out.
        /// </summary>
        private IEnumerator ClaimAnimation(int dayIndex, int caurisAmount)
        {
            if (_claimFeedbackText == null)
            {
                yield break;
            }

            // Show feedback text with cauris amount
            _claimFeedbackText.text = $"+{caurisAmount} cauris";
            _claimFeedbackText.gameObject.SetActive(true);

            RectTransform feedbackRect = _claimFeedbackText.rectTransform;

            // Store initial position
            Vector2 initialPosition = feedbackRect.anchoredPosition;

            // Scale punch: 1.3 -> 1.0 over 0.3s
            float punchDuration = 0.3f;
            float elapsed = 0f;

            while (elapsed < punchDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / punchDuration;
                float scale = Mathf.Lerp(1.3f, 1.0f, t);
                feedbackRect.localScale = Vector3.one * scale;
                yield return null;
            }

            feedbackRect.localScale = Vector3.one;

            // Wait 0.5s
            yield return new WaitForSeconds(0.5f);

            // Fade out while moving up 30px over 0.3s
            float fadeDuration = 0.3f;
            elapsed = 0f;

            Color startColor = _claimFeedbackText.color;
            Color endColor = startColor;
            endColor.a = 0f;

            Vector2 endPosition = initialPosition + Vector2.up * 30f;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / fadeDuration;

                // Lerp alpha
                _claimFeedbackText.color = Color.Lerp(startColor, endColor, t);

                // Lerp position
                feedbackRect.anchoredPosition = Vector2.Lerp(initialPosition, endPosition, t);

                yield return null;
            }

            // Final state
            _claimFeedbackText.color = endColor;
            feedbackRect.anchoredPosition = endPosition;

            // Hide feedback text
            _claimFeedbackText.gameObject.SetActive(false);

            // Reset position and alpha for next use
            feedbackRect.anchoredPosition = initialPosition;
            _claimFeedbackText.color = startColor;
        }

        #endregion
    }
}
