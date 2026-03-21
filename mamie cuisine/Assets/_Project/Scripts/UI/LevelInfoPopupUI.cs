using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Gameplay;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Enriched popup shown when tapping a level node on the map.
    /// Replaces both the old LevelInfoPopupUI and LevelIntroUI into a single screen.
    ///
    /// Layout (matching mockup):
    ///   - Dish name banner (top)
    ///   - City name
    ///   - "INGREDIENTS PRINCIPAUX" with 3 ingredient icons + labels
    ///   - Dish image (center)
    ///   - Mamie portrait + speech bubble (bottom-left)
    ///   - Budget marche (bottom-right)
    ///   - 3 stars
    ///   - "Commencer" button
    ///   - Close button (top-right)
    /// </summary>
    public class LevelInfoPopupUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Popup Root")]
        [SerializeField] private GameObject _popupPanel;

        [Header("Level & Dish Info")]
        [SerializeField] private TextMeshProUGUI _dishNameText;
        [SerializeField] private TextMeshProUGUI _cityNameText;

        [Header("Ingredients (3)")]
        [SerializeField] private Image[] _ingredientIcons = new Image[3];
        [SerializeField] private TextMeshProUGUI[] _ingredientLabels = new TextMeshProUGUI[3];

        [Header("Dish Image")]
        [SerializeField] private Image _dishImage;

        [Header("Mamie")]
        [SerializeField] private Image _mamiePortrait;
        [SerializeField] private TextMeshProUGUI _mamieSpeechText;

        [Header("Budget")]
        [SerializeField] private TextMeshProUGUI _budgetText;

        [Header("Stars")]
        [SerializeField] private Image[] _starImages = new Image[3];

        [Header("Buttons")]
        [SerializeField] private Button _playButton;
        [SerializeField] private Button _closeButton;

        [Header("Sprite Config")]
        [SerializeField] private SO_TileSpriteConfig _tileSpriteConfig;

        [Header("Visual Settings")]
        [SerializeField] private Color _starActiveColor = new Color(1f, 0.84f, 0f, 1f);
        [SerializeField] private Color _starInactiveColor = new Color(0.3f, 0.3f, 0.3f, 1f);

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Private State

        private int _currentLevelNumber;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_playButton != null)
                _playButton.onClick.AddListener(OnPlayButtonClicked);

            if (_closeButton != null)
                _closeButton.onClick.AddListener(OnCloseButtonClicked);

            if (_popupPanel != null)
                _popupPanel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_playButton != null)
                _playButton.onClick.RemoveListener(OnPlayButtonClicked);

            if (_closeButton != null)
                _closeButton.onClick.RemoveListener(OnCloseButtonClicked);
        }

        #endregion

        #region Public API

        /// <summary>
        /// Shows the enriched popup for a given level, pulling all data from SO_LevelConfig.
        /// </summary>
        public void Show(int levelNumber, string dishName, string cityName, int bestStars, int bestScore)
        {
            _currentLevelNumber = levelNumber;

            // Fetch full level config for ingredients, budget, mamie
            SO_LevelConfig config = null;
            if (LevelManager.HasInstance)
                config = LevelManager.Instance.GetLevelConfig(levelNumber);

            // -- Dish name --
            if (_dishNameText != null)
                _dishNameText.text = config != null && config.dish != null
                    ? config.dish.dishName
                    : dishName;

            // -- City name --
            if (_cityNameText != null)
                _cityNameText.text = config != null && config.dish != null
                    ? config.dish.cityName
                    : cityName;

            // -- Ingredients --
            PopulateIngredients(config);

            // -- Mamie portrait & speech --
            PopulateMamie(config);

            // -- Budget --
            if (_budgetText != null)
            {
                int budget = config != null ? Mathf.RoundToInt(config.marketBudget) : 0;
                _budgetText.text = $"{budget} Cauris";
            }

            // -- Stars --
            UpdateStarDisplay(bestStars);

            // -- Play button affordability --
            UpdatePlayButtonState(config);

            // -- Show --
            if (_popupPanel != null)
                _popupPanel.SetActive(true);

            if (_enableDebugLogs)
                Debug.Log($"[LevelInfoPopupUI] Showing level {levelNumber}: {dishName} ({cityName})");
        }

        public void Hide()
        {
            if (_popupPanel != null)
                _popupPanel.SetActive(false);
        }

        #endregion

        #region Private Methods

        private void PopulateIngredients(SO_LevelConfig config)
        {
            if (config == null || config.dish == null) return;

            var ingredients = config.dish.requiredIngredients;
            if (ingredients == null) return;

            for (int i = 0; i < Mathf.Min(3, ingredients.Count); i++)
            {
                if (i >= _ingredientIcons.Length || i >= _ingredientLabels.Length)
                    continue;

                TileType type = TileTypeHelper.FromName(ingredients[i]);

                // Icon sprite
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

                // Label
                if (_ingredientLabels[i] != null)
                    _ingredientLabels[i].text = TileTypeHelper.ToDisplayName(type);
            }
        }

        private void PopulateMamie(SO_LevelConfig config)
        {
            if (config == null || config.mamie == null) return;

            // Portrait
            if (_mamiePortrait != null && config.mamie.portrait != null)
            {
                _mamiePortrait.sprite = config.mamie.portrait;
                _mamiePortrait.color = Color.white;
            }

            // Speech bubble - use first pre-market dialogue or fallback
            if (_mamieSpeechText != null)
            {
                if (config.mamie.preMarketDialogues != null && config.mamie.preMarketDialogues.Count > 0)
                    _mamieSpeechText.text = $"Mamie {config.mamie.mamieName}:\n\"{config.mamie.preMarketDialogues[0]}\"";
                else
                    _mamieSpeechText.text = $"Mamie {config.mamie.mamieName}:\n\"Collecte tout pour le chef-d'oeuvre!\"";
            }
        }

        private void UpdateStarDisplay(int starCount)
        {
            if (_starImages == null) return;

            for (int i = 0; i < _starImages.Length; i++)
            {
                if (_starImages[i] != null)
                {
                    _starImages[i].gameObject.SetActive(true);
                    _starImages[i].color = (i < starCount) ? _starActiveColor : _starInactiveColor;
                }
            }
        }

        private void UpdatePlayButtonState(SO_LevelConfig config)
        {
            if (config == null) return;

            int cost = Mathf.RoundToInt(config.marketBudget);
            bool canAfford = GameSessionService.CanAffordLevel(cost);

            if (_playButton != null)
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                _playButton.interactable = true;
#else
                _playButton.interactable = canAfford;
#endif
            }
        }

        private void OnPlayButtonClicked()
        {
            Debug.Log($"[LevelInfoPopupUI] Commencer clicked for level {_currentLevelNumber}");

            LevelManager.SelectedLevelNumber = _currentLevelNumber;
            Hide();

            if (GameManager.Instance != null)
                GameManager.Instance.ChangeState(GameState.Loading);
            else
                Debug.LogError("[LevelInfoPopupUI] GameManager not found! Cannot start level.");
        }

        private void OnCloseButtonClicked()
        {
            Hide();
        }

        #endregion
    }
}
