using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Core;
using MamieCuisine.Economy;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Modal popup displayed when the player tries to start a level
    /// but does not have enough cauris for the market budget.
    ///
    /// Shows:
    ///   - "Pas assez de cauris !" message with deficit amount
    ///   - "Credit Mamie" button (if eligible: balance &lt; 100 and not claimed today)
    ///   - "Regarder une pub" button (placeholder — grants cauris reward)
    ///   - "Retour" button (returns to map)
    ///
    /// This popup blocks level start until the player acquires enough cauris
    /// or returns to the map.
    /// </summary>
    public class NoCaurisPopupUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Text Elements")]
        [SerializeField] private TextMeshProUGUI _messageText;
        [SerializeField] private TextMeshProUGUI _balanceText;
        [SerializeField] private TextMeshProUGUI _costText;

        [Header("Buttons")]
        [SerializeField] private Button _creditMamieButton;
        [SerializeField] private TextMeshProUGUI _creditMamieLabel;

        [SerializeField] private Button _watchAdButton;
        [SerializeField] private TextMeshProUGUI _watchAdLabel;

        [SerializeField] private Button _returnButton;

        [Header("Visual")]
        [SerializeField] private GameObject _creditMamieSection;

        #endregion

        #region Private State

        private Action _onReturn;
        private Action _onBalanceChanged;
        private int _requiredCost;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_creditMamieButton != null)
                _creditMamieButton.onClick.AddListener(OnCreditMamieClicked);

            if (_watchAdButton != null)
                _watchAdButton.onClick.AddListener(OnWatchAdClicked);

            if (_returnButton != null)
                _returnButton.onClick.AddListener(OnReturnClicked);

            if (gameObject.activeSelf)
                gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.CreditMamieClaimedEvent>(OnCreditMamieClaimed);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.CreditMamieClaimedEvent>(OnCreditMamieClaimed);
        }

        private void OnDestroy()
        {
            if (_creditMamieButton != null)
                _creditMamieButton.onClick.RemoveListener(OnCreditMamieClicked);

            if (_watchAdButton != null)
                _watchAdButton.onClick.RemoveListener(OnWatchAdClicked);

            if (_returnButton != null)
                _returnButton.onClick.RemoveListener(OnReturnClicked);
        }

        #endregion

        #region Public API

        /// <summary>
        /// Shows the popup with the required cost and current balance.
        /// </summary>
        /// <param name="requiredCost">The cauris cost the player cannot afford.</param>
        /// <param name="onReturn">Callback when the player chooses to return to map.</param>
        /// <param name="onBalanceChanged">Callback when balance changes (credit or ad).
        /// Caller should re-check if player can now afford the level.</param>
        public void Show(int requiredCost, Action onReturn, Action onBalanceChanged = null)
        {
            _requiredCost = requiredCost;
            _onReturn = onReturn;
            _onBalanceChanged = onBalanceChanged;

            UpdateDisplay();

            if (!gameObject.activeSelf)
                gameObject.SetActive(true);
        }

        /// <summary>
        /// Hides the popup.
        /// </summary>
        public void Hide()
        {
            if (gameObject.activeSelf)
                gameObject.SetActive(false);
        }

        #endregion

        #region Display

        private void UpdateDisplay()
        {
            int balance = CaurisManager.Balance;
            int deficit = _requiredCost - balance;

            if (_messageText != null)
                _messageText.text = "Pas assez de cauris !";

            if (_balanceText != null)
                _balanceText.text = $"Solde : {balance} cauris";

            if (_costText != null)
                _costText.text = $"Il te manque {Mathf.Max(0, deficit)} cauris";

            // Credit Mamie: show only if eligible
            bool creditAvailable = CreditMamieManager.IsEligible;
            if (_creditMamieSection != null)
                _creditMamieSection.SetActive(creditAvailable);

            if (_creditMamieButton != null)
                _creditMamieButton.interactable = creditAvailable;

            if (_creditMamieLabel != null)
            {
                _creditMamieLabel.text = creditAvailable
                    ? $"Credit Mamie (+{GameConstants.CAURIS_CREDIT_MAMIE})"
                    : "Deja utilise aujourd'hui";
            }

            if (_watchAdLabel != null)
                _watchAdLabel.text = "Regarder une pub (+50)";
        }

        #endregion

        #region Button Handlers

        private void OnCreditMamieClicked()
        {
            if (CreditMamieManager.ClaimCredit())
            {
                // Balance updated via event, display will refresh in OnCreditMamieClaimed
            }
        }

        private void OnWatchAdClicked()
        {
            // Placeholder: grant 50 cauris directly
            // TODO: Replace with real ad integration (Sprint 17)
            CaurisManager.Earn(50, "AdReward");

            UpdateDisplay();
            _onBalanceChanged?.Invoke();

            // Auto-hide if player can now afford
            if (CaurisManager.Balance >= _requiredCost)
                Hide();
        }

        private void OnReturnClicked()
        {
            Hide();
            _onReturn?.Invoke();
        }

        #endregion

        #region Event Handlers

        private void OnCreditMamieClaimed(GameEvents.CreditMamieClaimedEvent evt)
        {
            UpdateDisplay();
            _onBalanceChanged?.Invoke();

            // Auto-hide if player can now afford
            if (CaurisManager.Balance >= _requiredCost)
                Hide();
        }

        #endregion
    }
}
