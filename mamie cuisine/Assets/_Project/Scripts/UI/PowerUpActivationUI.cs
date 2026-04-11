using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// In-game button for activating active power-ups during gameplay.
    /// Only shown for power-ups that have manual activation (Melangeur, Oeil de Mamie).
    /// Positioned in the thumb zone for easy access.
    ///
    /// Setup:
    /// - Attach to a Canvas GameObject in the gameplay scene
    /// - Position in bottom-right corner (thumb zone for portrait)
    /// - Assign icon image, uses counter text, and activation button
    ///
    /// Configured via SendMessage("Configure", IPowerUp, Action) from GameManager.
    /// </summary>
    public class PowerUpActivationUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("UI Elements")]
        [SerializeField] [Tooltip("Icon image for the power-up")]
        private Image _iconImage;

        [SerializeField] [Tooltip("Text showing remaining uses (e.g., '2/2')")]
        private TextMeshProUGUI _usesText;

        [SerializeField] [Tooltip("Activation button")]
        private Button _activateButton;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Private State

        private Action _onActivate;
        private int _remainingUses;
        private int _maxUses;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_activateButton != null)
            {
                _activateButton.onClick.AddListener(OnActivateClicked);
            }

            // Initially hide
            gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_activateButton != null)
            {
                _activateButton.onClick.RemoveListener(OnActivateClicked);
            }
        }

        #endregion

        #region Public API

        /// <summary>
        /// Configures the activation button with power-up data and callback.
        /// Called via SendMessage from KitchenGameManager or MarketGameManager.
        /// </summary>
        /// <param name="powerUpName">Name of the power-up (for display/debugging)</param>
        /// <param name="maxUses">Maximum uses available</param>
        /// <param name="onActivate">Callback invoked when the button is clicked</param>
        public void Configure(string powerUpName, int maxUses, Action onActivate)
        {
            _onActivate = onActivate;
            _remainingUses = maxUses;
            _maxUses = maxUses;

            RefreshDisplay();

            // Show the UI
            gameObject.SetActive(true);

            if (_enableDebugLogs)
            {
                Debug.Log($"[PowerUpActivationUI] Configured: {powerUpName}, Uses: {maxUses}");
            }
        }

        /// <summary>
        /// Updates the remaining uses counter after activation.
        /// Called after the power-up consumes one use.
        /// </summary>
        public void UpdateRemainingUses(int remainingUses)
        {
            _remainingUses = remainingUses;
            RefreshDisplay();

            if (_enableDebugLogs)
            {
                Debug.Log($"[PowerUpActivationUI] Remaining uses updated: {remainingUses}");
            }

            // Hide if no uses left
            if (_remainingUses <= 0)
            {
                if (_enableDebugLogs)
                {
                    Debug.Log("[PowerUpActivationUI] No uses remaining. Hiding UI.");
                }

                gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Hides the activation UI.
        /// Call this when the power-up is consumed or the stage ends.
        /// </summary>
        public void Hide()
        {
            gameObject.SetActive(false);

            if (_enableDebugLogs)
            {
                Debug.Log("[PowerUpActivationUI] Hidden");
            }
        }

        #endregion

        #region Button Handler

        /// <summary>
        /// Called when the activation button is clicked.
        /// Invokes the activation callback only — KitchenGameManager is the single source of truth
        /// for remaining uses and will call UpdateRemainingUses() after the effect resolves.
        /// </summary>
        private void OnActivateClicked()
        {
            if (_remainingUses <= 0)
            {
                Debug.LogWarning("[PowerUpActivationUI] Activation button clicked but no uses remaining");
                return;
            }

            if (_enableDebugLogs)
            {
                Debug.Log($"[PowerUpActivationUI] Activation button clicked. Uses: {_remainingUses}/{_maxUses}");
            }

            // Disable button to prevent double-tap while effect resolves.
            // KitchenGameManager will call UpdateRemainingUses() with the authoritative count.
            if (_activateButton != null)
                _activateButton.interactable = false;

            // Invoke callback — KitchenGameManager handles decrement via IPowerUp.Activate()
            _onActivate?.Invoke();
        }

        #endregion

        #region Display Update

        /// <summary>
        /// Refreshes the uses text and button interactability.
        /// </summary>
        private void RefreshDisplay()
        {
            // Update uses text
            if (_usesText != null)
            {
                _usesText.text = $"{_remainingUses}/{_maxUses}";
            }

            // Update button interactability
            if (_activateButton != null)
            {
                _activateButton.interactable = (_remainingUses > 0);
            }
        }

        #endregion
    }

}
