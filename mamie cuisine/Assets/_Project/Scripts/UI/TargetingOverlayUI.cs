using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Core;
using MamieCuisine.Gameplay;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Overlay shown during power-up targeting mode (Pilon, Main de Mamie).
    /// Displays instruction text and a Cancel button.
    /// Subscribes to TargetingModeEnteredEvent / TargetingModeExitedEvent.
    /// Auto-wires cancel to GridController.ExitTargetingMode().
    /// </summary>
    public class TargetingOverlayUI : MonoBehaviour
    {
        [SerializeField] private GameObject _overlayRoot;
        [SerializeField] private Text _instructionText;
        [SerializeField] private Button _cancelButton;
        [SerializeField] private Image _dimBackground;
        [SerializeField] private float _timeoutSeconds = 15f;

        private System.Action _onCancel;
        private float _timer;
        private bool _isActive;
        private GridController _gridController;

        private void Awake()
        {
            if (_cancelButton != null)
                _cancelButton.onClick.AddListener(OnCancelClicked);

            // Auto-wire to GridController if available
            _gridController = FindFirstObjectByType<GridController>();

            Hide();
        }

        private void OnDestroy()
        {
            if (_cancelButton != null)
                _cancelButton.onClick.RemoveListener(OnCancelClicked);
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.TargetingModeEnteredEvent>(OnTargetingEntered);
            GameEvents.Subscribe<GameEvents.TargetingModeExitedEvent>(OnTargetingExited);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.TargetingModeEnteredEvent>(OnTargetingEntered);
            GameEvents.Unsubscribe<GameEvents.TargetingModeExitedEvent>(OnTargetingExited);
        }

        private void Update()
        {
            if (!_isActive) return;

            _timer -= Time.deltaTime;
            if (_timer <= 0f)
            {
                // Auto-cancel on timeout
                OnCancelClicked();
            }
        }

        private void OnTargetingEntered(GameEvents.TargetingModeEnteredEvent evt)
        {
            string instruction = evt.TargetCount == 1
                ? "Choisis une tuile"
                : "Choisis 2 tuiles";

            Show(instruction);
        }

        private void OnTargetingExited(GameEvents.TargetingModeExitedEvent evt)
        {
            Hide();
        }

        public void Show(string instruction)
        {
            _isActive = true;
            _timer = _timeoutSeconds;

            if (_instructionText != null)
                _instructionText.text = instruction;

            if (_overlayRoot != null)
                _overlayRoot.SetActive(true);

            gameObject.SetActive(true);
        }

        public void Hide()
        {
            _isActive = false;

            if (_overlayRoot != null)
                _overlayRoot.SetActive(false);
        }

        public void SetCancelCallback(System.Action onCancel)
        {
            _onCancel = onCancel;
        }

        private void OnCancelClicked()
        {
            if (_onCancel != null)
            {
                _onCancel.Invoke();
            }
            else if (_gridController != null)
            {
                // Default: cancel via GridController (which publishes TargetingModeExitedEvent)
                _gridController.ExitTargetingMode();
            }
            else
            {
                // Fallback: publish event directly if no controller found
                Hide();
                GameEvents.Publish(new GameEvents.TargetingModeExitedEvent
                {
                    WasCancelled = true
                });
            }
        }
    }
}
