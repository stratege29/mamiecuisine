using UnityEngine;
using UnityEngine.UI;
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
        [SerializeField] private Text _messageText;
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private RectTransform _toastRect;
        [SerializeField] private float _displayDuration = 2f;
        #pragma warning disable CS0414
        [SerializeField] private float _slideSpeed = 800f;
        #pragma warning restore CS0414

        private float _dismissTimer;
        private bool _isShowing;
        #pragma warning disable CS0414
        private float _targetY;
        private float _hiddenY;
        #pragma warning restore CS0414

        private void Awake()
        {
            if (_canvasGroup == null)
                _canvasGroup = GetComponent<CanvasGroup>();
            if (_toastRect == null)
                _toastRect = GetComponent<RectTransform>();

            _targetY = 0f;
            _hiddenY = 120f; // Off-screen above
            Hide();
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.PowerUpActivationFailedEvent>(OnActivationFailed);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.PowerUpActivationFailedEvent>(OnActivationFailed);
        }

        private void Update()
        {
            if (!_isShowing) return;

            _dismissTimer -= Time.deltaTime;
            if (_dismissTimer <= 0f)
            {
                Hide();
            }
        }

        private void OnActivationFailed(GameEvents.PowerUpActivationFailedEvent evt)
        {
            ShowToast(evt.Reason);
        }

        public void ShowToast(string message)
        {
            if (_messageText != null)
                _messageText.text = message;

            _isShowing = true;
            _dismissTimer = _displayDuration;

            if (_canvasGroup != null)
                _canvasGroup.alpha = 1f;

            gameObject.SetActive(true);
        }

        private void Hide()
        {
            _isShowing = false;
            if (_canvasGroup != null)
                _canvasGroup.alpha = 0f;
            gameObject.SetActive(false);
        }
    }
}
