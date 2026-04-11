using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Utils;
using MamieCuisine.Core;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Simple slide-in toast notification for power-up activation failures.
    /// Subscribes to PowerUpActivationFailedEvent and displays the reason.
    /// Auto-dismisses after 2 seconds.
    /// </summary>
    public class ToastNotificationUI : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _messageText;
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private RectTransform _toastRect;
        [SerializeField] private float _displayDuration = 2f;
        #pragma warning disable CS0414
        [SerializeField] private float _slideSpeed = 800f;
        #pragma warning restore CS0414

        private void Awake()
        {
            if (_canvasGroup == null)
                _canvasGroup = GetComponent<CanvasGroup>();
            if (_toastRect == null)
                _toastRect = GetComponent<RectTransform>();

            Hide();
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.PowerUpActivationFailedEvent>(OnActivationFailed);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.PowerUpActivationFailedEvent>(OnActivationFailed);
            CancelInvoke(nameof(Hide));
        }

        private void OnActivationFailed(GameEvents.PowerUpActivationFailedEvent evt)
        {
            ShowToast(evt.Reason);
        }

        public void ShowToast(string message)
        {
            if (_messageText != null)
                _messageText.text = message;

            if (_canvasGroup != null)
                _canvasGroup.alpha = 1f;

            gameObject.SetActive(true);

            // Cancel any pending dismiss and schedule a new one - no Update() needed
            CancelInvoke(nameof(Hide));
            Invoke(nameof(Hide), _displayDuration);
        }

        private void Hide()
        {
            if (_canvasGroup != null)
                _canvasGroup.alpha = 0f;
            gameObject.SetActive(false);
        }
    }
}
