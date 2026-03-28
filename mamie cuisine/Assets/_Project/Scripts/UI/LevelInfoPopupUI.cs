using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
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

        [Header("Animation")]
        [SerializeField] private CanvasGroup _popupCanvasGroup;
        [SerializeField] private RectTransform _popupPanelRT;
        [SerializeField] private Image _backdropImage;

        [Header("Animation Durations")]
        [SerializeField] private float _backdropFadeDuration = 0.2f;
        [SerializeField] private float _panelScaleDuration = 0.28f;
        [SerializeField] private float _canvasGroupFadeDuration = 0.2f;
        [SerializeField] private float _starScaleDuration = 0.22f;
        [SerializeField] private float _starStaggerDelay = 0.07f;
        [SerializeField] private float _hideDuration = 0.15f;
        [SerializeField] private float _showScaleFrom = 0.85f;
        [SerializeField] private float _hideScaleTo = 0.9f;
        [SerializeField] private float _backdropTargetAlpha = 0.6f;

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
        private int _bestStars;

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
            DOTween.Kill("level_info_popup");

            if (_playButton != null)
                _playButton.onClick.RemoveListener(OnPlayButtonClicked);

            if (_closeButton != null)
                _closeButton.onClick.RemoveListener(OnCloseButtonClicked);
        }

        #endregion

        #region Public API

        /// <summary>
        /// Shows the enriched popup for a given level, pulling all data from SO_LevelConfig.
        /// Animates in with DOTween: backdrop fade, panel scale with OutBack, CanvasGroup fade,
        /// and per-star staggered OutElastic scale.
        /// </summary>
        public void Show(int levelNumber, string dishName, string cityName, int bestStars, int bestScore)
        {
            _currentLevelNumber = levelNumber;
            _bestStars = bestStars;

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

            // -- Stars (colors only, scale set by animation) --
            UpdateStarDisplay(bestStars);

            // -- Play button affordability --
            UpdatePlayButtonState(config);

            // -- Animated Show --
            AnimateShow();

            if (_enableDebugLogs)
                Debug.Log($"[LevelInfoPopupUI] Showing level {levelNumber}: {dishName} ({cityName})");
        }

        public void Hide()
        {
            // If no panel RT, fall back immediately
            if (_popupPanelRT == null)
            {
                if (_popupPanel != null)
                    _popupPanel.SetActive(false);
                return;
            }

            AnimateHide();
        }

        #endregion

        #region Animation

        private void AnimateShow()
        {
            DOTween.Kill("level_info_popup");

            if (_popupPanel != null)
                _popupPanel.SetActive(true);

            Sequence seq = DOTween.Sequence().SetId("level_info_popup");

            // Backdrop fade in
            if (_backdropImage != null)
            {
                Color c = _backdropImage.color;
                c.a = 0f;
                _backdropImage.color = c;
                seq.Join(_backdropImage.DOFade(_backdropTargetAlpha, _backdropFadeDuration));
            }

            // Panel scale from compressed to full with OutBack overshoot
            if (_popupPanelRT != null)
            {
                _popupPanelRT.localScale = Vector3.one * _showScaleFrom;
                seq.Join(_popupPanelRT.DOScale(1f, _panelScaleDuration)
                    .SetEase(Ease.OutBack, 1.4f));
            }

            // CanvasGroup fade in
            if (_popupCanvasGroup != null)
            {
                _popupCanvasGroup.alpha = 0f;
                seq.Join(_popupCanvasGroup.DOFade(1f, _canvasGroupFadeDuration));
            }

            // Stars stagger in with OutElastic
            if (_starImages != null)
            {
                for (int i = 0; i < _starImages.Length; i++)
                {
                    if (_starImages[i] == null) continue;

                    RectTransform starRT = _starImages[i].rectTransform;
                    starRT.localScale = Vector3.zero;
                    float delay = i * _starStaggerDelay;
                    seq.Insert(delay, starRT.DOScale(1f, _starScaleDuration)
                        .SetEase(Ease.OutElastic));
                }
            }
        }

        private void AnimateHide()
        {
            DOTween.Kill("level_info_popup");

            Sequence seq = DOTween.Sequence().SetId("level_info_popup");

            // Panel scale down with InBack
            if (_popupPanelRT != null)
            {
                seq.Join(_popupPanelRT.DOScale(_hideScaleTo, _hideDuration)
                    .SetEase(Ease.InBack));
            }

            // CanvasGroup fade out
            if (_popupCanvasGroup != null)
            {
                seq.Join(_popupCanvasGroup.DOFade(0f, _hideDuration));
            }

            // Backdrop fade out
            if (_backdropImage != null)
            {
                seq.Join(_backdropImage.DOFade(0f, _hideDuration));
            }

            seq.OnComplete(() =>
            {
                if (_popupPanel != null)
                    _popupPanel.SetActive(false);
            });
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
