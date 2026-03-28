using UnityEngine;
using UnityEngine.UI;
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

        [Header("Visual Elements")]
        [SerializeField] private TextMeshProUGUI _zoneNameText;

        [Header("Scroll Settings")]
        [SerializeField] private float _scrollAnimationDuration = 0.6f;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs = true;

        #endregion

        #region Private State

        private int _currentZone = 1;
        private int _previousZone = -1;
        private Tweener _scrollTween;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_backButton != null)
                _backButton.onClick.AddListener(OnBackButtonClicked);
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

            KillAllTweens();
        }

        #endregion

        #region Public API

        public void Show()
        {
            if (_mapPanel != null)
                _mapPanel.SetActive(true);

            SetCanvasEnabled(true);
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

                SO_LevelConfig config = LevelManager.Instance.GetLevelConfig(levelNumber);
                if (config != null && config.dish != null)
                {
                    dishName = config.dish.dishName;
                    cityName = config.dish.cityName;
                }

                _levelNodes[i].Configure(levelNumber, dishName, cityName);

                bool isUnlocked = LevelManager.Instance.IsLevelUnlocked(levelNumber);
                int bestStars = LevelManager.Instance.GetBestStars(levelNumber);
                int bestScore = LevelManager.Instance.GetBestScore(levelNumber);

                _levelNodes[i].UpdateState(isUnlocked, bestStars, bestScore);
                _levelNodes[i].SetAsCurrentLevel(levelNumber == highestUnlocked);
            }

            UpdateZoneDisplay(highestUnlocked);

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
            _scrollTween?.Kill();
            _scrollTween = null;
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
            if (evt.NewState == GameState.MainMenu)
            {
                Show();
            }
            else if (_mapPanel != null && _mapPanel.activeSelf)
            {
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

        private void OnBackButtonClicked()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.MainMenu)
                return;

            Hide();
        }

        #endregion
    }
}
