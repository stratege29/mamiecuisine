using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Core;
using MamieCuisine.Economy;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Permanent cauris counter shown in the HUD header.
    /// Subscribes to CaurisChangedEvent and updates the display in real-time.
    ///
    /// Setup:
    /// - Attach to a HUD header Canvas GameObject
    /// - Assign _balanceText in inspector
    ///
    /// This UI element is always visible during gameplay and menu screens.
    /// </summary>
    public class CaurisDisplayUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("UI Elements")]
        [SerializeField] [Tooltip("Text label showing cauris balance")]
        private Text _balanceText;

        [SerializeField] [Tooltip("Text label showing delta flash (e.g. +50)")]
        private Text _deltaFlashText;

        [Header("Debug")]
        [SerializeField] [Tooltip("Enable debug logging for this component")]
        private bool _enableDebugLogs;

        #endregion

        #region Private State

        private int _displayedBalance;
        private int _targetBalance;
        private float _animTimer;

        #endregion

        #region Unity Lifecycle

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.CaurisChangedEvent>(OnCaurisChanged);
            RefreshDisplay();

            if (_enableDebugLogs)
            {
                Debug.Log("[CaurisDisplayUI] Subscribed to CaurisChangedEvent");
            }
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.CaurisChangedEvent>(OnCaurisChanged);

            if (_enableDebugLogs)
            {
                Debug.Log("[CaurisDisplayUI] Unsubscribed from CaurisChangedEvent");
            }
        }

        private void Start()
        {
            // Ensure display is synced on start
            RefreshDisplay();

            // Hide delta flash text initially
            if (_deltaFlashText != null)
                _deltaFlashText.gameObject.SetActive(false);
        }

        private void Update()
        {
            // Lerp displayed balance toward target
            if (_displayedBalance != _targetBalance)
            {
                int previousDisplayed = _displayedBalance;

                // Move toward target value
                float delta = _targetBalance - _displayedBalance;
                float step = Mathf.Sign(delta) * Mathf.Max(1f, Mathf.Abs(delta) * Time.deltaTime * 5f);
                _displayedBalance = (int)Mathf.MoveTowards(_displayedBalance, _targetBalance, Mathf.Abs(step));

                // Update text only when value changes (avoid constant string allocations)
                if (_displayedBalance != previousDisplayed && _balanceText != null)
                {
                    _balanceText.text = $"{_displayedBalance}";
                }
            }
        }

        #endregion

        #region Event Handlers

        /// <summary>
        /// Called when CaurisManager publishes a balance change.
        /// </summary>
        private void OnCaurisChanged(GameEvents.CaurisChangedEvent evt)
        {
            // Set target balance for animated counter
            _targetBalance = evt.NewBalance;

            // Show delta flash text if there's a change
            if (evt.Delta != 0 && _deltaFlashText != null)
            {
                string deltaStr = evt.Delta > 0 ? $"+{evt.Delta}" : $"{evt.Delta}";
                _deltaFlashText.text = deltaStr;
                _deltaFlashText.gameObject.SetActive(true);
                StartCoroutine(FadeDeltaFlash());
            }

            if (_enableDebugLogs)
            {
                Debug.Log($"[CaurisDisplayUI] Balance updated: {evt.PreviousBalance} -> {evt.NewBalance} (Delta: {evt.Delta:+#;-#;0}, Source: {evt.Source})");
            }
        }

        #endregion

        #region Display Update

        /// <summary>
        /// Refreshes the balance text from CaurisManager.Balance.
        /// Safe to call at any time.
        /// </summary>
        private void RefreshDisplay()
        {
            _displayedBalance = CaurisManager.Balance;
            _targetBalance = CaurisManager.Balance;

            if (_balanceText != null)
            {
                _balanceText.text = $"{_displayedBalance}";
            }
            else
            {
                Debug.LogWarning("[CaurisDisplayUI] Balance text reference is null. Assign it in the inspector.");
            }
        }

        /// <summary>
        /// Coroutine that fades out the delta flash text.
        /// Waits 0.5s then fades alpha over 0.3s.
        /// </summary>
        private IEnumerator FadeDeltaFlash()
        {
            if (_deltaFlashText == null) yield break;

            // Wait before starting fade
            yield return new WaitForSeconds(0.5f);

            // Fade out over 0.3s
            float fadeDuration = 0.3f;
            float elapsed = 0f;
            Color startColor = _deltaFlashText.color;
            Color endColor = startColor;
            endColor.a = 0f;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / fadeDuration;
                _deltaFlashText.color = Color.Lerp(startColor, endColor, t);
                yield return null;
            }

            // Hide after fade complete
            _deltaFlashText.gameObject.SetActive(false);

            // Restore alpha for next use
            _deltaFlashText.color = startColor;
        }

        #endregion
    }
}
