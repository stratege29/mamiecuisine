using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Core;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Displays active filler bonus indicators in the kitchen phase.
    ///
    /// Two bonus types can be shown:
    ///   - Maggi: "NEXT x2" golden badge (shown/hidden instantly)
    ///   - Piment: "x2" label with countdown timer and fill bar
    ///
    /// Controlled by KitchenGameManager via FillerEffectManager callbacks.
    /// </summary>
    public class ActiveBonusUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Maggi Bonus")]
        [SerializeField] private GameObject _maggiBadge;
        [SerializeField] private Text _maggiLabel;
        [SerializeField] private Color _maggiColor = new Color(1f, 0.843f, 0f); // Gold

        [Header("Piment Bonus")]
        [SerializeField] private GameObject _pimentBadge;
        [SerializeField] private Text _pimentLabel;
        [SerializeField] private Text _pimentTimerText;
        [SerializeField] private Image _pimentFillBar;
        [SerializeField] private Color _pimentColor = new Color(1f, 0.271f, 0f); // Hot red-orange

        [Header("Legendary Bonus")]
        [SerializeField] [Tooltip("Badge container for legendary effects")]
        private GameObject _legendaryBadge;

        [SerializeField] [Tooltip("Label showing legendary name")]
        private Text _legendaryLabel;

        [SerializeField] [Tooltip("Timer text for legendary duration countdown")]
        private Text _legendaryTimerText;

        [SerializeField] [Tooltip("Fill bar showing remaining legendary duration")]
        private Image _legendaryFillBar;

        #endregion

        #region Private State

        #pragma warning disable CS0414
        private bool _isMaggiVisible;
        #pragma warning restore CS0414
        private bool _isPimentVisible;
        private float _pimentTotalDuration;
        #pragma warning disable CS0414
        private bool _isLegendaryVisible;
        #pragma warning restore CS0414
        private Coroutine _legendaryTimerCoroutine;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            // Initialize all badges as hidden
            HideAll();

            // Set label text defaults
            if (_maggiLabel != null)
            {
                _maggiLabel.text = "NEXT x2";
                _maggiLabel.color = _maggiColor;
            }

            if (_pimentLabel != null)
            {
                _pimentLabel.text = "x2";
                _pimentLabel.color = _pimentColor;
            }
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.LegendaryActivatedEvent>(OnLegendaryActivated);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.LegendaryActivatedEvent>(OnLegendaryActivated);
        }

        #endregion

        #region Maggi Bonus

        /// <summary>
        /// Shows the Maggi "NEXT x2" golden badge.
        /// Called when the Maggi filler effect is activated.
        /// </summary>
        public void ShowMaggiBonus()
        {
            _isMaggiVisible = true;

            if (_maggiBadge != null)
                _maggiBadge.SetActive(true);

            Debug.Log("[ActiveBonusUI] Maggi bonus shown.");
        }

        /// <summary>
        /// Hides the Maggi badge.
        /// Called when the Maggi buff is consumed on dish production.
        /// </summary>
        public void HideMaggiBonus()
        {
            _isMaggiVisible = false;

            if (_maggiBadge != null)
                _maggiBadge.SetActive(false);

            Debug.Log("[ActiveBonusUI] Maggi bonus hidden.");
        }

        #endregion

        #region Piment Bonus

        /// <summary>
        /// Shows the Piment "x2" badge with countdown timer.
        /// Called when the Piment filler effect is activated.
        /// </summary>
        /// <param name="duration">Total duration of the Piment effect in seconds.</param>
        public void ShowPimentBonus(float duration)
        {
            _isPimentVisible = true;
            _pimentTotalDuration = duration;

            if (_pimentBadge != null)
                _pimentBadge.SetActive(true);

            if (_pimentFillBar != null)
                _pimentFillBar.fillAmount = 1f;

            if (_pimentTimerText != null)
                _pimentTimerText.text = FormatTime(duration);

            Debug.Log($"[ActiveBonusUI] Piment bonus shown ({duration}s).");
        }

        /// <summary>
        /// Updates the Piment countdown timer display and fill bar.
        /// Called each frame while the Piment effect is active.
        /// </summary>
        /// <param name="remaining">Remaining time in seconds.</param>
        /// <param name="total">Total duration in seconds.</param>
        public void UpdatePimentTimer(float remaining, float total)
        {
            if (!_isPimentVisible) return;

            // Update timer text
            if (_pimentTimerText != null)
            {
                float displayTime = Mathf.Max(0f, remaining);
                _pimentTimerText.text = FormatTime(displayTime);
            }

            // Update fill bar
            if (_pimentFillBar != null && total > 0f)
            {
                _pimentFillBar.fillAmount = Mathf.Clamp01(remaining / total);
            }
        }

        /// <summary>
        /// Hides the Piment badge and timer.
        /// Called when the Piment effect expires.
        /// </summary>
        public void HidePimentBonus()
        {
            _isPimentVisible = false;

            if (_pimentBadge != null)
                _pimentBadge.SetActive(false);

            Debug.Log("[ActiveBonusUI] Piment bonus hidden.");
        }

        #endregion

        #region Legendary Bonus

        /// <summary>
        /// Shows the Legendary badge with countdown timer.
        /// Called when a legendary ingredient effect is activated.
        /// </summary>
        /// <param name="legendaryName">Name of the legendary (e.g. "Kankankan", "SelDuVillage").</param>
        /// <param name="duration">Total duration of the legendary effect in seconds.</param>
        public void ShowLegendaryBonus(string legendaryName, float duration)
        {
            _isLegendaryVisible = true;

            if (_legendaryBadge != null)
                _legendaryBadge.SetActive(true);

            if (_legendaryLabel != null)
                _legendaryLabel.text = legendaryName;

            if (_legendaryFillBar != null)
                _legendaryFillBar.fillAmount = 1f;

            // Stop any existing timer coroutine
            if (_legendaryTimerCoroutine != null)
            {
                StopCoroutine(_legendaryTimerCoroutine);
            }

            // Start countdown timer
            if (duration > 0f)
            {
                _legendaryTimerCoroutine = StartCoroutine(LegendaryTimerCoroutine(duration));
            }
            else
            {
                // Instant effect (e.g., Adjovan) — show briefly then auto-hide
                if (_legendaryTimerText != null)
                    _legendaryTimerText.text = "INSTANT!";
                _legendaryTimerCoroutine = StartCoroutine(InstantLegendaryHideCoroutine());
            }

            Debug.Log($"[ActiveBonusUI] Legendary bonus shown: {legendaryName} ({duration}s)");
        }

        /// <summary>
        /// Hides the Legendary badge.
        /// Called when the legendary effect expires.
        /// </summary>
        public void HideLegendaryBonus()
        {
            _isLegendaryVisible = false;

            if (_legendaryBadge != null)
                _legendaryBadge.SetActive(false);

            // Stop timer coroutine if running
            if (_legendaryTimerCoroutine != null)
            {
                StopCoroutine(_legendaryTimerCoroutine);
                _legendaryTimerCoroutine = null;
            }

            Debug.Log("[ActiveBonusUI] Legendary bonus hidden.");
        }

        /// <summary>
        /// Coroutine that hides the legendary badge after a brief display for instant effects.
        /// </summary>
        private IEnumerator InstantLegendaryHideCoroutine()
        {
            yield return new WaitForSeconds(1.5f);
            HideLegendaryBonus();
        }

        /// <summary>
        /// Coroutine that counts down the legendary timer and updates the fill bar.
        /// </summary>
        private IEnumerator LegendaryTimerCoroutine(float duration)
        {
            float remaining = duration;

            while (remaining > 0f)
            {
                remaining -= Time.deltaTime;

                // Update timer text
                if (_legendaryTimerText != null)
                {
                    float displayTime = Mathf.Max(0f, remaining);
                    _legendaryTimerText.text = FormatTime(displayTime);
                }

                // Update fill bar
                if (_legendaryFillBar != null)
                {
                    _legendaryFillBar.fillAmount = Mathf.Clamp01(remaining / duration);
                }

                yield return null;
            }

            // Timer complete - hide the badge
            HideLegendaryBonus();
        }

        #endregion

        #region Event Handlers

        /// <summary>
        /// Handles LegendaryActivatedEvent. Shows the legendary bonus badge.
        /// </summary>
        private void OnLegendaryActivated(GameEvents.LegendaryActivatedEvent evt)
        {
            ShowLegendaryBonus(evt.LegendaryType, evt.Duration);

            Debug.Log($"[ActiveBonusUI] Legendary activated: {evt.LegendaryType} ({evt.Duration}s)");
        }

        #endregion

        #region General

        /// <summary>
        /// Hides all bonus indicators. Called on kitchen end or reset.
        /// </summary>
        public void HideAll()
        {
            _isMaggiVisible = false;
            _isPimentVisible = false;
            _isLegendaryVisible = false;

            if (_maggiBadge != null)
                _maggiBadge.SetActive(false);

            if (_pimentBadge != null)
                _pimentBadge.SetActive(false);

            if (_legendaryBadge != null)
                _legendaryBadge.SetActive(false);

            // Stop legendary timer if running
            if (_legendaryTimerCoroutine != null)
            {
                StopCoroutine(_legendaryTimerCoroutine);
                _legendaryTimerCoroutine = null;
            }
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Formats a time value as "X.Xs" (e.g. "5.2s") for the countdown display.
        /// </summary>
        private static string FormatTime(float seconds)
        {
            // Use pre-formatted string to minimize GC allocation.
            // For values under 10s, show one decimal place.
            if (seconds >= 10f)
                return $"{Mathf.FloorToInt(seconds)}s";
            return $"{seconds:F1}s";
        }

        #endregion
    }
}
