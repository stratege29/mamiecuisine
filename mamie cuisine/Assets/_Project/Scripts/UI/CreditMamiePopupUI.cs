using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Economy;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Popup shown when the player can't afford a level entry and Credit Mamie is eligible.
    /// Offers a one-time-per-day loan of 200 cauris from Mamie.
    ///
    /// Setup:
    /// - Mamie portrait placeholder (Image)
    /// - Main message text: "Mamie te prete 200 cauris !"
    /// - Subtitle text: "Rembourse quand tu peux"
    /// - "Accepter" button - accepts loan and retries level
    /// - "Non merci" button - declines and returns to map
    ///
    /// Configured via SendMessage("Configure", Action onAccepted, Action onDeclined).
    /// </summary>
    public class CreditMamiePopupUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("UI Elements")]
        [SerializeField] [Tooltip("Mamie portrait image placeholder")]
        private Image _mamiePortrait;

        [SerializeField] [Tooltip("Main message: 'Mamie te prete 200 cauris !'")]
        private TextMeshProUGUI _messageText;

        [SerializeField] [Tooltip("Subtitle: 'Rembourse quand tu peux'")]
        private TextMeshProUGUI _subtitleText;

        [Header("Buttons")]
        [SerializeField] [Tooltip("'Accepter' button")]
        private Button _acceptButton;

        [SerializeField] [Tooltip("'Non merci' button")]
        private Button _declineButton;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Private State

        private Action _onAccepted;
        private Action _onDeclined;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_acceptButton != null)
            {
                _acceptButton.onClick.AddListener(OnAcceptClicked);
            }

            if (_declineButton != null)
            {
                _declineButton.onClick.AddListener(OnDeclineClicked);
            }

            // Set default text if not set in inspector
            if (_messageText != null && string.IsNullOrEmpty(_messageText.text))
            {
                _messageText.text = $"Mamie te prete {GameConstants.CAURIS_CREDIT_MAMIE} cauris !";
            }

            if (_subtitleText != null && string.IsNullOrEmpty(_subtitleText.text))
            {
                _subtitleText.text = "Rembourse quand tu peux";
            }

            // Initially hide
            gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_acceptButton != null)
            {
                _acceptButton.onClick.RemoveListener(OnAcceptClicked);
            }

            if (_declineButton != null)
            {
                _declineButton.onClick.RemoveListener(OnDeclineClicked);
            }
        }

        #endregion

        #region Public API

        /// <summary>
        /// Configures the popup with a single bool callback (true=accepted, false=declined).
        /// Called via BroadcastMessage from LevelFlowManager which can only pass one parameter.
        /// </summary>
        public void Configure(Action<bool> onResult)
        {
            Configure(
                () => onResult?.Invoke(true),
                () => onResult?.Invoke(false)
            );
        }

        /// <summary>
        /// Configures the popup with callbacks for accept and decline.
        /// Called via SendMessage from LevelFlowManager or WorldMapController.
        /// </summary>
        /// <param name="onAccepted">Callback invoked when player accepts the credit</param>
        /// <param name="onDeclined">Callback invoked when player declines the credit</param>
        public void Configure(Action onAccepted, Action onDeclined)
        {
            _onAccepted = onAccepted;
            _onDeclined = onDeclined;

            // Check if Credit Mamie is actually eligible
            if (!CreditMamieManager.IsEligible)
            {
                Debug.LogWarning("[CreditMamiePopupUI] Configured but Credit Mamie is not eligible. Hiding popup.");
                gameObject.SetActive(false);
                return;
            }

            // Show the popup
            gameObject.SetActive(true);

            if (_enableDebugLogs)
            {
                Debug.Log("[CreditMamiePopupUI] Configured and shown");
            }
        }

        /// <summary>
        /// Shows the Credit Mamie popup.
        /// </summary>
        public void Show()
        {
            if (!CreditMamieManager.IsEligible)
            {
                Debug.LogWarning("[CreditMamiePopupUI] Cannot show popup. Credit Mamie is not eligible.");
                return;
            }

            gameObject.SetActive(true);

            if (_enableDebugLogs)
            {
                Debug.Log("[CreditMamiePopupUI] Shown");
            }
        }

        /// <summary>
        /// Hides the Credit Mamie popup.
        /// </summary>
        public void Hide()
        {
            gameObject.SetActive(false);

            if (_enableDebugLogs)
            {
                Debug.Log("[CreditMamiePopupUI] Hidden");
            }
        }

        #endregion

        #region Button Handlers

        /// <summary>
        /// Called when "Accepter" button is clicked.
        /// Claims the credit from CreditMamieManager and invokes the accepted callback.
        /// </summary>
        private void OnAcceptClicked()
        {
            if (!CreditMamieManager.IsEligible)
            {
                Debug.LogWarning("[CreditMamiePopupUI] Accept clicked but Credit Mamie is not eligible");
                return;
            }

            // Claim the credit
            bool claimed = CreditMamieManager.ClaimCredit();

            if (claimed)
            {
                if (_enableDebugLogs)
                {
                    Debug.Log($"[CreditMamiePopupUI] Credit accepted. New balance: {CaurisManager.Balance}");
                }

                // Invoke callback
                _onAccepted?.Invoke();

                // Hide popup
                Hide();
            }
            else
            {
                Debug.LogError("[CreditMamiePopupUI] Failed to claim credit despite being eligible");
            }
        }

        /// <summary>
        /// Called when "Non merci" button is clicked.
        /// Invokes the declined callback and closes the popup.
        /// </summary>
        private void OnDeclineClicked()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[CreditMamiePopupUI] Credit declined");
            }

            // Invoke callback
            _onDeclined?.Invoke();

            // Hide popup
            Hide();
        }

        #endregion
    }
}
