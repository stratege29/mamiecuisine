using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Gameplay;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Displays the Market basket with ingredient progress bars.
    /// Shows X/8 for each ingredient being collected.
    /// Dynamically creates ingredient display rows as ingredients are collected.
    /// </summary>
    public class BasketUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform _ingredientContainer;
        [SerializeField] private GameObject _ingredientRowPrefab; // Prefab with Text + Slider

        [Header("Settings")]
        [SerializeField] private Color _normalColor = Color.white;
        [SerializeField] private Color _cappedColor = Color.gray;

        private BasketManager _basketManager;
        private Dictionary<string, IngredientRow> _ingredientRows;

        private class IngredientRow
        {
            public GameObject GameObject;
            public TextMeshProUGUI NameText;
            public TextMeshProUGUI CountText;
            public Slider ProgressSlider;
            public Image FillImage;
        }

        private void Awake()
        {
            _ingredientRows = new Dictionary<string, IngredientRow>();
        }

        /// <summary>
        /// Initializes the basket UI with a BasketManager reference.
        /// </summary>
        public void Initialize(BasketManager basketManager)
        {
            Debug.Log("[BasketUI] Initialize called");

            if (basketManager == null)
            {
                Debug.LogError("[BasketUI] Initialize called with null basketManager!");
                return;
            }

            if (_ingredientContainer == null)
            {
                Debug.LogError("[BasketUI] _ingredientContainer is null! Cannot create ingredient rows.");
                return;
            }

            if (_ingredientRowPrefab == null)
            {
                Debug.LogError("[BasketUI] _ingredientRowPrefab is null! Cannot create ingredient rows.");
                return;
            }

            _basketManager = basketManager;

            // Subscribe to basket events
            _basketManager.OnIngredientCollected += OnIngredientCollected;
            _basketManager.OnIngredientCapped += OnIngredientCapped;

            // Clear any existing rows
            ClearAllRows();

            Debug.Log("[BasketUI] Initialize complete - ready to display ingredients");
        }

        /// <summary>
        /// Called when an ingredient is collected.
        /// Creates a row if it doesn't exist, then updates the display.
        /// </summary>
        private void OnIngredientCollected(string ingredientName, int newCount, bool isCapped)
        {
            Debug.Log($"[BasketUI] OnIngredientCollected: {ingredientName} = {newCount}/8 (capped: {isCapped})");

            // Create row if it doesn't exist
            if (!_ingredientRows.ContainsKey(ingredientName))
            {
                Debug.Log($"[BasketUI] Creating new row for {ingredientName}");
                CreateIngredientRow(ingredientName);
            }

            // Update the row
            UpdateIngredientRow(ingredientName, newCount, isCapped);
        }

        /// <summary>
        /// Called when an ingredient reaches its cap (8/8).
        /// </summary>
        private void OnIngredientCapped(string ingredientName)
        {
            if (_ingredientRows.TryGetValue(ingredientName, out IngredientRow row))
            {
                // Change color to indicate capped
                if (row.FillImage != null)
                    row.FillImage.color = _cappedColor;
            }
        }

        /// <summary>
        /// Creates a new ingredient display row.
        /// </summary>
        private void CreateIngredientRow(string ingredientName)
        {
            if (_ingredientRowPrefab == null || _ingredientContainer == null)
            {
                Debug.LogWarning("[BasketUI] Missing prefab or container reference");
                return;
            }

            GameObject rowObj = Instantiate(_ingredientRowPrefab, _ingredientContainer);
            rowObj.name = $"Ingredient_{ingredientName}";

            var row = new IngredientRow
            {
                GameObject = rowObj,
                NameText = rowObj.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>(),
                CountText = rowObj.transform.Find("CountText")?.GetComponent<TextMeshProUGUI>(),
                ProgressSlider = rowObj.GetComponentInChildren<Slider>(),
                FillImage = rowObj.GetComponentInChildren<Slider>()?.fillRect?.GetComponent<Image>()
            };

            // Set ingredient name
            if (row.NameText != null)
                row.NameText.text = GetDisplayName(ingredientName);

            // Configure slider
            if (row.ProgressSlider != null)
            {
                row.ProgressSlider.minValue = 0;
                row.ProgressSlider.maxValue = 8; // Individual cap
                row.ProgressSlider.value = 0;
            }

            // Set initial color
            if (row.FillImage != null)
                row.FillImage.color = _normalColor;

            _ingredientRows[ingredientName] = row;
        }

        /// <summary>
        /// Updates an ingredient row with the new count.
        /// </summary>
        private void UpdateIngredientRow(string ingredientName, int count, bool isCapped)
        {
            if (!_ingredientRows.TryGetValue(ingredientName, out IngredientRow row))
                return;

            // Update count text
            if (row.CountText != null)
                row.CountText.text = $"{count}/8";

            // Update slider
            if (row.ProgressSlider != null)
                row.ProgressSlider.value = count;

            // Update color if capped
            if (isCapped && row.FillImage != null)
                row.FillImage.color = _cappedColor;
        }

        /// <summary>
        /// Clears all ingredient rows.
        /// </summary>
        private void ClearAllRows()
        {
            foreach (var row in _ingredientRows.Values)
            {
                if (row.GameObject != null)
                    Destroy(row.GameObject);
            }

            _ingredientRows.Clear();
        }

        /// <summary>
        /// Converts internal ingredient name to display-friendly name.
        /// </summary>
        private string GetDisplayName(string ingredientName)
        {
            // For prototype, just return the name as-is
            // In final version, this would look up localized names
            return ingredientName;
        }

        /// <summary>
        /// Manually refreshes the entire basket display.
        /// Useful for initial setup or after loading.
        /// </summary>
        public void RefreshDisplay()
        {
            if (_basketManager == null) return;

            ClearAllRows();

            var allCounts = _basketManager.GetAllCounts();
            foreach (var kvp in allCounts)
            {
                CreateIngredientRow(kvp.Key);
                bool isCapped = _basketManager.IsIngredientCapped(kvp.Key);
                UpdateIngredientRow(kvp.Key, kvp.Value, isCapped);
            }
        }

        private void OnDestroy()
        {
            if (_basketManager != null)
            {
                _basketManager.OnIngredientCollected -= OnIngredientCollected;
                _basketManager.OnIngredientCapped -= OnIngredientCapped;
            }
        }
    }
}
