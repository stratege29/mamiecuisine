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
    /// HUD orchestrator for the Kitchen and MamieChallenge phases.
    /// Uses CanvasGroup for visibility (NOT SetActive) so events stay subscribed
    /// even when the HUD is hidden. The GameObject must remain active.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class KitchenHudUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Sub-Components")]
        [SerializeField] private RecipeTrackerUI _recipeTrackerUI;
        [SerializeField] private FireGaugeUI _fireGaugeUI;
        [SerializeField] private ActiveBonusUI _activeBonusUI;
        [SerializeField] private PowerUpSlotsHUD _powerUpSlotsHUD;
        [SerializeField] private StarProgressUI _starProgressUI;
        [SerializeField] private MamieBubbleUI _mamieBubbleUI;

        [Header("Header Objective")]
        [SerializeField] [Tooltip("GameObject with TMP or Text showing dish name + dish count (e.g. 'GARBA  2/5')")]
        private GameObject _objectiveLabelGO;

        [Header("Score Display")]
        [SerializeField] private TextMeshProUGUI _scoreText;
        [SerializeField] private TextMeshProUGUI _multiplierText;

        [Header("Cauris Display")]
        [SerializeField] private TextMeshProUGUI _caurisText;
        [SerializeField] private TextMeshProUGUI _caurisLabel;

        [Header("Controls")]
        [SerializeField] private Button _pauseButton;

        [Header("Animation Settings")]
        [SerializeField] private float _scoreCounterSpeed = 500f;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Private State

        private CanvasGroup _canvasGroup;
        private int _displayedScore;
        private int _targetScore;
        private float _currentMultiplier = 1f;
        private int _lastCaurisBalance = -1;
        private bool _isVisible;
        private string _dishName;
        private int _dishTarget;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null)
                _canvasGroup = gameObject.AddComponent<CanvasGroup>();

            if (_pauseButton != null)
                _pauseButton.onClick.AddListener(OnPauseButtonClicked);

            // Auto-attach KitchenThemeInstaller on the parent canvas
            EnsureKitchenThemeInstaller();

            // Ensure the GO is active so OnEnable fires and events get subscribed.
            // Visibility is controlled via CanvasGroup, not SetActive.
            gameObject.SetActive(true);
            Hide();
        }

        private void EnsureKitchenThemeInstaller()
        {
            var canvas = GetComponentInParent<Canvas>();
            Transform target = canvas != null ? canvas.transform : transform;

            if (target.GetComponent<KitchenThemeInstaller>() == null)
                target.gameObject.AddComponent<KitchenThemeInstaller>();
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);
            GameEvents.Subscribe<GameEvents.ScoreChangedEvent>(OnScoreChanged);
            GameEvents.Subscribe<GameEvents.FireGaugeChangedEvent>(OnFireGaugeChanged);
            GameEvents.Subscribe<GameEvents.DishProducedEvent>(OnDishProduced);
            GameEvents.Subscribe<GameEvents.CaurisChangedEvent>(OnCaurisChanged);

            if (_enableDebugLogs)
                Debug.Log("[KitchenHudUI] Subscribed to events");
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);
            GameEvents.Unsubscribe<GameEvents.ScoreChangedEvent>(OnScoreChanged);
            GameEvents.Unsubscribe<GameEvents.FireGaugeChangedEvent>(OnFireGaugeChanged);
            GameEvents.Unsubscribe<GameEvents.DishProducedEvent>(OnDishProduced);
            GameEvents.Unsubscribe<GameEvents.CaurisChangedEvent>(OnCaurisChanged);
        }

        private void Update()
        {
            if (!_isVisible) return;

            // Poll cauris balance
            if (_caurisText != null)
            {
                int balance = CaurisManager.Balance;
                if (balance != _lastCaurisBalance)
                {
                    _lastCaurisBalance = balance;
                    _caurisText.text = balance.ToString();
                }
            }

            if (_displayedScore != _targetScore)
            {
                float previousDisplayed = _displayedScore;
                _displayedScore = (int)Mathf.MoveTowards(_displayedScore, _targetScore, _scoreCounterSpeed * Time.deltaTime);

                if (_displayedScore != (int)previousDisplayed)
                    UpdateScoreDisplay();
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
            Debug.Log($"[BUG][KitchenHudUI] Show() called. wasVisible={_isVisible} frame={Time.frameCount}");
            if (_isVisible) return;
            _isVisible = true;

            // Ensure GO is active (in case it was deactivated externally)
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);

            // Show via CanvasGroup
            if (_canvasGroup == null)
                _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 1f;
                _canvasGroup.interactable = true;
                _canvasGroup.blocksRaycasts = true;
            }

            // Auto-discover or create PowerUpSlotsHUD
            EnsurePowerUpSlotsHUD();
            if (_powerUpSlotsHUD != null)
                _powerUpSlotsHUD.gameObject.SetActive(true);

            // Reset score display
            _displayedScore = 0;
            _targetScore = 0;
            UpdateScoreDisplay();
            UpdateMultiplierDisplay();
            UpdateObjectiveText(0);

            // Init cauris display
            SetupCaurisCounter();
            UpdateCaurisDisplay(CaurisManager.Balance);

            // Mamie portrait next to power-ups
            SetupMamieDisplay();

            if (_enableDebugLogs)
                Debug.Log("[KitchenHudUI] Kitchen HUD shown");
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
                Debug.Log("[KitchenHudUI] Kitchen HUD hidden");
        }

        /// <summary>
        /// Sets the header objective text with dish name and target.
        /// Called by KitchenGameManager after initialization.
        /// </summary>
        public void SetObjective(string dishName, int targetCount)
        {
            _dishName = dishName;
            _dishTarget = targetCount;
            UpdateObjectiveText(0);
        }

        /// <summary>
        /// SendMessage-compatible entry point for SetObjective.
        /// Receives object[] { string dishName, int targetCount }.
        /// </summary>
        public void SetObjectiveFromManager(object[] args)
        {
            if (args == null || args.Length < 2) return;
            string dishName = args[0] as string;
            int targetCount = (int)args[1];
            SetObjective(dishName, targetCount);
        }

        #endregion

        #region Event Handlers

        private void OnDishProduced(GameEvents.DishProducedEvent evt)
        {
            UpdateObjectiveText(evt.TotalProduced);
        }

        private void OnGameStateChanged(GameEvents.GameStateChangedEvent evt)
        {
            // Ignore pause transitions — HUD stays visible while paused
            if (evt.NewState == GameState.Paused || evt.PreviousState == GameState.Paused)
                return;

            if (evt.NewState == GameState.Kitchen)
            {
                Show();
            }
            else if (evt.PreviousState == GameState.Kitchen && evt.NewState != GameState.Kitchen)
            {
                Hide();
            }

            if (_enableDebugLogs)
                Debug.Log($"[KitchenHudUI] GameState changed: {evt.PreviousState} -> {evt.NewState}");
        }

        private void OnScoreChanged(GameEvents.ScoreChangedEvent evt)
        {
            _targetScore = evt.NewScore;

            if (_displayedScore == 0 && evt.PreviousScore == 0)
            {
                _displayedScore = _targetScore;
                UpdateScoreDisplay();
            }

            if (_enableDebugLogs)
                Debug.Log($"[KitchenHudUI] Score changed: {evt.PreviousScore} -> {evt.NewScore} (Delta: {evt.Delta:+#;-#;0})");
        }

        private void OnFireGaugeChanged(GameEvents.FireGaugeChangedEvent evt)
        {
            _currentMultiplier = evt.ScoreMultiplier;
            UpdateMultiplierDisplay();

            if (_enableDebugLogs)
                Debug.Log($"[KitchenHudUI] Fire gauge changed: {evt.FireZone} zone, x{evt.ScoreMultiplier} multiplier");
        }

        private void OnCaurisChanged(GameEvents.CaurisChangedEvent evt)
        {
            UpdateCaurisDisplay(evt.NewBalance);
        }

        private void OnPauseButtonClicked()
        {
            GameEvents.Publish(new GameEvents.PauseStateChangedEvent { IsPaused = true });

            if (_enableDebugLogs)
                Debug.Log("[KitchenHudUI] Pause button clicked - game paused");
        }

        #endregion

        #region Helper Methods

        private void UpdateScoreDisplay()
        {
            if (_scoreText != null)
                _scoreText.text = _displayedScore.ToString();
        }

        private void UpdateMultiplierDisplay()
        {
            if (_multiplierText != null)
            {
                string multiplierStr = _currentMultiplier == Mathf.Floor(_currentMultiplier)
                    ? $"x{_currentMultiplier:F0}"
                    : $"x{_currentMultiplier:F1}";
                _multiplierText.text = multiplierStr;
            }
        }

        private void UpdateObjectiveText(int currentDishes)
        {
            if (string.IsNullOrEmpty(_dishName)) return;

            // Two-line format: big counter on top, smaller dish name below
            string text = $"{currentDishes}/{_dishTarget}\n<size=50%>{_dishName.ToUpper()}</size>";

            // Try assigned reference first
            if (_objectiveLabelGO != null)
            {
                SetTextOnGameObject(_objectiveLabelGO, text);
                return;
            }

            // Auto-find ObjectiveLabel in children
            var found = FindChildRecursive(transform, "ObjectiveLabel");
            if (found != null)
            {
                _objectiveLabelGO = found.gameObject;
                SetTextOnGameObject(_objectiveLabelGO, text);
            }
        }

        /// <summary>
        /// Sets text on a GameObject that may have either TMP or legacy Text.
        /// </summary>
        private static void SetTextOnGameObject(GameObject go, string text)
        {
            // Try legacy Text first
            var legacyText = go.GetComponent<TextMeshProUGUI>();
            if (legacyText != null)
            {
                legacyText.text = text;
                return;
            }

            // Try TMP via reflection (avoids assembly dependency)
            var components = go.GetComponents<Component>();
            foreach (var comp in components)
            {
                if (comp == null) continue;
                var type = comp.GetType();
                if (type.Name == "TextMeshProUGUI" || type.Name == "TMP_Text")
                {
                    var textProp = type.GetProperty("text");
                    if (textProp != null)
                    {
                        textProp.SetValue(comp, text);
                        return;
                    }
                }
            }
        }

        private static Transform FindChildRecursive(Transform parent, string name)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i);
                if (child.name == name) return child;
                var found = FindChildRecursive(child, name);
                if (found != null) return found;
            }
            return null;
        }

        /// <summary>
        /// Finds or builds a cauris counter.
        /// </summary>
        private void SetupCaurisCounter()
        {
            // Auto-find CaurisText in children (CaurisSection > CaurisText)
            var allTMP = GetComponentsInChildren<TextMeshProUGUI>(true);
            foreach (var tmp in allTMP)
            {
                if (tmp.gameObject.name == "CaurisText" &&
                    tmp.transform.parent != null &&
                    tmp.transform.parent.gameObject.name == "CaurisSection")
                {
                    _caurisText = tmp;
                    break;
                }
            }
            if (_caurisText == null)
            {
                foreach (var tmp in allTMP)
                {
                    if (tmp.gameObject.name == "CaurisText")
                    {
                        _caurisText = tmp;
                        break;
                    }
                }
            }

            if (_caurisText != null) return; // found in scene

            var containerGO = new GameObject("CaurisContainer");
            containerGO.transform.SetParent(transform, false);

            var cRect = containerGO.AddComponent<RectTransform>();
            cRect.anchorMin        = new Vector2(0f, 1f);
            cRect.anchorMax        = new Vector2(0f, 1f);
            cRect.pivot            = new Vector2(0f, 1f);
            cRect.anchoredPosition = new Vector2(12f, -12f);
            cRect.sizeDelta        = new Vector2(160f, 48f);

            var bgImage = containerGO.AddComponent<Image>();
            bgImage.color = new Color(0f, 0f, 0f, 0.45f);
            bgImage.raycastTarget = false;

            var hlg = containerGO.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment       = TextAnchor.MiddleLeft;
            hlg.spacing              = 8f;
            hlg.childControlWidth    = false;
            hlg.childControlHeight   = false;
            hlg.childForceExpandWidth = false;
            hlg.padding              = new RectOffset(8, 8, 4, 4);

            // Cauris icon
            var iconGO = new GameObject("CaurisIcon");
            iconGO.transform.SetParent(containerGO.transform, false);
            var iconRect = iconGO.AddComponent<RectTransform>();
            iconRect.sizeDelta = new Vector2(40f, 40f);
            var iconLE = iconGO.AddComponent<LayoutElement>();
            iconLE.preferredWidth = 40f;
            iconLE.preferredHeight = 40f;
            var iconImg = iconGO.AddComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            var caurisSprite = Resources.Load<Sprite>("MarketTheme/Icon_Cauris_Gold");
            if (caurisSprite != null)
            {
                iconImg.sprite = caurisSprite;
                iconImg.color = Color.white;
            }
            else
            {
                iconImg.color = new Color(1f, 0.85f, 0.3f);
            }

            // Cauris text
            var numGO = new GameObject("CaurisText");
            numGO.transform.SetParent(containerGO.transform, false);
            numGO.AddComponent<LayoutElement>().preferredHeight = 40f;
            _caurisText = numGO.AddComponent<TextMeshProUGUI>();
            _caurisText.text          = CaurisManager.Balance.ToString();
            _caurisText.alignment     = TextAlignmentOptions.MidlineLeft;
            UITypography.ApplyImpact(_caurisText, UITypography.Size.Body);
            _caurisText.fontStyle     = FontStyles.Bold;
            _caurisText.color         = new Color(1f, 0.85f, 0.3f);
            _caurisText.raycastTarget = false;
        }

        private void UpdateCaurisDisplay(int balance)
        {
            if (_caurisText != null)
                _caurisText.text = balance.ToString();
        }

        private void EnsurePowerUpSlotsHUD()
        {
            if (_powerUpSlotsHUD != null) return;

            _powerUpSlotsHUD = GetComponentInChildren<PowerUpSlotsHUD>(true);
            if (_powerUpSlotsHUD != null)
            {
                if (_enableDebugLogs)
                    Debug.Log("[KitchenHudUI] Found existing PowerUpSlotsHUD in children");
                return;
            }

            // Create at runtime as fallback
            _powerUpSlotsHUD = PowerUpSlotsHUDFactory.Create(transform);
            Debug.Log("[KitchenHudUI] Created PowerUpSlotsHUD at runtime");
        }

        private GameObject _mamieDisplayGO;

        private void SetupMamieDisplay()
        {
            // Only create once
            if (_mamieDisplayGO != null) return;

            var renderSetup = FindFirstObjectByType<MamieLive2DRenderSetup>();
            if (renderSetup == null) return;

            renderSetup.EnableRenderCamera();

            _mamieDisplayGO = new GameObject("MamieHudDisplay");
            _mamieDisplayGO.transform.SetParent(transform, false);

            var rect = _mamieDisplayGO.AddComponent<RectTransform>();
            rect.anchorMin        = new Vector2(0f, 0f);
            rect.anchorMax        = new Vector2(0f, 0f);
            rect.pivot            = new Vector2(0f, 0f);
            rect.anchoredPosition = new Vector2(12f, 12f);
            rect.sizeDelta        = new Vector2(160f, 220f);

            var rawImage = _mamieDisplayGO.AddComponent<RawImage>();
            rawImage.raycastTarget = false;

            if (renderSetup.RenderTex != null)
            {
                rawImage.texture = renderSetup.RenderTex;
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
                    yield break;
                }
            }
        }

        #endregion
    }
}
