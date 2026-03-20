using System.Collections;
using UnityEngine;
using UnityEngine.UI;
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

        [Header("Level Nodes")]
        [SerializeField] private MapNodeUI[] _levelNodes = new MapNodeUI[0];

        [Header("Popups")]
        [SerializeField] private LevelInfoPopupUI _levelInfoPopup;

        [Header("Navigation")]
        [SerializeField] private Button _backButton;

        [Header("Visual Elements")]
        [SerializeField] private Text _zoneNameText;

        [Header("Scroll Settings")]
        [SerializeField] private float _scrollAnimationDuration = 0.5f;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs = true;

        #endregion

        #region Private State

        private int _currentZone = 1;
        private Coroutine _scrollCoroutine;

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
        }

        private void OnDestroy()
        {
            if (_backButton != null)
                _backButton.onClick.RemoveListener(OnBackButtonClicked);
        }

        #endregion

        #region Public API

        public void Show()
        {
            if (_mapPanel != null)
                _mapPanel.SetActive(true);

            SetCanvasEnabled(true);
            RefreshNodes();

            if (LevelManager.HasInstance)
                ScrollToLevel(LevelManager.Instance.HighestUnlockedLevel);

            Debug.Log("[CoteIvoireMapUI] Map shown");
        }

        public void Hide()
        {
            if (_mapPanel != null)
                _mapPanel.SetActive(false);

            if (_levelInfoPopup != null)
                _levelInfoPopup.Hide();

            // Disable canvas so it stops blocking input on screens below
            SetCanvasEnabled(false);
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
            if (_scrollRect == null || _mapContent == null) return;
            if (levelNumber < 1 || levelNumber > _levelNodes.Length) return;

            MapNodeUI targetNode = _levelNodes[levelNumber - 1];
            if (targetNode == null) return;

            if (_scrollCoroutine != null)
                StopCoroutine(_scrollCoroutine);

            _scrollCoroutine = StartCoroutine(ScrollToNodeCoroutine(targetNode.GetComponent<RectTransform>()));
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

        #endregion

        #region Zone Management

        private void UpdateZoneDisplay(int currentLevel)
        {
            if (currentLevel <= GameConstants.ZONE_1_END)
                _currentZone = 1;
            else if (currentLevel <= GameConstants.ZONE_2_END)
                _currentZone = 2;
            else if (currentLevel <= GameConstants.ZONE_3_END)
                _currentZone = 3;
            else if (currentLevel <= GameConstants.ZONE_4_END)
                _currentZone = 4;
            else
                _currentZone = 5;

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
            }
        }

        #endregion

        #region Scroll Animation

        private IEnumerator ScrollToNodeCoroutine(RectTransform targetNode)
        {
            Canvas.ForceUpdateCanvases();

            Vector2 targetPos = (Vector2)_scrollRect.transform.InverseTransformPoint(_mapContent.position)
                              - (Vector2)_scrollRect.transform.InverseTransformPoint(targetNode.position);

            RectTransform viewport = _scrollRect.viewport;
            float viewportHeight = viewport != null ? viewport.rect.height : 0f;
            float contentHeight = _mapContent.rect.height;
            float maxY = Mathf.Max(1f, contentHeight - viewportHeight);

            targetPos.y += viewportHeight / 2f;
            float targetNormalized = Mathf.Clamp01(targetPos.y / maxY);

            float startNormalized = _scrollRect.verticalNormalizedPosition;
            float elapsed = 0f;

            while (elapsed < _scrollAnimationDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / _scrollAnimationDuration);
                _scrollRect.verticalNormalizedPosition = Mathf.Lerp(startNormalized, targetNormalized, t);
                yield return null;
            }

            _scrollRect.verticalNormalizedPosition = targetNormalized;
            _scrollCoroutine = null;
        }

        #endregion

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
