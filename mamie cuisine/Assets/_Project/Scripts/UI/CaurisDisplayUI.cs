using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Utils;
using DG.Tweening;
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
        private TextMeshProUGUI _balanceText;

        [SerializeField] [Tooltip("Text label showing delta flash (e.g. +50)")]
        private TextMeshProUGUI _deltaFlashText;

        [Header("Debug")]
        [SerializeField] [Tooltip("Enable debug logging for this component")]
        private bool _enableDebugLogs;

        #endregion

        #region Private State

        private int _displayedBalance;
        private Tweener _counterTween;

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

        #endregion

        #region Event Handlers

        /// <summary>
        /// Called when CaurisManager publishes a balance change.
        /// </summary>
        private void OnCaurisChanged(GameEvents.CaurisChangedEvent evt)
        {
            // Animate counter from current displayed value to new balance via DOTween
            int startValue = _displayedBalance;
            int endValue = evt.NewBalance;

            _counterTween?.Kill();
            _counterTween = DOTween.To(
                    () => startValue,
                    x =>
                    {
                        _displayedBalance = x;
                        if (_balanceText != null)
                            _balanceText.text = $"{x}";
                    },
                    endValue,
                    0.5f)
                .SetEase(Ease.OutQuad)
                .SetAutoKill(true);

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
            _counterTween?.Kill();
            _displayedBalance = CaurisManager.Balance;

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
