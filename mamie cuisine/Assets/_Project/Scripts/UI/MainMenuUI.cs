using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Core;
using MamieCuisine.Gameplay;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Main menu screen with navigation and background animations.
    /// Shows title, player profile, and entry points to gameplay and features.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Title")]
        [SerializeField] private TextMeshProUGUI _titleText;
        [Tooltip("Logo image for the game")]
        [SerializeField] private Image _logoImage;

        [Header("Background Animation")]
        [Tooltip("Steam/smoke image that animates vertically")]
        [SerializeField] private Image _steamImage;
        [SerializeField] private float _steamSpeed = 0.5f;
        [SerializeField] private float _steamAmplitude = 10f;

        [Header("Navigation Buttons")]
        [SerializeField] private Button _playButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _recipeBookButton;
        [SerializeField] private Button _shopButton;
        [SerializeField] private Button _friendsButton;
        [SerializeField] private Button _leaderboardButton;

        [Header("Social Badges")]
        [SerializeField] private GameObject _friendsBadge;
        [SerializeField] private TextMeshProUGUI _friendsBadgeText;

        [Header("Header Display")]
        [SerializeField] private GameObject _caurisDisplay;
        [SerializeField] private GameObject _livesDisplay;

        [Header("Player Profile")]
        [SerializeField] private Image _avatarImage;
        [SerializeField] private TextMeshProUGUI _playerNameText;
        [SerializeField] private TextMeshProUGUI _playerLevelText;

        [Header("Sub-screens")]
        [Tooltip("Map of Cote d'Ivoire with level progression.")]
        [SerializeField] private CoteIvoireMapUI _mapScreen;
        [Tooltip("Settings screen.")]
        [SerializeField] private SettingsScreenUI _settingsScreen;
        [Tooltip("Recipe book collection screen.")]
        [SerializeField] private CahierRecettesUI _recipeBookScreen;
        [Tooltip("Friends list and social screen.")]
        [SerializeField] private FriendsScreenUI _friendsScreen;
        [Tooltip("Leaderboard screen.")]
        [SerializeField] private LeaderboardScreenUI _leaderboardScreen;
        [Tooltip("Shop screen.")]
        [SerializeField] private ShopScreenUI _shopScreen;

        [Header("Event Banner")]
        [SerializeField] private EventBannerUI _eventBanner;

        [Header("VIP Badge")]
        [SerializeField] private GameObject _vipBadge;

        [Header("Placeholders")]
        [Tooltip("Generic popup for 'Coming soon' messages")]
        [SerializeField] private GenericPopupUI _genericPopup;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Private State

        private Vector3 _steamInitialPosition;
        private float _steamAnimationTime;
        private CanvasGroup _canvasGroup;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            // Ensure CanvasGroup exists for visibility control (never use SetActive)
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null)
                _canvasGroup = gameObject.AddComponent<CanvasGroup>();

            // Start hidden — Show() will be called on GameState.MainMenu
            _canvasGroup.alpha = 0f;
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;

            if (_steamImage != null)
            {
                _steamInitialPosition = _steamImage.transform.localPosition;
            }

            // Subscribe to button clicks
            if (_playButton != null)
            {
                _playButton.onClick.AddListener(OnPlayClicked);
            }

            if (_settingsButton != null)
            {
                _settingsButton.onClick.AddListener(OnSettingsClicked);
            }

            if (_recipeBookButton != null)
            {
                _recipeBookButton.onClick.AddListener(OnRecipeBookClicked);
            }

            if (_shopButton != null)
            {
                _shopButton.onClick.AddListener(OnShopClicked);
            }

            if (_friendsButton != null)
            {
                _friendsButton.onClick.AddListener(OnFriendsClicked);
            }

            if (_leaderboardButton != null)
            {
                _leaderboardButton.onClick.AddListener(OnLeaderboardClicked);
            }

            if (_enableDebugLogs)
            {
                Debug.Log("[MainMenuUI] Awake complete");
            }
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);
            GameEvents.Subscribe<GameEvents.MapScreenEvent>(OnMapScreenEvent);
            GameEvents.Subscribe<GameEvents.FriendsListChangedEvent>(OnFriendsListChanged);
            GameEvents.Subscribe<GameEvents.VIPStatusChangedEvent>(OnVIPStatusChanged);
            GameEvents.Subscribe<GameEvents.EventsListUpdatedEvent>(OnEventsListUpdated);

            if (_enableDebugLogs)
            {
                Debug.Log("[MainMenuUI] Subscribed to GameStateChangedEvent");
            }
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);
            GameEvents.Unsubscribe<GameEvents.MapScreenEvent>(OnMapScreenEvent);
            GameEvents.Unsubscribe<GameEvents.FriendsListChangedEvent>(OnFriendsListChanged);
            GameEvents.Unsubscribe<GameEvents.VIPStatusChangedEvent>(OnVIPStatusChanged);
            GameEvents.Unsubscribe<GameEvents.EventsListUpdatedEvent>(OnEventsListUpdated);

            if (_enableDebugLogs)
            {
                Debug.Log("[MainMenuUI] Unsubscribed from GameStateChangedEvent");
            }
        }

        private void OnDestroy()
        {
            // Clean up button listeners
            if (_playButton != null)
            {
                _playButton.onClick.RemoveListener(OnPlayClicked);
            }

            if (_settingsButton != null)
            {
                _settingsButton.onClick.RemoveListener(OnSettingsClicked);
            }

            if (_recipeBookButton != null)
            {
                _recipeBookButton.onClick.RemoveListener(OnRecipeBookClicked);
            }

            if (_shopButton != null)
            {
                _shopButton.onClick.RemoveListener(OnShopClicked);
            }

            if (_friendsButton != null)
            {
                _friendsButton.onClick.RemoveListener(OnFriendsClicked);
            }

            if (_leaderboardButton != null)
            {
                _leaderboardButton.onClick.RemoveListener(OnLeaderboardClicked);
            }

            if (_enableDebugLogs)
            {
                Debug.Log("[MainMenuUI] OnDestroy complete");
            }
        }

        private void Update()
        {
            AnimateSteam();
        }

        #endregion

        #region Public API

        /// <summary>
        /// Shows the main menu UI.
        /// </summary>
        public void Show()
        {
            Debug.Log($"[MainMenuUI] Show() called. active={gameObject.activeSelf}, scale={transform.localScale}, canvasGroup={_canvasGroup != null}");

            // Ensure GameObject is active (Awake may not have run if it started inactive)
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);

            // Fix scale if zero (scene bug)
            if (transform.localScale == Vector3.zero)
                transform.localScale = Vector3.one;

            if (_canvasGroup == null)
            {
                _canvasGroup = GetComponent<CanvasGroup>();
                if (_canvasGroup == null)
                    _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            _canvasGroup.alpha = 1f;
            _canvasGroup.blocksRaycasts = true;
            _canvasGroup.interactable = true;

            // Verify Canvas component is enabled and has high enough sorting order
            var canvas = GetComponent<Canvas>();
            if (canvas != null)
            {
                if (!canvas.enabled)
                    canvas.enabled = true;

                // MainMenu must render above gameplay canvases (HUD=10, Map=15)
                if (canvas.sortingOrder < 20)
                    canvas.sortingOrder = 20;
            }

            // Hide gameplay canvases that shouldn't be visible during MainMenu
            HideGameplayCanvases();

            // Ensure there's an opaque background so the camera/grid doesn't show through
            EnsureBackground();

            Debug.Log($"[MainMenuUI] Show() done. alpha={_canvasGroup.alpha}, scale={transform.localScale}, canvas={canvas != null && canvas.enabled}, sortingOrder={canvas?.sortingOrder}, renderMode={canvas?.renderMode}");

            // Debug: check children
            for (int i = 0; i < transform.childCount; i++)
            {
                var child = transform.GetChild(i);
                Debug.Log($"[MainMenuUI] Child[{i}]: '{child.name}' active={child.gameObject.activeSelf}, scale={child.localScale}");
            }

            // Debug: list all active canvases and their sorting orders
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (c.gameObject.activeSelf && c.enabled)
                    Debug.Log($"[MainMenuUI] Active Canvas: '{c.gameObject.name}' sortingOrder={c.sortingOrder} renderMode={c.renderMode}");
            }

            RefreshPlayerProfile();

            // Refresh VIP badge
            if (_vipBadge != null)
            {
                _vipBadge.SetActive(MamieCuisine.Economy.VIPManager.IsVip);
            }

            // Refresh event banner
            RefreshEventBanner();
        }

        /// <summary>
        /// Hides the main menu UI.
        /// </summary>
        public void Hide()
        {
            if (_canvasGroup == null)
            {
                _canvasGroup = GetComponent<CanvasGroup>();
                if (_canvasGroup == null)
                    _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            _canvasGroup.alpha = 0f;
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;

            if (_enableDebugLogs)
            {
                Debug.Log("[MainMenuUI] Main menu hidden");
            }
        }

        #endregion

        #region Event Handlers

        private void OnGameStateChanged(GameEvents.GameStateChangedEvent evt)
        {
            if (evt.NewState == GameState.MainMenu)
            {
                // Don't show the main menu when transitioning from Boot.
                // The boot flow goes Boot → splash → Map, so MainMenu should
                // stay hidden to avoid flashing the Play button behind the splash.
                if (evt.PreviousState != GameState.Boot)
                {
                    Show();
                }
            }
            else
            {
                Hide();
            }

            if (_enableDebugLogs)
            {
                Debug.Log($"[MainMenuUI] GameState changed: {evt.PreviousState} -> {evt.NewState}");
            }
        }

        private void OnMapScreenEvent(GameEvents.MapScreenEvent evt)
        {
            if (!evt.IsShowing)
            {
                // Map closed → re-show main menu
                Show();
            }
        }

        private void OnPlayClicked()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[MainMenuUI] Play button clicked");
            }

            // Multi-scene mode: use MainMenuSceneController to navigate to Map scene
            var sceneController = FindFirstObjectByType<MainMenuSceneController>();
            if (sceneController != null)
            {
                Hide();
                sceneController.NavigateToMap();
                return;
            }

            // Legacy single-scene mode: open map sub-screen
            if (_mapScreen != null)
            {
                _mapScreen.Show();
                Hide();
                GameEvents.Publish(new GameEvents.MapScreenEvent { IsShowing = true });
            }
            else
            {
                // Fallback: start highest unlocked level directly
                if (GameManager.Instance == null)
                {
                    Debug.LogError("[MainMenuUI] GameManager instance not found!");
                    return;
                }

                if (LevelManager.HasInstance)
                {
                    LevelManager.SelectedLevelNumber = LevelManager.Instance.HighestUnlockedLevel;
                }

                GameManager.Instance.ChangeState(GameState.Loading);
            }
        }

        private void OnSettingsClicked()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[MainMenuUI] Settings button clicked");
            }

            if (_settingsScreen != null)
            {
                _settingsScreen.Show();
            }
            else
            {
                Debug.LogError("[MainMenuUI] SettingsScreenUI not found!");
            }
        }

        private void OnRecipeBookClicked()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[MainMenuUI] Recipe book button clicked");
            }

            if (_recipeBookScreen != null)
            {
                _recipeBookScreen.Show();
            }
            else if (_genericPopup != null)
            {
                _genericPopup.Show(
                    "Cahier de Recettes",
                    "Bientot disponible !",
                    "OK",
                    null
                );
            }
        }

        private void OnShopClicked()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[MainMenuUI] Shop button clicked");
            }

            if (_shopScreen != null)
            {
                _shopScreen.Show("Cauris");
            }
            else
            {
                // Fallback: use event for decoupled opening
                GameEvents.Publish(new GameEvents.OpenShopEvent { TabName = "Cauris" });
            }
        }

        private void OnFriendsClicked()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[MainMenuUI] Friends button clicked");
            }

            if (_friendsScreen != null)
            {
                _friendsScreen.Show();
            }
            else if (_genericPopup != null)
            {
                _genericPopup.Show("Amis", "Bientot disponible !", "OK", null);
            }
        }

        private void OnLeaderboardClicked()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[MainMenuUI] Leaderboard button clicked");
            }

            if (_leaderboardScreen != null)
            {
                _leaderboardScreen.Show();
            }
            else if (_genericPopup != null)
            {
                _genericPopup.Show("Classement", "Bientot disponible !", "OK", null);
            }
        }

        private void OnFriendsListChanged(GameEvents.FriendsListChangedEvent evt)
        {
            if (_friendsBadge != null)
            {
                _friendsBadge.SetActive(evt.PendingRequestCount > 0);
            }
            if (_friendsBadgeText != null)
            {
                _friendsBadgeText.text = evt.PendingRequestCount.ToString();
            }
        }

        private void OnVIPStatusChanged(GameEvents.VIPStatusChangedEvent evt)
        {
            if (_vipBadge != null)
            {
                _vipBadge.SetActive(evt.IsVip);
            }
        }

        private void OnEventsListUpdated(GameEvents.EventsListUpdatedEvent evt)
        {
            RefreshEventBanner();
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// Ensures the MainMenu has an opaque background image so the 3D camera
        /// and gameplay grids don't show through. Creates one at runtime if missing.
        /// </summary>
        private void EnsureBackground()
        {
            Transform safeArea = transform.Find("SafeArea");
            Transform parent = safeArea != null ? safeArea : transform;

            // Check if a background already exists
            Transform existingBg = parent.Find("MainMenuBackground");
            if (existingBg != null) return;

            // Create a full-screen background as the first child
            var bgGO = new GameObject("MainMenuBackground");
            bgGO.transform.SetParent(parent, false);
            bgGO.transform.SetAsFirstSibling();

            var bgRect = bgGO.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;

            var bgImage = bgGO.AddComponent<Image>();
            // Warm beige color matching Ivorian theme
            bgImage.color = new Color(0.92f, 0.87f, 0.76f, 1f);
            bgImage.raycastTarget = false;
        }

        /// <summary>
        /// Hides gameplay canvases that should not be visible during MainMenu.
        /// Uses name matching to avoid assembly dependencies.
        /// </summary>
        private void HideGameplayCanvases()
        {
            string[] gameplayCanvasNames = {
                "KitchenHud_Canvas", "MarketHud_Canvas", "Canvas_Hostess",
                "FloatingTextCanvas_Overlay", "Canvas_Subtitle", "ComboMultiplier_Canvas",
                "[ScreenFlash] Overlay", "[ScreenBorderGlow] Overlay",
                "FlyAnimation_Canvas", "Canvas_Gallery", "Canvas_RecipeBook",
                "CoteIvoireMap_Canvas", "PauseMenu_Canvas", "MamieBubble_Canvas",
                "UICanvas"
            };

            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (c == null || c.gameObject == gameObject) continue;

                foreach (var name in gameplayCanvasNames)
                {
                    if (c.gameObject.name == name)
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
        /// Refreshes the event banner from EventManager if available.
        /// Uses SendMessage to avoid assembly dependency on Gameplay.
        /// </summary>
        private void RefreshEventBanner()
        {
            if (_eventBanner == null) return;

            // Try to find EventManager via FindObjectOfType (avoids hard dependency)
            var eventManager = FindFirstObjectByType<EventManager>();
            if (eventManager == null)
            {
                _eventBanner.Hide();
                return;
            }

            var activeEvents = eventManager.GetActiveEvents();
            if (activeEvents != null && activeEvents.Count > 0)
            {
                var evt = activeEvents[0];
                int progress = eventManager.GetProgress(evt.event_key);
                int target = (evt.rewards != null && evt.rewards.Length > 0) ? evt.rewards[0].day : 10;
                string rewardDesc = (evt.rewards != null && evt.rewards.Length > 0)
                    ? $"{evt.rewards[0].cauris} cauris"
                    : "";
                _eventBanner.Show(evt.event_key, evt.title, evt.end_date, progress, target, rewardDesc);
            }
            else
            {
                _eventBanner.Hide();
            }
        }

        /// <summary>
        /// Animates the steam image with a vertical sine wave motion.
        /// </summary>
        private void AnimateSteam()
        {
            if (_steamImage == null)
            {
                return;
            }

            _steamAnimationTime += Time.deltaTime * _steamSpeed;
            float offsetY = Mathf.Sin(_steamAnimationTime) * _steamAmplitude;

            Vector3 newPosition = _steamInitialPosition;
            newPosition.y += offsetY;
            _steamImage.transform.localPosition = newPosition;
        }

        /// <summary>
        /// Refreshes player profile display with current data.
        /// </summary>
        private void RefreshPlayerProfile()
        {
            // Load player data from PlayerPrefs
            string playerName = PlayerPrefs.GetString("PlayerName", "Mamie");
            int playerLevel = PlayerPrefs.GetInt("PlayerLevel", 1);

            if (_playerNameText != null)
            {
                _playerNameText.text = playerName;
            }

            if (_playerLevelText != null)
            {
                _playerLevelText.text = $"Niveau {playerLevel}";
            }

            if (_enableDebugLogs)
            {
                Debug.Log($"[MainMenuUI] Player profile refreshed: {playerName}, Level {playerLevel}");
            }
        }

        #endregion
    }
}
