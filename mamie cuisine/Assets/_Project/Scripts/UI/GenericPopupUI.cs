using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Reusable generic popup with configurable title, message, and 1-2 buttons.
    /// Supports single-button (confirm-only) and two-button (confirm + cancel) modes.
    /// Animates in with scale 0->1 and out with scale 1->0 using coroutines.
    ///
    /// Usage:
    ///   popup.Show("Title", "Message", "OK", OnConfirm);
    ///   popup.Show("Title", "Message", "Yes", OnYes, "No", OnNo);
    ///   popup.Hide();
    ///
    /// Hierarchy setup:
    ///   GenericPopupUI (this script)
    ///     - DarkOverlay (Image, black with alpha)
    ///     - PopupPanel (RectTransform for scale animation)
    ///       - TitleText (Text)
    ///       - MessageText (Text)
    ///       - ButtonContainer (HorizontalLayoutGroup)
    ///         - ConfirmButton (Button with Text child)
    ///         - CancelButton (Button with Text child)
    /// </summary>
    public class GenericPopupUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("References")]
        [Tooltip("Dark overlay image behind the popup")]
        [SerializeField] private Image _darkOverlay;

        [Tooltip("Main popup panel (this will be scaled for animation)")]
        [SerializeField] private RectTransform _popupPanel;

        [Tooltip("Title text component")]
        [SerializeField] private TextMeshProUGUI _titleText;

        [Tooltip("Message/body text component")]
        [SerializeField] private TextMeshProUGUI _messageText;

        [Tooltip("Confirm/OK button")]
        [SerializeField] private Button _confirmButton;

        [Tooltip("Cancel/No button (hidden in single-button mode)")]
        [SerializeField] private Button _cancelButton;

        [Tooltip("Text component inside confirm button")]
        [SerializeField] private TextMeshProUGUI _confirmButtonText;

        [Tooltip("Text component inside cancel button")]
        [SerializeField] private TextMeshProUGUI _cancelButtonText;

        [Header("Settings")]
        [Tooltip("Color of the dark overlay")]
        [SerializeField] private Color _overlayColor = new Color(0f, 0f, 0f, 0.7f);

        [Tooltip("Enable debug logging")]
        [SerializeField] private bool _enableDebugLogs = false;

        #endregion

        #region Private State

        private Action _onConfirmCallback;
        private Action _onCancelCallback;
        private Coroutine _animationCoroutine;
        private bool _isVisible;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            // Subscribe to button clicks
            if (_confirmButton != null)
                _confirmButton.onClick.AddListener(OnConfirmClicked);

            if (_cancelButton != null)
                _cancelButton.onClick.AddListener(OnCancelClicked);

            // Disable raycast target on non-interactive elements
            if (_titleText != null)
                _titleText.raycastTarget = false;

            if (_messageText != null)
                _messageText.raycastTarget = false;

            if (_confirmButtonText != null)
                _confirmButtonText.raycastTarget = false;

            if (_cancelButtonText != null)
                _cancelButtonText.raycastTarget = false;

            // Set overlay color
            if (_darkOverlay != null)
                _darkOverlay.color = _overlayColor;

            // Hide visually — panel scale 0, but keep GO active so Show() works
            if (_popupPanel != null)
                _popupPanel.localScale = Vector3.zero;
        }

        private void OnDestroy()
        {
            // Unsubscribe from button clicks
            if (_confirmButton != null)
                _confirmButton.onClick.RemoveListener(OnConfirmClicked);

            if (_cancelButton != null)
                _cancelButton.onClick.RemoveListener(OnCancelClicked);
        }

        #endregion

        #region Public API

        /// <summary>
        /// Shows the popup with a single confirm button.
        /// </summary>
        /// <param name="title">Title text to display</param>
        /// <param name="message">Body message text</param>
        /// <param name="confirmText">Text for the confirm button</param>
        /// <param name="onConfirm">Callback when confirm is pressed</param>
        public void Show(string title, string message, string confirmText, Action onConfirm)
        {
            Show(title, message, confirmText, onConfirm, null, null);
        }

        /// <summary>
        /// Shows the popup with confirm and cancel buttons.
        /// </summary>
        /// <param name="title">Title text to display</param>
        /// <param name="message">Body message text</param>
        /// <param name="confirmText">Text for the confirm button</param>
        /// <param name="onConfirm">Callback when confirm is pressed</param>
        /// <param name="cancelText">Text for the cancel button (null to hide cancel button)</param>
        /// <param name="onCancel">Callback when cancel is pressed</param>
        public void Show(string title, string message, string confirmText, Action onConfirm, string cancelText, Action onCancel)
        {
            if (_enableDebugLogs)
            {
                Debug.Log($"[GenericPopupUI] Show called: {title}");
            }

            // Set text content
            if (_titleText != null)
                _titleText.text = title;

            if (_messageText != null)
                _messageText.text = message;

            if (_confirmButtonText != null)
                _confirmButtonText.text = confirmText;

            // Configure cancel button (show/hide based on cancelText)
            bool hasCancelButton = !string.IsNullOrEmpty(cancelText);
            if (_cancelButton != null)
            {
                _cancelButton.gameObject.SetActive(hasCancelButton);
                if (hasCancelButton && _cancelButtonText != null)
                    _cancelButtonText.text = cancelText;
            }

            // Store callbacks
            _onConfirmCallback = onConfirm;
            _onCancelCallback = onCancel;

            // Ensure GO is active so coroutines can run (editor setup starts it inactive)
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);

            // Show and animate
            _isVisible = true;

            if (_animationCoroutine != null)
                StopCoroutine(_animationCoroutine);

            _animationCoroutine = StartCoroutine(AnimateAppear());
        }

        /// <summary>
        /// Hides the popup with scale-down animation.
        /// </summary>
        public void Hide()
        {
            if (!_isVisible)
                return;

            if (_enableDebugLogs)
            {
                Debug.Log("[GenericPopupUI] Hide called");
            }

            _isVisible = false;

            if (_animationCoroutine != null)
                StopCoroutine(_animationCoroutine);

            _animationCoroutine = StartCoroutine(AnimateDisappear());
        }

        #endregion

        #region Event Handlers

        /// <summary>
        /// Called when the confirm button is clicked.
        /// </summary>
        private void OnConfirmClicked()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[GenericPopupUI] Confirm button clicked");
            }

            Hide();

            // Invoke callback after hide animation starts
            _onConfirmCallback?.Invoke();
        }

        /// <summary>
        /// Called when the cancel button is clicked.
        /// </summary>
        private void OnCancelClicked()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[GenericPopupUI] Cancel button clicked");
            }

            Hide();

            // Invoke callback after hide animation starts
            _onCancelCallback?.Invoke();
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// Animates the popup appearing with scale 0->1.
        /// </summary>
        private IEnumerator AnimateAppear()
        {
            if (_popupPanel == null)
                yield break;

            float elapsed = 0f;
            float duration = GameConstants.POPUP_APPEAR_DURATION;

            _popupPanel.localScale = Vector3.zero;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / duration;

                // Ease out back for bouncy feel
                float scale = EaseOutBack(t);
                _popupPanel.localScale = Vector3.one * scale;

                yield return null;
            }

            _popupPanel.localScale = Vector3.one;
            _animationCoroutine = null;
        }

        /// <summary>
        /// Animates the popup disappearing with scale 1->0.
        /// </summary>
        private IEnumerator AnimateDisappear()
        {
            if (_popupPanel == null)
                yield break;

            float elapsed = 0f;
            float duration = GameConstants.POPUP_DISAPPEAR_DURATION;

            _popupPanel.localScale = Vector3.one;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / duration;

                // Linear scale down
                float scale = Mathf.Lerp(1f, 0f, t);
                _popupPanel.localScale = Vector3.one * scale;

                yield return null;
            }

            _popupPanel.localScale = Vector3.zero;

            _animationCoroutine = null;

            // Deactivate so next Show() can re-activate cleanly
            gameObject.SetActive(false);
        }

        /// <summary>
        /// Ease out back easing function for bouncy animation.
        /// </summary>
        private float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;

            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }

        #endregion
    }
}
