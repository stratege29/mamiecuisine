using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using MamieCuisine.Data;
using MamieCuisine.Economy;
using MamieCuisine.Gameplay;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Result of the ingredient purchase popup interaction.
    /// </summary>
    public enum IngredientPopupResult
    {
        Decline = 0,
        Buy = 1,
        WatchAd = 2
    }

    /// <summary>
    /// Premium popup shown during kitchen when a recipe deadlock is detected.
    /// Displays missing ingredients with icons and offers purchase/ad/decline.
    /// All UI elements are prefab-based — no runtime creation.
    /// Styled to match the map LevelInfoPopup aesthetic.
    /// </summary>
    public class IngredientPurchasePopupUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Popup Structure")]
        [SerializeField] private CanvasGroup _popupCanvasGroup;
        [SerializeField] private RectTransform _panelRT;
        [SerializeField] private Image _backdropImage;
        [SerializeField] private Image _panelBackground;

        [Header("Title")]
        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private Image _titleDivider;

        [Header("Ingredient Slots (up to 3)")]
        [SerializeField] private GameObject[] _ingredientSlots = new GameObject[3];
        [SerializeField] private Image[] _ingredientIcons = new Image[3];
        [SerializeField] private Image[] _ingredientBgs = new Image[3];
        [SerializeField] private TextMeshProUGUI[] _ingredientNames = new TextMeshProUGUI[3];
        [SerializeField] private Image[] _ingredientBorders = new Image[3];

        [Header("Description & Balance")]
        [SerializeField] private TextMeshProUGUI _descriptionText;
        [SerializeField] private TextMeshProUGUI _balanceText;
        [SerializeField] private Image _caurisIcon;

        [Header("Buttons")]
        [SerializeField] private Button _watchAdButton;
        [SerializeField] private TextMeshProUGUI _watchAdButtonText;
        [SerializeField] private Image _watchAdButtonImage;
        [SerializeField] private Button _buyButton;
        [SerializeField] private TextMeshProUGUI _buyButtonText;
        [SerializeField] private Image _buyButtonImage;
        [SerializeField] private Button _declineButton;
        [SerializeField] private TextMeshProUGUI _declineButtonText;
        [SerializeField] private Image _declineButtonImage;

        [Header("Theme")]
        [SerializeField] private MapSpriteConfig _spriteConfig;

        [Header("Sprite Config")]
        [SerializeField] private SO_TileSpriteConfig _tileSpriteConfig;

        [Header("Animation Durations")]
        [SerializeField] private float _backdropFadeDuration = 0.2f;
        [SerializeField] private float _panelScaleDuration = 0.3f;
        [SerializeField] private float _cardStaggerDelay = 0.08f;
        [SerializeField] private float _cardScaleDuration = 0.3f;
        [SerializeField] private float _buttonSlideDelay = 0.15f;
        [SerializeField] private float _hideDuration = 0.15f;

        #endregion

        #region Private State

        private Action<int> _onResult;
        private Sequence _showSequence;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_watchAdButton != null)
                _watchAdButton.onClick.AddListener(OnWatchAdClicked);
            if (_buyButton != null)
                _buyButton.onClick.AddListener(OnBuyClicked);
            if (_declineButton != null)
                _declineButton.onClick.AddListener(OnDeclineClicked);

            ApplyThemeSprites();
        }

        private void OnDestroy()
        {
            KillAnimations();

            if (_watchAdButton != null)
                _watchAdButton.onClick.RemoveListener(OnWatchAdClicked);
            if (_buyButton != null)
                _buyButton.onClick.RemoveListener(OnBuyClicked);
            if (_declineButton != null)
                _declineButton.onClick.RemoveListener(OnDeclineClicked);
        }

        #endregion

        #region Public API

        public void Configure(Action<int> onResult)
        {
            _onResult = onResult;
        }

        public void SetPurchaseInfo(object[] args)
        {
            if (args == null || args.Length < 3) return;

            var missingTypes = args[0] as List<TileType>;
            int cost = (int)args[1];
            bool canWatchAd = (bool)args[2];
            bool canAfford = CaurisManager.CanAfford(cost);

            if (_tileSpriteConfig == null)
                _tileSpriteConfig = Resources.Load<SO_TileSpriteConfig>("TileSpriteConfig");

            // ── Title ──
            if (_titleText != null)
                _titleText.text = "Ingredients manquants !";

            // ── Populate ingredient slots ──
            PopulateIngredientSlots(missingTypes);

            // ── Description ──
            if (_descriptionText != null)
            {
                _descriptionText.text =
                    $"Achete {GameConstants.KITCHEN_INGREDIENT_PURCHASE_COUNT} de chaque\npour continuer a cuisiner !";
            }

            // ── Balance ──
            if (_balanceText != null)
            {
                int balance = CaurisManager.Balance;
                _balanceText.text = $"{balance} cauris";
                _balanceText.color = canAfford
                    ? new Color(1f, 0.85f, 0f)
                    : new Color(0.9f, 0.3f, 0.2f);
            }

            // ── Watch Ad button ──
            if (_watchAdButton != null)
            {
                _watchAdButton.gameObject.SetActive(canWatchAd);
                _watchAdButton.interactable = canWatchAd;
            }
            if (_watchAdButtonText != null)
                _watchAdButtonText.text = $"Pub gratuite ({GameConstants.KITCHEN_AD_INGREDIENT_COUNT})";

            // ── Buy button ──
            if (_buyButton != null)
                _buyButton.interactable = canAfford;
            if (_buyButtonText != null)
            {
                _buyButtonText.text = canAfford
                    ? $"Acheter ({cost} cauris)"
                    : $"Pas assez ({cost} cauris)";
                _buyButtonText.color = canAfford ? Color.white : new Color(0.6f, 0.55f, 0.5f);
            }
            if (_buyButtonImage != null)
            {
                _buyButtonImage.color = canAfford
                    ? new Color(0.18f, 0.62f, 0.12f)
                    : new Color(0.30f, 0.25f, 0.18f);
            }

            // ── Decline button ──
            if (_declineButtonText != null)
                _declineButtonText.text = "Continuer sans";

            // ── Entrance animation ──
            AnimateShow();
        }

        public void Hide()
        {
            KillAnimations();

            Sequence seq = DOTween.Sequence().SetId("ingredient_popup");

            if (_panelRT != null)
                seq.Join(_panelRT.DOScale(0.85f, _hideDuration).SetEase(Ease.InBack));

            if (_popupCanvasGroup != null)
                seq.Join(_popupCanvasGroup.DOFade(0f, _hideDuration));

            if (_backdropImage != null)
                seq.Join(_backdropImage.DOFade(0f, _hideDuration));

            seq.SetUpdate(true).OnComplete(() =>
            {
                gameObject.SetActive(false);
                // Reset for next show
                if (_panelRT != null) _panelRT.localScale = Vector3.one;
                if (_popupCanvasGroup != null) _popupCanvasGroup.alpha = 1f;
            });
        }

        #endregion

        #region Theme

        private void ApplyThemeSprites()
        {
            if (_spriteConfig == null) return;

            if (_panelBackground != null && _spriteConfig.popupBg != null)
                _panelBackground.sprite = _spriteConfig.popupBg;

            if (_backdropImage != null && _spriteConfig.backdrop != null)
                _backdropImage.sprite = _spriteConfig.backdrop;

            if (_caurisIcon != null && _spriteConfig.iconCauris != null)
                _caurisIcon.sprite = _spriteConfig.iconCauris;
        }

        #endregion

        #region Ingredient Slots

        private void PopulateIngredientSlots(List<TileType> missingTypes)
        {
            int count = missingTypes != null ? missingTypes.Count : 0;

            for (int i = 0; i < _ingredientSlots.Length; i++)
            {
                if (_ingredientSlots[i] == null) continue;

                bool active = i < count;
                _ingredientSlots[i].SetActive(active);

                if (!active) continue;

                TileType type = missingTypes[i];

                // Icon sprite
                if (_ingredientIcons[i] != null)
                {
                    Sprite sprite = GetIngredientSprite(type);
                    if (sprite != null)
                    {
                        _ingredientIcons[i].sprite = sprite;
                        _ingredientIcons[i].color = Color.white;
                    }
                    else
                    {
                        _ingredientIcons[i].color = TileTypeHelper.GetColorForType(type);
                    }
                }

                // Name label
                if (_ingredientNames[i] != null)
                    _ingredientNames[i].text = TileTypeHelper.ToDisplayName(type);

                // Red pulsing border for "missing" emphasis
                if (_ingredientBorders[i] != null)
                {
                    DOTween.Kill(_ingredientBorders[i]);
                    _ingredientBorders[i].color = new Color(0.9f, 0.2f, 0.1f, 0.7f);
                    _ingredientBorders[i].DOFade(0.25f, 0.8f)
                        .SetLoops(-1, LoopType.Yoyo)
                        .SetEase(Ease.InOutSine)
                        .SetUpdate(true);
                }
            }
        }

        private Sprite GetIngredientSprite(TileType type)
        {
            if (_tileSpriteConfig == null) return null;

            // Try cooked sprite first (kitchen mode)
            string key = TileTypeHelper.GetSpriteKey(type, true);
            Sprite sprite = key != null ? _tileSpriteConfig.GetSprite(key) : null;

            // Fallback to raw
            if (sprite == null)
            {
                key = TileTypeHelper.GetSpriteKey(type, false);
                sprite = key != null ? _tileSpriteConfig.GetSprite(key) : null;
            }

            return sprite;
        }

        #endregion

        #region Animation

        private void AnimateShow()
        {
            KillAnimations();

            _showSequence = DOTween.Sequence().SetId("ingredient_popup").SetUpdate(true);

            // Backdrop fade in
            if (_backdropImage != null)
            {
                Color c = _backdropImage.color;
                c.a = 0f;
                _backdropImage.color = c;
                _showSequence.Join(_backdropImage.DOFade(0.7f, _backdropFadeDuration));
            }

            // Panel scale from small with OutBack overshoot
            if (_panelRT != null)
            {
                _panelRT.localScale = Vector3.one * 0.8f;
                _showSequence.Join(_panelRT.DOScale(1f, _panelScaleDuration)
                    .SetEase(Ease.OutBack, 1.4f));
            }

            // CanvasGroup fade in
            if (_popupCanvasGroup != null)
            {
                _popupCanvasGroup.alpha = 0f;
                _showSequence.Join(_popupCanvasGroup.DOFade(1f, _backdropFadeDuration));
            }

            // Stagger ingredient cards with OutElastic
            for (int i = 0; i < _ingredientSlots.Length; i++)
            {
                if (_ingredientSlots[i] == null || !_ingredientSlots[i].activeSelf)
                    continue;

                Transform card = _ingredientSlots[i].transform;
                card.localScale = Vector3.zero;
                float delay = 0.12f + i * _cardStaggerDelay;

                _showSequence.Insert(delay, card.DOScale(1f, _cardScaleDuration)
                    .SetEase(Ease.OutElastic));
            }

            // Buttons fade + scale (no anchoredPosition — VLG controls position)
            float btnDelay = 0.2f + _buttonSlideDelay;
            AnimateButtonEntrance(_watchAdButton, btnDelay);
            AnimateButtonEntrance(_buyButton, btnDelay + 0.05f);
            AnimateButtonEntrance(_declineButton, btnDelay + 0.1f);
        }

        private void AnimateButtonEntrance(Button btn, float delay)
        {
            if (btn == null || !btn.gameObject.activeSelf) return;

            var cg = btn.GetComponent<CanvasGroup>();
            if (cg == null) cg = btn.gameObject.AddComponent<CanvasGroup>();

            cg.alpha = 0f;
            btn.transform.localScale = Vector3.one * 0.85f;

            _showSequence.Insert(delay, cg.DOFade(1f, 0.2f));
            _showSequence.Insert(delay, btn.transform.DOScale(1f, 0.25f)
                .SetEase(Ease.OutBack));
        }

        private void KillAnimations()
        {
            DOTween.Kill("ingredient_popup");
            _showSequence = null;

            // Kill border pulses
            for (int i = 0; i < _ingredientBorders.Length; i++)
            {
                if (_ingredientBorders[i] != null)
                    DOTween.Kill(_ingredientBorders[i]);
            }
        }

        #endregion

        #region Button Handlers

        private void OnWatchAdClicked()
        {
            KillAnimations();
            gameObject.SetActive(false);
            _onResult?.Invoke((int)IngredientPopupResult.WatchAd);
        }

        private void OnBuyClicked()
        {
            KillAnimations();
            gameObject.SetActive(false);
            _onResult?.Invoke((int)IngredientPopupResult.Buy);
        }

        private void OnDeclineClicked()
        {
            KillAnimations();
            gameObject.SetActive(false);
            _onResult?.Invoke((int)IngredientPopupResult.Decline);
        }

        #endregion
    }
}
