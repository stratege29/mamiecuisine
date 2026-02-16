using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Economy;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Inventory screen showing owned power-ups and legendary ingredients with purchase options.
    /// Accessible from the main menu or world map.
    ///
    /// Setup:
    /// - Grid of 8 item slots (5 power-ups + 3 legendaries)
    /// - Each slot shows: icon placeholder, name, count owned, cost, "Acheter" button
    /// - "Acheter" button calls InventoryManager.PurchasePowerUp/PurchaseLegendary
    /// - Subscribe to PowerUpInventoryChangedEvent and CaurisChangedEvent for live updates
    /// - "Fermer" button to close the screen
    ///
    /// This UI is read-only for owned counts, but allows purchasing more.
    /// </summary>
    public class InventoryUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Power-Up Item Slots")]
        [SerializeField] [Tooltip("Pousse-Pousse slot")]
        private GameObject _poussePousseSlot;
        [SerializeField] private Text _poussePousseLabel;
        [SerializeField] private Button _poussePousseButton;

        [SerializeField] [Tooltip("Allume-Feu slot")]
        private GameObject _allumeFeuSlot;
        [SerializeField] private Text _allumeFeuLabel;
        [SerializeField] private Button _allumeFeuButton;

        [SerializeField] [Tooltip("Melangeur slot")]
        private GameObject _melangeurSlot;
        [SerializeField] private Text _melangeurLabel;
        [SerializeField] private Button _melangeurButton;

        [SerializeField] [Tooltip("Oeil de Mamie slot")]
        private GameObject _oeilDeMamieSlot;
        [SerializeField] private Text _oeilDeMamieLabel;
        [SerializeField] private Button _oeilDeMamieButton;

        [SerializeField] [Tooltip("Panier d'Avance slot")]
        private GameObject _panierDAvanceSlot;
        [SerializeField] private Text _panierDAvanceLabel;
        [SerializeField] private Button _panierDAvanceButton;

        [Header("Legendary Item Slots")]
        [SerializeField] [Tooltip("Adjovan slot")]
        private GameObject _adjovanSlot;
        [SerializeField] private Text _adjovanLabel;
        [SerializeField] private Button _adjovanButton;

        [SerializeField] [Tooltip("Kankankan slot")]
        private GameObject _kankankanSlot;
        [SerializeField] private Text _kankankanLabel;
        [SerializeField] private Button _kankankanButton;

        [SerializeField] [Tooltip("Sel du Village slot")]
        private GameObject _selDuVillageSlot;
        [SerializeField] private Text _selDuVillageLabel;
        [SerializeField] private Button _selDuVillageButton;

        [Header("Control Buttons")]
        [SerializeField] [Tooltip("'Fermer' button to close inventory")]
        private Button _closeButton;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            // Setup power-up purchase listeners
            if (_poussePousseButton != null)
                _poussePousseButton.onClick.AddListener(() => OnPurchaseClicked(PowerUpType.PoussePousse));
            if (_allumeFeuButton != null)
                _allumeFeuButton.onClick.AddListener(() => OnPurchaseClicked(PowerUpType.AllumeFeu));
            if (_melangeurButton != null)
                _melangeurButton.onClick.AddListener(() => OnPurchaseClicked(PowerUpType.Melangeur));
            if (_oeilDeMamieButton != null)
                _oeilDeMamieButton.onClick.AddListener(() => OnPurchaseClicked(PowerUpType.OeilDeMamie));
            if (_panierDAvanceButton != null)
                _panierDAvanceButton.onClick.AddListener(() => OnPurchaseClicked(PowerUpType.PanierDAvance));

            // Setup legendary purchase listeners (currently disabled - purchase not supported in Sprint 9)
            if (_adjovanButton != null)
                _adjovanButton.onClick.AddListener(() => OnLegendaryPurchaseClicked(LegendaryIngredientType.Adjovan));
            if (_kankankanButton != null)
                _kankankanButton.onClick.AddListener(() => OnLegendaryPurchaseClicked(LegendaryIngredientType.Kankankan));
            if (_selDuVillageButton != null)
                _selDuVillageButton.onClick.AddListener(() => OnLegendaryPurchaseClicked(LegendaryIngredientType.SelDuVillage));

            // Setup close button
            if (_closeButton != null)
                _closeButton.onClick.AddListener(OnCloseClicked);
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.PowerUpInventoryChangedEvent>(OnInventoryChanged);
            GameEvents.Subscribe<GameEvents.CaurisChangedEvent>(OnCaurisChanged);

            RefreshAllSlots();

            if (_enableDebugLogs)
            {
                Debug.Log("[InventoryUI] Subscribed to events and refreshed display");
            }
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.PowerUpInventoryChangedEvent>(OnInventoryChanged);
            GameEvents.Unsubscribe<GameEvents.CaurisChangedEvent>(OnCaurisChanged);

            if (_enableDebugLogs)
            {
                Debug.Log("[InventoryUI] Unsubscribed from events");
            }
        }

        private void OnDestroy()
        {
            // Clean up button listeners
            if (_poussePousseButton != null)
                _poussePousseButton.onClick.RemoveAllListeners();
            if (_allumeFeuButton != null)
                _allumeFeuButton.onClick.RemoveAllListeners();
            if (_melangeurButton != null)
                _melangeurButton.onClick.RemoveAllListeners();
            if (_oeilDeMamieButton != null)
                _oeilDeMamieButton.onClick.RemoveAllListeners();
            if (_panierDAvanceButton != null)
                _panierDAvanceButton.onClick.RemoveAllListeners();

            if (_adjovanButton != null)
                _adjovanButton.onClick.RemoveAllListeners();
            if (_kankankanButton != null)
                _kankankanButton.onClick.RemoveAllListeners();
            if (_selDuVillageButton != null)
                _selDuVillageButton.onClick.RemoveAllListeners();

            if (_closeButton != null)
                _closeButton.onClick.RemoveAllListeners();
        }

        #endregion

        #region Event Handlers

        /// <summary>
        /// Called when PowerUpInventoryChangedEvent is published.
        /// </summary>
        private void OnInventoryChanged(GameEvents.PowerUpInventoryChangedEvent evt)
        {
            RefreshAllSlots();

            if (_enableDebugLogs)
            {
                Debug.Log($"[InventoryUI] Inventory changed: {evt.PowerUpType} = {evt.NewCount} ({evt.Action})");
            }
        }

        /// <summary>
        /// Called when CaurisChangedEvent is published.
        /// </summary>
        private void OnCaurisChanged(GameEvents.CaurisChangedEvent evt)
        {
            RefreshAllSlots();

            if (_enableDebugLogs)
            {
                Debug.Log($"[InventoryUI] Cauris changed: {evt.NewBalance}. Refreshing affordability.");
            }
        }

        #endregion

        #region Button Handlers

        /// <summary>
        /// Called when a power-up purchase button is clicked.
        /// </summary>
        private void OnPurchaseClicked(PowerUpType type)
        {
            int cost = PowerUpTypeHelper.GetCost(type);

            if (!CaurisManager.CanAfford(cost))
            {
                if (_enableDebugLogs)
                {
                    Debug.LogWarning($"[InventoryUI] Cannot afford {type}. Cost: {cost}, Balance: {CaurisManager.Balance}");
                }
                return;
            }

            bool purchased = InventoryManager.PurchasePowerUp(type);

            if (purchased)
            {
                if (_enableDebugLogs)
                {
                    Debug.Log($"[InventoryUI] Purchased {type} for {cost} cauris");
                }

                RefreshAllSlots();
            }
            else
            {
                Debug.LogError($"[InventoryUI] Failed to purchase {type} despite having enough cauris");
            }
        }

        /// <summary>
        /// Called when a legendary purchase button is clicked.
        /// (Currently disabled - legendary purchase not implemented in Sprint 9)
        /// </summary>
        private void OnLegendaryPurchaseClicked(LegendaryIngredientType type)
        {
            if (_enableDebugLogs)
            {
                Debug.LogWarning($"[InventoryUI] Legendary purchase not yet supported: {type}");
            }

            // TODO: Implement legendary purchase flow in future sprint
        }

        /// <summary>
        /// Called when "Fermer" button is clicked.
        /// Hides the inventory screen.
        /// </summary>
        private void OnCloseClicked()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[InventoryUI] Close button clicked");
            }

            gameObject.SetActive(false);
        }

        #endregion

        #region Display Refresh

        /// <summary>
        /// Refreshes all item slots to show current inventory counts, costs, and button states.
        /// </summary>
        private void RefreshAllSlots()
        {
            RefreshPowerUpSlot(PowerUpType.PoussePousse, _poussePousseLabel, _poussePousseButton);
            RefreshPowerUpSlot(PowerUpType.AllumeFeu, _allumeFeuLabel, _allumeFeuButton);
            RefreshPowerUpSlot(PowerUpType.Melangeur, _melangeurLabel, _melangeurButton);
            RefreshPowerUpSlot(PowerUpType.OeilDeMamie, _oeilDeMamieLabel, _oeilDeMamieButton);
            RefreshPowerUpSlot(PowerUpType.PanierDAvance, _panierDAvanceLabel, _panierDAvanceButton);

            RefreshLegendarySlot(LegendaryIngredientType.Adjovan, _adjovanLabel, _adjovanButton);
            RefreshLegendarySlot(LegendaryIngredientType.Kankankan, _kankankanLabel, _kankankanButton);
            RefreshLegendarySlot(LegendaryIngredientType.SelDuVillage, _selDuVillageLabel, _selDuVillageButton);
        }

        /// <summary>
        /// Refreshes a single power-up slot display.
        /// </summary>
        private void RefreshPowerUpSlot(PowerUpType type, Text label, Button button)
        {
            if (label == null || button == null)
                return;

            int ownedCount = InventoryManager.GetPowerUpCount(type);
            int cost = PowerUpTypeHelper.GetCost(type);
            string displayName = PowerUpTypeHelper.GetDisplayName(type);
            bool canAfford = CaurisManager.CanAfford(cost);

            // Update label
            label.text = $"{displayName}\nOwned: {ownedCount}\nCost: {cost} cauris";

            // Update button state
            button.interactable = canAfford;

            // Update button label (if button has a Text child component)
            var buttonText = button.GetComponentInChildren<Text>();
            if (buttonText != null)
            {
                buttonText.text = canAfford ? "Acheter" : "Trop cher";
            }
        }

        /// <summary>
        /// Refreshes a single legendary slot display.
        /// </summary>
        private void RefreshLegendarySlot(LegendaryIngredientType type, Text label, Button button)
        {
            if (label == null || button == null)
                return;

            int ownedCount = InventoryManager.GetLegendaryCount(type);
            string displayName = PowerUpTypeHelper.GetDisplayName(type);

            // Update label
            label.text = $"{displayName}\nOwned: {ownedCount}\nNot purchasable";

            // Disable button (legendary purchase not yet supported)
            button.interactable = false;

            // Update button label
            var buttonText = button.GetComponentInChildren<Text>();
            if (buttonText != null)
            {
                buttonText.text = "Not available";
            }
        }

        #endregion
    }
}
