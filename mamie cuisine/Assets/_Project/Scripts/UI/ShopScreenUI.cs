using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Utils;
using MamieCuisine.Core;
using MamieCuisine.Economy;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Shop screen with 4 tabs: Cauris, Power-ups, VIP, Cosmetics.
    /// Opened via OpenShopEvent from MainMenu.
    /// </summary>
    public class ShopScreenUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Navigation")]
        [SerializeField] private Button _closeButton;
        [SerializeField] private Button _tabCaurisButton;
        [SerializeField] private Button _tabPowerUpsButton;
        [SerializeField] private Button _tabVipButton;
        [SerializeField] private Button _tabCosmeticsButton;

        [Header("Tab Panels")]
        [SerializeField] private GameObject _caurisPanel;
        [SerializeField] private GameObject _powerUpsPanel;
        [SerializeField] private GameObject _vipPanel;
        [SerializeField] private GameObject _cosmeticsPanel;

        [Header("Tab Highlights")]
        [SerializeField] private Image _tabCaurisHighlight;
        [SerializeField] private Image _tabPowerUpsHighlight;
        [SerializeField] private Image _tabVipHighlight;
        [SerializeField] private Image _tabCosmeticsHighlight;

        [Header("Cauris Tab")]
        [SerializeField] private Button _buyPack500Button;
        [SerializeField] private TextMeshProUGUI _pack500PriceText;
        [SerializeField] private Button _buyPack2000Button;
        [SerializeField] private TextMeshProUGUI _pack2000PriceText;
        [SerializeField] private Button _buyPack5000Button;
        [SerializeField] private TextMeshProUGUI _pack5000PriceText;
        [SerializeField] private Button _watchAdButton;
        [SerializeField] private TextMeshProUGUI _caurisBalanceText;

        [Header("Power-ups Tab")]
        [SerializeField] private Button _buyPowerPackButton;
        [SerializeField] private TextMeshProUGUI _powerPackPriceText;

        [Header("VIP Tab")]
        [SerializeField] private TextMeshProUGUI _vipStatusText;
        [SerializeField] private TextMeshProUGUI _vipExpiryText;
        [SerializeField] private Button _buyVipButton;
        [SerializeField] private TextMeshProUGUI _vipPriceText;
        [SerializeField] private Button _claimDailyButton;
        [SerializeField] private Button _claimWeeklyButton;
        [SerializeField] private TextMeshProUGUI _dailyBonusText;
        [SerializeField] private TextMeshProUGUI _weeklyBonusText;

        [Header("Payment Method")]
        [SerializeField] private PaymentMethodPopupUI _paymentMethodPopup;

        [Header("Feedback")]
        [SerializeField] private GenericPopupUI _genericPopup;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Private State

        private string _activeTab = "Cauris";
        private string _pendingProductId;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_closeButton != null) _closeButton.onClick.AddListener(Hide);
            if (_tabCaurisButton != null) _tabCaurisButton.onClick.AddListener(() => SwitchTab("Cauris"));
            if (_tabPowerUpsButton != null) _tabPowerUpsButton.onClick.AddListener(() => SwitchTab("PowerUps"));
            if (_tabVipButton != null) _tabVipButton.onClick.AddListener(() => SwitchTab("VIP"));
            if (_tabCosmeticsButton != null) _tabCosmeticsButton.onClick.AddListener(() => SwitchTab("Cosmetics"));

            // Cauris purchase buttons
            if (_buyPack500Button != null) _buyPack500Button.onClick.AddListener(() => OnBuyProduct("com.mamiecuisine.cauris_500"));
            if (_buyPack2000Button != null) _buyPack2000Button.onClick.AddListener(() => OnBuyProduct("com.mamiecuisine.cauris_2000"));
            if (_buyPack5000Button != null) _buyPack5000Button.onClick.AddListener(() => OnBuyProduct("com.mamiecuisine.cauris_5000"));
            if (_watchAdButton != null) _watchAdButton.onClick.AddListener(OnWatchAdClicked);

            // Power-ups
            if (_buyPowerPackButton != null) _buyPowerPackButton.onClick.AddListener(() => OnBuyProduct("com.mamiecuisine.power_pack"));

            // VIP
            if (_buyVipButton != null) _buyVipButton.onClick.AddListener(() => OnBuyProduct("com.mamiecuisine.vip_monthly"));
            if (_claimDailyButton != null) _claimDailyButton.onClick.AddListener(OnClaimDailyBonus);
            if (_claimWeeklyButton != null) _claimWeeklyButton.onClick.AddListener(OnClaimWeeklyLegendary);

            gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.OpenShopEvent>(OnOpenShop);
            GameEvents.Subscribe<GameEvents.CaurisChangedEvent>(OnCaurisChanged);
            GameEvents.Subscribe<GameEvents.IAPPurchaseCompletedEvent>(OnIAPPurchaseCompleted);
            GameEvents.Subscribe<GameEvents.IAPPurchaseFailedEvent>(OnIAPPurchaseFailed);
            GameEvents.Subscribe<GameEvents.VIPStatusChangedEvent>(OnVIPStatusChanged);
            GameEvents.Subscribe<GameEvents.MobileMoneyPaymentStatusEvent>(OnMobileMoneyStatus);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.OpenShopEvent>(OnOpenShop);
            GameEvents.Unsubscribe<GameEvents.CaurisChangedEvent>(OnCaurisChanged);
            GameEvents.Unsubscribe<GameEvents.IAPPurchaseCompletedEvent>(OnIAPPurchaseCompleted);
            GameEvents.Unsubscribe<GameEvents.IAPPurchaseFailedEvent>(OnIAPPurchaseFailed);
            GameEvents.Unsubscribe<GameEvents.VIPStatusChangedEvent>(OnVIPStatusChanged);
            GameEvents.Unsubscribe<GameEvents.MobileMoneyPaymentStatusEvent>(OnMobileMoneyStatus);
        }

        #endregion

        #region Public API

        public void Show(string tab = "Cauris")
        {
            gameObject.SetActive(true);
            SwitchTab(tab);
            RefreshAll();

            if (_enableDebugLogs) Debug.Log($"[ShopScreenUI] Shown on tab: {tab}");
        }

        public void Hide()
        {
            gameObject.SetActive(false);
            if (_enableDebugLogs) Debug.Log("[ShopScreenUI] Hidden");
        }

        #endregion

        #region Tab Navigation

        private void SwitchTab(string tabName)
        {
            _activeTab = tabName;

            if (_caurisPanel != null) _caurisPanel.SetActive(tabName == "Cauris");
            if (_powerUpsPanel != null) _powerUpsPanel.SetActive(tabName == "PowerUps");
            if (_vipPanel != null) _vipPanel.SetActive(tabName == "VIP");
            if (_cosmeticsPanel != null) _cosmeticsPanel.SetActive(tabName == "Cosmetics");

            // Update tab highlights
            Color active = new Color(1f, 0.8f, 0.2f, 1f);
            Color inactive = new Color(1f, 1f, 1f, 0.5f);

            if (_tabCaurisHighlight != null) _tabCaurisHighlight.color = tabName == "Cauris" ? active : inactive;
            if (_tabPowerUpsHighlight != null) _tabPowerUpsHighlight.color = tabName == "PowerUps" ? active : inactive;
            if (_tabVipHighlight != null) _tabVipHighlight.color = tabName == "VIP" ? active : inactive;
            if (_tabCosmeticsHighlight != null) _tabCosmeticsHighlight.color = tabName == "Cosmetics" ? active : inactive;

            if (_enableDebugLogs) Debug.Log($"[ShopScreenUI] Tab switched to: {tabName}");
        }

        #endregion

        #region Refresh

        private void RefreshAll()
        {
            RefreshCaurisBalance();
            RefreshIAPPrices();
            RefreshVIPStatus();
        }

        private void RefreshCaurisBalance()
        {
            if (_caurisBalanceText != null)
            {
                _caurisBalanceText.text = CaurisManager.Balance.ToString("N0");
            }
        }

        private void RefreshIAPPrices()
        {
#if UNITY_PURCHASING
            if (_pack500PriceText != null)
                _pack500PriceText.text = IAPManager.GetLocalizedPrice("com.mamiecuisine.cauris_500");
            if (_pack2000PriceText != null)
                _pack2000PriceText.text = IAPManager.GetLocalizedPrice("com.mamiecuisine.cauris_2000");
            if (_pack5000PriceText != null)
                _pack5000PriceText.text = IAPManager.GetLocalizedPrice("com.mamiecuisine.cauris_5000");
            if (_powerPackPriceText != null)
                _powerPackPriceText.text = IAPManager.GetLocalizedPrice("com.mamiecuisine.power_pack");
            if (_vipPriceText != null)
                _vipPriceText.text = IAPManager.GetLocalizedPrice("com.mamiecuisine.vip_monthly");
#else
            string placeholder = "---";
            if (_pack500PriceText != null) _pack500PriceText.text = placeholder;
            if (_pack2000PriceText != null) _pack2000PriceText.text = placeholder;
            if (_pack5000PriceText != null) _pack5000PriceText.text = placeholder;
            if (_powerPackPriceText != null) _powerPackPriceText.text = placeholder;
            if (_vipPriceText != null) _vipPriceText.text = placeholder;
#endif
        }

        private void RefreshVIPStatus()
        {
            bool isVip = VIPManager.IsVip;

            if (_vipStatusText != null)
            {
                _vipStatusText.text = isVip ? "Pass Chef VIP Actif" : "Pass Chef VIP";
            }

            if (_vipExpiryText != null)
            {
                _vipExpiryText.text = isVip
                    ? $"Expire le {VIPManager.ExpiresAt:dd/MM/yyyy}"
                    : "";
            }

            if (_buyVipButton != null)
            {
                _buyVipButton.interactable = !isVip;
            }

            if (_claimDailyButton != null)
            {
                _claimDailyButton.interactable = isVip;
                if (_dailyBonusText != null)
                    _dailyBonusText.text = isVip ? "+100 Cauris" : "VIP requis";
            }

            if (_claimWeeklyButton != null)
            {
                _claimWeeklyButton.interactable = isVip;
                if (_weeklyBonusText != null)
                    _weeklyBonusText.text = isVip ? "Legendaire gratuit !" : "VIP requis";
            }

            // Ad button state
            if (_watchAdButton != null)
            {
#if UNITY_ADS
                _watchAdButton.interactable = AdManager.IsRewardedAdReady;
#else
                _watchAdButton.interactable = false;
#endif
            }
        }

        #endregion

        #region Purchase Flow

        private void OnBuyProduct(string productId)
        {
            _pendingProductId = productId;

            if (_enableDebugLogs) Debug.Log($"[ShopScreenUI] Buy product: {productId}");

            // Show payment method popup if available
            if (_paymentMethodPopup != null)
            {
                _paymentMethodPopup.Show(productId);
            }
            else
            {
                // Fallback: direct IAP purchase
#if UNITY_PURCHASING
                IAPManager.PurchaseProduct(productId);
#endif
            }
        }

        private void OnWatchAdClicked()
        {
            if (_enableDebugLogs) Debug.Log("[ShopScreenUI] Watch ad clicked");

#if UNITY_ADS
            AdManager.ShowRewardedAd(AdManager.AdRewardType.Cauris);
#else
            if (_genericPopup != null)
                _genericPopup.Show("Publicite", "Les publicites ne sont pas disponibles.", "OK", null);
#endif
        }

        private void OnClaimDailyBonus()
        {
            if (_enableDebugLogs) Debug.Log("[ShopScreenUI] Claim daily VIP bonus");
            VIPManager.ClaimDailyBonus();
        }

        private void OnClaimWeeklyLegendary()
        {
            if (_enableDebugLogs) Debug.Log("[ShopScreenUI] Claim weekly VIP legendary");
            VIPManager.ClaimWeeklyLegendary();
        }

        #endregion

        #region Event Handlers

        private void OnOpenShop(GameEvents.OpenShopEvent evt)
        {
            string tab = string.IsNullOrEmpty(evt.TabName) ? "Cauris" : evt.TabName;
            Show(tab);
        }

        private void OnCaurisChanged(GameEvents.CaurisChangedEvent evt)
        {
            RefreshCaurisBalance();
        }

        private void OnIAPPurchaseCompleted(GameEvents.IAPPurchaseCompletedEvent evt)
        {
            if (_enableDebugLogs) Debug.Log($"[ShopScreenUI] IAP completed: {evt.ProductId}");

            RefreshAll();

            if (_genericPopup != null)
            {
                _genericPopup.Show("Achat reussi", $"Vous avez recu {evt.CaurisGranted} cauris !", "OK", null);
            }
        }

        private void OnIAPPurchaseFailed(GameEvents.IAPPurchaseFailedEvent evt)
        {
            if (_enableDebugLogs) Debug.Log($"[ShopScreenUI] IAP failed: {evt.ErrorMessage}");

            if (_genericPopup != null)
            {
                _genericPopup.Show("Achat echoue", evt.ErrorMessage, "OK", null);
            }
        }

        private void OnVIPStatusChanged(GameEvents.VIPStatusChangedEvent evt)
        {
            RefreshVIPStatus();
        }

        private void OnMobileMoneyStatus(GameEvents.MobileMoneyPaymentStatusEvent evt)
        {
            if (_enableDebugLogs) Debug.Log($"[ShopScreenUI] Mobile Money status: {evt.Status}");

            if (evt.Status == "completed")
            {
                RefreshAll();
                if (_genericPopup != null)
                    _genericPopup.Show("Paiement reussi", $"Vous avez recu {evt.CaurisGranted} cauris !", "OK", null);
            }
            else if (evt.Status == "failed" || evt.Status == "cancelled")
            {
                if (_genericPopup != null)
                    _genericPopup.Show("Paiement echoue", "Le paiement n'a pas abouti. Reessayez.", "OK", null);
            }
        }

        #endregion
    }
}
