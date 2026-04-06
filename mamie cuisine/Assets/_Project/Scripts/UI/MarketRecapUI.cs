using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Gameplay;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Displays the Market recap screen showing collected ingredients.
    /// Shows which ingredients were collected and warns about missing/low quantities.
    /// </summary>
    public class MarketRecapUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private TextMeshProUGUI _reasonText;
        [SerializeField] private Transform _ingredientListContainer;
        [SerializeField] private GameObject _ingredientItemPrefab;
        [SerializeField] private Button _continueButton;

        [Header("Settings")]
        [SerializeField] private Color _goodColor = Color.green;
        [SerializeField] private Color _warningColor = Color.yellow;
        [SerializeField] private Color _missingColor = Color.red;
        [SerializeField] private int _warningThreshold = 3; // Show warning if < 3

        private BasketManager _basketManager;
        private MarketEndReason _endReason;

        private void Awake()
        {
            // Note: Do NOT call gameObject.SetActive(false) here.
            // The scene sets this panel inactive. If Awake deactivates it,
            // ShowRecapScreen's SetActive(true) triggers Awake which immediately
            // deactivates it again, causing SendMessage("ShowRecap") to fail
            // on the now-inactive object.

            // Setup continue button
            if (_continueButton != null)
            {
                _continueButton.onClick.AddListener(OnContinueClicked);
            }
        }

        /// <summary>
        /// Shows the recap screen with basket contents.
        /// </summary>
        public void ShowRecap(MarketRecapData recapData)
        {
            Debug.Log($"[MarketRecapUI] ShowRecap called. reason={recapData.EndReason}, basket={recapData.BasketManager?.GetTotalCount()}");
            _basketManager = recapData.BasketManager;
            _endReason = recapData.EndReason;

            gameObject.SetActive(true);

            // Force this screen to render on top of the market grid
            var canvas = GetComponent<Canvas>();
            if (canvas == null)
            {
                canvas = gameObject.AddComponent<Canvas>();
                canvas.overrideSorting = true;
                canvas.sortingOrder = 100;
                // Need a GraphicRaycaster for button clicks to work
                if (GetComponent<UnityEngine.UI.GraphicRaycaster>() == null)
                    gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            }
            else
            {
                canvas.overrideSorting = true;
                canvas.sortingOrder = 100;
            }

            Debug.Log($"[MarketRecapUI] activeInHierarchy={gameObject.activeInHierarchy}, continueButton={_continueButton != null}, sortingOrder={canvas.sortingOrder}");

            UpdateDisplay();
        }

        /// <summary>
        /// Updates the recap display.
        /// </summary>
        private void UpdateDisplay()
        {
            // Update title
            if (_titleText != null)
            {
                _titleText.text = "Marché Terminé";
            }

            // Update reason
            if (_reasonText != null)
            {
                _reasonText.text = GetReasonText(_endReason);
            }

            // Clear existing items
            ClearIngredientList();

            // Display collected ingredients
            DisplayIngredients();
        }

        /// <summary>
        /// Returns the display text for the end reason.
        /// </summary>
        private string GetReasonText(MarketEndReason reason)
        {
            return reason switch
            {
                MarketEndReason.BudgetDepleted => "Budget épuisé!",
                MarketEndReason.BasketFull => "Panier plein! (24/24)",
                MarketEndReason.Manual => "Marché terminé",
                _ => "Marché terminé"
            };
        }

        /// <summary>
        /// Displays all collected ingredients.
        /// </summary>
        private void DisplayIngredients()
        {
            if (_basketManager == null) return;

            var allCounts = _basketManager.GetAllCounts();

            // Get all ingredient types that could be collected (from TileType enum)
            var allIngredients = GetAllIngredientTypes();

            foreach (var ingredientName in allIngredients)
            {
                int count = allCounts.ContainsKey(ingredientName) ? allCounts[ingredientName] : 0;
                CreateIngredientItem(ingredientName, count);
            }

            // Show summary
            int total = _basketManager.GetTotalCount();
            CreateSummaryItem(total);
        }

        /// <summary>
        /// Creates a single ingredient display item.
        /// </summary>
        private void CreateIngredientItem(string ingredientName, int count)
        {
            if (_ingredientItemPrefab == null || _ingredientListContainer == null)
                return;

            GameObject itemObj = Instantiate(_ingredientItemPrefab, _ingredientListContainer);

            // Find text components
            var nameText = itemObj.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
            var countText = itemObj.transform.Find("CountText")?.GetComponent<TextMeshProUGUI>();
            var statusText = itemObj.transform.Find("StatusText")?.GetComponent<TextMeshProUGUI>();

            // Set name
            if (nameText != null)
                nameText.text = GetDisplayName(ingredientName);

            // Set count
            if (countText != null)
            {
                countText.text = $"{count}/8";

                // Color based on quantity
                if (count == 0)
                    countText.color = _missingColor;
                else if (count < _warningThreshold)
                    countText.color = _warningColor;
                else
                    countText.color = _goodColor;
            }

            // Set status message
            if (statusText != null)
            {
                if (count == 0)
                    statusText.text = "Manquant!";
                else if (count < _warningThreshold)
                    statusText.text = "Faible";
                else if (count >= 8)
                    statusText.text = "Complet";
                else
                    statusText.text = "OK";
            }
        }

        /// <summary>
        /// Creates the summary item showing total collected.
        /// </summary>
        private void CreateSummaryItem(int total)
        {
            if (_ingredientItemPrefab == null || _ingredientListContainer == null)
                return;

            GameObject itemObj = Instantiate(_ingredientItemPrefab, _ingredientListContainer);

            var nameText = itemObj.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
            var countText = itemObj.transform.Find("CountText")?.GetComponent<TextMeshProUGUI>();

            if (nameText != null)
            {
                nameText.text = "TOTAL";
                nameText.fontStyle = FontStyles.Bold;
            }

            if (countText != null)
            {
                countText.text = $"{total}/24";
                countText.fontStyle = FontStyles.Bold;
                countText.color = total >= 24 ? _goodColor : _warningColor;
            }
        }

        /// <summary>
        /// Clears all ingredient items from the list.
        /// </summary>
        private void ClearIngredientList()
        {
            if (_ingredientListContainer == null) return;

            foreach (Transform child in _ingredientListContainer)
            {
                Destroy(child.gameObject);
            }
        }

        /// <summary>
        /// Returns all possible ingredient type names.
        /// </summary>
        private List<string> GetAllIngredientTypes()
        {
            // For prototype, return the 7 ingredient types
            return new List<string>
            {
                "Tomate",
                "Oignon",
                "Ail",
                "Poisson",
                "Viande",
                "BananePlantain",
                "Attieke"
            };
        }

        /// <summary>
        /// Converts internal name to display name.
        /// </summary>
        private string GetDisplayName(string ingredientName)
        {
            // For prototype, return as-is
            // In final version, use localization
            return ingredientName;
        }

        /// <summary>
        /// Called when continue button is clicked.
        /// </summary>
        private void OnContinueClicked()
        {
            Debug.Log("[MarketRecapUI] Continue clicked - transitioning to Kitchen phase");

            // Find the market manager BEFORE deactivating this screen
            var marketManager = FindFirstObjectByType<MarketGameManager>();
            if (marketManager != null)
            {
                Debug.Log("[MarketRecapUI] Found MarketGameManager, invoking OnRecapContinueClicked...");
                gameObject.SetActive(false);
                marketManager.OnRecapContinueClicked?.Invoke();
            }
            else
            {
                Debug.LogError("[MarketRecapUI] MarketGameManager NOT FOUND! Cannot transition to kitchen.");
                gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Hides the recap screen.
        /// </summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
