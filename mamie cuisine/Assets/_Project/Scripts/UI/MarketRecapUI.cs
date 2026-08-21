using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using DG.Tweening;
using MamieCuisine.Audio;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Gameplay;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Juicy Market recap screen with orchestrated celebration sequence.
    ///
    /// Timeline:
    ///   t=0.0  Overlay fade in + haptic
    ///   t=0.2  "Marche Termine" title slam from top with bounce
    ///   t=0.5  Reason text (e.g. "Panier plein!") elastic pop-in
    ///   t=0.7  Ingredient rows stagger in one by one (slide + fade)
    ///          Each row: count animates 0→N, color pulses on complete
    ///   t=~2.0 Summary row punches in bold
    ///   t=~2.3 "CONTINUER" button slides up from bottom + pulse
    ///
    /// Shows which ingredients were collected and warns about missing/low quantities.
    /// </summary>
    public class MarketRecapUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Root")]
        [SerializeField] private CanvasGroup _rootCanvasGroup;
        [SerializeField] private RectTransform _panelRect;

        [Header("References")]
        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private RectTransform _titleRect;
        [SerializeField] private TextMeshProUGUI _reasonText;
        [SerializeField] private Transform _ingredientListContainer;
        [SerializeField] private GameObject _ingredientItemPrefab;
        [SerializeField] private Button _continueButton;
        [SerializeField] private RectTransform _continueButtonRect;

        [Header("Summary")]
        [SerializeField] private TextMeshProUGUI _totalText;
        [SerializeField] private RectTransform _totalRect;

        [Header("Sprites")]
        [SerializeField] private SO_TileSpriteConfig _tileSpriteConfig;

        [Header("Settings")]
        [SerializeField] private Color _goodColor = new Color(0.2f, 0.85f, 0.3f);
        [SerializeField] private Color _warningColor = new Color(1f, 0.82f, 0.2f);
        [SerializeField] private Color _missingColor = new Color(0.95f, 0.25f, 0.2f);
        [SerializeField] private Color _completeColor = new Color(0.2f, 0.85f, 0.3f);
        [SerializeField] private int _warningThreshold = 3;

        [Header("SFX")]
        [SerializeField] private AudioClip _sfxItemReveal;
        [SerializeField] private AudioClip _sfxComplete;
        [SerializeField] private AudioClip _sfxTitleSlam;

        [Header("Timing")]
        [SerializeField] private float _fadeInDuration = 0.3f;
        [SerializeField] private float _titleDelay = 0.2f;
        [SerializeField] private float _reasonDelay = 0.5f;
        [SerializeField] private float _itemsStartDelay = 0.7f;
        [SerializeField] private float _itemStagger = 0.12f;
        [SerializeField] private float _buttonExtraDelay = 0.4f;

        #endregion

        #region Private State

        private BasketManager _basketManager;
        private MarketEndReason _endReason;
        private List<string> _recipeIngredients;
        private Sequence _masterSequence;
        private readonly List<GameObject> _spawnedItems = new List<GameObject>();

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_continueButton != null)
                _continueButton.onClick.AddListener(OnContinueClicked);
        }

        private bool _recapVisible;

        private void Update()
        {
            if (!_recapVisible) return;

            var mouse = UnityEngine.InputSystem.Mouse.current;
            bool clicked = mouse != null && mouse.leftButton.wasPressedThisFrame;
            if (!clicked)
            {
                var touch = UnityEngine.InputSystem.Touchscreen.current;
                if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
                    clicked = true;
            }
            if (!clicked) return;

            // Never intercept a tap that lands ON a UI element (same guard as
            // VictoryScreenUI): the EventSystem delivers that click itself.
            var eventSystem = UnityEngine.EventSystems.EventSystem.current;
            if (eventSystem != null && eventSystem.IsPointerOverGameObject()) return;
            var touchNow = UnityEngine.InputSystem.Touchscreen.current;
            if (eventSystem != null && touchNow != null && touchNow.primaryTouch.press.isPressed
                && eventSystem.IsPointerOverGameObject(touchNow.primaryTouch.touchId.ReadValue()))
                return;

            if (_continueButton != null && _continueButton.interactable)
            {
                Vector2 pos = mouse != null ? mouse.position.ReadValue()
                    : UnityEngine.InputSystem.Touchscreen.current.primaryTouch.position.ReadValue();

                if (pos.y < Screen.height * 0.3f)
                {
                    OnContinueClicked();
                }
            }
        }

        private void OnDestroy()
        {
            _recapVisible = false;

            // Stop every coroutine started by this component so they don't try to
            // touch destroyed Unity objects after a scene unload.
            StopAllCoroutines();

            KillSequence();

            if (_continueButton != null)
                _continueButton.onClick.RemoveListener(OnContinueClicked);
        }

        #endregion

        #region Public API

        /// <summary>
        /// Shows the recap screen with full juicy animation sequence.
        /// </summary>
        public void ShowRecap(MarketRecapData recapData)
        {
            _recapVisible = true;
            Debug.Log($"[MarketRecapUI] ShowRecap called. reason={recapData.EndReason}, " +
                      $"basket={recapData.BasketManager?.GetTotalCount()}");

            _basketManager = recapData.BasketManager;
            _endReason = recapData.EndReason;
            _recipeIngredients = recapData.RecipeIngredients;

            gameObject.SetActive(true);

            // Force this screen to render on top of everything
            var canvas = GetComponent<Canvas>();
            if (canvas == null)
            {
                canvas = gameObject.AddComponent<Canvas>();
                if (GetComponent<GraphicRaycaster>() == null)
                    gameObject.AddComponent<GraphicRaycaster>();
            }
            canvas.overrideSorting = true;
            canvas.sortingOrder = 200;

            // Also ensure parent UICanvas Canvas is enabled and rendering
            var allParentCanvases = GetComponentsInParent<Canvas>(true);
            foreach (var pc in allParentCanvases)
            {
                if (pc == canvas) continue;
                if (!pc.enabled)
                {
                    pc.enabled = true;
                    Debug.Log($"[MarketRecapUI] Re-enabled parent Canvas '{pc.gameObject.name}'");
                }
                var pcg = pc.GetComponent<CanvasGroup>();
                if (pcg != null && pcg.alpha < 0.01f)
                {
                    pcg.alpha = 1f;
                    pcg.blocksRaycasts = true;
                    Debug.Log($"[MarketRecapUI] Re-enabled parent CanvasGroup '{pc.gameObject.name}'");
                }
            }

            Debug.Log($"[MarketRecapUI] Canvas setup: sortingOrder={canvas.sortingOrder}, " +
                      $"overrideSorting={canvas.overrideSorting}, enabled={canvas.enabled}, " +
                      $"panelRect={(_panelRect != null ? _panelRect.rect.ToString() : "NULL")}, " +
                      $"panelScale={(_panelRect != null ? _panelRect.localScale.ToString() : "NULL")}");

            // Auto-detect CanvasGroup if not wired
            if (_rootCanvasGroup == null)
                _rootCanvasGroup = GetComponent<CanvasGroup>();

            // Auto-detect panel RectTransform if not wired
            if (_panelRect == null)
            {
                var panel = transform.Find("Panel");
                if (panel != null) _panelRect = panel.GetComponent<RectTransform>();
            }

            // Auto-detect title rect
            if (_titleRect == null && _titleText != null)
                _titleRect = _titleText.GetComponent<RectTransform>();

            // Auto-detect continue button rect
            if (_continueButtonRect == null && _continueButton != null)
                _continueButtonRect = _continueButton.GetComponent<RectTransform>();

            // Auto-detect total text/rect
            if (_totalText == null)
            {
                var totalGO = transform.GetComponentInChildren<Transform>()?.Find("Panel/TotalText");
                if (totalGO == null)
                {
                    // Deep search
                    foreach (var tmp in GetComponentsInChildren<TextMeshProUGUI>(true))
                    {
                        if (tmp.gameObject.name == "TotalText")
                        {
                            _totalText = tmp;
                            _totalRect = tmp.GetComponent<RectTransform>();
                            break;
                        }
                    }
                }
            }

            // Auto-detect TileSpriteConfig if not wired
            if (_tileSpriteConfig == null)
            {
                _tileSpriteConfig = Resources.FindObjectsOfTypeAll<SO_TileSpriteConfig>()
                    .Length > 0 ? Resources.FindObjectsOfTypeAll<SO_TileSpriteConfig>()[0] : null;
            }

            Debug.Log($"[MarketRecapUI] Wiring check: rootCG={_rootCanvasGroup != null}, " +
                      $"panel={_panelRect != null}, title={_titleText != null}, " +
                      $"titleRect={_titleRect != null}, btnRect={_continueButtonRect != null}, " +
                      $"spriteConfig={_tileSpriteConfig != null}, " +
                      $"itemPrefab={_ingredientItemPrefab != null}, " +
                      $"listContainer={_ingredientListContainer != null}");

            // Prepare
            HideAllElements();
            PrepareTexts();
            ClearIngredientList();

            // Build and play celebration
            KillSequence();
            _masterSequence = BuildRecapSequence();
            _masterSequence.Play();

            // Log parent canvas state for debugging
            var parentCanvas = GetComponentInParent<Canvas>(true);
            Debug.Log($"[MarketRecapUI] Recap animation started. " +
                      $"activeInHierarchy={gameObject.activeInHierarchy}, " +
                      $"rootCG.alpha={(_rootCanvasGroup != null ? _rootCanvasGroup.alpha : -1f)}, " +
                      $"parentCanvas={parentCanvas?.gameObject.name ?? "NULL"}, " +
                      $"parentEnabled={parentCanvas?.enabled}, " +
                      $"parentSortOrder={parentCanvas?.sortingOrder}");

            // Safety: ensure CanvasGroup reaches alpha=1 even if DOTween breaks
            StartCoroutine(EnsureVisibleCoroutine());
        }

        private System.Collections.IEnumerator EnsureVisibleCoroutine()
        {
            yield return new WaitForSecondsRealtime(1.5f);
            if (_rootCanvasGroup != null && _rootCanvasGroup.alpha < 0.5f)
            {
                Debug.LogWarning("[MarketRecapUI] CanvasGroup still invisible after 1.5s! Forcing alpha=1.");
                _rootCanvasGroup.alpha = 1f;
                _rootCanvasGroup.blocksRaycasts = true;
                _rootCanvasGroup.interactable = true;
            }

            // DOTween sequence may never complete — force button interactable after safety delay
            yield return new WaitForSecondsRealtime(1f);
            if (_continueButton != null && !_continueButton.interactable)
            {
                Debug.LogWarning("[MarketRecapUI] DOTween OnComplete never fired — forcing button interactable.");
                _continueButton.interactable = true;
            }
        }

        /// <summary>
        /// Hides the recap screen with fade out.
        /// </summary>
        public void Hide()
        {
            AnimateOut();
        }

        #endregion

        #region Sequence Builder

        private Sequence BuildRecapSequence()
        {
            Sequence seq = DOTween.Sequence();

            // ── t=0.0: Overlay fade in ──────────────────────────────────
            if (_rootCanvasGroup != null)
            {
                _rootCanvasGroup.alpha = 0f;
                _rootCanvasGroup.blocksRaycasts = true;
                _rootCanvasGroup.interactable = true;
                seq.Insert(0f,
                    DOTween.To(() => _rootCanvasGroup.alpha, a => _rootCanvasGroup.alpha = a, 1f, _fadeInDuration)
                           .SetEase(Ease.OutCubic));
            }

            // Panel scale pop
            if (_panelRect != null)
            {
                _panelRect.localScale = Vector3.one * 0.85f;
                seq.Insert(0f,
                    _panelRect.DOScale(Vector3.one, 0.35f).SetEase(Ease.OutBack));
            }

            seq.InsertCallback(0f, () => HapticsManager.Medium());

            // ── t=0.2: Title slam from top ──────────────────────────────
            if (_titleRect != null && _titleText != null)
            {
                _titleText.gameObject.SetActive(true);
                Vector2 titleEnd = _titleRect.anchoredPosition;
                _titleRect.anchoredPosition = titleEnd + Vector2.up * 300f;

                seq.Insert(_titleDelay,
                    DOTween.To(() => _titleRect.anchoredPosition,
                               v => _titleRect.anchoredPosition = v,
                               titleEnd, 0.4f)
                           .SetEase(Ease.OutBounce));

                seq.Insert(_titleDelay + 0.35f,
                    _titleRect.DOPunchScale(Vector3.one * 0.12f, 0.25f, 2, 0.5f));

                seq.InsertCallback(_titleDelay + 0.3f, () =>
                {
                    PlaySFX(_sfxTitleSlam, 1f, 1f);
                    HapticsManager.Light();
                });
            }

            // ── t=0.5: Reason text elastic pop ─────────────────────────
            if (_reasonText != null)
            {
                _reasonText.gameObject.SetActive(true);
                _reasonText.transform.localScale = Vector3.zero;

                seq.Insert(_reasonDelay,
                    _reasonText.transform.DOScale(Vector3.one, 0.45f)
                                         .SetEase(Ease.OutElastic));

                // Color flash for "Panier plein!"
                if (_endReason == MarketEndReason.BasketFull)
                {
                    seq.InsertCallback(_reasonDelay + 0.3f, () =>
                    {
                        _reasonText.color = _completeColor;
                        GameEvents.Publish(new GameEvents.ScreenFlashEvent
                        {
                            FlashColor = new Color(0.2f, 0.85f, 0.3f, 1f),
                            Alpha = 0.15f,
                            Duration = 0.15f
                        });
                    });
                }
            }

            // ── t=0.7+: Ingredient rows stagger ────────────────────────
            // Split into recipe ingredients vs gaspillage (waste)
            float itemTime = _itemsStartDelay;
            if (_basketManager != null && _ingredientItemPrefab != null && _ingredientListContainer != null)
            {
                var allCounts = _basketManager.GetAllCounts();

                // Separate recipe vs waste ingredients
                var recipeItems = new List<KeyValuePair<string, int>>();
                var wasteItems = new List<KeyValuePair<string, int>>();

                foreach (var kvp in allCounts)
                {
                    if (_recipeIngredients != null && _recipeIngredients.Contains(kvp.Key))
                        recipeItems.Add(kvp);
                    else
                        wasteItems.Add(kvp);
                }

                // Sort each group: highest count first
                recipeItems = recipeItems.OrderByDescending(kvp => kvp.Value).ToList();
                wasteItems = wasteItems.OrderByDescending(kvp => kvp.Value).ToList();

                int rowIndex = 0;

                // ── Section: Recette ──
                if (_recipeIngredients != null && recipeItems.Count > 0)
                {
                    var headerGO = CreateSectionHeader("Recette", _goodColor);
                    if (headerGO != null)
                    {
                        AppendItemAnimation(seq, headerGO, 0, itemTime + rowIndex * _itemStagger, rowIndex);
                        rowIndex++;
                    }
                }

                foreach (var kvp in recipeItems)
                {
                    float t = itemTime + rowIndex * _itemStagger;
                    var itemGO = CreateIngredientItem(kvp.Key, kvp.Value, false);
                    if (itemGO != null)
                    {
                        AppendItemAnimation(seq, itemGO, kvp.Value, t, rowIndex);
                        rowIndex++;
                    }
                }

                // ── Section: Gaspillage ──
                if (_recipeIngredients != null && wasteItems.Count > 0)
                {
                    var headerGO = CreateSectionHeader("Gaspillage", _warningColor);
                    if (headerGO != null)
                    {
                        AppendItemAnimation(seq, headerGO, 0, itemTime + rowIndex * _itemStagger, rowIndex);
                        rowIndex++;
                    }
                }

                foreach (var kvp in wasteItems)
                {
                    float t = itemTime + rowIndex * _itemStagger;
                    // Only mark as waste when we have recipe info to compare against
                    bool markAsWaste = _recipeIngredients != null && _recipeIngredients.Count > 0;
                    var itemGO = CreateIngredientItem(kvp.Key, kvp.Value, markAsWaste);
                    if (itemGO != null)
                    {
                        AppendItemAnimation(seq, itemGO, kvp.Value, t, rowIndex);
                        rowIndex++;
                    }
                }

                // ── Summary row ──
                float summaryTime = itemTime + rowIndex * _itemStagger + 0.15f;
                int total = _basketManager.GetTotalCount();

                if (_totalText != null && _totalRect != null)
                {
                    _totalText.text = $"TOTAL: {total}/24";
                    _totalText.fontStyle = FontStyles.Bold;
                    _totalText.color = total >= 24 ? _completeColor : _warningColor;
                    _totalText.gameObject.SetActive(true);
                    _totalRect.localScale = Vector3.zero;

                    // Elastic pop + punch
                    seq.Insert(summaryTime,
                        _totalRect.DOScale(Vector3.one, 0.4f).SetEase(Ease.OutBack));
                    seq.Insert(summaryTime + 0.4f,
                        _totalRect.DOPunchScale(Vector3.one * 0.15f, 0.3f, 2, 0.5f));

                    if (total >= 24)
                    {
                        seq.InsertCallback(summaryTime + 0.2f, () =>
                        {
                            PlaySFX(_sfxComplete, 1f, 1f);
                            HapticsManager.Success();
                        });
                    }

                    itemTime = summaryTime + 0.5f;
                }
                else
                {
                    // Fallback: create summary as spawned item
                    var summaryGO = CreateSummaryItem(total);
                    if (summaryGO != null)
                    {
                        AppendItemAnimation(seq, summaryGO, total, summaryTime, rowIndex);
                        if (total >= 24)
                        {
                            seq.InsertCallback(summaryTime + 0.2f, () =>
                            {
                                PlaySFX(_sfxComplete, 1f, 1f);
                                HapticsManager.Success();
                            });
                        }
                    }
                    itemTime = summaryTime + _itemStagger + 0.3f;
                }

                itemTime += _buttonExtraDelay;
            }
            else
            {
                itemTime = _itemsStartDelay + 0.5f;
            }

            // ── Button slide in ─────────────────────────────────────────
            if (_continueButton != null && _continueButtonRect != null)
            {
                _continueButton.interactable = false;
                _continueButton.gameObject.SetActive(true);

                Vector2 btnEnd = _continueButtonRect.anchoredPosition;
                _continueButtonRect.anchoredPosition = btnEnd + Vector2.down * 200f;
                _continueButtonRect.localScale = Vector3.one;

                seq.Insert(itemTime,
                    DOTween.To(() => _continueButtonRect.anchoredPosition,
                               v => _continueButtonRect.anchoredPosition = v,
                               btnEnd, 0.4f)
                           .SetEase(Ease.OutBack));

                // Pulse to attract attention + enable button
                seq.InsertCallback(itemTime + 0.5f, () =>
                {
                    TweenPresets.StartPulse(_continueButtonRect, 0.03f, 0.8f);
                    if (_continueButton != null)
                    {
                        _continueButton.interactable = true;
                        Debug.Log("[MarketRecapUI] Button enabled via slide-in callback");
                    }
                });
            }

            // Enable button and CanvasGroup interaction at the end
            seq.OnComplete(() =>
            {
                Debug.Log("[MarketRecapUI] Sequence OnComplete fired — enabling button");
                if (_rootCanvasGroup != null)
                {
                    _rootCanvasGroup.blocksRaycasts = true;
                    _rootCanvasGroup.interactable = true;
                }
                if (_continueButton != null) _continueButton.interactable = true;
            });

            // Safety: ensure button becomes interactable even if DOTween sequence stalls
            seq.InsertCallback(itemTime + 1.5f, () =>
            {
                if (_continueButton != null && !_continueButton.interactable)
                {
                    Debug.LogWarning("[MarketRecapUI] Safety callback — forcing button interactable");
                    _continueButton.interactable = true;
                }
            });

            seq.SetAutoKill(true);
            seq.SetUpdate(true);
            return seq;
        }

        #endregion

        #region Item Animation

        private void AppendItemAnimation(Sequence seq, GameObject itemGO, int count,
            float time, int rowIndex)
        {
            var itemRect = itemGO.GetComponent<RectTransform>();
            var itemCG = itemGO.GetComponent<CanvasGroup>();
            if (itemCG == null) itemCG = itemGO.AddComponent<CanvasGroup>();

            // Start: invisible + small scale (position managed by LayoutGroup, don't tween it)
            itemCG.alpha = 0f;
            itemRect.localScale = Vector3.one * 0.5f;
            itemGO.SetActive(true);

            // Fade in + scale pop (no anchoredPosition tween — LayoutGroup controls position)
            seq.Insert(time,
                DOTween.To(() => itemCG.alpha, a => itemCG.alpha = a, 1f, 0.25f)
                       .SetEase(Ease.OutCubic));
            seq.Insert(time,
                itemRect.DOScale(Vector3.one, 0.35f).SetEase(Ease.OutBack));

            // Count text animation: animate from 0 to final count
            var countText = itemGO.transform.Find("CountText")?.GetComponent<TextMeshProUGUI>();
            if (countText != null && count > 0)
            {
                string suffix = "/8";
                // Check if this is the summary row
                var nameText = itemGO.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
                if (nameText != null && nameText.text == "TOTAL")
                    suffix = "/24";

                int currentVal = 0;
                int targetVal = count;
                string sfx = suffix;
                seq.Insert(time + 0.15f,
                    DOTween.To(() => currentVal,
                               x =>
                               {
                                   currentVal = x;
                                   countText.text = $"{x}{sfx}";
                               },
                               targetVal, 0.3f + count * 0.02f)
                           .SetEase(Ease.OutCubic));

                // Punch on count complete if full
                if ((suffix == "/8" && count >= 8) || (suffix == "/24" && count >= 24))
                {
                    seq.Insert(time + 0.5f,
                        itemRect.DOPunchScale(Vector3.one * 0.08f, 0.2f, 1, 0.5f));
                }
            }

            // Light haptic per row + subtle pitch escalation on SFX
            float pitch = 1f + rowIndex * 0.04f;
            seq.InsertCallback(time + 0.1f, () =>
            {
                PlaySFX(_sfxItemReveal, 0.4f, pitch);
                HapticsManager.Light();
            });
        }

        #endregion

        #region Ingredient Display

        private GameObject CreateIngredientItem(string ingredientName, int count, bool isWaste = false)
        {
            if (_ingredientItemPrefab == null || _ingredientListContainer == null)
                return null;

            GameObject itemObj = Instantiate(_ingredientItemPrefab, _ingredientListContainer);
            _spawnedItems.Add(itemObj);
            itemObj.SetActive(false);

            // Waste items are visually dimmed
            float wasteAlpha = isWaste ? 0.5f : 1f;

            // Set ingredient icon from TileSpriteConfig
            var iconImage = itemObj.transform.Find("IconImage")?.GetComponent<Image>();
            if (iconImage != null && _tileSpriteConfig != null)
            {
                var spriteData = _tileSpriteConfig.GetSpriteData(ingredientName);
                if (spriteData != null && spriteData.sprite != null)
                {
                    iconImage.sprite = spriteData.sprite;
                    iconImage.color = isWaste ? new Color(1f, 1f, 1f, wasteAlpha) : Color.white;
                    iconImage.preserveAspect = true;
                }
                else
                {
                    iconImage.color = new Color(1f, 1f, 1f, 0.3f);
                }
            }

            var nameText = itemObj.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
            var countText = itemObj.transform.Find("CountText")?.GetComponent<TextMeshProUGUI>();
            var statusText = itemObj.transform.Find("StatusText")?.GetComponent<TextMeshProUGUI>();

            // Use displayName from config if available, else fallback to raw name
            if (nameText != null)
            {
                string displayName = ingredientName;
                if (_tileSpriteConfig != null)
                {
                    var spriteData = _tileSpriteConfig.GetSpriteData(ingredientName);
                    if (spriteData != null && !string.IsNullOrEmpty(spriteData.displayName))
                        displayName = spriteData.displayName;
                }
                nameText.text = displayName;
                if (isWaste)
                    nameText.alpha = wasteAlpha;
            }

            if (countText != null)
            {
                countText.text = "0/8"; // Starts at 0, will animate up

                if (isWaste)
                {
                    // Waste ingredients always shown in warning/dim color
                    countText.color = new Color(_warningColor.r, _warningColor.g, _warningColor.b, wasteAlpha);
                }
                else if (count == 0)
                    countText.color = _missingColor;
                else if (count < _warningThreshold)
                    countText.color = _warningColor;
                else
                    countText.color = _goodColor;
            }

            if (statusText != null)
            {
                if (isWaste)
                {
                    statusText.text = "Perdu";
                    statusText.color = new Color(_warningColor.r, _warningColor.g, _warningColor.b, wasteAlpha);
                }
                else if (count == 0)
                {
                    statusText.text = "Manquant!";
                    statusText.color = _missingColor;
                }
                else if (count < _warningThreshold)
                {
                    statusText.text = "Faible";
                    statusText.color = _warningColor;
                }
                else if (count >= 8)
                {
                    statusText.text = "Complet";
                    statusText.color = _completeColor;
                }
                else
                {
                    statusText.text = "OK";
                    statusText.color = _goodColor;
                }
            }

            return itemObj;
        }

        /// <summary>
        /// Creates a section header label (e.g. "Recette", "Gaspillage") in the ingredient list.
        /// Reuses the ingredient item prefab but only shows the name text as a header.
        /// </summary>
        private GameObject CreateSectionHeader(string title, Color color)
        {
            if (_ingredientItemPrefab == null || _ingredientListContainer == null)
                return null;

            GameObject itemObj = Instantiate(_ingredientItemPrefab, _ingredientListContainer);
            _spawnedItems.Add(itemObj);
            itemObj.SetActive(false);

            // Hide icon, count, and status — only show name as section header
            var iconImage = itemObj.transform.Find("IconImage")?.GetComponent<Image>();
            if (iconImage != null) iconImage.color = Color.clear;

            var countText = itemObj.transform.Find("CountText")?.GetComponent<TextMeshProUGUI>();
            if (countText != null) countText.text = "";

            var statusText = itemObj.transform.Find("StatusText")?.GetComponent<TextMeshProUGUI>();
            if (statusText != null) statusText.text = "";

            var nameText = itemObj.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
            if (nameText != null)
            {
                nameText.text = $"── {title} ──";
                nameText.color = color;
                nameText.fontStyle = FontStyles.Bold;
                nameText.fontSize = nameText.fontSize * 0.85f;
            }

            return itemObj;
        }

        private GameObject CreateSummaryItem(int total)
        {
            if (_ingredientItemPrefab == null || _ingredientListContainer == null)
                return null;

            GameObject itemObj = Instantiate(_ingredientItemPrefab, _ingredientListContainer);
            _spawnedItems.Add(itemObj);
            itemObj.SetActive(false);

            var nameText = itemObj.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
            var countText = itemObj.transform.Find("CountText")?.GetComponent<TextMeshProUGUI>();

            if (nameText != null)
            {
                nameText.text = "TOTAL";
                nameText.fontStyle = FontStyles.Bold;
            }

            if (countText != null)
            {
                countText.text = "0/24";
                countText.fontStyle = FontStyles.Bold;
                countText.color = total >= 24 ? _completeColor : _warningColor;
            }

            return itemObj;
        }

        private void ClearIngredientList()
        {
            // Destroy ONLY the rows this class spawned. The old blanket sweep
            // over every child of the container also destroyed designer-placed
            // prefab content (headers, spacers, in-scene item templates) on the
            // first recap — and then Instantiate on the destroyed template threw.
            foreach (var item in _spawnedItems)
            {
                if (item != null) Destroy(item);
            }
            _spawnedItems.Clear();
        }

        #endregion

        #region Animation Helpers

        private void HideAllElements()
        {
            if (_rootCanvasGroup != null) _rootCanvasGroup.alpha = 0f;

            if (_titleText != null) _titleText.gameObject.SetActive(false);
            if (_reasonText != null) _reasonText.gameObject.SetActive(false);
            if (_totalText != null) _totalText.gameObject.SetActive(false);

            if (_continueButton != null)
            {
                _continueButton.gameObject.SetActive(false);
                _continueButton.interactable = false;
            }
        }

        private void PrepareTexts()
        {
            if (_titleText != null)
                _titleText.text = "Marché Terminé";

            if (_reasonText != null)
                _reasonText.text = GetReasonText(_endReason);
        }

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

        private void PlaySFX(AudioClip clip, float volume, float pitch)
        {
            if (clip == null) return;
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(clip, volume, 5, pitch);
        }

        private void KillSequence()
        {
            if (_masterSequence != null && _masterSequence.IsActive())
            {
                _masterSequence.Kill();
            }
            _masterSequence = null;

            // Kill the canvas-group fade tween created by AnimateOut so its OnComplete
            // doesn't fire on a destroyed CanvasGroup.
            if (_rootCanvasGroup != null) DOTween.Kill(_rootCanvasGroup);

            if (_panelRect != null) _panelRect.DOKill();
            if (_titleRect != null) _titleRect.DOKill();
            if (_continueButtonRect != null)
            {
                TweenPresets.StopPulse(_continueButtonRect);
                _continueButtonRect.DOKill();
            }
            if (_reasonText != null) _reasonText.transform.DOKill();
            if (_totalRect != null) _totalRect.DOKill();

            // Kill any per-row tweens still alive on spawned items (count lerp, scale pop).
            for (int i = 0; i < _spawnedItems.Count; i++)
            {
                var item = _spawnedItems[i];
                if (item == null) continue;
                item.transform.DOKill();
                var rect = item.transform as RectTransform;
                if (rect != null) rect.DOKill();
            }
        }

        private void AnimateOut()
        {
            _recapVisible = false;
            KillSequence();

            if (_continueButton != null) _continueButton.interactable = false;
            if (_continueButtonRect != null) TweenPresets.StopPulse(_continueButtonRect);

            var cg = _rootCanvasGroup != null ? _rootCanvasGroup : GetComponent<CanvasGroup>();
            if (cg != null)
            {
                // Immediately stop blocking raycasts so screens underneath are clickable
                cg.blocksRaycasts = false;
                cg.interactable = false;

                // SetTarget makes this tween killable by KillSequence's
                // DOTween.Kill(_rootCanvasGroup) — an untargeted DOTween.To was
                // unreachable, so its OnComplete could fire on destroyed objects
                // after a scene unload (MissingReferenceException).
                DOTween.To(() => cg.alpha, a => cg.alpha = a, 0f, 0.2f)
                       .SetTarget(cg)
                       .SetEase(Ease.InCubic)
                       .SetUpdate(true)
                       .OnComplete(() =>
                       {
                           ClearIngredientList();
                           gameObject.SetActive(false);
                       });

                // Safety: deactivate even if DOTween OnComplete never fires
                StartCoroutine(DeactivateAfterDelay(0.5f));
            }
            else
            {
                ClearIngredientList();
                gameObject.SetActive(false);
            }
        }

        private System.Collections.IEnumerator DeactivateAfterDelay(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (gameObject.activeSelf)
            {
                ClearIngredientList();
                gameObject.SetActive(false);
            }
        }

        #endregion

        #region Event Handlers

        private void OnContinueClicked()
        {
            Debug.Log("[MarketRecapUI] Continue clicked - transitioning to Kitchen phase");

            // Button press feedback
            if (_continueButtonRect != null)
                TweenPresets.PunchScale(_continueButtonRect, 0.15f);
            HapticsManager.Light();

            var marketManager = FindFirstObjectByType<MarketGameManager>(FindObjectsInactive.Include);
            if (marketManager != null)
            {
                Debug.Log("[MarketRecapUI] Found MarketGameManager, invoking OnRecapContinueClicked...");
                AnimateOut();
                // Delay the callback slightly so the fade-out is visible.
                // Capture marketManager and re-check it in the callback — the scene
                // can unload during the 0.25s delay on slow devices.
                var capturedManager = marketManager;
                DOVirtual.DelayedCall(0.25f, () =>
                {
                    if (capturedManager != null)
                        capturedManager.OnRecapContinueClicked?.Invoke();
                }).SetUpdate(true);
            }
            else
            {
                Debug.LogError("[MarketRecapUI] MarketGameManager NOT FOUND! Cannot transition to kitchen.");
                AnimateOut();
            }
        }

        #endregion
    }
}
