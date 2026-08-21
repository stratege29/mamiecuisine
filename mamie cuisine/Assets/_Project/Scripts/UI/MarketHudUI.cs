using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Core;
using MamieCuisine.Economy;
using MamieCuisine.Utils;
using MamieCuisine.Gameplay;

namespace MamieCuisine.UI
{
    /// <summary>
    /// HUD orchestrator for the Market phase.
    /// Layout: basket top-bar below header, moves counter top-center, power-ups bottom.
    /// Uses CanvasGroup for visibility so event subscriptions remain active when hidden.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class MarketHudUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Sub-Components")]
        [SerializeField] private BasketUI _basketUI;
        [SerializeField] private PowerUpSlotsHUD _powerUpSlotsHUD;

        [Header("Ingredients Counter (replaces moves)")]
        [SerializeField] private TextMeshProUGUI _movesText;   // large count "24"
        [SerializeField] private TextMeshProUGUI _movesLabel;  // small "INGRÉDIENTS"

        [Header("Cauris Display")]
        [SerializeField] private TextMeshProUGUI _caurisText;
        [SerializeField] private TextMeshProUGUI _caurisLabel;

        [Header("Legacy — assign old budget objects to auto-hide them")]
        [Tooltip("Drag any old BudgetText / BudgetUI / MovesText GameObjects here.")]
        [SerializeField] private GameObject[] _legacyBudgetObjects;

        [Header("Controls")]
        [SerializeField] private Button _pauseButton;

        [Header("Basket Top Bar Layout")]
        [Tooltip("Distance from the top of the safe area (below header bar).")]
        [SerializeField] private float _basketTopOffset = 94f;
        [Tooltip("Height of the basket bar.")]
        [SerializeField] private float _basketBarHeight = 120f;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Private State

        private CanvasGroup _canvasGroup;
        private int _remainingIngredients;
        private const int BASKET_TOTAL_CAP = GameConstants.MARKET_CAP_TOTAL;
        private bool _isVisible;
        private int _lastCaurisBalance = -1;
        private GameObject _mamieHudDisplay;

