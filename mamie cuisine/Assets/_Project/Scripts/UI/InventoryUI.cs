using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Utils;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Economy;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Inventory screen showing owned power-ups with purchase options.
    /// Accessible from the main menu or world map.
    ///
    /// Setup:
    /// - Grid of 10 item slots (one per PowerUpType)
    /// - Each slot shows: icon placeholder, name, count owned, cost, "Acheter" button
    /// - "Acheter" button calls InventoryManager.PurchasePowerUp
    /// - Subscribe to PowerUpInventoryChangedEvent and CaurisChangedEvent for live updates
    /// - "Fermer" button to close the screen
    ///
    /// This UI is read-only for owned counts, but allows purchasing more.
    /// </summary>
    public class InventoryUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Power-Up Item Slots")]
        [SerializeField] [Tooltip("Eventail de Mamie slot")]
        private GameObject _eventailDeMamieSlot;
        [SerializeField] private TextMeshProUGUI _eventailDeMamieLabel;
        [SerializeField] private Button _eventailDeMamieButton;

        [SerializeField] [Tooltip("Oeil de Mamie slot")]
        private GameObject _oeilDeMamieSlot;
        [SerializeField] private TextMeshProUGUI _oeilDeMamieLabel;
        [SerializeField] private Button _oeilDeMamieButton;

        [SerializeField] [Tooltip("Charbon Ardent slot")]
        private GameObject _charbonArdentSlot;
        [SerializeField] private TextMeshProUGUI _charbonArdentLabel;
        [SerializeField] private Button _charbonArdentButton;

        [SerializeField] [Tooltip("Louche de Mamie slot")]
        private GameObject _loucheDeMamieSlot;
        [SerializeField] private TextMeshProUGUI _loucheDeMamieLabel;
        [SerializeField] private Button _loucheDeMamieButton;

        [SerializeField] [Tooltip("Pilon Destructeur slot")]
        private GameObject _pilonDestructeurSlot;
        [SerializeField] private TextMeshProUGUI _pilonDestructeurLabel;
        [SerializeField] private Button _pilonDestructeurButton;

        [SerializeField] [Tooltip("Piment Atomique slot")]
        private GameObject _pimentAtomiqueSlot;
        [SerializeField] private TextMeshProUGUI _pimentAtomiqueLabel;
        [SerializeField] private Button _pimentAtomiqueButton;

        [SerializeField] [Tooltip("Coup de Pouce de Mamie slot")]
        private GameObject _coupDePouceDeMamieSlot;
        [SerializeField] private TextMeshProUGUI _coupDePouceDeMamieLabel;
        [SerializeField] private Button _coupDePouceDeMamieButton;

        [SerializeField] [Tooltip("Maggi Secret slot")]
        private GameObject _maggiSecretSlot;
        [SerializeField] private TextMeshProUGUI _maggiSecretLabel;
        [SerializeField] private Button _maggiSecretButton;

        [SerializeField] [Tooltip("Canari de Grand-Mere slot")]
        private GameObject _canariDeGrandMereSlot;
        [SerializeField] private TextMeshProUGUI _canariDeGrandMereLabel;
        [SerializeField] private Button _canariDeGrandMereButton;

        [SerializeField] [Tooltip("Mamie Adjoua slot")]
        private GameObject _mamieAdjouaSlot;
        [SerializeField] private TextMeshProUGUI _mamieAdjouaLabel;
        [SerializeField] private Button _mamieAdjouaButton;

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
            if (_eventailDeMamieButton != null)
                _eventailDeMamieButton.onClick.AddListener(() => OnPurchaseClicked(PowerUpType.EventailDeMamie));
            if (_oeilDeMamieButton != null)
                _oeilDeMamieButton.onClick.AddListener(() => OnPurchaseClicked(PowerUpType.OeilDeMamie));
            if (_charbonArdentButton != null)
                _charbonArdentButton.onClick.AddListener(() => OnPurchaseClicked(PowerUpType.CharbonArdent));
            if (_loucheDeMamieButton != null)
                _loucheDeMamieButton.onClick.AddListener(() => OnPurchaseClicked(PowerUpType.LoucheDeMamie));
            if (_pilonDestructeurButton != null)
                _pilonDestructeurButton.onClick.AddListener(() => OnPurchaseClicked(PowerUpType.PilonDestructeur));
            if (_pimentAtomiqueButton != null)
                _pimentAtomiqueButton.onClick.AddListener(() => OnPurchaseClicked(PowerUpType.PimentAtomique));
            if (_coupDePouceDeMamieButton != null)
                _coupDePouceDeMamieButton.onClick.AddListener(() => OnPurchaseClicked(PowerUpType.CoupDePouceDeMamie));
            if (_maggiSecretButton != null)
                _maggiSecretButton.onClick.AddListener(() => OnPurchaseClicked(PowerUpType.MaggiSecret));
            if (_canariDeGrandMereButton != null)
                _canariDeGrandMereButton.onClick.AddListener(() => OnPurchaseClicked(PowerUpType.CanariDeGrandMere));
            if (_mamieAdjouaButton != null)
                _mamieAdjouaButton.onClick.AddListener(() => OnPurchaseClicked(PowerUpType.MamieAdjoua));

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
            if (_eventailDeMamieButton != null)
                _eventailDeMamieButton.onClick.RemoveAllListeners();
            if (_oeilDeMamieButton != null)
                _oeilDeMamieButton.onClick.RemoveAllListeners();
            if (_charbonArdentButton != null)
                _charbonArdentButton.onClick.RemoveAllListeners();
            if (_loucheDeMamieButton != null)
                _loucheDeMamieButton.onClick.RemoveAllListeners();
            if (_pilonDestructeurButton != null)
                _pilonDestructeurButton.onClick.RemoveAllListeners();
            if (_pimentAtomiqueButton != null)
                _pimentAtomiqueButton.onClick.RemoveAllListeners();
            if (_coupDePouceDeMamieButton != null)
                _coupDePouceDeMamieButton.onClick.RemoveAllListeners();
            if (_maggiSecretButton != null)
                _maggiSecretButton.onClick.RemoveAllListeners();
            if (_canariDeGrandMereButton != null)
                _canariDeGrandMereButton.onClick.RemoveAllListeners();
            if (_mamieAdjouaButton != null)
                _mamieAdjouaButton.onClick.RemoveAllListeners();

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
            RefreshPowerUpSlot(PowerUpType.EventailDeMamie, _eventailDeMamieLabel, _eventailDeMamieButton);
            RefreshPowerUpSlot(PowerUpType.OeilDeMamie, _oeilDeMamieLabel, _oeilDeMamieButton);
            RefreshPowerUpSlot(PowerUpType.CharbonArdent, _charbonArdentLabel, _charbonArdentButton);
            RefreshPowerUpSlot(PowerUpType.LoucheDeMamie, _loucheDeMamieLabel, _loucheDeMamieButton);
            RefreshPowerUpSlot(PowerUpType.PilonDestructeur, _pilonDestructeurLabel, _pilonDestructeurButton);
            RefreshPowerUpSlot(PowerUpType.PimentAtomique, _pimentAtomiqueLabel, _pimentAtomiqueButton);
            RefreshPowerUpSlot(PowerUpType.CoupDePouceDeMamie, _coupDePouceDeMamieLabel, _coupDePouceDeMamieButton);
            RefreshPowerUpSlot(PowerUpType.MaggiSecret, _maggiSecretLabel, _maggiSecretButton);
            RefreshPowerUpSlot(PowerUpType.CanariDeGrandMere, _canariDeGrandMereLabel, _canariDeGrandMereButton);
            RefreshPowerUpSlot(PowerUpType.MamieAdjoua, _mamieAdjouaLabel, _mamieAdjouaButton);
        }

        /// <summary>
        /// Refreshes a single power-up slot display.
        /// </summary>
        private void RefreshPowerUpSlot(PowerUpType type, TextMeshProUGUI label, Button button)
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
            var buttonText = button.GetComponentInChildren<TextMeshProUGUI>();
            if (buttonText != null)
            {
                buttonText.text = canAfford ? "Acheter" : "Trop cher";
            }
        }

        #endregion
    }
}
