using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Gameplay;
using MamieCuisine.Data;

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
        [SerializeField] private SO_TileSpriteConfig _tileSpriteConfig;

        [Header("Settings")]
        [SerializeField] private Color _normalColor = Color.white;
        [SerializeField] private Color _cappedColor = Color.gray;

        [Header("Full Indicator")]
        [SerializeField] [Tooltip("GameObject shown when ingredient reaches 8/8")]
        private GameObject _pleinIndicator;

        [SerializeField] [Tooltip("Duration for fill animation")]
        private float _fillAnimDuration = 0.3f;

        private BasketManager _basketManager;
        private Dictionary<string, IngredientRow> _ingredientRows;

        private class IngredientRow
        {
            public GameObject GameObject;
            public Image IconImage;
            public TextMeshProUGUI NameText;
            public TextMeshProUGUI CountText;
            public Slider ProgressSlider;
            public Image FillImage;
        }

        private void Awake()
        {
            _ingredientRows = new Dictionary<string, IngredientRow>();

            // Hide plein indicator initially
            if (_pleinIndicator != null)
                _pleinIndicator.SetActive(false);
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

                // Show plein indicator with bounce animation
                if (_pleinIndicator != null)
                {
                    _pleinIndicator.SetActive(true);
                    StartCoroutine(AnimatePleinBounce());
                }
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
            rowObj.SetActive(true);

            var row = new IngredientRow
            {
                GameObject = rowObj,
                IconImage = rowObj.transform.Find("IngredientIcon")?.GetComponent<Image>(),
                NameText = rowObj.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>(),
                CountText = rowObj.transform.Find("CountText")?.GetComponent<TextMeshProUGUI>(),
                ProgressSlider = rowObj.GetComponentInChildren<Slider>(true),
                FillImage = rowObj.GetComponentInChildren<Slider>(true)?.fillRect?.GetComponent<Image>()
            };

            // Create icon programmatically if not found in prefab
            if (row.IconImage == null)
            {
                var iconGO = new GameObject("IngredientIcon");
                iconGO.transform.SetParent(rowObj.transform, false);
                iconGO.transform.SetAsFirstSibling();

                var iconRect = iconGO.AddComponent<RectTransform>();
                iconRect.anchorMin = new Vector2(0, 0);
                iconRect.anchorMax = new Vector2(0, 1);
                iconRect.pivot = new Vector2(0, 0.5f);
                iconRect.anchoredPosition = new Vector2(5, 0);
                iconRect.sizeDelta = new Vector2(40, 0);

                row.IconImage = iconGO.AddComponent<Image>();
                row.IconImage.preserveAspect = true;
                row.IconImage.raycastTarget = false;
            }

            // Set ingredient icon sprite or fallback color
            TileType tileType = TileTypeHelper.FromName(ingredientName);
            string spriteKey = TileTypeHelper.GetRawSpriteKey(tileType);
            Sprite sprite = spriteKey != null && _tileSpriteConfig != null
                ? _tileSpriteConfig.GetSprite(spriteKey) : null;

            if (sprite != null)
            {
                row.IconImage.sprite = sprite;
                row.IconImage.color = Color.white;
            }
            else
            {
                // Fallback: colored square matching the tile color
                row.IconImage.sprite = null;
                row.IconImage.color = TileTypeHelper.GetColorForType(tileType);
            }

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

            // Update slider with animation
            if (row.ProgressSlider != null)
            {
                float previousValue = row.ProgressSlider.value;
                StartCoroutine(AnimateFill(row.ProgressSlider, previousValue, count));
            }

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

        /// <summary>
        /// Returns the RectTransform of an ingredient row's icon.
        /// Used by IngredientFlyAnimator to determine fly-to target.
        /// Returns null if the row doesn't exist yet.
        /// </summary>
        public RectTransform GetIngredientIconTransform(string ingredientName)
        {
            if (!_ingredientRows.TryGetValue(ingredientName, out IngredientRow row))
                return null;
            return row.IconImage?.rectTransform;
        }

        /// <summary>
        /// Returns the RectTransform of the ingredient container (fallback target).
        /// </summary>
        public RectTransform GetContainerTransform()
        {
            return _ingredientContainer as RectTransform;
        }

        private void OnDestroy()
        {
            if (_basketManager != null)
            {
                _basketManager.OnIngredientCollected -= OnIngredientCollected;
                _basketManager.OnIngredientCapped -= OnIngredientCapped;
            }
        }

        /// <summary>
        /// Animates the fill of a slider from one value to another.
        /// </summary>
        private IEnumerator AnimateFill(Slider slider, float from, float to)
        {
            if (slider == null) yield break;

            float elapsed = 0f;

            while (elapsed < _fillAnimDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / _fillAnimDuration;
                slider.value = Mathf.Lerp(from, to, t);
                yield return null;
            }

            slider.value = to;
        }

        /// <summary>
        /// Animates the plein indicator with a bounce effect.
        /// Scales from 1.3 to 1.0 over 0.5s then keeps it visible.
        /// </summary>
        private IEnumerator AnimatePleinBounce()
        {
            if (_pleinIndicator == null) yield break;

            float duration = 0.5f;
            float elapsed = 0f;
            Vector3 startScale = Vector3.one * 1.3f;
            Vector3 endScale = Vector3.one;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                _pleinIndicator.transform.localScale = Vector3.Lerp(startScale, endScale, t);
                yield return null;
            }

            _pleinIndicator.transform.localScale = endScale;
        }
    }
}