        /// <summary>Top safe area inset in canvas units (notch, status bar).</summary>
        private float _safeAreaTopInset;
        /// <summary>Left safe area inset in canvas units.</summary>
        private float _safeAreaLeftInset;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null)
                _canvasGroup = gameObject.AddComponent<CanvasGroup>();

            if (_pauseButton != null)
                _pauseButton.onClick.AddListener(OnPauseButtonClicked);

            gameObject.SetActive(true);
            Hide();
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);
            GameEvents.Subscribe<GameEvents.IngredientCollectedEvent>(OnIngredientCollected);
            GameEvents.Subscribe<GameEvents.CaurisChangedEvent>(OnCaurisChanged);
            GameEvents.Subscribe<GameEvents.TutorialStepChangedEvent>(OnTutorialStepChanged);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);
            GameEvents.Unsubscribe<GameEvents.IngredientCollectedEvent>(OnIngredientCollected);
            GameEvents.Unsubscribe<GameEvents.CaurisChangedEvent>(OnCaurisChanged);
            GameEvents.Unsubscribe<GameEvents.TutorialStepChangedEvent>(OnTutorialStepChanged);
        }

        private void Start()
        {
            ComputeSafeAreaInsets();
            HideLegacyBudgetObjects();
            SetupBasketTopBar();
            SetupMovesCounter();
            SetupCaurisCounter();
            SetupMamieDisplay();
        }

        private void Update()
        {
            if (!_isVisible || _caurisText == null) return;

            int balance = CaurisManager.Balance;
            if (balance != _lastCaurisBalance)
            {
                _lastCaurisBalance = balance;
                _caurisText.text = balance.ToString();
            }
        }

        private void OnDestroy()
        {
            if (_pauseButton != null)
                _pauseButton.onClick.RemoveListener(OnPauseButtonClicked);
        }

        #endregion

        #region Public API

        public void Show()
        {
            if (_isVisible) return;
            _isVisible = true;

            if (!gameObject.activeSelf)
                gameObject.SetActive(true);

            if (_canvasGroup == null)
                _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 1f;
                _canvasGroup.interactable = true;
                _canvasGroup.blocksRaycasts = true;
            }

            EnsurePowerUpSlotsHUD();
            if (_powerUpSlotsHUD != null)
                _powerUpSlotsHUD.gameObject.SetActive(true);

            // Refresh cauris display with current balance
            UpdateCaurisDisplay(CaurisManager.Balance);

            // Reset the ingredient counter for the new market phase — it was
            // only initialized once per scene, so a second market (retry/next
            // level) showed the previous run's leftover value (usually 0).
            _remainingIngredients = BASKET_TOTAL_CAP;
            UpdateIngredientsDisplay();

            if (_enableDebugLogs)
                Debug.Log("[MarketHudUI] HUD shown");
        }

        public void Hide()
        {
            _isVisible = false;

            if (_canvasGroup == null)
                _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 0f;
                _canvasGroup.interactable = false;
                _canvasGroup.blocksRaycasts = false;
            }

            if (_enableDebugLogs)
                Debug.Log("[MarketHudUI] HUD hidden");
        }

        #endregion

        #region Event Handlers

        private void OnGameStateChanged(GameEvents.GameStateChangedEvent evt)
        {
            // Ignore pause transitions — HUD stays visible while paused
            if (evt.NewState == GameState.Paused || evt.PreviousState == GameState.Paused)
                return;

            if (evt.NewState == GameState.Market)
                Show();
            else if (evt.PreviousState == GameState.Market)
                Hide();
        }

        private void OnIngredientCollected(GameEvents.IngredientCollectedEvent evt)
        {
            _remainingIngredients = BASKET_TOTAL_CAP - evt.TotalCollected;
            UpdateIngredientsDisplay();
        }

        private void OnCaurisChanged(GameEvents.CaurisChangedEvent evt)
        {
            UpdateCaurisDisplay(evt.NewBalance);
        }

        private void OnPauseButtonClicked()
        {
            GameEvents.Publish(new GameEvents.PauseStateChangedEvent { IsPaused = true });
        }

        private void OnTutorialStepChanged(GameEvents.TutorialStepChangedEvent evt)
        {
            if (_mamieHudDisplay == null) return;

            // Hide Live2D Mamie during tutorial (TutorialOverlayUI has its own portrait)
            bool tutorialActive = evt.StepIndex >= 0;
            _mamieHudDisplay.SetActive(!tutorialActive);
        }

        #endregion

        #region Layout Setup

        /// <summary>
        /// Converts the device safe area into canvas-space insets so UI elements
        /// can be offset correctly on notched / punch-hole devices.
        /// </summary>
        private void ComputeSafeAreaInsets()
        {
            Rect safeArea = Screen.safeArea;
            float screenW = Screen.width;
            float screenH = Screen.height;

            // Fraction of screen that is unsafe at the top and left
            float topFraction  = 1f - (safeArea.yMax / screenH);
            float leftFraction = safeArea.xMin / screenW;

            // Convert to canvas units using the Canvas' reference resolution
            var canvas = GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                var scaler = canvas.GetComponent<CanvasScaler>();
                if (scaler != null)
                {
                    Vector2 refRes = scaler.referenceResolution;
                    _safeAreaTopInset  = topFraction  * refRes.y;
                    _safeAreaLeftInset = leftFraction * refRes.x;
                }
                else
                {
                    // Fallback: use pixel values
                    _safeAreaTopInset  = screenH - safeArea.yMax;
                    _safeAreaLeftInset = safeArea.xMin;
                }
            }
            else
            {
                _safeAreaTopInset  = screenH - safeArea.yMax;
                _safeAreaLeftInset = safeArea.xMin;
            }

            if (_enableDebugLogs)
                Debug.Log($"[MarketHudUI] Safe area insets — top={_safeAreaTopInset:F0}px, left={_safeAreaLeftInset:F0}px (safeArea={safeArea})");
        }

        /// <summary>Hide all legacy budget GameObjects (array — supports any number).</summary>
        private void HideLegacyBudgetObjects()
        {
            if (_legacyBudgetObjects == null) return;
            foreach (var go in _legacyBudgetObjects)
            {
                if (go != null)
                {
                    go.SetActive(false);
                    if (_enableDebugLogs)
                        Debug.Log($"[MarketHudUI] Hidden legacy: {go.name}");
                }
            }
        }

        /// <summary>
        /// Anchors the basket panel below the header bar.
        /// The MarketThemeInstaller will override positioning later, but this
        /// provides a sensible default.
        /// </summary>
        private void SetupBasketTopBar()
        {
            if (_basketUI == null)
            {
                Debug.LogWarning("[MarketHudUI] SetupBasketTopBar: _basketUI is NULL!");
                return;
            }

            var rect = _basketUI.GetComponent<RectTransform>();
            if (rect == null)
            {
                Debug.LogWarning("[MarketHudUI] SetupBasketTopBar: RectTransform is NULL!");
                return;
            }

            // BasketUI lives inside the SafeArea container — SafeAreaHandler on that parent
            // already accounts for the notch. Position the basket directly below the 90px
            // header (no extra safeTop offset, otherwise the inset is double-applied on iOS).
            rect.anchorMin        = new Vector2(0.03f, 1f);
            rect.anchorMax        = new Vector2(0.97f, 1f);
            rect.pivot            = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -90f);
            rect.sizeDelta        = new Vector2(0f, 140f);
        }

        /// <summary>
        /// Builds a compact ingredients counter (large number + small label) at top-center
        /// if _movesText is not already wired in the Inspector.
        /// Shows remaining ingredients to buy (counts down from 24 to 0).
        /// </summary>
        private void SetupMovesCounter()
        {
            _remainingIngredients = BASKET_TOTAL_CAP;

            // If already wired in Inspector, just update the label text
            if (_movesText != null)
            {
                _movesText.text = BASKET_TOTAL_CAP.ToString();
                if (_movesLabel != null)
                    _movesLabel.text = "INGRÉDIENTS";
                return;
            }

            var containerGO = new GameObject("IngredientsCounter");
            containerGO.transform.SetParent(transform, false);

            var cRect = containerGO.AddComponent<RectTransform>();
            cRect.anchorMin        = new Vector2(0.3f, 1f);
            cRect.anchorMax        = new Vector2(0.7f, 1f);
            cRect.pivot            = new Vector2(0.5f, 1f);
            cRect.anchoredPosition = new Vector2(0f, -12f - _safeAreaTopInset);
            cRect.sizeDelta        = new Vector2(0f, 80f);

            var vlg = containerGO.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment       = TextAnchor.UpperCenter;
            vlg.spacing              = 0f;
            vlg.childControlWidth    = true;
            vlg.childControlHeight   = false;
            vlg.childForceExpandWidth = true;

            // Big number
            var numGO = new GameObject("IngredientsNumber");
            numGO.transform.SetParent(containerGO.transform, false);
            numGO.AddComponent<LayoutElement>().preferredHeight = 52f;
            _movesText = numGO.AddComponent<TextMeshProUGUI>();
            _movesText.text          = BASKET_TOTAL_CAP.ToString();
            _movesText.alignment     = TextAlignmentOptions.Center;
            UITypography.ApplyImpact(_movesText, UITypography.Size.DisplaySmall);
            _movesText.fontStyle     = FontStyles.Bold;
            _movesText.color         = Color.white;
            _movesText.raycastTarget = false;

            // Small label
            var lblGO = new GameObject("IngredientsLabel");
            lblGO.transform.SetParent(containerGO.transform, false);
            lblGO.AddComponent<LayoutElement>().preferredHeight = 20f;
            _movesLabel = lblGO.AddComponent<TextMeshProUGUI>();
            _movesLabel.text          = "INGRÉDIENTS";
            _movesLabel.alignment     = TextAlignmentOptions.Center;
            UITypography.ApplyPrimary(_movesLabel, UITypography.Size.CaptionSmall);
            _movesLabel.color         = new Color(1f, 1f, 1f, 0.7f);
            _movesLabel.raycastTarget = false;
        }

        private void UpdateIngredientsDisplay()
        {
            if (_movesText != null)
            {
                _movesText.text  = _remainingIngredients.ToString();
                _movesText.color = _remainingIngredients <= 5
                    ? new Color(0.2f, 0.9f, 0.3f) // green when close to full basket
                    : Color.white;
            }
        }

        /// <summary>
        /// Finds the CaurisText TMP in the HeaderBar > CaurisSection hierarchy.
        /// Falls back to searching all children by name "CaurisText".
        /// </summary>
        private void SetupCaurisCounter()
        {
            // Always auto-find: the Inspector reference may point to wrong object
            _caurisText = FindCaurisTextInChildren();

            if (_caurisText != null)
            {
                _caurisText.text = CaurisManager.Balance.ToString();
                _lastCaurisBalance = CaurisManager.Balance;

                // Apply cauris icon sprite from Resources to the sibling CaurisIcon
                var caurisSprite = Resources.Load<Sprite>("MarketTheme/Icon_Cauris_Gold");
                if (caurisSprite != null)
                {
                    var iconTransform = _caurisText.transform.parent?.Find("CaurisIcon");
                    if (iconTransform != null)
                    {
                        var iconImg = iconTransform.GetComponent<Image>();
                        if (iconImg != null)
                        {
                            iconImg.sprite = caurisSprite;
                            iconImg.color = Color.white;
                            iconImg.preserveAspect = true;
                        }
                        var iconRect = iconTransform.GetComponent<RectTransform>();
                        if (iconRect != null)
                            iconRect.sizeDelta = new Vector2(36f, 36f);
                    }
                    _caurisText.fontSize = 28f;
                    _caurisText.fontStyle = FontStyles.Bold;
                }

                Debug.Log($"[MarketHudUI] Found CaurisText: {_caurisText.gameObject.name}, init balance={CaurisManager.Balance}");
                return;
            }

            Debug.LogWarning("[MarketHudUI] CaurisText not found in children. Creating runtime counter.");

            var containerGO = new GameObject("CaurisCounter");
            containerGO.transform.SetParent(transform, false);

            var cRect = containerGO.AddComponent<RectTransform>();
            cRect.anchorMin        = new Vector2(0f, 1f);
            cRect.anchorMax        = new Vector2(0f, 1f);
            cRect.pivot            = new Vector2(0f, 1f);
            cRect.anchoredPosition = new Vector2(12f + _safeAreaLeftInset, -12f - _safeAreaTopInset);
            cRect.sizeDelta        = new Vector2(140f, 56f);

            // Add cauris icon from Resources
            var caurisIcon = Resources.Load<Sprite>("MarketTheme/Icon_Cauris_Gold");
            if (caurisIcon != null)
            {
                var iconGO = new GameObject("CaurisIcon");
                iconGO.transform.SetParent(containerGO.transform, false);
                var iconRect = iconGO.AddComponent<RectTransform>();
                iconRect.anchorMin = new Vector2(0f, 0.5f);
                iconRect.anchorMax = new Vector2(0f, 0.5f);
                iconRect.pivot = new Vector2(0f, 0.5f);
                iconRect.anchoredPosition = new Vector2(8f, 0f);
                iconRect.sizeDelta = new Vector2(48f, 48f);
                var iconImg = iconGO.AddComponent<Image>();
                iconImg.sprite = caurisIcon;
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
            }

            var bgImage = containerGO.AddComponent<Image>();
            bgImage.color = new Color(0f, 0f, 0f, 0.45f);
            bgImage.raycastTarget = false;

            var vlg = containerGO.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment       = TextAnchor.UpperCenter;
            vlg.spacing              = 0f;
            vlg.childControlWidth    = true;
            vlg.childControlHeight   = false;
            vlg.childForceExpandWidth = true;
            vlg.padding              = new RectOffset(8, 8, 4, 4);

            var numGO = new GameObject("CaurisNumber");
            numGO.transform.SetParent(containerGO.transform, false);
            numGO.AddComponent<LayoutElement>().preferredHeight = 32f;
            _caurisText = numGO.AddComponent<TextMeshProUGUI>();
            _caurisText.text          = CaurisManager.Balance.ToString();
            _caurisText.alignment     = TextAlignmentOptions.Center;
            UITypography.ApplyImpact(_caurisText, UITypography.Size.Title);
            _caurisText.fontStyle     = FontStyles.Bold;
            _caurisText.fontSize      = 36f;
            _caurisText.color         = new Color(1f, 0.85f, 0.3f); // gold
            _caurisText.raycastTarget = false;

            // Label
            var lblGO = new GameObject("CaurisLabel");
            lblGO.transform.SetParent(containerGO.transform, false);
            lblGO.AddComponent<LayoutElement>().preferredHeight = 16f;
            _caurisLabel = lblGO.AddComponent<TextMeshProUGUI>();
            _caurisLabel.text          = "CAURIS";
            _caurisLabel.alignment     = TextAlignmentOptions.Center;
            UITypography.ApplyPrimary(_caurisLabel, UITypography.Size.CaptionSmall);
            _caurisLabel.color         = new Color(1f, 1f, 1f, 0.7f);
            _caurisLabel.raycastTarget = false;
        }

        private void UpdateCaurisDisplay(int balance)
        {
            if (_caurisText != null)
                _caurisText.text = balance.ToString();
        }

        /// <summary>
        /// Searches for a TMP named "CaurisText" inside a "CaurisSection" in children.
        /// </summary>
        private TextMeshProUGUI FindCaurisTextInChildren()
        {
            // Search for CaurisSection > CaurisText in all descendants
            var allTMP = GetComponentsInChildren<TextMeshProUGUI>(true);
            foreach (var tmp in allTMP)
            {
                if (tmp.gameObject.name == "CaurisText" &&
                    tmp.transform.parent != null &&
                    tmp.transform.parent.gameObject.name == "CaurisSection")
                {
                    return tmp;
                }
            }
            // Fallback: any TMP named CaurisText
            foreach (var tmp in allTMP)
            {
                if (tmp.gameObject.name == "CaurisText")
                    return tmp;
            }
            return null;
        }

        private void EnsurePowerUpSlotsHUD()
        {
            if (_powerUpSlotsHUD != null) return;

            _powerUpSlotsHUD = GetComponentInChildren<PowerUpSlotsHUD>(true);
            if (_powerUpSlotsHUD != null) return;

            _powerUpSlotsHUD = PowerUpSlotsHUDFactory.Create(transform);
            Debug.Log("[MarketHudUI] Created PowerUpSlotsHUD at runtime");
        }

        /// <summary>
        /// Creates a RawImage next to the power-up slots to display the Live2D Mamie portrait.
        /// </summary>
        private void SetupMamieDisplay()
        {
            var renderSetup = FindFirstObjectByType<MamieLive2DRenderSetup>();
            if (renderSetup == null) return;

            // Enable the RT camera (it's hidden by default for hostess screens)
            renderSetup.EnableRenderCamera();

            // Build the display next to power-ups (bottom-left)
            var mamieGO = new GameObject("MamieHudDisplay");
            _mamieHudDisplay = mamieGO;
            mamieGO.transform.SetParent(transform, false);

            var rect = mamieGO.AddComponent<RectTransform>();
            rect.anchorMin        = new Vector2(0f, 0f);
            rect.anchorMax        = new Vector2(0f, 0f);
            rect.pivot            = new Vector2(0f, 0f);
            rect.anchoredPosition = new Vector2(12f, 12f);
            rect.sizeDelta        = new Vector2(160f, 220f);

            var rawImage = mamieGO.AddComponent<RawImage>();
            rawImage.raycastTarget = false;

            if (renderSetup.RenderTex != null)
            {
                rawImage.texture = renderSetup.RenderTex;
                Debug.Log("[MarketHudUI] Mamie display wired to RenderTexture");
            }
            else
            {
                StartCoroutine(WaitForMamieRT(rawImage, renderSetup));
            }
        }

        private System.Collections.IEnumerator WaitForMamieRT(RawImage target, MamieLive2DRenderSetup setup)
        {
            for (int i = 0; i < 60; i++)
            {
                yield return null;
                if (setup.RenderTex != null)
                {
                    target.texture = setup.RenderTex;
                    setup.EnableRenderCamera();
                    Debug.Log("[MarketHudUI] Mamie display wired (delayed)");
                    yield break;
                }
            }
            Debug.LogWarning("[MarketHudUI] Could not find MamieLive2D_RT after 60 frames");
        }

        #endregion
    }
}
