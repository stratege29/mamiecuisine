using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using MamieCuisine.Core;
using MamieCuisine.Gameplay;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Installs the Market visual theme onto the existing HUD hierarchy at runtime.
    /// Reads a MarketVisualTheme SO and applies sprites, colors, and decorations
    /// to the HeaderBar, BasketUI, GridFrame, and BoosterBar.
    ///
    /// Attach to the same Canvas as MarketHudUI. Runs in Start() after MarketHudUI.Awake().
    /// </summary>
    public class MarketThemeInstaller : MonoBehaviour
    {
        [Header("Theme")]
        [SerializeField] private MarketVisualTheme _theme;

        [Header("References — Auto-found if null")]
        [SerializeField] private MarketHudUI _marketHudUI;
        [SerializeField] private Image _backgroundImage;
        [SerializeField] private RectTransform _headerBarRect;
        [SerializeField] private RectTransform _basketBarRect;
        [SerializeField] private RectTransform _boosterBarRect;

        // Created at runtime
        private GameObject _awningGO;
        private GameObject _basketLabelGO;

        private Tween _awningSwayTween;
        private Tween _movesLowPulseTween;

        private void Start()
        {
            if (_theme == null)
            {
                _theme = Resources.Load<MarketVisualTheme>("MarketVisualTheme");
                if (_theme == null)
                {
                    Debug.LogWarning("[MarketThemeInstaller] No MarketVisualTheme assigned or found in Resources.");
                    return;
                }
            }

            AutoFindReferences();
            ApplyTileCardTheme();
            ApplyBackground();
            ApplyAwning();
            ApplyHeaderBar();
            ApplyGridFrame();
            EnsureIngredientFlyAnimator();

            // Delay basket & booster styling so they run AFTER all Awake/Start cycles
            StartCoroutine(ApplyDelayedTheme());

            Debug.Log("[MarketThemeInstaller] Market theme applied successfully.");
        }

        private void OnDestroy()
        {
            _awningSwayTween?.Kill();
            _movesLowPulseTween?.Kill();
        }

        private System.Collections.IEnumerator ApplyDelayedTheme()
        {
            // Wait two frames for BasketUI
            yield return null;
            yield return null;
            ApplyBasketBar();

            // Wait for PowerUpSlots to be created (happens on Market state enter)
            for (int i = 0; i < 30; i++)
            {
                yield return null;
                var slots = FindObjectsByType<PowerUpSlotView>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                if (slots.Length > 0)
                {
                    ApplyBoosterBar();
                    Debug.Log($"[MarketThemeInstaller] Booster theme applied after {i + 3} frames.");
                    yield break;
                }
            }
            Debug.LogWarning("[MarketThemeInstaller] PowerUpSlotViews not found after 30 frames.");
        }

        private void EnsureIngredientFlyAnimator()
        {
            // Check if one already exists
            var existing = FindFirstObjectByType<IngredientFlyAnimator>(FindObjectsInactive.Include);
            if (existing != null) return;

            // Find market canvas
            Canvas hostCanvas = GetComponentInParent<Canvas>();
            if (hostCanvas == null) hostCanvas = GetComponent<Canvas>();
            if (hostCanvas == null) return;

            // Create fly animator
            var flyGO = new GameObject("IngredientFlyAnimator");
            flyGO.transform.SetParent(hostCanvas.transform, false);
            var animator = flyGO.AddComponent<IngredientFlyAnimator>();

            // Pool container (full-screen overlay for flying icons)
            var poolGO = new GameObject("FlyIconPool");
            poolGO.transform.SetParent(flyGO.transform, false);
            var poolRect = poolGO.AddComponent<RectTransform>();
            poolRect.anchorMin = Vector2.zero;
            poolRect.anchorMax = Vector2.one;
            poolRect.offsetMin = Vector2.zero;
            poolRect.offsetMax = Vector2.zero;

            // Flying icon template
            var templateGO = new GameObject("FlyingIconTemplate");
            templateGO.transform.SetParent(flyGO.transform, false);
            templateGO.SetActive(false);
            var tmplRect = templateGO.AddComponent<RectTransform>();
            tmplRect.sizeDelta = new Vector2(56f, 56f);
            var tmplImg = templateGO.AddComponent<Image>();
            tmplImg.raycastTarget = false;
            templateGO.AddComponent<FlyingIngredientIcon>();

            // Wire fields via reflection
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var t = typeof(IngredientFlyAnimator);
            t.GetField("_flyingIconPrefab", flags)?.SetValue(animator, templateGO);
            t.GetField("_poolContainer", flags)?.SetValue(animator, poolRect);

            // Wire sprite config from GridController
            var gc = FindFirstObjectByType<GridController>(FindObjectsInactive.Include);
            if (gc != null)
            {
                var gcFlags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                var configField = typeof(GridController).GetField("_tileSpriteConfig", gcFlags);
                var config = configField?.GetValue(gc);
                if (config != null)
                    t.GetField("_tileSpriteConfig", flags)?.SetValue(animator, config);
            }

            Debug.Log("[MarketThemeInstaller] Created IngredientFlyAnimator.");
        }

        #region Auto-Find

        private void AutoFindReferences()
        {
            if (_marketHudUI == null)
                _marketHudUI = GetComponentInChildren<MarketHudUI>(true);
            if (_marketHudUI == null)
                _marketHudUI = FindFirstObjectByType<MarketHudUI>(FindObjectsInactive.Include);
        }

        #endregion

        #region Tile Card Theme

        private void ApplyTileCardTheme()
        {
            // Only apply color to the procedural rounded-rect tile backgrounds.
            // Do NOT pass the external tileCardSprite — it's portrait-oriented and
            // SpriteRenderer doesn't support 9-slice properly, causing massive overflow.
            Color cardColor = _theme.tileCardColor;
            cardColor.a = _theme.tileCardAlpha;
            TileView.SetCustomTileBackground(null, cardColor);
        }

        #endregion

        #region Background

        private void ApplyBackground()
        {
            if (_theme.backgroundSprite == null) return;

            if (_backgroundImage == null)
            {
                // Find or create the background image
                var existingBg = transform.Find("MarketBackground");
                if (existingBg != null)
                {
                    _backgroundImage = existingBg.GetComponent<Image>();
                }
                else
                {
                    var bgGO = new GameObject("MarketBackground");
                    bgGO.transform.SetParent(transform, false);
                    bgGO.transform.SetAsFirstSibling();

                    var rect = bgGO.AddComponent<RectTransform>();
                    rect.anchorMin = Vector2.zero;
                    rect.anchorMax = Vector2.one;
                    rect.offsetMin = Vector2.zero;
                    rect.offsetMax = Vector2.zero;

                    _backgroundImage = bgGO.AddComponent<Image>();
                }
            }

            _backgroundImage.sprite = _theme.backgroundSprite;
            _backgroundImage.type = Image.Type.Simple;
            _backgroundImage.preserveAspect = false;
            _backgroundImage.raycastTarget = false;
        }

        #endregion

        #region Awning

        private void ApplyAwning()
        {
            if (_theme.awningSprite == null) return;

            _awningGO = new GameObject("AwningPagne");
            _awningGO.transform.SetParent(transform, false);

            // Position after background but before header
            int siblingIndex = _backgroundImage != null ? _backgroundImage.transform.GetSiblingIndex() + 1 : 0;
            _awningGO.transform.SetSiblingIndex(siblingIndex);

            var rect = _awningGO.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(0f, _theme.awningHeight);

            var img = _awningGO.AddComponent<Image>();
            img.sprite = _theme.awningSprite;
            img.type = _theme.awningSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            img.preserveAspect = false;
            img.raycastTarget = false;

            // Subtle sway animation
            if (_theme.awningSwayAmplitude > 0f)
            {
                _awningSwayTween = rect.DORotate(
                    new Vector3(0f, 0f, _theme.awningSwayAmplitude),
                    1f / _theme.awningSwaySpeed)
                    .SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetAutoKill(false);
            }
        }

        #endregion

        #region Header Bar

        private void ApplyHeaderBar()
        {
            if (_marketHudUI == null) return;

            // Find the HeaderBar in the hierarchy
            if (_headerBarRect == null)
            {
                var headerTransform = _marketHudUI.transform.Find("HeaderBar");
                if (headerTransform == null)
                    headerTransform = FindChildRecursive(_marketHudUI.transform, "HeaderBar");
                if (headerTransform != null)
                    _headerBarRect = headerTransform as RectTransform;
            }

            if (_headerBarRect == null) return;

            // Apply pill background
            if (_theme.headerPillSprite != null)
            {
                var headerImg = _headerBarRect.GetComponent<Image>();
                if (headerImg == null)
                    headerImg = _headerBarRect.gameObject.AddComponent<Image>();
                headerImg.sprite = _theme.headerPillSprite;
                headerImg.type = _theme.headerPillSprite.border != Vector4.zero
                    ? Image.Type.Sliced
                    : Image.Type.Simple;
                // Use white tint so the sprite texture shows its natural color
                headerImg.color = Color.white;
                headerImg.raycastTarget = false;
            }

            // Apply cauris icon — search everywhere
            if (_theme.caurisIconSprite != null)
            {
                Transform caurisIcon = FindChildRecursive(_headerBarRect, "CaurisIcon");
                if (caurisIcon == null)
                    caurisIcon = FindChildRecursive(_marketHudUI.transform, "CaurisIcon");
                if (caurisIcon == null)
                    caurisIcon = FindChildRecursive(transform, "CaurisIcon");

                if (caurisIcon != null)
                {
                    var img = caurisIcon.GetComponent<Image>();
                    if (img != null)
                    {
                        img.sprite = _theme.caurisIconSprite;
                        img.color = Color.white;
                        img.preserveAspect = true;
                        img.enabled = true;
                        caurisIcon.gameObject.SetActive(true);
                        Debug.Log("[MarketThemeInstaller] Cauris icon applied.");
                    }
                }
                else
                {
                    Debug.LogWarning("[MarketThemeInstaller] CaurisIcon not found in hierarchy. Creating one.");
                    // Create cauris icon next to the cauris text
                    var caurisText = FindChildRecursive(_marketHudUI.transform, "CaurisText");
                    if (caurisText == null)
                        caurisText = FindChildRecursive(_marketHudUI.transform, "CaurisNumber");
                    Transform parent = caurisText != null ? caurisText.parent : _headerBarRect;

                    var iconGO = new GameObject("CaurisIcon");
                    iconGO.transform.SetParent(parent, false);
                    iconGO.transform.SetAsFirstSibling();

                    var iconRect = iconGO.AddComponent<RectTransform>();
                    iconRect.sizeDelta = new Vector2(36f, 36f);

                    var iconImg = iconGO.AddComponent<Image>();
                    iconImg.sprite = _theme.caurisIconSprite;
                    iconImg.color = Color.white;
                    iconImg.preserveAspect = true;
                    iconImg.raycastTarget = false;
                }
            }

            // Apply pause icon
            if (_theme.pauseIconSprite != null)
            {
                var pauseBtn = FindChildRecursive(_headerBarRect, "PauseButton");
                if (pauseBtn == null)
                    pauseBtn = FindChildRecursive(_headerBarRect, "PauseBtn");
                if (pauseBtn == null)
                    pauseBtn = FindChildRecursive(_headerBarRect, "PauseIcon");
                if (pauseBtn != null)
                {
                    var img = pauseBtn.GetComponent<Image>();
                    if (img != null)
                    {
                        img.sprite = _theme.pauseIconSprite;
                        img.color = Color.white;
                        img.preserveAspect = true;
                    }
                }
            }

            // Style moves text — bold white, large
            var movesNumber = FindChildRecursive(_marketHudUI.transform, "MovesNumber");
            if (movesNumber == null)
                movesNumber = FindChildRecursive(_marketHudUI.transform, "MovesText");
            if (movesNumber != null)
            {
                var tmp = movesNumber.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                {
                    tmp.color = _theme.movesTextColor;
                    tmp.fontSize = _theme.movesNumberSize;
                    tmp.fontStyle = FontStyles.Bold;
                }
            }

            var movesLabel = FindChildRecursive(_marketHudUI.transform, "MovesLabel");
            if (movesLabel != null)
            {
                var tmp = movesLabel.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                {
                    tmp.text = _theme.movesLabelText;
                    tmp.color = _theme.movesLabelColor;
                    tmp.fontSize = _theme.movesLabelSize;
                }
            }
        }

        #endregion

        #region Basket Bar

        private void ApplyBasketBar()
        {
            if (_marketHudUI == null) return;

            var basketUI = _marketHudUI.GetComponentInChildren<BasketUI>(true);
            if (basketUI == null)
            {
                // Search broader — BasketUI might be on a sibling canvas
                basketUI = FindFirstObjectByType<BasketUI>(FindObjectsInactive.Include);
            }
            if (basketUI == null)
            {
                Debug.LogWarning("[MarketThemeInstaller] BasketUI not found!");
                return;
            }
            Debug.Log($"[MarketThemeInstaller] BasketUI found: {basketUI.gameObject.name}, sprite={_theme.basketPanelSprite?.name ?? "null"}");

            _basketBarRect = basketUI.GetComponent<RectTransform>();

            // Force basket bar size — larger to show ingredients clearly
            if (_basketBarRect != null)
            {
                _basketBarRect.anchorMin = new Vector2(0f, 1f);
                _basketBarRect.anchorMax = new Vector2(1f, 1f);
                _basketBarRect.pivot = new Vector2(0.5f, 1f);
                _basketBarRect.anchoredPosition = new Vector2(0f, -110f); // well below header
                _basketBarRect.sizeDelta = new Vector2(-24f, 100f); // full width with margins, 100px tall
            }

            // Apply wood panel background
            var basketImg = basketUI.GetComponent<Image>();
            if (basketImg == null)
                basketImg = basketUI.gameObject.AddComponent<Image>();

            if (_theme.basketPanelSprite != null)
            {
                basketImg.sprite = _theme.basketPanelSprite;
                basketImg.type = _theme.basketPanelSprite.border != Vector4.zero
                    ? Image.Type.Sliced
                    : Image.Type.Simple;
                basketImg.color = Color.white;
            }
            else
            {
                basketImg.color = _theme.basketPanelColor;
            }
            basketImg.raycastTarget = false;

            // Add "PANIER" label at the left
            AddBasketLabel(basketUI.transform);

            // Apply colors to existing ingredient rows
            ApplyBasketColors(basketUI);
        }

        private void AddBasketLabel(Transform basketParent)
        {
            // Check if label already exists
            var existing = basketParent.Find("PanierLabel");
            if (existing != null) return;

            _basketLabelGO = new GameObject("PanierLabel");
            _basketLabelGO.transform.SetParent(basketParent, false);
            _basketLabelGO.transform.SetAsFirstSibling();

            var rect = _basketLabelGO.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(8f, 0f);
            rect.sizeDelta = new Vector2(80f, 0f);

            var labelLE = _basketLabelGO.AddComponent<LayoutElement>();
            labelLE.ignoreLayout = true;

            var tmp = _basketLabelGO.AddComponent<TextMeshProUGUI>();
            tmp.text = _theme.basketLabelText;
            tmp.fontSize = _theme.basketLabelSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = _theme.basketLabelColor;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableWordWrapping = false;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.raycastTarget = false;
            UITypography.ApplyImpact(tmp, UITypography.Size.Caption);

            // Add a dark background pill behind the label
            var labelBgGO = new GameObject("PanierLabelBg");
            labelBgGO.transform.SetParent(_basketLabelGO.transform, false);
            labelBgGO.transform.SetAsFirstSibling();

            var bgRect = labelBgGO.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = new Vector2(-6f, -4f);
            bgRect.offsetMax = new Vector2(6f, 4f);

            var bgImg = labelBgGO.AddComponent<Image>();
            bgImg.color = new Color(0.1f, 0.08f, 0.05f, 0.85f);
            bgImg.raycastTarget = false;
        }

        private void ApplyBasketColors(BasketUI basketUI)
        {
            // Update serialized color fields via reflection
            var type = typeof(BasketUI);
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;

            var normalColorField = type.GetField("_normalCountColor", flags);
            if (normalColorField != null)
                normalColorField.SetValue(basketUI, _theme.ingredientCountColor);

            var cappedColorField = type.GetField("_cappedCountColor", flags);
            if (cappedColorField != null)
                cappedColorField.SetValue(basketUI, _theme.ingredientCappedColor);
        }

        #endregion

        #region Grid Frame

        private void ApplyGridFrame()
        {
            // Grid frame and board background are now world-space SpriteRenderers
            // managed directly by GridController. Wire sprites via Editor menu:
            // Mamie Cuisine > Market Theme > Wire Grid Frame to Scene
            // No runtime canvas overlay needed — world-space alignment is pixel-perfect.
        }

        #endregion

        #region Booster Bar

        private void ApplyBoosterBar()
        {
            if (_marketHudUI == null) return;

            var powerUpHUD = _marketHudUI.GetComponentInChildren<PowerUpSlotsHUD>(true);
            if (powerUpHUD == null) return;

            _boosterBarRect = powerUpHUD.GetComponent<RectTransform>();

            // Style each slot
            var slots = powerUpHUD.GetComponentsInChildren<PowerUpSlotView>(true);
            for (int i = 0; i < slots.Length; i++)
            {
                ApplyBoosterSlotStyle(slots[i], i);
            }
        }

        private void ApplyBoosterSlotStyle(PowerUpSlotView slot, int index)
        {
            var slotRect = slot.GetComponent<RectTransform>();
            if (slotRect != null)
                slotRect.sizeDelta = new Vector2(_theme.boosterSize, _theme.boosterSize);

            // Background: circular colored (use provided sprite or generate a circle)
            var bgImage = slot.GetComponent<Image>();
            if (bgImage != null)
            {
                bgImage.sprite = _theme.boosterBgSprite != null
                    ? _theme.boosterBgSprite
                    : GenerateCircleSprite();

                Color color = index < _theme.boosterColors.Length
                    ? _theme.boosterColors[index]
                    : _theme.boosterColors[0];
                bgImage.color = color;
            }

            // Badge: red circle — find by name "Badge" or "BadgeRoot"
            var badgeRoot = FindChildRecursive(slot.transform, "Badge");
            if (badgeRoot == null)
                badgeRoot = FindChildRecursive(slot.transform, "BadgeRoot");
            if (badgeRoot != null)
            {
                var badgeImg = badgeRoot.GetComponent<Image>();
                if (badgeImg != null)
                {
                    badgeImg.sprite = _theme.boosterBadgeSprite != null
                        ? _theme.boosterBadgeSprite
                        : GenerateCircleSprite();
                    badgeImg.color = _theme.boosterBadgeColor;
                }

                var badgeRect = badgeRoot.GetComponent<RectTransform>();
                if (badgeRect != null)
                {
                    badgeRect.sizeDelta = new Vector2(_theme.boosterBadgeSize, _theme.boosterBadgeSize);
                    // Move to bottom-right like the reference
                    badgeRect.anchorMin = new Vector2(1f, 0f);
                    badgeRect.anchorMax = new Vector2(1f, 0f);
                    badgeRect.pivot = new Vector2(0.5f, 0.5f);
                    badgeRect.anchoredPosition = new Vector2(2f, -2f);
                }
            }
        }

        private static Sprite _generatedCircle;

        private static Sprite GenerateCircleSprite()
        {
            if (_generatedCircle != null) return _generatedCircle;

            const int size = 128;
            float center = (size - 1) / 2f;
            float radius = center;
            var tex = new Texture2D(size, size);
            var pixels = new Color[size * size];

            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    if (dist <= radius - 1f)
                    {
                        float t = dist / radius;
                        float brightness = Mathf.Lerp(1.1f, 0.85f, t * t);
                        pixels[y * size + x] = new Color(
                            Mathf.Clamp01(brightness),
                            Mathf.Clamp01(brightness),
                            Mathf.Clamp01(brightness), 1f);
                    }
                    else if (dist <= radius)
                    {
                        float alpha = radius - dist;
                        pixels[y * size + x] = new Color(0.85f, 0.85f, 0.85f, alpha);
                    }
                    else
                    {
                        pixels[y * size + x] = Color.clear;
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply();

            _generatedCircle = Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
            _generatedCircle.name = "GeneratedCircle";
            return _generatedCircle;
        }

        #endregion

        #region Utility

        private static Transform FindChildRecursive(Transform parent, string name)
        {
            if (parent == null) return null;

            for (int i = 0; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i);
                if (child.name == name) return child;

                var found = FindChildRecursive(child, name);
                if (found != null) return found;
            }
            return null;
        }

        #endregion
    }
}
