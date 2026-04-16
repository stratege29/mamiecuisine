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
    /// Displays missing ingredients with their icons and offers purchase/ad/decline.
    /// Enhances whatever prefab layout exists at runtime for a world-class look.
    /// </summary>
    public class IngredientPurchasePopupUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("UI Elements")]
        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private TextMeshProUGUI _descriptionText;
        [SerializeField] private TextMeshProUGUI _balanceText;

        [Header("Buttons")]
        [SerializeField] private Button _watchAdButton;
        [SerializeField] private TextMeshProUGUI _watchAdButtonText;
        [SerializeField] private Button _buyButton;
        [SerializeField] private TextMeshProUGUI _buyButtonText;
        [SerializeField] private Button _declineButton;

        [Header("Sprite Config (for ingredient icons)")]
        [SerializeField] private SO_TileSpriteConfig _tileSpriteConfig;

        #endregion

        #region Private State

        private Action<int> _onResult;
        private List<GameObject> _spawnedIcons = new List<GameObject>();
        private bool _styled;

        #endregion

        // ── Premium Colors ──
        static readonly Color COL_PANEL = new Color(0.10f, 0.07f, 0.03f, 0.97f);
        static readonly Color COL_TITLE = new Color(1f, 0.35f, 0.15f);
        static readonly Color COL_DESC = new Color(0.85f, 0.80f, 0.70f);
        static readonly Color COL_BALANCE = new Color(1f, 0.85f, 0f);
        static readonly Color COL_BALANCE_LOW = new Color(0.8f, 0.3f, 0.2f);
        static readonly Color COL_BUY = new Color(0.18f, 0.62f, 0.12f, 1f);
        static readonly Color COL_BUY_DISABLED = new Color(0.30f, 0.25f, 0.18f, 1f);
        static readonly Color COL_AD = new Color(0.15f, 0.45f, 0.70f, 1f);
        static readonly Color COL_DECLINE = new Color(0.50f, 0.18f, 0.12f, 1f);
        static readonly Color COL_ICON_BG = new Color(0.25f, 0.18f, 0.10f, 0.9f);
        static readonly Color COL_DIVIDER = new Color(1f, 0.85f, 0.3f, 0.12f);

        #region Unity Lifecycle

        private void Awake()
        {
            if (_watchAdButton != null)
                _watchAdButton.onClick.AddListener(OnWatchAdClicked);
            if (_buyButton != null)
                _buyButton.onClick.AddListener(OnBuyClicked);
            if (_declineButton != null)
                _declineButton.onClick.AddListener(OnDeclineClicked);
        }

        private void OnDestroy()
        {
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

            // Try to find sprite config if not assigned
            if (_tileSpriteConfig == null)
                _tileSpriteConfig = Resources.Load<SO_TileSpriteConfig>("TileSpriteConfig");

            // ── Style the panel once ──
            StylePopup();

            // ── Title ──
            if (_titleText != null)
            {
                _titleText.text = "Ingredients manquants !";
                _titleText.color = COL_TITLE;
                _titleText.fontSize = Mathf.Max(_titleText.fontSize, 32);
                _titleText.fontStyle = FontStyles.Bold;
            }

            // ── Build ingredient icon strip ──
            ClearIcons();
            if (missingTypes != null && missingTypes.Count > 0)
                BuildIngredientStrip(missingTypes);

            // ── Description ──
            if (_descriptionText != null && missingTypes != null)
            {
                string names = "";
                for (int i = 0; i < missingTypes.Count; i++)
                {
                    if (i > 0) names += ", ";
                    names += TileTypeHelper.ToDisplayName(missingTypes[i]);
                }
                _descriptionText.text =
                    $"Achete {GameConstants.KITCHEN_INGREDIENT_PURCHASE_COUNT} de chaque\npour continuer a cuisiner !";
                _descriptionText.color = COL_DESC;
                _descriptionText.fontSize = Mathf.Max(_descriptionText.fontSize, 22);
            }

            // ── Balance ──
            if (_balanceText != null)
            {
                int balance = CaurisManager.Balance;
                _balanceText.text = $"Solde : {balance} cauris";
                _balanceText.color = canAfford ? COL_BALANCE : COL_BALANCE_LOW;
                _balanceText.fontSize = Mathf.Max(_balanceText.fontSize, 24);
                _balanceText.fontStyle = FontStyles.Bold;
            }

            // ── Watch Ad button ──
            if (_watchAdButton != null)
            {
                _watchAdButton.gameObject.SetActive(canWatchAd);
                _watchAdButton.interactable = canWatchAd;
                StyleButton(_watchAdButton, COL_AD);
            }
            if (_watchAdButtonText != null)
            {
                _watchAdButtonText.text = $"Pub gratuite ({GameConstants.KITCHEN_AD_INGREDIENT_COUNT} ingredients)";
                _watchAdButtonText.fontSize = Mathf.Max(_watchAdButtonText.fontSize, 22);
                _watchAdButtonText.fontStyle = FontStyles.Bold;
            }

            // ── Buy button ──
            if (_buyButton != null)
            {
                _buyButton.interactable = canAfford;
                StyleButton(_buyButton, canAfford ? COL_BUY : COL_BUY_DISABLED);
            }
            if (_buyButtonText != null)
            {
                _buyButtonText.text = canAfford
                    ? $"Acheter ({cost} cauris)"
                    : $"Pas assez ({cost} cauris)";
                _buyButtonText.fontSize = Mathf.Max(_buyButtonText.fontSize, 22);
                _buyButtonText.fontStyle = FontStyles.Bold;
                _buyButtonText.color = canAfford ? Color.white : new Color(0.6f, 0.6f, 0.6f);
            }

            // ── Decline button ──
            if (_declineButton != null)
            {
                StyleButton(_declineButton, COL_DECLINE);
                var declineText = _declineButton.GetComponentInChildren<TextMeshProUGUI>();
                if (declineText == null)
                {
                    var legacyText = _declineButton.GetComponentInChildren<Text>();
                    if (legacyText != null)
                    {
                        legacyText.fontSize = Mathf.Max(legacyText.fontSize, 20);
                        legacyText.fontStyle = FontStyle.Bold;
                    }
                }
                else
                {
                    declineText.fontSize = Mathf.Max(declineText.fontSize, 22);
                    declineText.fontStyle = FontStyles.Bold;
                }
            }

            // ── Entrance animation ──
            AnimateEntrance();
        }

        public void Hide()
        {
            // Scale-out animation
            transform.DOScale(Vector3.one * 0.85f, 0.15f)
                .SetEase(Ease.InBack)
                .SetUpdate(true)
                .OnComplete(() =>
                {
                    ClearIcons();
                    gameObject.SetActive(false);
                    transform.localScale = Vector3.one;
                });
        }

        #endregion

        #region Visual Enhancement

        private void StylePopup()
        {
            if (_styled) return;

            // Style the panel background
            var panelImg = GetComponent<Image>();
            if (panelImg != null)
                panelImg.color = COL_PANEL;

            // Check children for the actual panel
            for (int i = 0; i < transform.childCount; i++)
            {
                var child = transform.GetChild(i);
                var childImg = child.GetComponent<Image>();
                if (childImg != null && childImg.raycastTarget)
                {
                    childImg.color = COL_PANEL;
                }
            }

            _styled = true;
        }

        private void StyleButton(Button btn, Color bgColor)
        {
            if (btn == null) return;
            var img = btn.GetComponent<Image>();
            if (img != null) img.color = bgColor;

            // Increase button height
            var rect = btn.GetComponent<RectTransform>();
            if (rect != null)
            {
                var size = rect.sizeDelta;
                if (size.y < 65) rect.sizeDelta = new Vector2(size.x, 65);
            }
            var le = btn.GetComponent<LayoutElement>();
            if (le != null && le.preferredHeight < 65) le.preferredHeight = 65;
        }

        /// <summary>
        /// Builds a horizontal row of ingredient icons with names below each.
        /// Inserted above the description text.
        /// </summary>
        private void BuildIngredientStrip(List<TileType> missingTypes)
        {
            // Find where to parent the strip (above description, inside the panel)
            Transform parent = null;
            if (_descriptionText != null)
                parent = _descriptionText.transform.parent;
            else if (_titleText != null)
                parent = _titleText.transform.parent;
            if (parent == null) parent = transform;

            // Create strip container
            var stripGO = new GameObject("IngredientStrip");
            stripGO.transform.SetParent(parent, false);
            _spawnedIcons.Add(stripGO);

            // Position after title (sibling index)
            if (_titleText != null)
                stripGO.transform.SetSiblingIndex(_titleText.transform.GetSiblingIndex() + 1);

            var stripRect = stripGO.AddComponent<RectTransform>();
            stripRect.sizeDelta = new Vector2(0, 110);
            var stripLE = stripGO.AddComponent<LayoutElement>();
            stripLE.preferredHeight = 110;

            var stripLayout = stripGO.AddComponent<HorizontalLayoutGroup>();
            stripLayout.spacing = 16;
            stripLayout.childAlignment = TextAnchor.MiddleCenter;
            stripLayout.childControlWidth = false;
            stripLayout.childControlHeight = false;
            stripLayout.childForceExpandWidth = false;
            stripLayout.childForceExpandHeight = false;

            foreach (var type in missingTypes)
            {
                BuildIngredientCard(stripGO.transform, type);
            }
        }

        /// <summary>
        /// Builds a single ingredient card: icon circle (80px) + name below.
        /// </summary>
        private void BuildIngredientCard(Transform parent, TileType type)
        {
            var cardGO = new GameObject($"Ingredient_{type}");
            cardGO.transform.SetParent(parent, false);

            var cardRect = cardGO.AddComponent<RectTransform>();
            cardRect.sizeDelta = new Vector2(100, 110);

            // Icon background circle
            var iconBgGO = new GameObject("IconBg");
            iconBgGO.transform.SetParent(cardGO.transform, false);
            var iconBgRect = iconBgGO.AddComponent<RectTransform>();
            iconBgRect.anchorMin = new Vector2(0.5f, 1f);
            iconBgRect.anchorMax = new Vector2(0.5f, 1f);
            iconBgRect.pivot = new Vector2(0.5f, 1f);
            iconBgRect.sizeDelta = new Vector2(80, 80);
            iconBgRect.anchoredPosition = Vector2.zero;
            var iconBgImg = iconBgGO.AddComponent<Image>();
            iconBgImg.color = COL_ICON_BG;
            iconBgImg.raycastTarget = false;

            // Icon sprite
            var iconGO = new GameObject("Icon");
            iconGO.transform.SetParent(iconBgGO.transform, false);
            var iconRect = iconGO.AddComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.08f, 0.08f);
            iconRect.anchorMax = new Vector2(0.92f, 0.92f);
            iconRect.offsetMin = Vector2.zero;
            iconRect.offsetMax = Vector2.zero;
            var iconImg = iconGO.AddComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            // Try to load sprite
            if (_tileSpriteConfig != null)
            {
                // Kitchen mode uses cooked sprites
                string key = TileTypeHelper.GetSpriteKey(type, true);
                Sprite sprite = key != null ? _tileSpriteConfig.GetSprite(key) : null;
                // Fallback to raw
                if (sprite == null)
                {
                    key = TileTypeHelper.GetSpriteKey(type, false);
                    sprite = key != null ? _tileSpriteConfig.GetSprite(key) : null;
                }
                if (sprite != null) iconImg.sprite = sprite;
            }

            // Ingredient name below
            var nameGO = new GameObject("Name");
            nameGO.transform.SetParent(cardGO.transform, false);
            var nameRect = nameGO.AddComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0, 0);
            nameRect.anchorMax = new Vector2(1, 0);
            nameRect.pivot = new Vector2(0.5f, 0);
            nameRect.sizeDelta = new Vector2(0, 25);
            nameRect.anchoredPosition = Vector2.zero;
            var nameTMP = nameGO.AddComponent<TextMeshProUGUI>();
            nameTMP.text = TileTypeHelper.ToDisplayName(type);
            UITypography.ApplyPrimary(nameTMP, UITypography.Size.CaptionSmall);
            nameTMP.fontStyle = FontStyles.Bold;
            nameTMP.color = Color.white;
            nameTMP.alignment = TextAlignmentOptions.Center;
            nameTMP.enableWordWrapping = false;
            nameTMP.overflowMode = TextOverflowModes.Ellipsis;
            nameTMP.raycastTarget = false;

            // Red "missing" border glow
            var borderGO = new GameObject("Border");
            borderGO.transform.SetParent(iconBgGO.transform, false);
            borderGO.transform.SetAsFirstSibling();
            var borderRect = borderGO.AddComponent<RectTransform>();
            borderRect.anchorMin = Vector2.zero;
            borderRect.anchorMax = Vector2.one;
            borderRect.offsetMin = new Vector2(-3, -3);
            borderRect.offsetMax = new Vector2(3, 3);
            var borderImg = borderGO.AddComponent<Image>();
            borderImg.color = new Color(0.9f, 0.2f, 0.1f, 0.7f);
            borderImg.raycastTarget = false;

            // Pulse animation on the border
            borderImg.DOFade(0.3f, 0.8f)
                .SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine)
                .SetUpdate(true);
        }

        private void AnimateEntrance()
        {
            transform.localScale = Vector3.one * 0.85f;
            transform.DOScale(Vector3.one, 0.3f)
                .SetEase(Ease.OutBack, 1.2f)
                .SetUpdate(true);

            // Stagger animate ingredient icons
            foreach (var iconGO in _spawnedIcons)
            {
                if (iconGO == null) continue;
                // Find ingredient cards inside strip
                for (int i = 0; i < iconGO.transform.childCount; i++)
                {
                    var card = iconGO.transform.GetChild(i);
                    var cg = card.GetComponent<CanvasGroup>();
                    if (cg == null) cg = card.gameObject.AddComponent<CanvasGroup>();
                    cg.alpha = 0f;
                    card.localScale = Vector3.one * 0.7f;

                    float delay = 0.1f + i * 0.08f;
                    cg.DOFade(1f, 0.25f).SetDelay(delay).SetUpdate(true);
                    card.DOScale(Vector3.one, 0.3f)
                        .SetDelay(delay)
                        .SetEase(Ease.OutBack, 1.3f)
                        .SetUpdate(true);
                }
            }
        }

        #endregion

        #region Cleanup

        private void ClearIcons()
        {
            foreach (var go in _spawnedIcons)
            {
                if (go != null)
                {
                    // Kill ALL tweens on every child/grandchild (border pulse, fade, scale)
                    KillAllTweensRecursive(go.transform);
                    Destroy(go);
                }
            }
            _spawnedIcons.Clear();
        }

        private static void KillAllTweensRecursive(Transform root)
        {
            DOTween.Kill(root);
            var cg = root.GetComponent<CanvasGroup>();
            if (cg != null) DOTween.Kill(cg);
            var img = root.GetComponent<Image>();
            if (img != null) DOTween.Kill(img);
            for (int i = 0; i < root.childCount; i++)
                KillAllTweensRecursive(root.GetChild(i));
        }

        #endregion

        #region Button Handlers

        private void OnWatchAdClicked()
        {
            ClearIcons();
            gameObject.SetActive(false);
            _onResult?.Invoke((int)IngredientPopupResult.WatchAd);
        }

        private void OnBuyClicked()
        {
            ClearIcons();
            gameObject.SetActive(false);
            _onResult?.Invoke((int)IngredientPopupResult.Buy);
        }

        private void OnDeclineClicked()
        {
            ClearIcons();
            gameObject.SetActive(false);
            _onResult?.Invoke((int)IngredientPopupResult.Decline);
        }

        #endregion
    }
}
