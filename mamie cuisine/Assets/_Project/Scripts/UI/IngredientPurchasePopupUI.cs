using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Economy;
using MamieCuisine.Gameplay;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Result of the ingredient purchase popup interaction.
    /// </summary>
    public enum IngredientPopupResult
    {
        Decline = 0,
        Buy = 1,
        WatchAd = 2
    }

    /// <summary>
    /// Popup shown during kitchen when a recipe deadlock is detected
    /// (no recipe match possible because ingredient types are missing from the grid).
    /// Offers the player three choices:
    ///   1. Watch a rewarded ad for free ingredients (limited to KITCHEN_MAX_AD_WATCHES per level)
    ///   2. Buy missing ingredients with cauris
    ///   3. Continue without (filler matches only, will likely lose to fire)
    ///
    /// Setup:
    /// - Attach to a popup GameObject under the Kitchen HUD canvas
    /// - Assign buttons and labels in Inspector
    /// - Configured via SendMessage pattern:
    ///   1. BroadcastMessage("Configure", Action&lt;int&gt;) — sets the callback (int = IngredientPopupResult)
    ///   2. BroadcastMessage("SetPurchaseInfo", object[]) — sets display data
    ///      object[0] = List&lt;TileType&gt; missingTypes
    ///      object[1] = int cost
    ///      object[2] = bool canWatchAd
    /// </summary>
    public class IngredientPurchasePopupUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("UI Elements")]
        [SerializeField] [Tooltip("Title text (e.g., 'Ingredients manquants !')")]
        private TextMeshProUGUI _titleText;

        [SerializeField] [Tooltip("Description showing what's missing and cost")]
        private TextMeshProUGUI _descriptionText;

        [SerializeField] [Tooltip("Text showing current cauris balance")]
        private TextMeshProUGUI _balanceText;

        [Header("Buttons")]
        [SerializeField] [Tooltip("'Regarder une pub' button - watch ad for free ingredients")]
        private Button _watchAdButton;

        [SerializeField] [Tooltip("Text on the watch ad button")]
        private TextMeshProUGUI _watchAdButtonText;

        [SerializeField] [Tooltip("'Acheter' button - purchase ingredients")]
        private Button _buyButton;

        [SerializeField] [Tooltip("Text on the buy button showing the cost")]
        private TextMeshProUGUI _buyButtonText;

        [SerializeField] [Tooltip("'Continuer sans' button - decline purchase")]
        private Button _declineButton;

        #endregion

        #region Private State

        private Action<int> _onResult;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_watchAdButton != null)
                _watchAdButton.onClick.AddListener(OnWatchAdClicked);
            if (_buyButton != null)
                _buyButton.onClick.AddListener(OnBuyClicked);
            if (_declineButton != null)
                _declineButton.onClick.AddListener(OnDeclineClicked);
        }

        private void OnDestroy()
        {
            if (_watchAdButton != null)
                _watchAdButton.onClick.RemoveListener(OnWatchAdClicked);
            if (_buyButton != null)
                _buyButton.onClick.RemoveListener(OnBuyClicked);
            if (_declineButton != null)
                _declineButton.onClick.RemoveListener(OnDeclineClicked);
        }

        #endregion

        #region Public API

        /// <summary>
        /// Sets the callback for the purchase decision.
        /// Called via BroadcastMessage("Configure", Action&lt;int&gt;) from KitchenGameManager.
        /// Result int maps to IngredientPopupResult enum.
        /// </summary>
        public void Configure(Action<int> onResult)
        {
            _onResult = onResult;
        }

        /// <summary>
        /// Sets the display info: missing ingredient types, cost, and ad availability.
        /// Called via BroadcastMessage("SetPurchaseInfo", object[]) from KitchenGameManager.
        /// object[0] = List&lt;TileType&gt; missingTypes
        /// object[1] = int cost
        /// object[2] = bool canWatchAd (has ad watches remaining and ad is loaded)
        /// </summary>
        public void SetPurchaseInfo(object[] args)
        {
            if (args == null || args.Length < 3) return;

            var missingTypes = args[0] as List<TileType>;
            int cost = (int)args[1];
            bool canWatchAd = (bool)args[2];

            if (_titleText != null)
                _titleText.text = "Ingredients manquants !";

            if (_descriptionText != null && missingTypes != null)
            {
                string missingNames = "";
                for (int i = 0; i < missingTypes.Count; i++)
                {
                    if (i > 0) missingNames += ", ";
                    missingNames += TileTypeHelper.ToDisplayName(missingTypes[i]);
                }

                _descriptionText.text = $"Il te manque : {missingNames}\n" +
                    $"Achete {GameConstants.KITCHEN_INGREDIENT_PURCHASE_COUNT} de chaque " +
                    $"pour continuer a cuisiner !";
            }

            bool canAfford = CaurisManager.CanAfford(cost);

            if (_balanceText != null)
                _balanceText.text = $"Solde : {CaurisManager.Balance} cauris";

            // Watch ad button: shown first as the free option
            if (_watchAdButton != null)
            {
                _watchAdButton.gameObject.SetActive(canWatchAd);
                _watchAdButton.interactable = canWatchAd;
            }

            if (_watchAdButtonText != null)
                _watchAdButtonText.text = $"Regarder une pub ({GameConstants.KITCHEN_AD_INGREDIENT_COUNT} gratuits)";

            // Buy button
            if (_buyButton != null)
                _buyButton.interactable = canAfford;

            if (_buyButtonText != null)
                _buyButtonText.text = canAfford
                    ? $"Acheter ({cost} cauris)"
                    : $"Pas assez ({cost} cauris)";
        }

        /// <summary>
        /// Hides the popup.
        /// </summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }

        #endregion

        #region Button Handlers

        private void OnWatchAdClicked()
        {
            gameObject.SetActive(false);
            _onResult?.Invoke((int)IngredientPopupResult.WatchAd);
        }

        private void OnBuyClicked()
        {
            gameObject.SetActive(false);
            _onResult?.Invoke((int)IngredientPopupResult.Buy);
        }

        private void OnDeclineClicked()
        {
            gameObject.SetActive(false);
            _onResult?.Invoke((int)IngredientPopupResult.Decline);
        }

        #endregion
    }
}
