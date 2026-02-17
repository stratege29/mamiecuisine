using System;
using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Core;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Popup to choose payment method: Store (Google Play / App Store) or Mobile Money (Orange, MTN, Wave).
    /// Shown when the player wants to purchase a product.
    /// </summary>
    public class PaymentMethodPopupUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Panel")]
        [SerializeField] private GameObject _panel;
        [SerializeField] private Button _closeButton;

        [Header("Store Payment")]
        [SerializeField] private Button _storeButton;
        [SerializeField] private Text _storeButtonText;

        [Header("Mobile Money")]
        [SerializeField] private Button _orangeMoneyButton;
        [SerializeField] private Button _mtnMomoButton;
        [SerializeField] private Button _waveButton;

        [Header("Loading")]
        [SerializeField] private GameObject _loadingSpinner;
        [SerializeField] private Text _loadingText;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Private State

        private string _currentProductId;
        private bool _isProcessing;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_closeButton != null) _closeButton.onClick.AddListener(Hide);
            if (_storeButton != null) _storeButton.onClick.AddListener(OnStorePayment);
            if (_orangeMoneyButton != null) _orangeMoneyButton.onClick.AddListener(() => OnMobileMoneyPayment("orange_money"));
            if (_mtnMomoButton != null) _mtnMomoButton.onClick.AddListener(() => OnMobileMoneyPayment("mtn_momo"));
            if (_waveButton != null) _waveButton.onClick.AddListener(() => OnMobileMoneyPayment("wave"));

            if (_panel != null) _panel.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.IAPPurchaseCompletedEvent>(OnPurchaseCompleted);
            GameEvents.Subscribe<GameEvents.IAPPurchaseFailedEvent>(OnPurchaseFailed);
            GameEvents.Subscribe<GameEvents.MobileMoneyPaymentStatusEvent>(OnMobileMoneyStatus);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.IAPPurchaseCompletedEvent>(OnPurchaseCompleted);
            GameEvents.Unsubscribe<GameEvents.IAPPurchaseFailedEvent>(OnPurchaseFailed);
            GameEvents.Unsubscribe<GameEvents.MobileMoneyPaymentStatusEvent>(OnMobileMoneyStatus);
        }

        #endregion

        #region Public API

        public void Show(string productId)
        {
            _currentProductId = productId;
            _isProcessing = false;

            if (_panel != null) _panel.SetActive(true);
            if (_loadingSpinner != null) _loadingSpinner.SetActive(false);

            // Update store button label based on platform
            if (_storeButtonText != null)
            {
#if UNITY_ANDROID
                _storeButtonText.text = "Google Play";
#elif UNITY_IOS
                _storeButtonText.text = "App Store";
#else
                _storeButtonText.text = "Boutique";
#endif
            }

            SetButtonsInteractable(true);

            if (_enableDebugLogs) Debug.Log($"[PaymentMethodPopup] Shown for product: {productId}");
        }

        public void Hide()
        {
            if (_panel != null) _panel.SetActive(false);
            _isProcessing = false;

            if (_enableDebugLogs) Debug.Log("[PaymentMethodPopup] Hidden");
        }

        #endregion

        #region Button Handlers

        private void OnStorePayment()
        {
            if (_isProcessing) return;
            _isProcessing = true;

            if (_enableDebugLogs) Debug.Log($"[PaymentMethodPopup] Store payment for: {_currentProductId}");

            SetButtonsInteractable(false);
            ShowLoading("Achat en cours...");

#if UNITY_PURCHASING
            MamieCuisine.Economy.IAPManager.PurchaseProduct(_currentProductId);
#else
            Debug.LogWarning("[PaymentMethodPopup] Unity Purchasing not available");
            HideLoading();
            SetButtonsInteractable(true);
            _isProcessing = false;
#endif
        }

        private void OnMobileMoneyPayment(string method)
        {
            if (_isProcessing) return;
            _isProcessing = true;

            if (_enableDebugLogs) Debug.Log($"[PaymentMethodPopup] Mobile Money ({method}) for: {_currentProductId}");

            SetButtonsInteractable(false);
            ShowLoading("Paiement en cours...");

            // Publish sync request for CinetPay initiate
            GameEvents.Publish(new GameEvents.EconomySyncRequestEvent
            {
                ActionType = 8, // CinetPayInitiate
                Payload = $"{{\"product_id\":\"{_currentProductId}\",\"payment_method\":\"{method}\"}}"
            });
        }

        #endregion

        #region Event Handlers

        private void OnPurchaseCompleted(GameEvents.IAPPurchaseCompletedEvent evt)
        {
            if (!_isProcessing) return;
            HideLoading();
            Hide();
        }

        private void OnPurchaseFailed(GameEvents.IAPPurchaseFailedEvent evt)
        {
            if (!_isProcessing) return;
            HideLoading();
            SetButtonsInteractable(true);
            _isProcessing = false;
        }

        private void OnMobileMoneyStatus(GameEvents.MobileMoneyPaymentStatusEvent evt)
        {
            if (!_isProcessing) return;

            if (evt.Status == "completed" || evt.Status == "failed" || evt.Status == "cancelled")
            {
                HideLoading();
                if (evt.Status == "completed")
                {
                    Hide();
                }
                else
                {
                    SetButtonsInteractable(true);
                    _isProcessing = false;
                }
            }
            else if (evt.Status == "pending")
            {
                ShowLoading("En attente de confirmation...");
            }
        }

        #endregion

        #region Helpers

        private void SetButtonsInteractable(bool interactable)
        {
            if (_storeButton != null) _storeButton.interactable = interactable;
            if (_orangeMoneyButton != null) _orangeMoneyButton.interactable = interactable;
            if (_mtnMomoButton != null) _mtnMomoButton.interactable = interactable;
            if (_waveButton != null) _waveButton.interactable = interactable;
            if (_closeButton != null) _closeButton.interactable = interactable;
        }

        private void ShowLoading(string message)
        {
            if (_loadingSpinner != null) _loadingSpinner.SetActive(true);
            if (_loadingText != null) _loadingText.text = message;
        }

        private void HideLoading()
        {
            if (_loadingSpinner != null) _loadingSpinner.SetActive(false);
        }

        #endregion
    }
}
