using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Economy;
using MamieCuisine.Gameplay;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Popup shown during kitchen when a recipe deadlock is detected
    /// (no recipe match possible because ingredient types are missing from the grid).
    /// Offers the player a choice: buy missing ingredients with cauris, or continue
    /// without (filler matches only, will likely lose to fire).
    ///
    /// Setup:
    /// - Attach to a popup GameObject under the Kitchen HUD canvas
    /// - Assign buttons and labels in Inspector
    /// - Configured via SendMessage pattern (same as DerniereChancePopupUI):
    ///   1. BroadcastMessage("Configure", Action&lt;bool&gt;) — sets the callback
    ///   2. BroadcastMessage("SetPurchaseInfo", object[]{List&lt;TileType&gt;, int}) — sets display data
    /// </summary>
    public class IngredientPurchasePopupUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("UI Elements")]
        [SerializeField] [Tooltip("Title text (e.g., 'Ingredients manquants !')")]
        private Text _titleText;

        [SerializeField] [Tooltip("Description showing what's missing and cost")]
        private Text _descriptionText;

        [SerializeField] [Tooltip("Text showing current cauris balance")]
        private Text _balanceText;

        [SerializeField] [Tooltip("'Acheter' button - purchase ingredients")]
        private Button _buyButton;

        [SerializeField] [Tooltip("Text on the buy button showing the cost")]
        private Text _buyButtonText;

        [SerializeField] [Tooltip("'Continuer sans' button - decline purchase")]
        private Button _declineButton;

        #endregion

        #region Private State

        private Action<bool> _onResult;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_buyButton != null)
                _buyButton.onClick.AddListener(OnBuyClicked);
            if (_declineButton != null)
                _declineButton.onClick.AddListener(OnDeclineClicked);

            // Don't self-deactivate here — the popup starts inactive in the scene
            // and is activated by KitchenGameManager when needed.
        }

        private void OnDestroy()
        {
            if (_buyButton != null)
                _buyButton.onClick.RemoveListener(OnBuyClicked);
            if (_declineButton != null)
                _declineButton.onClick.RemoveListener(OnDeclineClicked);
        }

        #endregion

        #region Public API

        /// <summary>
        /// Sets the callback for the purchase decision.
        /// Called via BroadcastMessage("Configure", Action&lt;bool&gt;) from KitchenGameManager.
        /// </summary>
        public void Configure(Action<bool> onResult)
        {
            _onResult = onResult;
        }

        /// <summary>
        /// Sets the display info: missing ingredient types and cost.
        /// Called via BroadcastMessage("SetPurchaseInfo", object[]) from KitchenGameManager.
        /// object[0] = List&lt;TileType&gt; missingTypes, object[1] = int cost
        /// </summary>
        public void SetPurchaseInfo(object[] args)
        {
            if (args == null || args.Length < 2) return;

            var missingTypes = args[0] as List<TileType>;
            int cost = (int)args[1];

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

        private void OnBuyClicked()
        {
            gameObject.SetActive(false);
            _onResult?.Invoke(true);
        }

        private void OnDeclineClicked()
        {
            gameObject.SetActive(false);
            _onResult?.Invoke(false);
        }

        #endregion
    }
}
