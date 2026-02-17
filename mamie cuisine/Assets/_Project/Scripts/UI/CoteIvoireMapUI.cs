using System.Collections;
using System.Collections.Generic;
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
    /// Self-builds its UI at runtime if serialized references are missing.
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
        private bool _isBuilt;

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
            if (!_isBuilt)
            {
                // Destroy any editor-created children so we can rebuild cleanly
                if (_mapPanel != null)
                {
                    Debug.Log("[CoteIvoireMapUI] Destroying editor-created panel, rebuilding at runtime...");
                    DestroyImmediate(_mapPanel);
                }
                _mapPanel = null;
                _mapContent = null;
                _scrollRect = null;
                _zoneNameText = null;
                _backButton = null;
                _levelNodes = new MapNodeUI[0];
                _levelInfoPopup = null;

                BuildUI();
            }

            if (_mapPanel != null)
                _mapPanel.SetActive(true);

            // Re-enable canvas so it receives input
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

        #region Runtime UI Builder

        private void BuildUI()
        {
            Debug.Log("[CoteIvoireMapUI] Building UI at runtime...");

            // Ensure we have a Canvas on this GameObject or parent
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                canvas = gameObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 15;

                var scaler = gameObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1080, 1920);
                scaler.matchWidthOrHeight = 0.5f;

                gameObject.AddComponent<GraphicRaycaster>();
            }

            // Map Panel (root container)
            _mapPanel = CreateChild(transform, "MapPanel");
            var mapImg = _mapPanel.AddComponent<Image>();
            mapImg.color = new Color(0.85f, 0.78f, 0.65f, 1f);
            StretchFill(_mapPanel);

            // Header bar
            var headerGO = CreateChild(_mapPanel.transform, "Header");
            var headerRect = headerGO.GetComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0, 0.92f);
            headerRect.anchorMax = Vector2.one;
            headerRect.offsetMin = Vector2.zero;
            headerRect.offsetMax = Vector2.zero;
            var headerImg = headerGO.AddComponent<Image>();
            headerImg.color = new Color(0.75f, 0.60f, 0.40f, 0.9f);

            // Zone name text
            var zoneGO = CreateChild(headerGO.transform, "ZoneName");
            StretchFill(zoneGO);
            _zoneNameText = zoneGO.AddComponent<Text>();
            _zoneNameText.text = "Abidjan";
            _zoneNameText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _zoneNameText.fontSize = 36;
            _zoneNameText.alignment = TextAnchor.MiddleCenter;
            _zoneNameText.color = Color.white;

            // Scroll area
            var scrollGO = CreateChild(_mapPanel.transform, "ScrollView");
            var scrollRectComp = scrollGO.GetComponent<RectTransform>();
            scrollRectComp.anchorMin = new Vector2(0, 0);
            scrollRectComp.anchorMax = new Vector2(1, 0.92f);
            scrollRectComp.offsetMin = Vector2.zero;
            scrollRectComp.offsetMax = Vector2.zero;

            _scrollRect = scrollGO.AddComponent<ScrollRect>();
            _scrollRect.horizontal = false;
            _scrollRect.vertical = true;
            _scrollRect.movementType = ScrollRect.MovementType.Elastic;

            // Viewport
            var viewportGO = CreateChild(scrollGO.transform, "Viewport");
            StretchFill(viewportGO);
            var vpImg = viewportGO.AddComponent<Image>();
            vpImg.color = new Color(0, 0, 0, 0.01f); // Nearly invisible but needed for Mask
            viewportGO.AddComponent<Mask>().showMaskGraphic = false;
            _scrollRect.viewport = viewportGO.GetComponent<RectTransform>();

            // Content
            var contentGO = CreateChild(viewportGO.transform, "Content");
            _mapContent = contentGO.GetComponent<RectTransform>();
            _mapContent.anchorMin = new Vector2(0, 1);
            _mapContent.anchorMax = new Vector2(1, 1);
            _mapContent.pivot = new Vector2(0.5f, 1);

            int totalLevels = LevelManager.HasInstance
                ? Mathf.Max(GameConstants.TOTAL_LEVELS, LevelManager.Instance.TotalLevels)
                : GameConstants.TOTAL_LEVELS;

            float contentHeight = 150f + totalLevels * 140f;
            _mapContent.sizeDelta = new Vector2(0, contentHeight);
            _scrollRect.content = _mapContent;

            // City names per level (50 cities across 5 zones)
            string[] cityNames = {
                // Zone 1 - Abidjan (1-10)
                "Cocody", "Treichville", "Adjame", "Yopougon", "Marcory",
                "Abobo", "Port-Bouet", "Plateau", "Koumassi", "Vridi",
                // Zone 2 - Interieur (11-15)
                "Bouake", "Korhogo", "Man", "Daloa", "Bondoukou",
                // Zone 3 - Centre-Ouest (16-25)
                "San-Pedro", "Gagnoa", "Divo", "Soubre", "San-Pedro",
                "Gagnoa", "Divo", "Soubre", "San-Pedro", "Gagnoa",
                // Zone 4 - Nord-Est (26-35)
                "Odienne", "Boundiali", "Ferkessedougou", "Korhogo", "Odienne",
                "Bondoukou", "Ferkessedougou", "Korhogo", "Boundiali", "Bondoukou",
                // Zone 5 - Avance (36-50)
                "Yamoussoukro", "Bouake", "Abidjan", "Adjame", "Treichville",
                "Yamoussoukro", "Bouake", "Sassandra", "Cocody", "Bouake",
                "Plateau", "Grand-Bassam", "Marcory", "Yamoussoukro", "Abidjan"
            };

            // Create level nodes
            var nodeList = new List<MapNodeUI>();
            for (int i = 0; i < totalLevels; i++)
            {
                int levelNum = i + 1;
                var nodeGO = CreateChild(_mapContent, $"Node_{levelNum:D2}");
                var nodeRect = nodeGO.GetComponent<RectTransform>();
                nodeRect.anchorMin = new Vector2(0.5f, 1f);
                nodeRect.anchorMax = new Vector2(0.5f, 1f);
                nodeRect.pivot = new Vector2(0.5f, 0.5f);

                float xPos = (i % 2 == 0) ? -120f : 120f;
                float yPos = -100f - (i * 140f);
                nodeRect.anchoredPosition = new Vector2(xPos, yPos);
                nodeRect.sizeDelta = new Vector2(140, 140);

                // Node background - color per zone
                Color nodeColor = levelNum <= GameConstants.ZONE_1_END
                    ? new Color(0.95f, 0.85f, 0.55f)   // Zone 1: Gold
                    : levelNum <= GameConstants.ZONE_2_END
                    ? new Color(0.55f, 0.85f, 0.65f)   // Zone 2: Green
                    : levelNum <= GameConstants.ZONE_3_END
                    ? new Color(0.65f, 0.75f, 0.95f)   // Zone 3: Blue
                    : levelNum <= GameConstants.ZONE_4_END
                    ? new Color(0.95f, 0.70f, 0.55f)   // Zone 4: Orange
                    : new Color(0.85f, 0.60f, 0.95f);  // Zone 5: Purple

                var nodeImg = nodeGO.AddComponent<Image>();
                nodeImg.color = nodeColor;

                var btn = nodeGO.AddComponent<Button>();
                btn.targetGraphic = nodeImg;
                var colors = btn.colors;
                colors.highlightedColor = new Color(1f, 0.95f, 0.7f);
                colors.pressedColor = new Color(0.9f, 0.75f, 0.4f);
                btn.colors = colors;

                // Level number
                var numGO = CreateChild(nodeGO.transform, "Num");
                StretchFill(numGO);
                var numRect = numGO.GetComponent<RectTransform>();
                numRect.offsetMin = new Vector2(0, 20);
                numRect.offsetMax = Vector2.zero;
                var numText = numGO.AddComponent<Text>();
                numText.text = levelNum.ToString();
                numText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                numText.fontSize = 36;
                numText.fontStyle = FontStyle.Bold;
                numText.alignment = TextAnchor.MiddleCenter;
                numText.color = new Color(0.3f, 0.2f, 0.1f);

                // Lock icon
                var lockGO = CreateChild(nodeGO.transform, "Lock");
                StretchFill(lockGO);
                var lockImg = lockGO.AddComponent<Image>();
                lockImg.color = new Color(0.3f, 0.3f, 0.3f, 0.7f);

                // Glow
                var glowGO = CreateChild(nodeGO.transform, "Glow");
                var glowRect = glowGO.GetComponent<RectTransform>();
                glowRect.anchorMin = new Vector2(-0.1f, -0.1f);
                glowRect.anchorMax = new Vector2(1.1f, 1.1f);
                glowRect.offsetMin = Vector2.zero;
                glowRect.offsetMax = Vector2.zero;
                var glowImg = glowGO.AddComponent<Image>();
                glowImg.color = new Color(1f, 0.9f, 0.3f, 0.4f);
                glowGO.transform.SetAsFirstSibling();
                glowGO.SetActive(false);

                // Stars row
                Image[] stars = new Image[3];
                for (int s = 0; s < 3; s++)
                {
                    var starGO = CreateChild(nodeGO.transform, $"Star{s}");
                    var starRect = starGO.GetComponent<RectTransform>();
                    starRect.anchorMin = new Vector2(0.15f + s * 0.25f, 0);
                    starRect.anchorMax = new Vector2(0.35f + s * 0.25f, 0.22f);
                    starRect.offsetMin = Vector2.zero;
                    starRect.offsetMax = Vector2.zero;
                    stars[s] = starGO.AddComponent<Image>();
                    stars[s].color = new Color(1f, 0.84f, 0f);
                }

                // City label below node
                var cityGO = CreateChild(nodeGO.transform, "City");
                var cityRect = cityGO.GetComponent<RectTransform>();
                cityRect.anchorMin = new Vector2(-0.5f, -0.05f);
                cityRect.anchorMax = new Vector2(1.5f, -0.35f);
                cityRect.pivot = new Vector2(0.5f, 1f);
                cityRect.offsetMin = Vector2.zero;
                cityRect.offsetMax = Vector2.zero;
                var cityText = cityGO.AddComponent<Text>();
                cityText.text = (i < cityNames.Length) ? cityNames[i] : "";
                cityText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                cityText.fontSize = 18;
                cityText.alignment = TextAnchor.MiddleCenter;
                cityText.color = new Color(0.4f, 0.25f, 0.1f);

                // Wire MapNodeUI (AddComponent runs Awake before fields are set,
                // so we call BindButtons after reflection wiring)
                var mapNode = nodeGO.AddComponent<MapNodeUI>();
                WireMapNode(mapNode, btn, numText, nodeImg, lockImg, glowGO, stars);
                mapNode.BindButtons();
                nodeList.Add(mapNode);
            }

            _levelNodes = nodeList.ToArray();

            // Build popup
            BuildLevelInfoPopup();

            _isBuilt = true;
            Debug.Log($"[CoteIvoireMapUI] UI built: {_levelNodes.Length} nodes created");
        }

        private void BuildLevelInfoPopup()
        {
            var popupGO = CreateChild(_mapPanel.transform, "LevelInfoPopup");
            var popupRect = popupGO.GetComponent<RectTransform>();
            popupRect.anchorMin = new Vector2(0.08f, 0.25f);
            popupRect.anchorMax = new Vector2(0.92f, 0.75f);
            popupRect.offsetMin = Vector2.zero;
            popupRect.offsetMax = Vector2.zero;

            var bg = popupGO.AddComponent<Image>();
            bg.color = new Color(1f, 0.97f, 0.90f, 0.98f);

            // Level text
            var ltGO = CreateChild(popupGO.transform, "LevelText");
            SetAnchors(ltGO, 0.1f, 0.82f, 0.9f, 0.95f);
            var levelText = ltGO.AddComponent<Text>();
            levelText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            levelText.fontSize = 28;
            levelText.alignment = TextAnchor.MiddleCenter;
            levelText.color = new Color(0.3f, 0.2f, 0.1f);

            // Dish name
            var dnGO = CreateChild(popupGO.transform, "DishName");
            SetAnchors(dnGO, 0.1f, 0.62f, 0.9f, 0.82f);
            var dishText = dnGO.AddComponent<Text>();
            dishText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            dishText.fontSize = 40;
            dishText.fontStyle = FontStyle.Bold;
            dishText.alignment = TextAnchor.MiddleCenter;
            dishText.color = new Color(0.2f, 0.15f, 0.05f);

            // City
            var cnGO = CreateChild(popupGO.transform, "CityName");
            SetAnchors(cnGO, 0.1f, 0.52f, 0.9f, 0.62f);
            var cityText = cnGO.AddComponent<Text>();
            cityText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            cityText.fontSize = 24;
            cityText.alignment = TextAnchor.MiddleCenter;
            cityText.color = new Color(0.4f, 0.3f, 0.2f);

            // Score
            var scGO = CreateChild(popupGO.transform, "Score");
            SetAnchors(scGO, 0.1f, 0.40f, 0.9f, 0.52f);
            var scoreText = scGO.AddComponent<Text>();
            scoreText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            scoreText.fontSize = 20;
            scoreText.alignment = TextAnchor.MiddleCenter;
            scoreText.color = new Color(0.4f, 0.4f, 0.4f);

            // Stars
            Image[] popupStars = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var sGO = CreateChild(popupGO.transform, $"Star{i}");
                SetAnchors(sGO, 0.3f + i * 0.12f, 0.28f, 0.42f + i * 0.12f, 0.40f);
                popupStars[i] = sGO.AddComponent<Image>();
                popupStars[i].color = new Color(1f, 0.84f, 0f);
            }

            // Play button
            var playGO = CreateChild(popupGO.transform, "PlayBtn");
            SetAnchors(playGO, 0.2f, 0.05f, 0.8f, 0.22f);
            var playImg = playGO.AddComponent<Image>();
            playImg.color = new Color(0.2f, 0.75f, 0.3f);
            var playBtn = playGO.AddComponent<Button>();
            playBtn.targetGraphic = playImg;

            var playTextGO = CreateChild(playGO.transform, "Text");
            StretchFill(playTextGO);
            var playText = playTextGO.AddComponent<Text>();
            playText.text = "JOUER !";
            playText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            playText.fontSize = 32;
            playText.fontStyle = FontStyle.Bold;
            playText.alignment = TextAnchor.MiddleCenter;
            playText.color = Color.white;

            // Close button
            var closeGO = CreateChild(popupGO.transform, "CloseBtn");
            var closeRect = closeGO.GetComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(0.88f, 0.88f);
            closeRect.anchorMax = new Vector2(0.98f, 0.98f);
            closeRect.offsetMin = Vector2.zero;
            closeRect.offsetMax = Vector2.zero;
            var closeImg = closeGO.AddComponent<Image>();
            closeImg.color = new Color(0.8f, 0.3f, 0.2f);
            var closeBtn = closeGO.AddComponent<Button>();
            closeBtn.targetGraphic = closeImg;

            var closeTextGO = CreateChild(closeGO.transform, "X");
            StretchFill(closeTextGO);
            var closeText = closeTextGO.AddComponent<Text>();
            closeText.text = "X";
            closeText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            closeText.fontSize = 22;
            closeText.alignment = TextAnchor.MiddleCenter;
            closeText.color = Color.white;

            // Wire LevelInfoPopupUI (AddComponent runs Awake before fields are set,
            // so we call BindButtons after reflection wiring)
            _levelInfoPopup = popupGO.AddComponent<LevelInfoPopupUI>();
            WirePopup(_levelInfoPopup, popupGO, levelText, dishText, cityText, scoreText, playBtn, closeBtn, popupStars);
            _levelInfoPopup.BindButtons();
        }

        #endregion

        #region Wiring Helpers (Runtime)

        private void WireMapNode(MapNodeUI node, Button btn, Text numText, Image icon, Image lockIcon, GameObject glow, Image[] stars)
        {
            // Use reflection to set private serialized fields at runtime
            var t = typeof(MapNodeUI);
            SetField(t, node, "_nodeButton", btn);
            SetField(t, node, "_levelNumberText", numText);
            SetField(t, node, "_nodeIcon", icon);
            SetField(t, node, "_lockIcon", lockIcon);
            SetField(t, node, "_glowEffect", glow);
            SetField(t, node, "_starImages", stars);
        }

        private void WirePopup(LevelInfoPopupUI popup, GameObject panel, Text levelText, Text dishText, Text cityText, Text scoreText, Button playBtn, Button closeBtn, Image[] stars)
        {
            var t = typeof(LevelInfoPopupUI);
            SetField(t, popup, "_popupPanel", panel);
            SetField(t, popup, "_levelNumberText", levelText);
            SetField(t, popup, "_dishNameText", dishText);
            SetField(t, popup, "_cityNameText", cityText);
            SetField(t, popup, "_bestScoreText", scoreText);
            SetField(t, popup, "_playButton", playBtn);
            SetField(t, popup, "_closeButton", closeBtn);
            SetField(t, popup, "_starImages", stars);
        }

        private static void SetField(System.Type type, object obj, string fieldName, object value)
        {
            var field = type.GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
                field.SetValue(obj, value);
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

        private static GameObject CreateChild(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            return go;
        }

        private static void StretchFill(GameObject go)
        {
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void SetAnchors(GameObject go, float xMin, float yMin, float xMax, float yMax)
        {
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(xMin, yMin);
            rect.anchorMax = new Vector2(xMax, yMax);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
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
