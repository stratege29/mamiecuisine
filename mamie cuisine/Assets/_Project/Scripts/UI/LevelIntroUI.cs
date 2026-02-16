using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Data;
using MamieCuisine.Gameplay;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Level introduction screen displayed before starting a level.
    /// Shows:
    ///   - Dish name and city name
    ///   - 3 ingredient icons with labels (colored squares)
    ///   - Market budget display
    ///   - "Commencer" button to start the level
    ///
    /// Configured by LevelFlowManager via SendMessage:
    ///   - Configure(SO_LevelConfig) sets display data
    ///   - SetOnContinue(Action) sets the callback for "Commencer" button
    /// </summary>
    public class LevelIntroUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Text Labels")]
        [SerializeField] private TextMeshProUGUI _dishNameText;
        [SerializeField] private TextMeshProUGUI _cityNameText;
        [SerializeField] private TextMeshProUGUI _budgetText;

        [Header("Sprite Config")]
        [SerializeField] private SO_TileSpriteConfig _tileSpriteConfig;

        [Header("Ingredient Display (3 ingredients)")]
        [SerializeField] private Image[] _ingredientIcons = new Image[3];
        [SerializeField] private TextMeshProUGUI[] _ingredientLabels = new TextMeshProUGUI[3];

        [Header("Button")]
        [SerializeField] private Button _commencerButton;

        #endregion

        #region Private State

        private System.Action _onContinueCallback;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_commencerButton != null)
            {
                _commencerButton.onClick.AddListener(OnCommencerClicked);
            }
        }

        private void OnDestroy()
        {
            if (_commencerButton != null)
            {
                _commencerButton.onClick.RemoveListener(OnCommencerClicked);
            }
        }

        #endregion

        #region Public API (called via SendMessage from LevelFlowManager)

        /// <summary>
        /// Configures the intro screen from a level config ScriptableObject.
        /// Called via SendMessage from LevelFlowManager.
        /// </summary>
        public void Configure(SO_LevelConfig config)
        {
            if (config == null || config.dish == null)
            {
                Debug.LogError("[LevelIntroUI] Configure called with null config or dish");
                return;
            }

            // Set dish name
            if (_dishNameText != null)
                _dishNameText.text = config.dish.dishName;

            // Set city name
            if (_cityNameText != null)
                _cityNameText.text = config.dish.cityName;

            // Set budget text
            if (_budgetText != null)
                _budgetText.text = $"{Mathf.RoundToInt(config.marketBudget)} Cauris";

            // Set ingredient icons (sprites) and labels from dish data
            var ingredients = config.dish.requiredIngredients;
            if (ingredients != null)
            {
                for (int i = 0; i < Mathf.Min(3, ingredients.Count); i++)
                {
                    if (i >= _ingredientIcons.Length || i >= _ingredientLabels.Length)
                        continue;

                    TileType type = TileTypeHelper.FromName(ingredients[i]);

                    if (_ingredientIcons[i] != null)
                    {
                        bool spriteAssigned = false;
                        if (_tileSpriteConfig != null)
                        {
                            string key = TileTypeHelper.GetSpriteKey(type, false);
                            Sprite sprite = key != null ? _tileSpriteConfig.GetSprite(key) : null;
                            if (sprite != null)
                            {
                                _ingredientIcons[i].sprite = sprite;
                                _ingredientIcons[i].color = Color.white;
                                spriteAssigned = true;
                            }
                        }
                        if (!spriteAssigned)
                            _ingredientIcons[i].color = TileTypeHelper.GetColorForType(type);
                    }

                    if (_ingredientLabels[i] != null)
                        _ingredientLabels[i].text = TileTypeHelper.ToDisplayName(type);
                }
            }

            Debug.Log($"[LevelIntroUI] Configured: {config.dish.dishName} from {config.dish.cityName}");
        }

        /// <summary>
        /// Sets the callback invoked when the "Commencer" button is clicked.
        /// Called via SendMessage from LevelFlowManager.
        /// </summary>
        public void SetOnContinue(System.Action callback)
        {
            _onContinueCallback = callback;
        }

        #endregion

        #region Event Handlers

        private void OnCommencerClicked()
        {
            Debug.Log("[LevelIntroUI] Commencer button clicked");

            if (_onContinueCallback != null)
            {
                _onContinueCallback.Invoke();
            }
            else
            {
                Debug.LogWarning("[LevelIntroUI] No continue callback set");
            }
        }

        #endregion
    }
}
