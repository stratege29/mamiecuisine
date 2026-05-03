using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using DG.Tweening;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Main controller for the Cote d'Ivoire interactive map screen.
    /// Shows level nodes across zones with progression tracking.
    /// UI hierarchy is built via Editor script (MapPrefabWiringEditor).
    ///
    /// Features:
    ///   - ScrollRect-based vertical navigation
    ///   - Pinch-to-zoom via New Input System (two-finger touch) + scroll wheel in editor
    ///   - Zone lock overlays shown when a zone's first level is still locked
    /// </summary>
    public class CoteIvoireMapUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Map Panel")]
        [SerializeField] private GameObject _mapPanel;
        [SerializeField] private RectTransform _mapContent;
        [SerializeField] private ScrollRect _scrollRect;
        [SerializeField] private CanvasGroup _mapCanvasGroup;

        [Header("Level Nodes")]
        [SerializeField] private MapNodeUI[] _levelNodes = new MapNodeUI[0];

        [Header("Popups")]
        [SerializeField] private LevelInfoPopupUI _levelInfoPopup;

        [Header("Navigation")]
        [SerializeField] private Button _backButton;
        [SerializeField] private Button _goToCurrentButton;

        [Header("Hub Navigation - Top Bar")]
        [SerializeField] private GameObject _topBar;
        [SerializeField] private GameObject _caurisDisplay;
        [SerializeField] private GameObject _livesDisplay;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Image _profileAvatar;

        [Header("Hub Navigation - Bottom Bar")]
        [SerializeField] private GameObject _bottomBar;
        [SerializeField] private Button _recipeBookButton;
        [SerializeField] private Button _shopButton;
        [SerializeField] private Button _dailyRewardButton;
        [SerializeField] private Button _eventsButton;

        [Header("Sub-screens (found at runtime)")]
        [SerializeField] private GameObject _settingsScreen;
        [SerializeField] private GameObject _recipeBookScreen;
        [SerializeField] private GameObject _shopScreen;

        [Header("Visual Elements")]
        [SerializeField] private TextMeshProUGUI _zoneNameText;

        [Header("Theme")]
        [SerializeField] private MapSpriteConfig _spriteConfig;
        [SerializeField] private Image _mapBackground;
        [SerializeField] private Image _gradientTop;
        [SerializeField] private Image _cornerFold;
        [SerializeField] private Image _headerBackground;
        [SerializeField] private Image _navBarBackground;
        [SerializeField] private Image _navIndicator;
        [SerializeField] private Image _caurisIcon;
        [SerializeField] private Image _caurisCounterBg;
        [SerializeField] private Image _livesIcon;
        [SerializeField] private Image _livesCounterBg;
        [SerializeField] private Image _settingsIcon;
        [SerializeField] private Image[] _navBarIcons = new Image[4];
        [SerializeField] private Image _zoneDividerTemplate;
        [SerializeField] private Image _mamieAvatar;

        [Header("Scroll Settings")]
        [SerializeField] private float _scrollAnimationDuration = 0.6f;

        [Header("Zoom")]
        [SerializeField] private float _zoomSpeed = 0.01f;
        [SerializeField] private float _zoomMin = GameConstants.MAP_ZOOM_MIN;
        [SerializeField] private float _zoomMax = GameConstants.MAP_ZOOM_MAX;

        [Header("Zone Locks")]
        // Assign one overlay panel per zone in the Editor (index 0 = Zone 1 ... index 4 = Zone 5).
        // Each overlay should have a CanvasGroup, a dark Image, and a "Bientot disponible" TMP label.
        [SerializeField] private GameObject[] _zoneLockOverlays = new GameObject[5];

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs = true;

        #endregion

        #region Private State

        private int _currentZone = 1;
        private int _previousZone = -1;
        private Tweener _scrollTween;

        // True when the map is shown as the main hub (after splash), not as a sub-screen.
        // When true, the back button is hidden since there is no parent screen to return to.
        private bool _isMainHub = false;

        // Zoom state — all cached to avoid per-frame allocations
        private float _currentZoom = 1f;
        private float _previousPinchDistance = 0f;
        private bool _isPinching = false;

        // "Go to current level" button state
        private CanvasGroup _goToCurrentCG;
        private bool _goToCurrentVisible = false;
        private float _currentLevelNormalizedPos = -1f;

        // First level index for each zone (0-based zone index).
        // Zone 1 starts at level 1, Zone 2 at 11, Zone 3 at 16, Zone 4 at 26, Zone 5 at 36.
        private static readonly int[] s_zoneFirstLevels = { 1, 11, 16, 26, 36 };

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_backButton != null)
                _backButton.onClick.AddListener(OnBackButtonClicked);

            if (_settingsButton != null)
                _settingsButton.onClick.AddListener(OnSettingsClicked);
            else
                Debug.LogWarning("[CoteIvoireMapUI] _settingsButton is NULL — not wired");

            if (_recipeBookButton != null)
                _recipeBookButton.onClick.AddListener(OnRecipeBookClicked);
            else
                Debug.LogWarning("[CoteIvoireMapUI] _recipeBookButton is NULL — not wired");

            if (_shopButton != null)
                _shopButton.onClick.AddListener(OnShopClicked);
            else
                Debug.LogWarning("[CoteIvoireMapUI] _shopButton is NULL — not wired");

            if (_dailyRewardButton != null)
                _dailyRewardButton.onClick.AddListener(OnDailyRewardClicked);
            else
                Debug.LogWarning("[CoteIvoireMapUI] _dailyRewardButton is NULL — not wired");

            if (_eventsButton != null)
                _eventsButton.onClick.AddListener(OnEventsClicked);
            else
                Debug.LogWarning("[CoteIvoireMapUI] _eventsButton is NULL — not wired");

            if (_goToCurrentButton != null)
            {
                _goToCurrentButton.onClick.AddListener(OnGoToCurrentClicked);
                _goToCurrentCG = _goToCurrentButton.GetComponent<CanvasGroup>();
            }

            ApplyThemeSprites();
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);
            GameEvents.Subscribe<GameEvents.MapLevelSelectedEvent>(OnMapLevelSelected);
            GameEvents.Subscribe<GameEvents.LevelCompletedEvent>(OnLevelCompleted);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);
            GameEvents.Unsubscribe<GameEvents.MapLevelSelectedEvent>(OnMapLevelSelected);
            GameEvents.Unsubscribe<GameEvents.LevelCompletedEvent>(OnLevelCompleted);

            KillAllTweens();
        }

        private void OnDestroy()
        {
            if (_backButton != null)
                _backButton.onClick.RemoveListener(OnBackButtonClicked);

            if (_settingsButton != null)
                _settingsButton.onClick.RemoveListener(OnSettingsClicked);

            if (_recipeBookButton != null)
                _recipeBookButton.onClick.RemoveListener(OnRecipeBookClicked);

            if (_shopButton != null)
                _shopButton.onClick.RemoveListener(OnShopClicked);

            if (_dailyRewardButton != null)
                _dailyRewardButton.onClick.RemoveListener(OnDailyRewardClicked);

            if (_eventsButton != null)
                _eventsButton.onClick.RemoveListener(OnEventsClicked);

            if (_goToCurrentButton != null)
                _goToCurrentButton.onClick.RemoveListener(OnGoToCurrentClicked);

            KillAllTweens();
        }

        private void Update()
        {
            HandleZoom();
            UpdateGoToCurrentButton();
        }

        #endregion

        #region Public API

        /// <summary>
        /// Shows the map as the main hub (called when GameState.MainMenu is entered).
        /// The back button is hidden and gameplay canvases are cleared.
        /// </summary>
        public void ShowAsHub()
        {
            _isMainHub = true;
            Show();
            HideGameplayCanvases();
        }

        public void Show()
        {
            if (_mapPanel != null)
                _mapPanel.SetActive(true);

            SetCanvasEnabled(true);

            // Ensure this canvas renders above all gameplay canvases.
            var canvas = GetComponent<Canvas>();
            if (canvas != null && canvas.sortingOrder < 15)
                canvas.sortingOrder = 15;

            // Hide back button when operating as the main hub screen.
            if (_backButton != null)
                _backButton.gameObject.SetActive(!_isMainHub);

            RefreshNodes();

            // Fade in the map canvas group
            if (_mapCanvasGroup != null)
            {
                DOTween.Kill("map_show");
                _mapCanvasGroup.alpha = 0f;
                _mapCanvasGroup
                    .DOFade(1f, 0.25f)
                    .SetEase(Ease.OutCubic)
                    .SetId("map_show")
                    .SetUpdate(true);
            }

            // Center on current level: instant snap then smooth scroll for polish
            if (LevelManager.HasInstance)
            {
                int targetLevel = LevelManager.Instance.HighestUnlockedLevel;

                // Instant snap so the node is already centered when fade-in starts
                float pos = ComputeNormalizedScrollPosition(targetLevel);
                if (pos >= 0f && _scrollRect != null)
                    _scrollRect.verticalNormalizedPosition = pos;
            }

            // NOTE: MapScreenEvent { IsShowing = true } would be published here
            // once GameEvents.cs includes the struct definition.
            // Example: GameEvents.Publish(new GameEvents.MapScreenEvent { IsShowing = true });

            if (_enableDebugLogs)
                Debug.Log("[CoteIvoireMapUI] Map shown");
        }

        public void Hide()
        {
            DOTween.Kill("map_hide");

            if (_mapCanvasGroup != null)
            {
                _mapCanvasGroup
                    .DOFade(0f, 0.18f)
                    .SetEase(Ease.InCubic)
                    .SetId("map_hide")
                    .SetUpdate(true)
                    .OnComplete(() =>
                    {
                        if (_mapPanel != null)
                            _mapPanel.SetActive(false);

                        SetCanvasEnabled(false);

                        if (_levelInfoPopup != null)
                            _levelInfoPopup.Hide();
                    });
            }
            else
            {
                // Fallback: instant hide if no CanvasGroup is wired
                if (_mapPanel != null)
                    _mapPanel.SetActive(false);

                if (_levelInfoPopup != null)
                    _levelInfoPopup.Hide();

                SetCanvasEnabled(false);
            }

            // NOTE: MapScreenEvent { IsShowing = false } would be published here
            // once GameEvents.cs includes the struct definition.
            // Example: GameEvents.Publish(new GameEvents.MapScreenEvent { IsShowing = false });
        }

        public void RefreshNodes()
        {
            if (_levelNodes == null || _levelNodes.Length == 0)
            {
                Debug.LogWarning("[CoteIvoireMapUI] No level nodes!");
                return;
            }

            if (!LevelManager.HasInstance)
            {
                Debug.LogWarning("[CoteIvoireMapUI] LevelManager not available");
                return;
            }

            int highestUnlocked = LevelManager.Instance.HighestUnlockedLevel;

            for (int i = 0; i < _levelNodes.Length; i++)
            {
                if (_levelNodes[i] == null) continue;

                int levelNumber = i + 1;
                string dishName = "";
                string cityName = "";
                Sprite dishSprite = null;

                SO_LevelConfig config = LevelManager.Instance.GetLevelConfig(levelNumber);
                if (config != null && config.dish != null)
                {
                    dishName = config.dish.dishName;
                    cityName = config.dish.cityName;
                    dishSprite = config.dish.dishSprite;
                }

                _levelNodes[i].Configure(levelNumber, dishName, cityName, dishSprite);

                bool isUnlocked = LevelManager.Instance.IsLevelUnlocked(levelNumber);
                int bestStars = LevelManager.Instance.GetBestStars(levelNumber);
                int bestScore = LevelManager.Instance.GetBestScore(levelNumber);

                _levelNodes[i].UpdateState(isUnlocked, bestStars, bestScore);
                _levelNodes[i].SetAsCurrentLevel(levelNumber == highestUnlocked);
            }

            UpdateZoneDisplay(highestUnlocked);
            UpdateZoneLocks();

            // Recalculate cached position for GoToCurrentLevel button
            _currentLevelNormalizedPos = ComputeNormalizedScrollPosition(highestUnlocked);

            if (_enableDebugLogs)
                Debug.Log($"[CoteIvoireMapUI] Refreshed {_levelNodes.Length} nodes. Highest unlocked: {highestUnlocked}");
        }

        public void ScrollToLevel(int levelNumber)
        {
            float targetNormalized = ComputeNormalizedScrollPosition(levelNumber);
            if (targetNormalized < 0f) return;

            // Kill any running scroll tween before starting a new one
            _scrollTween?.Kill();
            DOTween.Kill("map_scroll");

            // Disable inertia during tween so scroll rect does not fight it
            bool previousInertia = _scrollRect.inertia;
            _scrollRect.inertia = false;

            _scrollTween = DOTween.To(
                    () => _scrollRect.verticalNormalizedPosition,
                    x => _scrollRect.verticalNormalizedPosition = x,
                    targetNormalized,
                    _scrollAnimationDuration)
                .SetEase(Ease.OutCubic)
                .SetId("map_scroll")
                .OnComplete(() =>
                {
                    _scrollRect.inertia = previousInertia;
                    _scrollTween = null;
                });
        }

        #endregion

        #region Theme

        private void ApplyThemeSprites()
        {
            if (_spriteConfig == null) return;

            // Background
            if (_mapBackground != null && _spriteConfig.bgPageWarm != null)
                _mapBackground.sprite = _spriteConfig.bgPageWarm;

            if (_gradientTop != null && _spriteConfig.bgGradientTop != null)
                _gradientTop.sprite = _spriteConfig.bgGradientTop;

            if (_cornerFold != null && _spriteConfig.cornerFoldSubtle != null)
                _cornerFold.sprite = _spriteConfig.cornerFoldSubtle;

            // Header
            if (_headerBackground != null && _spriteConfig.headerBg != null)
                _headerBackground.sprite = _spriteConfig.headerBg;

            if (_caurisIcon != null && _spriteConfig.iconCauris != null)
                _caurisIcon.sprite = _spriteConfig.iconCauris;

            if (_caurisCounterBg != null && _spriteConfig.counterPillBg != null)
                _caurisCounterBg.sprite = _spriteConfig.counterPillBg;

            if (_livesIcon != null && _spriteConfig.iconHeart != null)
                _livesIcon.sprite = _spriteConfig.iconHeart;

            if (_livesCounterBg != null && _spriteConfig.counterPillBg != null)
                _livesCounterBg.sprite = _spriteConfig.counterPillBg;

            if (_settingsIcon != null && _spriteConfig.iconSettings != null)
                _settingsIcon.sprite = _spriteConfig.iconSettings;

            if (_mamieAvatar != null && _spriteConfig.mamieMiniHappy != null)
                _mamieAvatar.sprite = _spriteConfig.mamieMiniHappy;

            // Nav Bar
            if (_navBarBackground != null && _spriteConfig.navbarBg != null)
                _navBarBackground.sprite = _spriteConfig.navbarBg;

            if (_navIndicator != null && _spriteConfig.navIndicator != null)
                _navIndicator.sprite = _spriteConfig.navIndicator;

            Sprite[] navIcons = {
                _spriteConfig.iconRecettes,
                _spriteConfig.iconBoutique,
                _spriteConfig.iconBonus,
                _spriteConfig.iconEvents
            };

            for (int i = 0; i < _navBarIcons.Length && i < navIcons.Length; i++)
            {
                if (_navBarIcons[i] != null && navIcons[i] != null)
                    _navBarIcons[i].sprite = navIcons[i];
            }

            // Zone divider
            if (_zoneDividerTemplate != null && _spriteConfig.zoneDividerModern != null)
                _zoneDividerTemplate.sprite = _spriteConfig.zoneDividerModern;
        }

        #endregion

        #region UI Helpers

        /// <summary>
        /// Enables or disables the Canvas and GraphicRaycaster on this GameObject
        /// to prevent blocking input when the map is hidden.
        /// </summary>
        private void SetCanvasEnabled(bool enabled)
        {
            var canvas = GetComponent<Canvas>();
            if (canvas != null) canvas.enabled = enabled;

            var raycaster = GetComponent<GraphicRaycaster>();
            if (raycaster != null) raycaster.enabled = enabled;
        }

        private void KillAllTweens()
        {
            DOTween.Kill("map_show");
            DOTween.Kill("map_hide");
            DOTween.Kill("map_scroll");
            DOTween.Kill("map_zone_name");
            DOTween.Kill("map_goto_fade");
            _scrollTween?.Kill();
            _scrollTween = null;
        }

        /// <summary>
        /// Shows/hides the "Go to current level" button based on scroll distance
        /// from the current level node.
        /// </summary>
        private void UpdateGoToCurrentButton()
        {
            if (_goToCurrentCG == null || _scrollRect == null) return;

            // Cache current level position on first call
            if (_currentLevelNormalizedPos < 0f && LevelManager.HasInstance)
                _currentLevelNormalizedPos = ComputeNormalizedScrollPosition(
                    LevelManager.Instance.HighestUnlockedLevel);

            if (_currentLevelNormalizedPos < 0f) return;

            float distance = Mathf.Abs(_scrollRect.verticalNormalizedPosition - _currentLevelNormalizedPos);
            bool shouldShow = distance > 0.08f;

            if (shouldShow != _goToCurrentVisible)
            {
                _goToCurrentVisible = shouldShow;
                DOTween.Kill("map_goto_fade");
                _goToCurrentCG
                    .DOFade(shouldShow ? 1f : 0f, 0.25f)
                    .SetEase(Ease.OutCubic)
                    .SetId("map_goto_fade")
                    .SetUpdate(true);
                _goToCurrentCG.blocksRaycasts = shouldShow;
            }
        }

        /// <summary>
        /// Hides gameplay and legacy menu canvases that must not be visible when
        /// the map is the active hub screen. Excludes CoteIvoireMap_Canvas (this GameObject).
        /// </summary>
        private void HideGameplayCanvases()
        {
            string[] canvasesToHide = {
                "KitchenHud_Canvas", "MarketHud_Canvas", "Canvas_Hostess",
                "FloatingTextCanvas_Overlay", "Canvas_Subtitle", "ComboMultiplier_Canvas",
                "[ScreenFlash] Overlay", "[ScreenBorderGlow] Overlay",
                "FlyAnimation_Canvas", "Canvas_Gallery", "Canvas_RecipeBook",
                "PauseMenu_Canvas", "MamieBubble_Canvas", "UICanvas",
                "MainMenu_Canvas"
            };

            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (c == null || c.gameObject == gameObject) continue;

                foreach (var canvasName in canvasesToHide)
                {
                    if (c.gameObject.name == canvasName)
                    {
                        var cg = c.GetComponent<CanvasGroup>();
                        if (cg != null)
                        {
                            cg.alpha = 0f;
                            cg.blocksRaycasts = false;
                        }
                        else
                        {
                            c.enabled = false;
                        }
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// Pinch-to-zoom using New Input System two-finger touch.
        /// Falls back to mouse scroll wheel for editor testing.
        /// All touch variables are cached locally each frame — zero heap allocation.
        /// </summary>
        private void HandleZoom()
        {
            if (_mapContent == null) return;

            float zoomDelta = 0f;

            // --- Touch: two-finger pinch ---
            var touchscreen = Touchscreen.current;
            int activeTouchCount = 0;
            Vector2 touch0Pos = Vector2.zero, touch1Pos = Vector2.zero;

            if (touchscreen != null)
            {
                // Count active touches and grab first two positions
                foreach (var touch in touchscreen.touches)
                {
                    if (touch.press.isPressed)
                    {
                        if (activeTouchCount == 0) touch0Pos = touch.position.ReadValue();
                        else if (activeTouchCount == 1) touch1Pos = touch.position.ReadValue();
                        activeTouchCount++;
                        if (activeTouchCount >= 2) break;
                    }
                }
            }

            if (activeTouchCount >= 2)
            {
                float currentDistance = Vector2.Distance(touch0Pos, touch1Pos);

                if (!_isPinching)
                {
                    // First frame of pinch: capture baseline distance, disable ScrollRect
                    // so the two-finger gesture does not also scroll the content.
                    _previousPinchDistance = currentDistance;
                    _isPinching = true;
                    if (_scrollRect != null) _scrollRect.enabled = false;
                }
                else
                {
                    zoomDelta = (currentDistance - _previousPinchDistance) * _zoomSpeed;
                    _previousPinchDistance = currentDistance;
                }
            }
            else
            {
                // No active two-finger touch: re-enable ScrollRect if it was disabled.
                if (_isPinching)
                {
                    _isPinching = false;
                    if (_scrollRect != null) _scrollRect.enabled = true;
                }

#if UNITY_EDITOR
                // --- Editor: mouse scroll wheel ---
                var mouse = Mouse.current;
                if (mouse != null)
                {
                    float scroll = mouse.scroll.ReadValue().y;
                    if (scroll != 0f)
                        zoomDelta = scroll * _zoomSpeed * 0.1f;
                }
#endif
            }

            if (zoomDelta == 0f) return;

            _currentZoom = Mathf.Clamp(_currentZoom + zoomDelta, _zoomMin, _zoomMax);
            _mapContent.localScale = new Vector3(_currentZoom, _currentZoom, 1f);
        }

        /// <summary>
        /// Shows or hides each zone lock overlay based on whether the zone's
        /// first level is unlocked. Called at the end of RefreshNodes().
        /// </summary>
        private void UpdateZoneLocks()
        {
            if (_zoneLockOverlays == null) return;
            if (!LevelManager.HasInstance) return;

            int overlayCount = _zoneLockOverlays.Length;
            for (int zoneIndex = 0; zoneIndex < overlayCount; zoneIndex++)
            {
                GameObject overlay = _zoneLockOverlays[zoneIndex];
                if (overlay == null) continue;

                // Zone index 0 = Zone 1, first level = s_zoneFirstLevels[0] = 1, etc.
                int firstLevel = (zoneIndex < s_zoneFirstLevels.Length)
                    ? s_zoneFirstLevels[zoneIndex]
                    : -1;

                if (firstLevel < 0)
                {
                    overlay.SetActive(false);
                    continue;
                }

                bool isZoneLocked = !LevelManager.Instance.IsLevelUnlocked(firstLevel);
                overlay.SetActive(isZoneLocked);

                // Ensure the CanvasGroup has the correct display alpha.
                // The overlay is already pre-configured in the prefab with alpha 0.6
                // and a dark tint Image child. We only set it when activating so we
                // do not create garbage on frames where the overlay stays hidden.
                if (isZoneLocked)
                {
                    CanvasGroup cg = overlay.GetComponent<CanvasGroup>();
                    if (cg != null) cg.alpha = 0.6f;
                }
            }
        }

        #endregion

        #region Zone Management

        private void UpdateZoneDisplay(int currentLevel)
        {
            int newZone;

            if (currentLevel <= GameConstants.ZONE_1_END)
                newZone = 1;
            else if (currentLevel <= GameConstants.ZONE_2_END)
                newZone = 2;
            else if (currentLevel <= GameConstants.ZONE_3_END)
                newZone = 3;
            else if (currentLevel <= GameConstants.ZONE_4_END)
                newZone = 4;
            else
                newZone = 5;

            bool zoneChanged = newZone != _previousZone;
            _currentZone = newZone;
            _previousZone = newZone;

            if (_zoneNameText != null)
            {
                _zoneNameText.text = _currentZone switch
                {
                    1 => GameConstants.ZONE_1_NAME,
                    2 => GameConstants.ZONE_2_NAME,
                    3 => GameConstants.ZONE_3_NAME,
                    4 => GameConstants.ZONE_4_NAME,
                    5 => GameConstants.ZONE_5_NAME,
                    _ => "Zone Bonus"
                };

                // Animate zone name transition only when zone actually changes
                if (zoneChanged)
                    AnimateZoneNameChange();
            }
        }

        /// <summary>
        /// Punch-scale + slide-from-left animation on the zone name label when
        /// the displayed zone changes.
        /// </summary>
        private void AnimateZoneNameChange()
        {
            if (_zoneNameText == null) return;

            DOTween.Kill("map_zone_name");

            RectTransform rt = _zoneNameText.rectTransform;

            // Slide from left: offset the anchored position by -80 px, tween back to 0
            Vector2 originalAnchoredPos = rt.anchoredPosition;
            rt.anchoredPosition = originalAnchoredPos + new Vector2(-80f, 0f);

            Sequence seq = DOTween.Sequence();
            seq.SetId("map_zone_name");

            // Slide back to original position
            seq.Join(rt.DOAnchorPos(originalAnchoredPos, 0.3f).SetEase(Ease.OutCubic));

            // Punch scale for extra game feel
            seq.Join(_zoneNameText.transform
                .DOPunchScale(new Vector3(0.15f, 0.15f, 0f), 0.4f, vibrato: 4, elasticity: 0.5f));
        }

        #endregion

        /// <summary>
        /// Returns a verticalNormalizedPosition (0-1) that centers the given level
        /// node in the middle of the viewport. 0 = bottom, 1 = top.
        /// </summary>
        private float ComputeNormalizedScrollPosition(int levelNumber)
        {
            if (_scrollRect == null || _mapContent == null) return -1f;
            if (levelNumber < 1 || levelNumber > _levelNodes.Length) return -1f;

            MapNodeUI targetNode = _levelNodes[levelNumber - 1];
            if (targetNode == null) return -1f;

            RectTransform targetRect = targetNode.GetComponent<RectTransform>();
            if (targetRect == null) return -1f;

            Canvas.ForceUpdateCanvases();

            RectTransform viewportRT = _scrollRect.viewport != null
                ? _scrollRect.viewport
                : _scrollRect.GetComponent<RectTransform>();

            float viewportHeight = viewportRT.rect.height;
            float contentHeight = _mapContent.rect.height;
            float scrollableHeight = contentHeight - viewportHeight;

            if (scrollableHeight <= 0f) return 0.5f;

            // Node Y in content local space, offset from content bottom edge
            float nodeLocalY = _mapContent.InverseTransformPoint(targetRect.position).y;
            float nodeFromBottom = nodeLocalY - _mapContent.rect.yMin;

            // Center the node in the viewport
            float targetOffset = nodeFromBottom - viewportHeight * 0.5f;

            return Mathf.Clamp01(targetOffset / scrollableHeight);
        }

        #region Event Handlers

        private void OnGameStateChanged(GameEvents.GameStateChangedEvent evt)
        {
            if (evt.NewState == GameState.MainMenu || evt.NewState == GameState.Map)
            {
                // Map is now the main hub — show it and clear any stale gameplay canvases.
                ShowAsHub();
            }
            else if (_mapPanel != null && _mapPanel.activeSelf)
            {
                // Leaving the hub (e.g. a level started) — hide the map.
                _isMainHub = false;
                Hide();
            }
        }

        private void OnMapLevelSelected(GameEvents.MapLevelSelectedEvent evt)
        {
            if (_levelInfoPopup == null)
            {
                Debug.LogWarning("[CoteIvoireMapUI] Level info popup not assigned!");
                return;
            }

            _levelInfoPopup.Show(evt.LevelNumber, evt.DishName, evt.CityName, evt.BestStars, evt.BestScore);
        }

        private void OnLevelCompleted(GameEvents.LevelCompletedEvent evt)
        {
            RefreshNodes();

            // After level completion, scroll to the new current level
            if (LevelManager.HasInstance && _mapPanel != null && _mapPanel.activeSelf)
            {
                int newCurrentLevel = LevelManager.Instance.HighestUnlockedLevel;
                ScrollToLevel(newCurrentLevel);
            }
        }

        private void OnGoToCurrentClicked()
        {
            if (!LevelManager.HasInstance) return;
            int currentLevel = LevelManager.Instance.HighestUnlockedLevel;
            ScrollToLevel(currentLevel);
        }

        private void OnBackButtonClicked()
        {
            // Multi-scene mode: use MapSceneController to navigate back to MainMenu
            var mapController = FindFirstObjectByType<MamieCuisine.Core.MapSceneController>();
            if (mapController != null)
            {
                mapController.NavigateToMainMenu();
                return;
            }

            // Legacy single-scene fallback: hide and notify listeners
            Hide();
            GameEvents.Publish(new GameEvents.MapScreenEvent { IsShowing = false });
        }

        private void OnSettingsClicked()
        {
            if (!ShowSubScreen(_settingsScreen, "Settings_Canvas"))
                Debug.LogWarning("[CoteIvoireMapUI] Settings screen not found");
        }

        private void OnRecipeBookClicked()
        {
            Debug.Log($"[CoteIvoireMapUI] Recipe book clicked. serializedRef={(_recipeBookScreen != null ? _recipeBookScreen.name : "NULL")}");

            // Try finding by name directly
            var go = FindInactiveByName("CahierRecettes_Canvas");
            if (go == null) go = FindInactiveByName("Canvas_RecipeBook");

            if (go != null)
            {
                Debug.Log($"[CoteIvoireMapUI] Found recipe book: '{go.name}', active={go.activeSelf}, scale={go.transform.localScale}");

                // Fix scale if zero (scene bug)
                if (go.transform.localScale == Vector3.zero)
                    go.transform.localScale = Vector3.one;

                go.SetActive(true);
                go.SendMessage("Show", SendMessageOptions.DontRequireReceiver);

                // Ensure canvas renders above the map
                var canvas = go.GetComponent<Canvas>();
                if (canvas != null)
                {
                    if (!canvas.enabled) canvas.enabled = true;
                    if (canvas.sortingOrder <= 15) canvas.sortingOrder = 25;
                }

                // Ensure CanvasGroup is visible
                var cg = go.GetComponent<CanvasGroup>();
                if (cg != null)
                {
                    cg.alpha = 1f;
                    cg.blocksRaycasts = true;
                    cg.interactable = true;
                }

                Debug.Log($"[CoteIvoireMapUI] Recipe book shown: scale={go.transform.localScale}, canvas={canvas != null && canvas.enabled}, sortOrder={canvas?.sortingOrder}, cgAlpha={cg?.alpha}");
            }
            else
            {
                Debug.LogWarning("[CoteIvoireMapUI] Recipe book canvas not found in scene root objects");
                // List all roots for debugging
                foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                {
                    if (root.name.Contains("Cahier") || root.name.Contains("Recipe") || root.name.Contains("recette"))
                        Debug.Log($"  Found potential: '{root.name}' active={root.activeSelf}");
                }
            }
        }

        private void OnShopClicked()
        {
            if (!ShowSubScreen(_shopScreen, "Shop_Canvas"))
            {
                Debug.Log("[CoteIvoireMapUI] Shop screen not in scene yet — feature pending");
            }
        }

        private void OnEventsClicked()
        {
            Debug.Log("[CoteIvoireMapUI] Events button clicked — feature pending");
        }

        private void OnDailyRewardClicked()
        {
            // Try to find any DailyReward popup in the scene
            var go = FindInactiveByName("DailyRewardPopup");
            if (go == null) go = FindInactiveByName("DailyReward_Canvas");
            if (go == null) go = FindInactiveByName("DailyReward_Popup");

            if (go != null)
            {
                go.SetActive(true);
                go.SendMessage("Show", SendMessageOptions.DontRequireReceiver);
            }
            else
            {
                Debug.Log("[CoteIvoireMapUI] Daily reward popup not in scene yet — feature pending");
            }
        }

        /// <summary>
        /// Shows a sub-screen. Tries the serialized reference first, falls back to finding by name.
        /// Activates the GameObject and sends "Show" message.
        /// Returns true if the screen was found and shown.
        /// </summary>
        private bool ShowSubScreen(GameObject serializedRef, string fallbackName)
        {
            GameObject target = serializedRef;

            if (target == null)
                target = FindInactiveByName(fallbackName);

            if (target != null)
            {
                // Fix scale if zero (common scene bug)
                if (target.transform.localScale == Vector3.zero)
                    target.transform.localScale = Vector3.one;

                target.SetActive(true);
                target.SendMessage("Show", SendMessageOptions.DontRequireReceiver);

                // Ensure canvas renders above the map
                var canvas = target.GetComponent<Canvas>();
                if (canvas != null)
                {
                    if (!canvas.enabled) canvas.enabled = true;
                    if (canvas.sortingOrder <= 15) canvas.sortingOrder = 25;
                }

                // Ensure CanvasGroup is visible
                var cg = target.GetComponent<CanvasGroup>();
                if (cg != null)
                {
                    cg.alpha = 1f;
                    cg.blocksRaycasts = true;
                    cg.interactable = true;
                }

                return true;
            }

            return false;
        }

        /// <summary>
        /// Finds a GameObject by name in all root objects, including inactive ones.
        /// </summary>
        private GameObject FindInactiveByName(string name)
        {
            foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.name == name) return root;
                // Check one level deep for non-root objects
                var child = root.transform.Find(name);
                if (child != null) return child.gameObject;
            }
            return null;
        }

        #endregion
    }
}
