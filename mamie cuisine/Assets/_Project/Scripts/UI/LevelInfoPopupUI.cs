using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Gameplay;

namespace MamieCuisine.UI
{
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
        [SerializeField] private TextMeshProUGUI _levelBadgeText;
        [SerializeField] private TextMeshProUGUI _bestScoreText;
        [SerializeField] private TextMeshProUGUI _mamieCommentText;
        [SerializeField] private Image _mamieAvatar;

        [Header("Ingredients (3)")]
        [SerializeField] private Image[] _ingredientIcons = new Image[3];
        [SerializeField] private TextMeshProUGUI[] _ingredientLabels = new TextMeshProUGUI[3];

        [Header("Dish Image")]
        [SerializeField] private Image _dishImage;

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

        [Header("Theme")]
        [SerializeField] private MapSpriteConfig _spriteConfig;
        [SerializeField] private Image _popupBackground;
        [SerializeField] private Image _playButtonImage;
        [SerializeField] private Image _closeButtonImage;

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

            ApplyThemeSprites();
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

            // -- Level badge --
            if (_levelBadgeText != null)
                _levelBadgeText.text = $"Niveau {levelNumber}";

            // -- Best score --
            if (_bestScoreText != null)
            {
                if (bestScore > 0)
                {
                    _bestScoreText.gameObject.SetActive(true);
                    _bestScoreText.text = $"Record : {bestScore:N0}";
                }
                else
                {
                    _bestScoreText.gameObject.SetActive(false);
                }
            }

            // -- Mamie comment --
            if (_mamieCommentText != null)
            {
                string comment = GetMamieComment(config);
                if (!string.IsNullOrEmpty(comment))
                {
                    _mamieCommentText.gameObject.SetActive(true);
                    _mamieCommentText.text = $"\"{comment}\"";
                }
                else
                {
                    _mamieCommentText.gameObject.SetActive(false);
                }
                if (_mamieAvatar != null)
                    _mamieAvatar.gameObject.SetActive(!string.IsNullOrEmpty(comment));
            }

            // -- Ingredients --
            PopulateIngredients(config);

            // -- Dish image --
            PopulateDishImage(config);

            // -- Stars (colors only, scale set by animation) --
            UpdateStarDisplay(bestStars);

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

        #region Theme

        private void ApplyThemeSprites()
        {
            if (_spriteConfig == null) return;

            if (_popupBackground != null && _spriteConfig.popupBg != null)
                _popupBackground.sprite = _spriteConfig.popupBg;

            if (_playButtonImage != null && _spriteConfig.btnPlay != null)
                _playButtonImage.sprite = _spriteConfig.btnPlay;

            if (_closeButtonImage != null && _spriteConfig.btnClose != null)
                _closeButtonImage.sprite = _spriteConfig.btnClose;

            if (_backdropImage != null && _spriteConfig.backdrop != null)
                _backdropImage.sprite = _spriteConfig.backdrop;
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

        private void PopulateDishImage(SO_LevelConfig config)
        {
            if (_dishImage == null) return;
            if (config != null && config.dish != null && config.dish.dishSprite != null)
            {
                _dishImage.sprite = config.dish.dishSprite;
                _dishImage.color = Color.white;
            }
        }

        private void UpdateStarDisplay(int starCount)
        {
            if (_starImages == null) return;

            bool hasSprites = _spriteConfig != null
                && _spriteConfig.starFilled != null
                && _spriteConfig.starEmpty != null;

            for (int i = 0; i < _starImages.Length; i++)
            {
                if (_starImages[i] != null)
                {
                    _starImages[i].gameObject.SetActive(true);
                    bool earned = i < starCount;

                    if (hasSprites)
                    {
                        _starImages[i].sprite = earned ? _spriteConfig.starFilled : _spriteConfig.starEmpty;
                        _starImages[i].color = Color.white;
                    }
                    else
                    {
                        _starImages[i].color = earned ? _starActiveColor : _starInactiveColor;
                    }
                }
            }
        }

        private string GetMamieComment(SO_LevelConfig config)
        {
            if (config == null || config.dish == null) return null;
            string dish = config.dish.dishName;
            if (string.IsNullOrEmpty(dish)) return null;

            // Short encouraging comments from Mamie about the dish
            return dish.ToLower() switch
            {
                "alloco" => "Faut bien dorer les plantains, mon enfant !",
                "attieke poisson" or "attieke" => "L'attieke de Mamie, personne ne refuse !",
                "garba" => "Le garba du bord de route, c'est ca la vraie Cote d'Ivoire !",
                "kedjenou" => "On fait le kedjenou avec amour, doucement doucement...",
                "riz gras" => "Le riz gras de Mamie, meme les voisins viennent manger !",
                "sauce graine" => "La sauce graine, c'est le gout de chez nous !",
                "foutou banane" => "Foutou banane bien tape, c'est la base !",
                "placali" => "Le placali, faut tourner tourner sans s'arreter !",
                "sauce arachide" => "Ma sauce arachide fait danser tout le quartier !",
                "poisson braise" => "Le poisson braise d'Abidjan, y'a pas deux !",
                _ => "Mamie va t'apprendre les secrets de ce plat !"
            };
        }

        private void OnPlayButtonClicked()
        {
            Debug.Log($"[LevelInfoPopupUI] Commencer clicked for level {_currentLevelNumber}");

            LevelManager.SelectedLevelNumber = _currentLevelNumber;
            Hide();

            // Multi-scene mode: use MapSceneController to load Gameplay scene
            var mapController = FindFirstObjectByType<MapSceneController>();
            if (mapController != null)
            {
                mapController.NavigateToGameplay();
                return;
            }

            // Legacy single-scene fallback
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
