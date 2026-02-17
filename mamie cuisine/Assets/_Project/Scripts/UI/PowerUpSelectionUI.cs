using System;
using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Data;
using MamieCuisine.Economy;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Pre-stage power-up selection screen.
    /// Shows 5 power-up slots + 1 legendary ingredient slot.
    /// Player can equip 1 power-up and 1 legendary before starting the stage.
    ///
    /// Setup:
    /// - 5 power-up slot buttons (one per PowerUpType enum value except None)
    /// - 3 legendary slot buttons (one per LegendaryIngredientType except None)
    /// - Each slot shows: icon placeholder, name, cost, owned count, "Equiper"/"Acheter" button
    /// - "Continuer" button to confirm selection
    /// - "Passer" button to skip power-up selection
    ///
    /// Configured via SendMessage("Configure", Action callback) from LevelFlowManager.
    /// </summary>
    public class PowerUpSelectionUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Power-Up Slots (9 total)")]
        [SerializeField] [Tooltip("Pousse-Pousse slot button")]
        private Button _poussePousseButton;
        [SerializeField] [Tooltip("Allume-Feu slot button")]
        private Button _allumeFeuButton;
        [SerializeField] [Tooltip("Melangeur slot button")]
        private Button _melangeurButton;
        [SerializeField] [Tooltip("Oeil de Mamie slot button")]
        private Button _oeilDeMamieButton;
        [SerializeField] [Tooltip("Panier d'Avance slot button")]
        private Button _panierDAvanceButton;
        [SerializeField] [Tooltip("Pilon slot button")]
        private Button _pilonButton;
        [SerializeField] [Tooltip("Main de Mamie slot button")]
        private Button _mainDeMamieButton;
        [SerializeField] [Tooltip("Sablier slot button")]
        private Button _sablierButton;
        [SerializeField] [Tooltip("Derniere Chance slot button")]
        private Button _derniereChanceButton;

        [Header("Power-Up Slot Labels")]
        [SerializeField] private Text _poussePousseLabel;
        [SerializeField] private Text _allumeFeuLabel;
        [SerializeField] private Text _melangeurLabel;
        [SerializeField] private Text _oeilDeMamieLabel;
        [SerializeField] private Text _panierDAvanceLabel;
        [SerializeField] private Text _pilonLabel;
        [SerializeField] private Text _mainDeMamieLabel;
        [SerializeField] private Text _sablierLabel;
        [SerializeField] private Text _derniereChanceLabel;

        [Header("Legendary Slots (3 total)")]
        [SerializeField] [Tooltip("Adjovan slot button")]
        private Button _adjovanButton;
        [SerializeField] [Tooltip("Kankankan slot button")]
        private Button _kankankanButton;
        [SerializeField] [Tooltip("Sel du Village slot button")]
        private Button _selDuVillageButton;

        [Header("Legendary Slot Labels")]
        [SerializeField] private Text _adjovanLabel;
        [SerializeField] private Text _kankankanLabel;
        [SerializeField] private Text _selDuVillageLabel;

        [Header("Control Buttons")]
        [SerializeField] [Tooltip("'Continuer' button - confirm selection")]
        private Button _continueButton;
        [SerializeField] [Tooltip("'Passer' button - skip selection")]
        private Button _skipButton;

        [Header("Selection Indicators (optional)")]
        [SerializeField] [Tooltip("Selected power-up highlight object")]
        private GameObject _powerUpSelectionHighlight;
        [SerializeField] [Tooltip("Selected legendary highlight object")]
        private GameObject _legendarySelectionHighlight;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Private State

        private Action<PowerUpType, LegendaryIngredientType> _onSelectionComplete;
        private PowerUpType _selectedPowerUp = PowerUpType.None;
        private LegendaryIngredientType _selectedLegendary = LegendaryIngredientType.None;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            // Setup button listeners
            if (_poussePousseButton != null)
                _poussePousseButton.onClick.AddListener(() => OnPowerUpSlotClicked(PowerUpType.PoussePousse));
            if (_allumeFeuButton != null)
                _allumeFeuButton.onClick.AddListener(() => OnPowerUpSlotClicked(PowerUpType.AllumeFeu));
            if (_melangeurButton != null)
                _melangeurButton.onClick.AddListener(() => OnPowerUpSlotClicked(PowerUpType.Melangeur));
            if (_oeilDeMamieButton != null)
                _oeilDeMamieButton.onClick.AddListener(() => OnPowerUpSlotClicked(PowerUpType.OeilDeMamie));
            if (_panierDAvanceButton != null)
                _panierDAvanceButton.onClick.AddListener(() => OnPowerUpSlotClicked(PowerUpType.PanierDAvance));
            if (_pilonButton != null)
                _pilonButton.onClick.AddListener(() => OnPowerUpSlotClicked(PowerUpType.Pilon));
            if (_mainDeMamieButton != null)
                _mainDeMamieButton.onClick.AddListener(() => OnPowerUpSlotClicked(PowerUpType.MainDeMamie));
            if (_sablierButton != null)
                _sablierButton.onClick.AddListener(() => OnPowerUpSlotClicked(PowerUpType.Sablier));
            if (_derniereChanceButton != null)
                _derniereChanceButton.onClick.AddListener(() => OnPowerUpSlotClicked(PowerUpType.DerniereChance));

            if (_adjovanButton != null)
                _adjovanButton.onClick.AddListener(() => OnLegendarySlotClicked(LegendaryIngredientType.Adjovan));
            if (_kankankanButton != null)
                _kankankanButton.onClick.AddListener(() => OnLegendarySlotClicked(LegendaryIngredientType.Kankankan));
            if (_selDuVillageButton != null)
                _selDuVillageButton.onClick.AddListener(() => OnLegendarySlotClicked(LegendaryIngredientType.SelDuVillage));

            if (_continueButton != null)
                _continueButton.onClick.AddListener(OnContinueClicked);
            if (_skipButton != null)
                _skipButton.onClick.AddListener(OnSkipClicked);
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
            if (_pilonButton != null)
                _pilonButton.onClick.RemoveAllListeners();
            if (_mainDeMamieButton != null)
                _mainDeMamieButton.onClick.RemoveAllListeners();
            if (_sablierButton != null)
                _sablierButton.onClick.RemoveAllListeners();
            if (_derniereChanceButton != null)
                _derniereChanceButton.onClick.RemoveAllListeners();

            if (_adjovanButton != null)
                _adjovanButton.onClick.RemoveAllListeners();
            if (_kankankanButton != null)
                _kankankanButton.onClick.RemoveAllListeners();
            if (_selDuVillageButton != null)
                _selDuVillageButton.onClick.RemoveAllListeners();

            if (_continueButton != null)
                _continueButton.onClick.RemoveAllListeners();
            if (_skipButton != null)
                _skipButton.onClick.RemoveAllListeners();
        }

        #endregion

        #region Public API

        /// <summary>
        /// Configures the selection screen with a completion callback.
        /// Called via SendMessage from LevelFlowManager.
        /// </summary>
        /// <param name="onSelectionComplete">
        /// Callback invoked when selection is confirmed.
        /// Parameters: (PowerUpType, LegendaryIngredientType)
        /// </param>
        public void Configure(Action<PowerUpType, LegendaryIngredientType> onSelectionComplete)
        {
            _onSelectionComplete = onSelectionComplete;
            _selectedPowerUp = PowerUpType.None;
            _selectedLegendary = LegendaryIngredientType.None;

            RefreshAllSlots();

            if (_powerUpSelectionHighlight != null)
                _powerUpSelectionHighlight.SetActive(false);
            if (_legendarySelectionHighlight != null)
                _legendarySelectionHighlight.SetActive(false);

            if (_enableDebugLogs)
            {
                Debug.Log("[PowerUpSelectionUI] Configured with callback");
            }
        }

        #endregion

        #region Button Handlers

        /// <summary>
        /// Called when a power-up slot is clicked.
        /// Handles equip/purchase logic and radio-button selection behavior.
        /// </summary>
        private void OnPowerUpSlotClicked(PowerUpType type)
        {
            // Block interaction with locked power-ups
            var progression = PowerUpRewardManager.Instance != null
                ? PowerUpRewardManager.Instance.Progression : null;
            if (!PlayerProgressionTracker.IsPowerUpUnlocked(type, progression))
                return;

            // Derniere Chance is not equipped pre-stage. It's an inventory item
            // that triggers automatically on defeat. Clicking its slot only purchases it.
            if (type == PowerUpType.DerniereChance)
            {
                OnDerniereChanceSlotClicked();
                return;
            }

            int ownedCount = InventoryManager.GetPowerUpCount(type);

            // If already selected, deselect
            if (_selectedPowerUp == type)
            {
                _selectedPowerUp = PowerUpType.None;
                if (_powerUpSelectionHighlight != null)
                    _powerUpSelectionHighlight.SetActive(false);

                if (_enableDebugLogs)
                {
                    Debug.Log($"[PowerUpSelectionUI] Deselected power-up: {type}");
                }

                RefreshAllSlots();
                return;
            }

            // If owned count > 0, equip it
            if (ownedCount > 0)
            {
                _selectedPowerUp = type;

                if (_enableDebugLogs)
                {
                    Debug.Log($"[PowerUpSelectionUI] Equipped power-up: {type}");
                }
            }
            else
            {
                // Attempt purchase
                int cost = PowerUpTypeHelper.GetCost(type);
                if (InventoryManager.PurchasePowerUp(type))
                {
                    _selectedPowerUp = type;

                    if (_enableDebugLogs)
                    {
                        Debug.Log($"[PowerUpSelectionUI] Purchased and equipped power-up: {type} for {cost} cauris");
                    }
                }
                else
                {
                    if (_enableDebugLogs)
                    {
                        Debug.LogWarning($"[PowerUpSelectionUI] Failed to purchase {type}. Cost: {cost}, Balance: {CaurisManager.Balance}");
                    }
                }
            }

            RefreshAllSlots();
        }

        /// <summary>
        /// Derniere Chance is special: it's not equipped pre-stage.
        /// It stays in inventory and triggers automatically on kitchen defeat.
        /// The slot only allows purchasing more.
        /// </summary>
        private void OnDerniereChanceSlotClicked()
        {
            int ownedCount = InventoryManager.GetPowerUpCount(PowerUpType.DerniereChance);

            if (ownedCount > 0)
            {
                if (_enableDebugLogs)
                    Debug.Log($"[PowerUpSelectionUI] Derniere Chance already owned ({ownedCount}). Auto-triggered on defeat.");
                return;
            }

            // Attempt purchase
            int cost = PowerUpTypeHelper.GetCost(PowerUpType.DerniereChance);
            if (InventoryManager.PurchasePowerUp(PowerUpType.DerniereChance))
            {
                if (_enableDebugLogs)
                    Debug.Log($"[PowerUpSelectionUI] Purchased Derniere Chance for {cost} cauris. Will auto-trigger on defeat.");
            }
            else
            {
                if (_enableDebugLogs)
                    Debug.LogWarning($"[PowerUpSelectionUI] Failed to purchase Derniere Chance. Cost: {cost}, Balance: {CaurisManager.Balance}");
            }

            RefreshAllSlots();
        }

        /// <summary>
        /// Called when a legendary slot is clicked.
        /// Handles equip/purchase logic and radio-button selection behavior.
        /// </summary>
        private void OnLegendarySlotClicked(LegendaryIngredientType type)
        {
            int ownedCount = InventoryManager.GetLegendaryCount(type);

            // If already selected, deselect
            if (_selectedLegendary == type)
            {
                _selectedLegendary = LegendaryIngredientType.None;
                if (_legendarySelectionHighlight != null)
                    _legendarySelectionHighlight.SetActive(false);

                if (_enableDebugLogs)
                {
                    Debug.Log($"[PowerUpSelectionUI] Deselected legendary: {type}");
                }

                RefreshAllSlots();
                return;
            }

            // If owned count > 0, equip it
            if (ownedCount > 0)
            {
                _selectedLegendary = type;

                if (_enableDebugLogs)
                {
                    Debug.Log($"[PowerUpSelectionUI] Equipped legendary: {type}");
                }
            }
            else
            {
                // TODO: Legendary purchase not yet supported in InventoryManager (Sprint 9)
                if (_enableDebugLogs)
                {
                    Debug.LogWarning($"[PowerUpSelectionUI] Legendary purchase not implemented yet: {type}");
                }
            }

            RefreshAllSlots();
        }

        /// <summary>
        /// Called when "Continuer" button is clicked.
        /// Invokes the callback with the selected power-up and legendary.
        /// Consumes the selected items from inventory.
        /// </summary>
        private void OnContinueClicked()
        {
            // Consume selected items from inventory
            if (_selectedPowerUp != PowerUpType.None)
            {
                InventoryManager.ConsumePowerUp(_selectedPowerUp);
            }

            if (_selectedLegendary != LegendaryIngredientType.None)
            {
                InventoryManager.ConsumeLegendary(_selectedLegendary);
            }

            if (_enableDebugLogs)
            {
                Debug.Log($"[PowerUpSelectionUI] Selection confirmed: PowerUp={_selectedPowerUp}, Legendary={_selectedLegendary}");
            }

            _onSelectionComplete?.Invoke(_selectedPowerUp, _selectedLegendary);
            gameObject.SetActive(false);
        }

        /// <summary>
        /// Called when "Passer" button is clicked.
        /// Invokes the callback with (None, None) to skip power-up selection.
        /// </summary>
        private void OnSkipClicked()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[PowerUpSelectionUI] Skipped power-up selection");
            }

            _onSelectionComplete?.Invoke(PowerUpType.None, LegendaryIngredientType.None);
            gameObject.SetActive(false);
        }

        #endregion

        #region Display Refresh

        /// <summary>
        /// Refreshes all slot displays to show current inventory counts, costs, and button states.
        /// </summary>
        private void RefreshAllSlots()
        {
            RefreshPowerUpSlot(PowerUpType.PoussePousse, _poussePousseLabel, _poussePousseButton);
            RefreshPowerUpSlot(PowerUpType.AllumeFeu, _allumeFeuLabel, _allumeFeuButton);
            RefreshPowerUpSlot(PowerUpType.Melangeur, _melangeurLabel, _melangeurButton);
            RefreshPowerUpSlot(PowerUpType.OeilDeMamie, _oeilDeMamieLabel, _oeilDeMamieButton);
            RefreshPowerUpSlot(PowerUpType.PanierDAvance, _panierDAvanceLabel, _panierDAvanceButton);
            RefreshPowerUpSlot(PowerUpType.Pilon, _pilonLabel, _pilonButton);
            RefreshPowerUpSlot(PowerUpType.MainDeMamie, _mainDeMamieLabel, _mainDeMamieButton);
            RefreshPowerUpSlot(PowerUpType.Sablier, _sablierLabel, _sablierButton);
            RefreshPowerUpSlot(PowerUpType.DerniereChance, _derniereChanceLabel, _derniereChanceButton);

            RefreshLegendarySlot(LegendaryIngredientType.Adjovan, _adjovanLabel, _adjovanButton);
            RefreshLegendarySlot(LegendaryIngredientType.Kankankan, _kankankanLabel, _kankankanButton);
            RefreshLegendarySlot(LegendaryIngredientType.SelDuVillage, _selDuVillageLabel, _selDuVillageButton);
        }

        /// <summary>
        /// Refreshes a single power-up slot display.
        /// Locked power-ups (not yet unlocked via progression) are greyed out.
        /// </summary>
        private void RefreshPowerUpSlot(PowerUpType type, Text label, Button button)
        {
            if (label == null || button == null)
                return;

            string displayName = PowerUpTypeHelper.GetDisplayName(type);

            // Check if power-up is unlocked via milestone progression
            var progression = PowerUpRewardManager.Instance != null
                ? PowerUpRewardManager.Instance.Progression : null;
            bool isUnlocked = PlayerProgressionTracker.IsPowerUpUnlocked(type, progression);

            if (!isUnlocked)
            {
                int unlockLevel = progression != null ? progression.GetUnlockLevel(type) : -1;
                label.text = unlockLevel > 0
                    ? $"{displayName}\nNiveau {unlockLevel}\npour debloquer"
                    : $"{displayName}\nVerrouille";
                button.interactable = false;
                label.color = new Color(0.5f, 0.5f, 0.5f);
                return;
            }

            label.color = Color.white;
            int ownedCount = InventoryManager.GetPowerUpCount(type);
            int cost = PowerUpTypeHelper.GetCost(type);
            bool isSelected = (_selectedPowerUp == type);

            // Update label
            if (ownedCount > 0)
            {
                label.text = $"{displayName}\nOwned: {ownedCount}\n{(isSelected ? "EQUIPE" : "Equiper")}";
            }
            else
            {
                bool canAfford = CaurisManager.CanAfford(cost);
                label.text = $"{displayName}\nCost: {cost}\n{(canAfford ? "Acheter" : "Trop cher")}";
                button.interactable = canAfford;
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
            bool isSelected = (_selectedLegendary == type);

            // Update label
            if (ownedCount > 0)
            {
                label.text = $"{displayName}\nOwned: {ownedCount}\n{(isSelected ? "EQUIPE" : "Equiper")}";
            }
            else
            {
                label.text = $"{displayName}\nNone owned";
                button.interactable = false; // Purchase not yet supported
            }
        }

        #endregion
    }
}
