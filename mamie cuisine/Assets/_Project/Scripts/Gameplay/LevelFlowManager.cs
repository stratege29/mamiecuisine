using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Economy;
using MamieCuisine.Network;
using MamieCuisine.Utils;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Data holder for the Victory results screen.
    /// Passed to the results UI via SendMessage to avoid assembly dependency.
    ///
    /// Sprint 10: Enhanced with per-stage breakdown and weakest-link stars.
    /// </summary>
    public class VictoryData
    {
        public int Score;
        public int Stars;
        public int CaurisEarned;
        public string DishName;
        public int LevelNumber;
        public string LegendaryIngredient;
        public Sprite DishSprite;

        // Per-stage breakdown
        public int KitchenScore;
        public int KitchenStars;
        public float KitchenAvgFire;
        public int KitchenCascadeX3;

        // Power-up rewards (milestone unlock or 3-star bonus)
        public string MilestoneUnlockName;
        public string BonusPowerUpName;
    }

    /// <summary>
    /// Data holder for the Defeat results screen.
    /// Passed to the results UI via SendMessage to avoid assembly dependency.
    /// </summary>
    public class DefeatData
    {
        public KitchenEndReason Reason;
        public string DishName;
        public int Score;
        public string StageName;
    }

    /// <summary>
    /// Central orchestrator for the complete level flow:
    ///   Intro → Market → Kitchen → Victory / Defeat
    ///
    /// Attached to the root GameObject of the LevelPlay scene.
    /// Coordinates MarketGameManager, KitchenGameManager,
    /// GameSessionService, and GameManager state transitions.
    /// </summary>
    public class LevelFlowManager : MonoBehaviour
    {
        #region Flow State

        /// <summary>
        /// Tracks which phase of the level flow is currently active.
        /// </summary>
        public enum FlowState
        {
            Idle,
            PowerUpSelection,
            Market,
            MarketRecap,
            Kitchen,
            Victory,
            Defeat
        }

        #endregion

        #region Serialized Fields

        [Header("Level Configuration")]
        [SerializeField] private SO_LevelConfig _levelConfig;

        [Header("Splash Screen")]
        [SerializeField] [Tooltip("Canvas_Splash GameObject with SplashScreenUI. If null, boot proceeds immediately.")]
        private GameObject _splashScreenObject;

        [Header("Section Root GameObjects")]
        [SerializeField] private GameObject _marketSection;
        [SerializeField] private GameObject _kitchenSection;
        [SerializeField] private GameObject _mamieSection;
        [SerializeField] private GameObject _resultsSection;

        [Header("Result Screens (children of ResultsSection)")]
        [SerializeField] private GameObject _victoryScreen;
        [SerializeField] private GameObject _defeatScreen;

        [Header("Managers")]
        [SerializeField] private MarketGameManager _marketManager;
        [SerializeField] private KitchenGameManager _kitchenManager;

        [Header("Mamie")]
        [SerializeField] private MamieChallengeManager _mamieManager;
        [SerializeField] private GameObject _mamieDialogueUIObject;
        [SerializeField] private VoiceManager _voiceManager;
        [SerializeField] private GameObject _mamieHostessUIObject;
        private IMamieHostess _mamieHostess;

        [Header("Tutorial")]
        [SerializeField] private TutorialManager _tutorialManager;
        [SerializeField] private GameObject _tutorialOverlay;

        [Header("Power-Up Selection")]
        [SerializeField] private GameObject _powerUpSelectionSection;
        [SerializeField] private GameObject _creditMamiePopup;

        [Header("Lives")]
        [SerializeField] private GameObject _noLivesPopup;

        [Header("Popups")]
        [SerializeField] private GameObject _insufficientCaurisPopup;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs = true;
        [SerializeField] [Tooltip("Auto-equip a power-up for testing (Editor/Dev only)")]
        private PowerUpType _debugAutoEquipPowerUp = PowerUpType.None;

        #endregion

        #region Private State

        private FlowState _currentFlowState = FlowState.Idle;
        private Dictionary<string, int> _basketData;
        private int _kitchenScore;
        private int _kitchenStars;

        // Sprint 10: Level-wide score aggregation (weakest link rule)
        private LevelScoreManager _levelScoreManager;

        // Power-up selections for the current level (4 slots, no legendaries)
        private PowerUpType[] _equippedPowerUpTypes = new PowerUpType[GameConstants.POWERUP_SLOT_COUNT];
        private IPowerUp[] _equippedPowerUps = new IPowerUp[GameConstants.POWERUP_SLOT_COUNT];

        #endregion

        #region Properties

        /// <summary>Current phase of the level flow.</summary>
        public FlowState CurrentFlowState => _currentFlowState;

        /// <summary>The level config driving this flow. Can be set before Start().</summary>
        public SO_LevelConfig LevelConfig
        {
            get => _levelConfig;
            set => _levelConfig = value;
        }

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            // Hide all gameplay sections immediately to prevent a visible flash
            // before Start() runs and the splash screen is shown.
            SetSectionActive(_powerUpSelectionSection, false);
            SetSectionActive(_marketSection, false);
            SetSectionActive(_kitchenSection, false);
            SetSectionActive(_mamieSection, false);
            SetSectionActive(_resultsSection, false);

            EnsureEventSystemInputModule();
        }

        private void Start()
        {
            // Ensure HUD canvases are active so their OnEnable() fires and events get subscribed.
            // HUDs now use CanvasGroup (alpha=0) for hiding instead of SetActive(false).
            EnsureHudCanvasesActive();

            // Grant starter kit on first launch (1x Oeil de Mamie)
            InventoryManager.GrantStarterKit();

            // Initialize free chest timer
            FreeChestManager.EnsureInitialized();

            // Sections already hidden in Awake() to prevent first-frame flash.

            // A level should be pre-selected via LevelManager before this scene loads.
            // In multi-scene flow: Map → MapSceneController.NavigateToGameplay() → here.
            if (LevelManager.HasInstance && LevelManager.SelectedLevelNumber > 0)
            {
                LogDebug($"Pre-selected level {LevelManager.SelectedLevelNumber}. Starting directly.");
                if (GameManager.Instance != null &&
                    GameManager.Instance.CurrentState != GameState.Loading)
                {
                    GameManager.Instance.ChangeState(GameState.Loading);
                }
                ResolveAndStartLevel();
                return;
            }

            // Fallback: no level selected (editor testing or direct scene open)
            // In Editor, start the level from inspector config for quick testing.
            // In a build, return to map since we should never reach here without a selection.
            if (Application.isEditor)
            {
                LogDebug("No level selected (Editor). Auto-starting level from inspector config.");
                ResolveAndStartLevel();
            }
            else if (GameManager.Instance != null)
            {
                LogDebug("No level selected. Returning to map.");
                GameManager.Instance.ReturnToMap();
            }
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);
            GameEvents.Subscribe<GameEvents.LevelRetryRequestedEvent>(OnLevelRetryRequested);
            GameEvents.Subscribe<GameEvents.LevelQuitRequestedEvent>(OnLevelQuitRequested);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);
            GameEvents.Unsubscribe<GameEvents.LevelRetryRequestedEvent>(OnLevelRetryRequested);
            GameEvents.Unsubscribe<GameEvents.LevelQuitRequestedEvent>(OnLevelQuitRequested);
        }

        /// <summary>
        /// Handles quit-to-map from the pause menu. Symmetric to OnReturnToMap (defeat screen),
        /// but also tears down market/kitchen/mamie sections that are still active mid-level.
        /// Without this cleanup, event subscriptions on _marketManager/_kitchenManager leak into
        /// the next level attempt and input/state can get wedged.
        /// </summary>
        private void OnLevelQuitRequested(GameEvents.LevelQuitRequestedEvent evt)
        {
            LogDebug("Level quit requested from pause menu");

            // Kill in-flight phase coroutines (ActivateAndInitialize*, hostess
            // sequences…) BEFORE deactivating their sections — surviving
            // coroutines touched deactivated objects on the next frame.
            StopAllCoroutines();
            _marketManager?.ResetMarket();

            UnsubscribeAll();
            SetSectionActive(_powerUpSelectionSection, false);
            SetSectionActive(_marketSection, false);
            SetSectionActive(_kitchenSection, false);
            SetSectionActive(_mamieSection, false);
            SetSectionActive(_resultsSection, false);
            _currentFlowState = FlowState.Idle;
        }

        private void OnDestroy()
        {
            UnsubscribeAll();
        }

        /// <summary>
        /// Listens for game state changes to trigger level flow.
        /// When state transitions to Loading (from MainMenu), starts a new level.
        /// </summary>
        private void OnGameStateChanged(GameEvents.GameStateChangedEvent evt)
        {
            if (evt.NewState == GameState.Loading &&
                (evt.PreviousState == GameState.MainMenu || evt.PreviousState == GameState.Map))
            {
                // Clean up any stale sections from a previous level session
                UnsubscribeAll();

                SetSectionActive(_powerUpSelectionSection, false);
                SetSectionActive(_marketSection, false);
                SetSectionActive(_kitchenSection, false);
                SetSectionActive(_mamieSection, false);
                SetSectionActive(_resultsSection, false);
                _currentFlowState = FlowState.Idle;

                ResolveAndStartLevel();
            }
        }

        private void OnLevelRetryRequested(GameEvents.LevelRetryRequestedEvent evt)
        {
            LogDebug("Level retry requested from pause menu");
            RetryLevel();
        }

        /// <summary>
        /// Resolves the level config from LevelManager (selected or frontier level)
        /// and starts the level flow. Falls back to Inspector config if LevelManager
        /// is not available.
        /// </summary>
        private void ResolveAndStartLevel()
        {
            // Try to get level config from LevelManager
            if (LevelManager.HasInstance)
            {
                int levelNumber = LevelManager.Instance.ConsumeSelectedLevel();
                var config = LevelManager.Instance.GetLevelConfig(levelNumber);

                if (config != null)
                {
                    _levelConfig = config;
                    LogDebug($"Level resolved from LevelManager: {levelNumber}");
                }
                else
                {
                    Debug.LogWarning($"[LevelFlowManager] No config for level {levelNumber}. Using Inspector fallback.");
                }
            }

            if (_levelConfig != null)
            {
                StartLevel();
            }
            else
            {
                Debug.LogError("[LevelFlowManager] No SO_LevelConfig available. Cannot start level.");
            }
        }

        #endregion

        #region Public API

        /// <summary>
        /// Begins the level flow from the top. Call this if setting _levelConfig at runtime
        /// after Start() has already run.
        /// </summary>
        public void StartLevel()
        {
            if (_levelConfig == null)
            {
                Debug.LogError("[LevelFlowManager] Cannot start level: SO_LevelConfig is null.");
                return;
            }

            if (_levelConfig.dish == null)
            {
                Debug.LogError($"[LevelFlowManager] Cannot start level {_levelConfig.levelNumber}: SO_DishData (dish) is null. Run 'Mamie Cuisine > Sprint 18 > Setup Complet' to create dish assets.");
                return;
            }

            LogDebug($"Starting level {_levelConfig.levelNumber}: {_levelConfig.dish.dishName} ({_levelConfig.dish.cityName})");

            // Ensure we're in Loading state for valid transitions to Market/Kitchen.
            // After Victory/Defeat the state is Results; Results → Loading is valid,
            // and Loading → Market is valid. Without this, Results → Market would fail.
            if (GameManager.Instance != null)
            {
                var current = GameManager.Instance.CurrentState;
                if (current != GameState.Loading && current != GameState.Boot)
                {
                    GameManager.Instance.ChangeState(GameState.Loading);
                }
            }

            // Check lives
            if (!LivesManager.HasLives)
            {
                LogDebug("No lives available. Showing no-lives popup.");
                if (_noLivesPopup != null)
                {
                    _noLivesPopup.SetActive(true);
                    _noLivesPopup.BroadcastMessage("Configure",
                        new System.Action(OnNoLivesReturn),
                        SendMessageOptions.DontRequireReceiver);
                }
                return;
            }

            // Validate cauris balance
            int budget = Mathf.RoundToInt(_levelConfig.marketBudget);
            if (!GameSessionService.CanAffordLevel(budget))
            {
                // Check if Credit Mamie can help
                if (CreditMamieManager.IsEligible)
                {
                    LogDebug("Insufficient cauris but Credit Mamie eligible. Showing popup.");
                    if (_creditMamiePopup != null)
                    {
                        _creditMamiePopup.SetActive(true);
                        _creditMamiePopup.BroadcastMessage("Configure",
                            new System.Action<bool>(OnCreditMamieResult),
                            SendMessageOptions.DontRequireReceiver);
                    }
                    else
                    {
                        // No popup UI, auto-claim
                        CreditMamieManager.ClaimCredit();
                    }
                    return;
                }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
                Debug.LogWarning($"[LevelFlowManager] Insufficient cauris ({GameSessionService.CaurisBalance} < {budget}). Auto-resetting to default for testing.");
                GameSessionService.ResetToDefault();
#else
                Debug.LogWarning($"[LevelFlowManager] Cannot afford level. Balance: {GameSessionService.CaurisBalance}, Budget: {budget}");
                ShowInsufficientCaurisPopup(GameSessionService.CaurisBalance, budget);
                return;
#endif
            }

            // Debit cauris for market budget
            bool sessionStarted = GameSessionService.StartSession(_levelConfig.levelNumber, budget);
            if (!sessionStarted)
            {
                Debug.LogWarning("[LevelFlowManager] GameSessionService.StartSession failed.");
                return;
            }

            // Publish level started event
            GameEvents.Publish(new GameEvents.LevelStartedEvent
            {
                LevelNumber = _levelConfig.levelNumber,
                DishName = _levelConfig.dish.dishName,
                CityName = _levelConfig.dish.cityName
            });

            // Reset transient state
            _basketData = null;
            _kitchenScore = 0;
            _kitchenStars = 0;
            _levelScoreManager = new LevelScoreManager();
            for (int i = 0; i < GameConstants.POWERUP_SLOT_COUNT; i++)
            {
                _equippedPowerUpTypes[i] = PowerUpType.None;
                _equippedPowerUps[i] = null;
            }

            // Set current Mamie + dish for voice manager
            if (_voiceManager != null && _levelConfig.mamie != null)
            {
                _voiceManager.SetCurrentMamie(_levelConfig.mamie);
                _voiceManager.SetCurrentDish(_levelConfig.dish);
            }

            // Show pre-market hostess screen, then proceed to power-up selection or market
            if (_mamieHostessUIObject != null && _levelConfig.mamie != null)
            {
                _mamieHostessUIObject.SetActive(true);
                if (_mamieHostess == null)
                    _mamieHostess = _mamieHostessUIObject.GetComponent<IMamieHostess>();

                if (_mamieHostess != null)
                {
                    _mamieHostess.SetCurrentDish(_levelConfig.dish);
                    string dishName = _levelConfig.dish?.dishName ?? "un bon plat";
                    LogDebug($"Showing pre-market hostess. dishName={dishName}");
                    _mamieHostess.ShowPreMarket(_levelConfig.mamie, dishName, OnPreMarketHostessComplete);
                }
                else
                {
                    Debug.LogWarning("[LevelFlowManager] _mamieHostessUIObject has no IMamieHostess component!");
                    OnPreMarketHostessComplete();
                }
            }
            else
            {
                LogDebug($"Skipping pre-market hostess (obj={_mamieHostessUIObject != null}, mamie={_levelConfig.mamie != null}).");
                OnPreMarketHostessComplete();
            }
        }

        /// <summary>
        /// Retries the current level from scratch (deactivates everything, restarts flow).
        /// </summary>
        public void RetryLevel()
        {
            LogDebug("Retrying level...");

            UnsubscribeAll();

            // Deactivate all sections

            SetSectionActive(_powerUpSelectionSection, false);
            SetSectionActive(_marketSection, false);
            SetSectionActive(_kitchenSection, false);
            SetSectionActive(_mamieSection, false);
            SetSectionActive(_resultsSection, false);

            // Reset managers
            if (_marketManager != null)
                _marketManager.ResetMarket();

            _currentFlowState = FlowState.Idle;

            StartLevel();
        }

        /// <summary>
        /// Loads and starts a specific level by number.
        /// Fetches the config from LevelManager and begins the flow.
        /// </summary>
        public void LoadLevel(int levelNumber)
        {
            if (!LevelManager.HasInstance)
            {
                Debug.LogError("[LevelFlowManager] LevelManager not found. Cannot load level.");
                return;
            }

            var config = LevelManager.Instance.GetLevelConfig(levelNumber);
            if (config == null)
            {
                Debug.LogError($"[LevelFlowManager] No config found for level {levelNumber}.");
                return;
            }

            _levelConfig = config;
            RetryLevel();
        }

        /// <summary>
        /// Loads the next level after the current one.
        /// Called by VictoryScreenUI "Niveau Suivant" button.
        /// </summary>
        public void OnNextLevel()
        {
            if (_levelConfig == null) return;

            int nextLevel = _levelConfig.levelNumber + 1;
            LogDebug($"Loading next level: {nextLevel}");
            LoadLevel(nextLevel);
        }

        #endregion

        #region Pre-Market

        private void OnPreMarketHostessComplete()
        {
            // Debug auto-equip: skip selection UI and equip directly
            if (_debugAutoEquipPowerUp != PowerUpType.None
                && _equippedPowerUps[0] == null && _equippedPowerUps[1] == null && _equippedPowerUps[2] == null)
            {
                LogDebug($"[DEBUG] Auto-equipping PowerUp={_debugAutoEquipPowerUp}");
                ApplyDebugAutoEquip();
                StartMarketPhase();
                return;
            }

            // Preparation/PowerUp selection step removed from flow — auto-equip from inventory.
            if (_powerUpSelectionSection != null)
                SetSectionActive(_powerUpSelectionSection, false);

            // Grant free common powerups if inventory is completely empty
            if (!InventoryManager.HasAnyPowerUp())
            {
                InventoryManager.GrantPowerUp(PowerUpType.OeilDeMamie, 1);
                InventoryManager.GrantPowerUp(PowerUpType.EventailDeMamie, 1);
                Debug.Log("[LevelFlowManager] Inventory empty — granted 1x Oeil + 1x Eventail as free refill");
            }

            AutoEquipFromInventory();
            StartMarketPhase();
        }

        /// <summary>
        /// Auto-equips up to 4 power-ups from the player's inventory (in PowerUpType enum order).
        /// Replaces the removed Preparation step. Each equipped power-up is consumed from inventory.
        /// </summary>
        private void AutoEquipFromInventory()
        {
            int currentLevel = _levelConfig != null ? _levelConfig.levelNumber : -1;

            // Retry of the same level: keep the loadout and refresh instances,
            // but do NOT consume inventory again — each retry used to burn up
            // to 4 more power-ups from the player's inventory.
            if (currentLevel >= 0 && currentLevel == _lastEquippedLevelNumber)
            {
                for (int i = 0; i < _equippedPowerUpTypes.Length; i++)
                {
                    if (_equippedPowerUpTypes[i] != PowerUpType.None)
                        _equippedPowerUps[i] = PowerUpFactory.Create(_equippedPowerUpTypes[i]);
                }
                LogDebug($"AutoEquipFromInventory: retry of level {currentLevel} — loadout kept, inventory untouched.");
                return;
            }

            // Fresh level: clear any loadout left from the previous level.
            for (int i = 0; i < _equippedPowerUpTypes.Length; i++)
            {
                _equippedPowerUpTypes[i] = PowerUpType.None;
                _equippedPowerUps[i] = null;
            }

            int slot = 0;
            foreach (PowerUpType type in System.Enum.GetValues(typeof(PowerUpType)))
            {
                if (slot >= GameConstants.POWERUP_SLOT_COUNT) break;
                if (type == PowerUpType.None) continue;

                int count = InventoryManager.GetPowerUpCount(type);
                if (count <= 0) continue;

                var powerUp = PowerUpFactory.Create(type);
                if (powerUp == null)
                {
                    Debug.LogWarning($"[LevelFlowManager] PowerUpFactory.Create({type}) returned null");
                    continue;
                }

                _equippedPowerUpTypes[slot] = type;
                _equippedPowerUps[slot] = powerUp;
                InventoryManager.ConsumePowerUp(type);

                var icon = PowerUpTypeHelper.GetIcon(type);
                Debug.Log($"[LevelFlowManager] Auto-equipped slot {slot}: {type} (inventory had {count}, icon={icon?.name ?? "NULL"})");
                slot++;
            }

            if (slot == 0)
                Debug.LogWarning("[LevelFlowManager] AutoEquipFromInventory: no power-ups in inventory!");
            else
                Debug.Log($"[LevelFlowManager] AutoEquipFromInventory: equipped {slot}/{GameConstants.POWERUP_SLOT_COUNT} slots");

            _lastEquippedLevelNumber = currentLevel;
        }

        // Level for which inventory was already consumed (retry guard).
        private int _lastEquippedLevelNumber = -1;

        /// <summary>
        /// Debug helper: auto-equips power-up into slot 0 without consuming inventory.
        /// Set _debugAutoEquipPowerUp in Inspector to test.
        /// </summary>
        private void ApplyDebugAutoEquip()
        {
            if (_debugAutoEquipPowerUp != PowerUpType.None)
            {
                var powerUp = PowerUpFactory.Create(_debugAutoEquipPowerUp);
                if (powerUp != null)
                {
                    _equippedPowerUpTypes[0] = _debugAutoEquipPowerUp;
                    _equippedPowerUps[0] = powerUp;
                    LogDebug($"[DEBUG] Equipped power-up in slot 0: {PowerUpTypeHelper.GetDisplayName(_debugAutoEquipPowerUp)}");
                }
                else
                {
                    UnityEngine.Debug.LogWarning($"[LevelFlowManager] Debug auto-equip: unknown PowerUpType {(int)_debugAutoEquipPowerUp}. Reset it in Inspector.");
                    _debugAutoEquipPowerUp = PowerUpType.None;
                }
            }
        }

        #endregion

        #region Power-Up Selection Phase

        private void StartPowerUpSelectionPhase()
        {
            _currentFlowState = FlowState.PowerUpSelection;
            LogDebug("Phase: PowerUpSelection");

            SetSectionActive(_powerUpSelectionSection, true);

            // Configure the selection UI with callbacks
            if (_powerUpSelectionSection != null)
            {
                _powerUpSelectionSection.BroadcastMessage("Configure",
                    new System.Action<PowerUpType[]>(OnPowerUpSelected),
                    SendMessageOptions.DontRequireReceiver);
            }
        }

        /// <summary>
        /// Called when the player confirms their power-up selection (up to 3 slots).
        /// Creates the effect instances and proceeds to the market phase.
        /// </summary>
        private void OnPowerUpSelected(PowerUpType[] selectedTypes)
        {
            for (int i = 0; i < GameConstants.POWERUP_SLOT_COUNT; i++)
            {
                var type = (i < selectedTypes.Length) ? selectedTypes[i] : PowerUpType.None;
                _equippedPowerUpTypes[i] = type;
                if (type != PowerUpType.None)
                {
                    _equippedPowerUps[i] = PowerUpFactory.Create(type);
                    InventoryManager.ConsumePowerUp(type);
                    LogDebug($"Equipped power-up slot {i}: {PowerUpTypeHelper.GetDisplayName(type)}");
                }
                else
                {
                    _equippedPowerUps[i] = null;
                }
            }

            SetSectionActive(_powerUpSelectionSection, false);
            StartMarketPhase();
        }

        /// <summary>
        /// Called when the Credit Mamie popup result is received.
        /// If accepted, claims the credit and restarts the level flow.
        /// </summary>
        private void OnCreditMamieResult(bool accepted)
        {
            if (_creditMamiePopup != null)
                _creditMamiePopup.SetActive(false);

            if (accepted)
            {
                CreditMamieManager.ClaimCredit();
                LogDebug("Credit Mamie claimed. Restarting level...");
                StartLevel();
            }
            else
            {
                LogDebug("Credit Mamie declined. Returning to map.");
                GameManager.Instance.ReturnToMap();
            }
        }

        #endregion

        #region Market Phase

        private void StartMarketPhase()
        {
            _currentFlowState = FlowState.Market;
            LogDebug("Phase: Market");

            // The results screen hides the HUD canvases (alpha 0, raycasts off)
            // and nothing restored them — retry/next-level ran with an invisible,
            // untouchable HUD. Restore on every phase entry.
            RestoreHudCanvas("MarketHud_Canvas");

            // Transition game state
            GameManager.Instance.ChangeState(GameState.Market);

            // Configure market before activation
            if (_marketManager != null)
            {
                TileType[] marketRecipe = null;
                if (_levelConfig.dish != null && _levelConfig.dish.requiredIngredients.Count > 0)
                {
                    marketRecipe = ConvertRecipeToTileTypes(_levelConfig.dish.requiredIngredients);
                }

                // Sprint 19: Compute move budget, caisses, parasites from zone defaults
                int moves = GetMarketMoves();
                int caisseCount = GetMarketCaisseCount();
                int caisseHealth = GetMarketCaisseHealth();
                TileType[] parasites = GetParasiteIngredients(marketRecipe);

                int caurisBudget = Mathf.RoundToInt(_levelConfig.marketBudget);
                _marketManager.ConfigureFromLevel(moves, GetMarketTileTypes(), marketRecipe,
                    parasites, caisseCount, caisseHealth, caurisBudget);

                // Pass equipped power-ups that target Market stage
                var marketPowerUps = new IPowerUp[GameConstants.POWERUP_SLOT_COUNT];
                for (int i = 0; i < GameConstants.POWERUP_SLOT_COUNT; i++)
                {
                    if (_equippedPowerUps[i] != null && Data.PowerUpTypeHelper.IsCompatibleWithStage(_equippedPowerUpTypes[i], "Market"))
                        marketPowerUps[i] = _equippedPowerUps[i];
                }
                _marketManager.SetEquippedPowerUps(marketPowerUps);

                // Disable auto-initialize so we control the timing
                // MarketGameManager._autoInitialize is serialized; we rely on it being false
                // when driven by LevelFlowManager. We subscribe before activating.
                _marketManager.OnMarketEnded += OnMarketEnded;
                _marketManager.OnRecapContinueClicked += OnRecapContinueClicked;
            }

            // Start tutorial for market phase if this is a tutorial level
            if (_levelConfig.isTutorialLevel && _tutorialManager != null)
            {
                // Activate the tutorial overlay so its OnEnable subscribes to events
                if (_tutorialOverlay != null && !_tutorialOverlay.activeSelf)
                    _tutorialOverlay.SetActive(true);

                SetupTutorialSteps();
                _tutorialManager.StartPhase("Market");
            }

            // Activate the market section, then wait one frame for GridController.Start()
            StartCoroutine(ActivateAndInitializeMarket());
        }

        /// <summary>
        /// Activates the market section GameObject, waits one frame for
        /// GridController.Start() to run, then calls InitializeMarket().
        /// </summary>
        private IEnumerator ActivateAndInitializeMarket()
        {
            SetSectionActive(_marketSection, true);

            // Wait one frame so GridController.Start() runs and initializes the grid
            yield return null;

            if (_marketManager != null)
            {
                _marketManager.InitializeMarket();
            }
        }

        /// <summary>
        /// Called when the market phase ends (budget depleted or basket full).
        /// </summary>
        private void OnMarketEnded(MarketEndReason reason)
        {
            _currentFlowState = FlowState.MarketRecap;
            LogDebug($"Market ended: {reason}. Entering recap...");

            // Deactivate tutorial overlay so it doesn't block recap UI
            if (_tutorialOverlay != null && _tutorialOverlay.activeSelf)
                _tutorialOverlay.SetActive(false);

            // Capture basket data for kitchen use
            if (_marketManager != null && _marketManager.BasketManager != null)
            {
                _basketData = _marketManager.BasketManager.GetAllCounts();
            }

            // MarketRecapUI is already shown by MarketGameManager.
            // We just wait for the recap continue callback.
        }

        /// <summary>
        /// Called when the player clicks "Continue" on the market recap screen.
        /// Sprint 12: Shows pre-kitchen hostess screen with basket quality comment.
        /// </summary>
        private void OnRecapContinueClicked()
        {
            LogDebug("Recap continue clicked. Transitioning to kitchen...");

            // Unsubscribe from market events
            if (_marketManager != null)
            {
                _marketManager.OnMarketEnded -= OnMarketEnded;
                _marketManager.OnRecapContinueClicked -= OnRecapContinueClicked;
            }

            // Deactivate market section
            SetSectionActive(_marketSection, false);

            // Show pre-kitchen hostess screen with basket quality comment
            if (_mamieHostessUIObject != null && _levelConfig.mamie != null)
            {
                _mamieHostessUIObject.SetActive(true);
                if (_mamieHostess == null)
                    _mamieHostess = _mamieHostessUIObject.GetComponent<IMamieHostess>();

                if (_mamieHostess != null)
                {
                    string qualityComment = EvaluateBasketQuality();
                    Debug.Log($"[LevelFlowManager] Showing pre-kitchen hostess. qualityComment={qualityComment}");
                    _mamieHostess.ShowPreKitchen(_levelConfig.mamie, qualityComment, StartKitchenPhase);
                }
                else
                {
                    Debug.LogWarning("[LevelFlowManager] _mamieHostessUIObject has no IMamieHostess component!");
                    StartKitchenPhase();
                }
            }
            else
            {
                LogDebug("Skipping pre-kitchen hostess. Going directly to kitchen.");
                StartKitchenPhase();
            }
        }

        /// <summary>
        /// Evaluates basket quality based on recipe ingredient coverage.
        /// Returns a localized Mamie comment for the pre-kitchen hostess screen.
        /// </summary>
        private string EvaluateBasketQuality()
        {
            if (_basketData == null || _levelConfig.dish == null)
                return "Allez, on cuisine!";

            var missing = new System.Collections.Generic.List<string>();
            foreach (var ingredient in _levelConfig.dish.requiredIngredients)
            {
                if (!_basketData.TryGetValue(ingredient, out int count) || count == 0)
                    missing.Add(ingredient);
            }

            if (missing.Count == 0)
                return "Excellent panier! Tous les ingrédients sont là!";
            if (missing.Count == 1)
                return $"Il manque {missing[0]}, mais on va faire avec!";
            return "Le panier n'est pas complet, mais Mamie va improviser!";
        }

        #endregion

        #region Kitchen Phase

        private void StartKitchenPhase()
        {
            _currentFlowState = FlowState.Kitchen;
            LogDebug("Phase: Kitchen");

            // Restore the HUD hidden by the results screen (see StartMarketPhase).
            RestoreHudCanvas("KitchenHud_Canvas");

            // Transition game state
            GameManager.Instance.ChangeState(GameState.Kitchen);

            if (_kitchenManager != null)
            {
                // Inject basket data BEFORE ConfigureFromLevel, because ConfigureFromLevel
                // creates the GridPopulator delegate that reads _runtimeBasketData.
                if (_basketData != null)
                {
                    _kitchenManager.SetBasketData(_basketData);
                }
                else
                {
                    Debug.LogWarning("[LevelFlowManager] No basket data from market. Kitchen will use test data.");
                }

                // Convert recipe ingredient names to TileType array
                TileType[] recipeTiles = ConvertRecipeToTileTypes(_levelConfig.dish.requiredIngredients);

                // Configure kitchen parameters before activation
                // Convert filler names (strings) to TileType[] for gameplay layer
                TileType[] activeFillers = ConvertFillerNamesToTileTypes(_levelConfig.activeFillerNames);

                _kitchenManager.ConfigureFromLevel(
                    _levelConfig.dish.dishName,
                    _levelConfig.targetDishes,
                    _levelConfig.fireStartValue,
                    _levelConfig.fireDecayMultiplier,
                    recipeTiles,
                    activeFillers,
                    _levelConfig.ingredientRarity,
                    _levelConfig.tutorialKitchenLayout,
                    _levelConfig.dish.dishSprite
                );

                // Apply grid size override if configured
                if (_levelConfig.kitchenCols > 0 && _levelConfig.kitchenRows > 0)
                {
                    _kitchenManager.SetGridSize(_levelConfig.kitchenCols, _levelConfig.kitchenRows);
                }

                // Pass equipped power-ups that target Kitchen stage — create fresh instances
                // for "Both" stage powerups so Market consumption doesn't deplete Kitchen uses
                var kitchenPowerUps = new IPowerUp[GameConstants.POWERUP_SLOT_COUNT];
                for (int i = 0; i < GameConstants.POWERUP_SLOT_COUNT; i++)
                {
                    if (_equippedPowerUps[i] != null && Data.PowerUpTypeHelper.IsCompatibleWithStage(_equippedPowerUpTypes[i], "Kitchen"))
                    {
                        // For "Both" stage powerups, create a fresh instance so Kitchen gets full uses
                        if (Data.PowerUpTypeHelper.IsCompatibleWithStage(_equippedPowerUpTypes[i], "Market"))
                            kitchenPowerUps[i] = PowerUpFactory.Create(_equippedPowerUpTypes[i]);
                        else
                            kitchenPowerUps[i] = _equippedPowerUps[i];
                    }
                }
                _kitchenManager.SetEquippedPowerUps(kitchenPowerUps);

                // Subscribe to kitchen end event
                _kitchenManager.OnKitchenEnded += OnKitchenEnded;
            }

            // Start tutorial for kitchen phase if this is a tutorial level
            if (_levelConfig.isTutorialLevel && _tutorialManager != null)
            {
                if (_tutorialOverlay != null && !_tutorialOverlay.activeSelf)
                    _tutorialOverlay.SetActive(true);

                _tutorialManager.StartPhase("Kitchen");
            }

            // Activate the kitchen section, then wait one frame for GridController.Start()
            StartCoroutine(ActivateAndInitializeKitchen());
        }

        /// <summary>
        /// Activates the kitchen section GameObject, waits one frame for
        /// GridController.Start() to run, then calls InitializeKitchen().
        /// </summary>
        private IEnumerator ActivateAndInitializeKitchen()
        {
            SetSectionActive(_kitchenSection, true);

            // Wait one frame so GridController.Start() runs and initializes the grid
            yield return null;

            if (_kitchenManager != null)
            {
                _kitchenManager.InitializeKitchen();
            }
        }

        /// <summary>
        /// Called when the kitchen phase ends (dish target reached, fire out, or no moves).
        /// </summary>
        private void OnKitchenEnded(KitchenEndReason reason, int score, int stars)
        {
            LogDebug($"Kitchen ended: {reason}. Score: {score}, Stars: {stars}");

            _kitchenScore = score;
            _kitchenStars = stars;

            // Sprint 10: Record kitchen stage result in LevelScoreManager
            if (_kitchenManager != null && _kitchenManager.StarTracker != null)
            {
                _levelScoreManager.RecordStageResult(
                    "Kitchen", score, stars,
                    _kitchenManager.StarTracker.AverageFireValue,
                    _kitchenManager.StarTracker.CascadeX3Count);
            }
            else
            {
                _levelScoreManager.RecordStageResult("Kitchen", score, stars);
            }

            // Unsubscribe from kitchen events
            if (_kitchenManager != null)
            {
                _kitchenManager.OnKitchenEnded -= OnKitchenEnded;
            }

            // Deactivate kitchen section
            SetSectionActive(_kitchenSection, false);

            if (reason == KitchenEndReason.DishTargetReached)
            {
                EnterVictory(_levelScoreManager.TotalScore, _levelScoreManager.LevelStars);
            }
            else
            {
                EnterDefeat(reason, score);
            }
        }

        #endregion

        #region Victory

        private void EnterVictory(int score, int stars)
        {
            _currentFlowState = FlowState.Victory;
            LogDebug($"Phase: Victory (Score: {score}, Stars: {stars})");

            // Transition game state
            GameManager.Instance.ChangeState(GameState.Results);

            // End the session and collect cauris reward (scaled to level cost)
            int budget = Mathf.RoundToInt(_levelConfig.marketBudget);
            int caurisEarned = GameSessionService.EndSession(
                _levelConfig.levelNumber, score, stars, true, budget);

            // Record result in LevelManager for progression
            if (LevelManager.HasInstance)
            {
                LevelManager.Instance.RecordLevelResult(_levelConfig.levelNumber, score, stars);
            }

            // Sprint 15: Sync level result to server
            if (CloudSaveManager.Instance != null)
            {
                CloudSaveManager.Instance.SyncLevelResult(
                    _levelConfig.levelNumber, score, stars, true, GameSessionService.CurrentSessionId);
            }

            // Sprint 15: Prompt account linking for guest players after level 5
            if (_levelConfig.levelNumber >= 5)
            {
                // Check auth provider from saved player data (avoids Auth assembly dependency)
                string savedPlayerData = PlayerPrefs.GetString("player_data", "");
                bool isGuest = string.IsNullOrEmpty(savedPlayerData) ||
                               savedPlayerData.Contains("\"auth_provider\":\"guest\"") ||
                               !savedPlayerData.Contains("auth_provider");

                if (isGuest)
                {
                    GameEvents.Publish(new GameEvents.AccountLinkPromptEvent
                    {
                        PlayerLevel = _levelConfig.levelNumber
                    });
                }
            }

            // Mark this tutorial level as complete so it doesn't replay on retry.
            // Persists per-level via PlayerPrefs (TutorialLevel_{N}_Complete).
            if (_levelConfig.isTutorialLevel && _tutorialManager != null)
            {
                _tutorialManager.CompleteTutorial();
            }

            // Publish level completed event
            GameEvents.Publish(new GameEvents.LevelCompletedEvent
            {
                LevelNumber = _levelConfig.levelNumber,
                TotalScore = score,
                StarsEarned = stars,
                CaurisRewarded = caurisEarned
            });

            // Process power-up rewards (milestone unlocks + 3-star bonus)
            string milestoneUnlockName = null;
            string bonusPowerUpName = null;
            if (PowerUpRewardManager.Instance != null)
            {
                var rewardResult = PowerUpRewardManager.Instance.ProcessVictoryRewards(
                    _levelConfig.levelNumber, stars);
                if (rewardResult.MilestoneUnlock != null)
                    milestoneUnlockName = rewardResult.MilestoneUnlock.powerUpType.ToString();
                if (rewardResult.BonusPowerUp != Data.PowerUpType.None)
                    bonusPowerUpName = rewardResult.BonusPowerUp.ToString();
            }

            // Build victory data
            string dishName = _levelConfig.dish != null ? _levelConfig.dish.dishName : "???";
            var victoryData = new VictoryData
            {
                Score = score,
                Stars = stars,
                CaurisEarned = caurisEarned,
                DishName = dishName,
                LevelNumber = _levelConfig.levelNumber,

                // Per-stage breakdown
                KitchenScore = _kitchenScore,
                KitchenStars = _kitchenStars,
                KitchenAvgFire = _kitchenManager != null && _kitchenManager.StarTracker != null
                    ? _kitchenManager.StarTracker.AverageFireValue : 0f,
                KitchenCascadeX3 = _kitchenManager != null && _kitchenManager.StarTracker != null
                    ? _kitchenManager.StarTracker.CascadeX3Count : 0,

                // Power-up rewards
                MilestoneUnlockName = milestoneUnlockName,
                BonusPowerUpName = bonusPowerUpName,

                // Dish sprite for victory screen display
                DishSprite = _levelConfig.dish != null ? _levelConfig.dish.dishSprite : null
            };

            // Sprint 17: Show interstitial ad before results (non-blocking)
            StartCoroutine(ShowInterstitialThenResults(victoryData));
        }

        /// <summary>
        /// Sprint 17: Shows an interstitial ad between level completion and results screen.
        /// Skipped for VIP players and respects the 3-minute cooldown.
        /// </summary>
        private IEnumerator ShowInterstitialThenResults(VictoryData victoryData)
        {
#if UNITY_ADS
            if (AdManager.CanShowInterstitial)
            {
                AdManager.ShowInterstitial();
                // Wait a short moment for the ad to display, then show results
                yield return new WaitForSecondsRealtime(0.5f);
            }
            else
            {
                yield return null;
            }
#else
            yield return null;
#endif
            ShowResultsScreen(victoryData);
        }

        #endregion

        #region Defeat

        private void EnterDefeat(KitchenEndReason reason, int score)
        {
            _currentFlowState = FlowState.Defeat;
            LogDebug($"Phase: Defeat (Reason: {reason}, Score: {score})");

            // Transition game state
            GameManager.Instance.ChangeState(GameState.Results);

            // End the session with failure (no cauris reward)
            GameSessionService.EndSession(_levelConfig.levelNumber, score, 0, false);

            // Sprint 15: Sync defeat result to server
            if (CloudSaveManager.Instance != null)
            {
                CloudSaveManager.Instance.SyncLevelResult(
                    _levelConfig.levelNumber, score, 0, false, GameSessionService.CurrentSessionId);
            }

            // Consume a life on defeat
            LivesManager.ConsumeLife();

            // Publish level failed event
            GameEvents.Publish(new GameEvents.LevelFailedEvent
            {
                LevelNumber = _levelConfig.levelNumber,
                StageName = "Kitchen",
                FailReason = reason.ToString()
            });

            // Build defeat data and show results screen
            var defeatData = new DefeatData
            {
                Reason = reason,
                DishName = _levelConfig.dish != null ? _levelConfig.dish.dishName : "???",
                Score = score,
                StageName = "Kitchen"
            };

            ShowResultsScreen(defeatData);
        }

        #endregion

        #region Results Screen

        /// <summary>
        /// Shows the results section with victory data.
        /// Explicitly activates the victory screen child and deactivates defeat screen,
        /// because BroadcastMessage cannot reach inactive children.
        /// </summary>
        private void ShowResultsScreen(VictoryData data)
        {
            if (_resultsSection == null)
            {
                Debug.LogError("[LevelFlowManager] _resultsSection is NULL! Assign it in Inspector or run 'Mamie Cuisine > Wire LevelPlay Scene'.");
                return;
            }
            if (_victoryScreen == null)
            {
                Debug.LogError("[LevelFlowManager] _victoryScreen is NULL! Assign it in Inspector or run 'Mamie Cuisine > Wire LevelPlay Scene'.");
                return;
            }

            EnsureResultsCanvasOnTop();

            SetSectionActive(_resultsSection, true);
            SetSectionActive(_victoryScreen, true);
            SetSectionActive(_defeatScreen, false);

            _victoryScreen.BroadcastMessage("ShowVictory", data, SendMessageOptions.DontRequireReceiver);
        }

        /// <summary>
        /// Shows the results section with defeat data.
        /// Explicitly activates the defeat screen child and deactivates victory screen,
        /// because BroadcastMessage cannot reach inactive children.
        /// </summary>
        private void ShowResultsScreen(DefeatData data)
        {
            if (_resultsSection == null)
            {
                Debug.LogError("[LevelFlowManager] _resultsSection is NULL! Assign it in Inspector or run 'Mamie Cuisine > Wire LevelPlay Scene'.");
                return;
            }
            if (_defeatScreen == null)
            {
                Debug.LogError("[LevelFlowManager] _defeatScreen is NULL! Assign it in Inspector or run 'Mamie Cuisine > Wire LevelPlay Scene'.");
                return;
            }

            EnsureResultsCanvasOnTop();

            SetSectionActive(_resultsSection, true);
            SetSectionActive(_defeatScreen, true);
            SetSectionActive(_victoryScreen, false);

            _defeatScreen.BroadcastMessage("ShowDefeat", data, SendMessageOptions.DontRequireReceiver);
        }

        #endregion

        #region SendMessage Handlers (called by UI via SendMessage)

        /// <summary>
        /// Called when SplashScreenUI finishes (via Action callback).
        /// Completes the boot sequence and transitions to MainMenu.
        /// </summary>
        /// <summary>
        /// Legacy callback kept for backward compatibility with SendMessage.
        /// In multi-scene flow, splash is handled by MainMenuSceneController.
        /// </summary>
        private void OnSplashComplete()
        {
            LogDebug("OnSplashComplete called (legacy path).");
            if (_splashScreenObject != null)
                _splashScreenObject.SetActive(false);

            if (GameManager.Instance != null)
                GameManager.Instance.OnBootComplete();
        }

        private void OnNoLivesReturn()
        {
            if (_noLivesPopup != null)
                _noLivesPopup.SetActive(false);
            ReloadScene();
        }

        /// <summary>
        /// Called by VictoryScreenUI "Continuer" button via SendMessage.
        /// Returns to the map so the player can see their progression and pick the next level.
        /// </summary>
        public void OnVictoryContinue()
        {
            LogDebug("Victory continue → returning to map");
            ResetResultsCanvasSortOrder();
            SetSectionActive(_resultsSection, false);
            UnsubscribeAll();
            _currentFlowState = FlowState.Idle;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.ReturnToMap();
            }
        }

        /// <summary>
        /// Called by DefeatScreenUI "Recommencer la Cuisine" button via SendMessage.
        /// Retries the kitchen phase only, keeping the saved basket data.
        /// </summary>
        public void OnRetryKitchen()
        {
            LogDebug("Retrying kitchen with saved basket...");
            ResetResultsCanvasSortOrder();
            SetSectionActive(_resultsSection, false);

            // Drop the failed attempt's stage result: LevelStars is the MINIMUM
            // across recorded stages, so keeping it forced 0 stars (and 0
            // cauris) on the eventual victory, with an inflated total score.
            _levelScoreManager?.RemoveStageResult("Kitchen");

            // Don't call ResetAndRestart — StartKitchenPhase handles everything:
            // ChangeState(Kitchen) → HUD shows, SetBasketData, ConfigureFromLevel,
            // ActivateAndInitializeKitchen (waits 1 frame then InitializeKitchen).
            StartKitchenPhase();
        }

        /// <summary>
        /// Called by DefeatScreenUI "Recommencer le Marché" button via SendMessage.
        /// Restarts the entire level from the market phase.
        /// </summary>
        public void OnRetryMarket()
        {
            LogDebug("Retrying from market...");
            ResetResultsCanvasSortOrder();
            SetSectionActive(_resultsSection, false);
            SetSectionActive(_kitchenSection, false);

            RetryLevel();
        }

        /// <summary>
        /// Called by DefeatScreenUI "Retour à la carte" button via SendMessage.
        /// Returns to the map screen without reloading the scene.
        /// </summary>
        public void OnReturnToMap()
        {
            LogDebug("Returning to map");
            ResetResultsCanvasSortOrder();
            SetSectionActive(_resultsSection, false);
            UnsubscribeAll();
            _currentFlowState = FlowState.Idle;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.ReturnToMap();
            }
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// Shows a popup when the player doesn't have enough cauris to start the level.
        /// Returns to the map after the player dismisses the popup.
        /// </summary>
        private void ShowInsufficientCaurisPopup(int currentBalance, int required)
        {
            if (_insufficientCaurisPopup != null)
            {
                string title = "Cauris insuffisants";
                string message = $"Il vous faut {required} cauris pour jouer ce niveau.\nVous n'avez que {currentBalance} cauris.\n\nJouez d'autres niveaux pour gagner plus de cauris !";

                _insufficientCaurisPopup.SendMessage("Show",
                    new object[] { title, message, "OK", new System.Action(ReturnToMap) },
                    SendMessageOptions.DontRequireReceiver);
            }
            else
            {
                Debug.LogWarning("[LevelFlowManager] _insufficientCaurisPopup is not assigned. Returning to map directly.");
                ReturnToMap();
            }
        }

        /// <summary>
        /// Returns to the main map screen.
        /// </summary>
        private void ReturnToMap()
        {
            LogDebug("Returning to map due to insufficient cauris");
            UnsubscribeAll();
            _currentFlowState = FlowState.Idle;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.ReturnToMap();
            }
        }

        /// <summary>
        /// Converts recipe ingredient names (from SO_DishData) to a TileType array.
        /// Ingredient names are stored as List of string (e.g., "BananePlantain", "Tomate", "Oignon").
        /// Uses Enum.TryParse for safe conversion.
        /// </summary>
        private TileType[] ConvertRecipeToTileTypes(List<string> names)
        {
            var types = new TileType[names.Count];
            for (int i = 0; i < names.Count; i++)
            {
                if (System.Enum.TryParse<TileType>(names[i], out var tileType))
                {
                    types[i] = tileType;
                }
                else
                {
                    Debug.LogWarning($"[LevelFlowManager] Unknown ingredient: {names[i]}");
                }
            }
            return types;
        }

        /// <summary>
        /// Converts filler name strings from SO_LevelConfig to TileType array.
        /// Returns null if input is null or empty (meaning "use all defaults").
        /// </summary>
        private TileType[] ConvertFillerNamesToTileTypes(string[] names)
        {
            if (names == null || names.Length == 0) return null;

            var types = new System.Collections.Generic.List<TileType>(names.Length);
            foreach (var name in names)
            {
                if (string.IsNullOrEmpty(name)) continue;
                if (System.Enum.TryParse<TileType>(name, out var tileType))
                {
                    // Reject types that are not actual fillers ("Piment" is now
                    // an ingredient): spawning them as fillers filled the grid
                    // with unmatchable tiles — guaranteed soft-lock.
                    if (!TileTypeHelper.IsFiller(tileType))
                    {
                        Debug.LogError($"[LevelFlowManager] '{name}' is configured as a filler but IsFiller({tileType}) is false — ignored. Fix the level config (valid: {string.Join(", ", GameConstants.FILLER_NAMES)}).");
                        continue;
                    }
                    types.Add(tileType);
                }
                else
                    Debug.LogWarning($"[LevelFlowManager] Unknown filler name: '{name}'");
            }
            return types.Count > 0 ? types.ToArray() : null;
        }

        /// <summary>
        /// Returns the number of tile types to use in the market grid.
        /// Uses SO_LevelConfig.marketTileTypes if set (> 0), otherwise falls back
        /// to the recipe ingredient count (typically 3), clamped to valid range.
        /// </summary>
        private int GetMarketTileTypes()
        {
            if (_levelConfig != null)
            {
                // Use explicit override if set
                if (_levelConfig.marketTileTypes > 0)
                {
                    return Mathf.Clamp(_levelConfig.marketTileTypes, 2, TileTypeHelper.IngredientCount);
                }

                // Fall back to recipe ingredient count
                if (_levelConfig.dish != null)
                {
                    return Mathf.Clamp(_levelConfig.dish.requiredIngredients.Count, 2, TileTypeHelper.IngredientCount);
                }
            }
            return 3;
        }

        /// <summary>
        /// Returns the market move budget: uses SO_LevelConfig override if > 0,
        /// otherwise returns the zone default from GameConstants.
        /// </summary>
        private int GetMarketMoves()
        {
            if (_levelConfig.marketMoves > 0)
                return _levelConfig.marketMoves;

            int lvl = _levelConfig.levelNumber;
            if (lvl <= 10) return GameConstants.MARKET_MOVES_ZONE_1;
            if (lvl <= 15) return GameConstants.MARKET_MOVES_ZONE_2;
            if (lvl <= 25) return GameConstants.MARKET_MOVES_ZONE_3;
            if (lvl <= 35) return GameConstants.MARKET_MOVES_ZONE_4;
            return GameConstants.MARKET_MOVES_ZONE_5;
        }

        /// <summary>
        /// Returns the number of caisse obstacles for the market grid.
        /// Uses SO_LevelConfig override if explicitly set, otherwise zone default.
        /// </summary>
        private int GetMarketCaisseCount()
        {
            int count;

            // marketCaisseCount is 0 by default → use zone default
            if (_levelConfig.marketCaisseCount > 0)
                count = _levelConfig.marketCaisseCount;
            else
            {
                int lvl = _levelConfig.levelNumber;
                if (lvl <= 10) count = GameConstants.MARKET_CAISSES_ZONE_1;
                else if (lvl <= 15) count = GameConstants.MARKET_CAISSES_ZONE_2;
                else if (lvl <= 25) count = GameConstants.MARKET_CAISSES_ZONE_3;
                else if (lvl <= 35) count = GameConstants.MARKET_CAISSES_ZONE_4;
                else count = GameConstants.MARKET_CAISSES_ZONE_5;
            }

            // Double caisse count for increased difficulty
            return count * 2;
        }

        /// <summary>
        /// Returns caisse health for the level. Zone 4-5 use HARD (2 hits), others use DEFAULT (1).
        /// </summary>
        private int GetMarketCaisseHealth()
        {
            if (_levelConfig.marketCaisseHealth > 0)
                return _levelConfig.marketCaisseHealth;

            int lvl = _levelConfig.levelNumber;
            if (lvl > 25) return GameConstants.MARKET_CAISSE_HEALTH_HARD;
            return GameConstants.MARKET_CAISSE_HEALTH_DEFAULT;
        }

        /// <summary>
        /// Selects parasite ingredient types (not in the recipe) based on zone defaults.
        /// Returns null if no parasites for this zone.
        /// </summary>
        private TileType[] GetParasiteIngredients(TileType[] recipeTypes)
        {
            int parasiteCount = _levelConfig.marketParasiteCount;
            if (parasiteCount <= 0)
            {
                // Use zone default
                int lvl = _levelConfig.levelNumber;
                if (lvl <= 10) parasiteCount = GameConstants.MARKET_PARASITES_ZONE_1;
                else if (lvl <= 15) parasiteCount = GameConstants.MARKET_PARASITES_ZONE_2;
                else if (lvl <= 25) parasiteCount = GameConstants.MARKET_PARASITES_ZONE_3;
                else if (lvl <= 35) parasiteCount = GameConstants.MARKET_PARASITES_ZONE_4;
                else parasiteCount = GameConstants.MARKET_PARASITES_ZONE_5;
            }

            if (parasiteCount <= 0 || recipeTypes == null) return null;

            // Build a set of recipe types for exclusion
            var recipeSet = new System.Collections.Generic.HashSet<TileType>();
            foreach (var t in recipeTypes)
                recipeSet.Add(t);

            // Collect all non-recipe ingredients
            var candidates = new System.Collections.Generic.List<TileType>();
            for (int i = 0; i < TileTypeHelper.IngredientCount; i++)
            {
                var candidate = TileTypeHelper.GetIngredientByIndex(i);
                if (!recipeSet.Contains(candidate))
                    candidates.Add(candidate);
            }

            // Shuffle and pick parasiteCount types
            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
            }

            int count = Mathf.Min(parasiteCount, candidates.Count);
            var result = new TileType[count];
            for (int i = 0; i < count; i++)
                result[i] = candidates[i];

            LogDebug($"Parasite ingredients ({count}): {string.Join(", ", result)}");
            return result;
        }

        /// <summary>
        /// Reloads the current scene to restart from the player's frontier level.
        /// When the scene reloads, LevelFlowManager.Start() will resolve the correct
        /// level from LevelManager based on the player's progression.
        /// </summary>
        private void ReloadScene()
        {
            UnsubscribeAll();
            _currentFlowState = FlowState.Idle;

            void DoReload() => SceneLoader.Instance.ReloadCurrentScene();

            if (LoadingOverlay.Instance != null && !LoadingOverlay.Instance.IsFullyVisible)
                LoadingOverlay.Instance.Show(DoReload);
            else
                DoReload();
        }

        /// <summary>
        /// Safely activates or deactivates a section GameObject.
        /// Null-safe to handle missing optional sections.
        /// </summary>
        private void SetSectionActive(GameObject section, bool active)
        {
            if (section != null)
            {
                section.SetActive(active);
            }
        }

        /// <summary>
        /// Ensures the UICanvas hosting the results section is enabled and renders above
        /// all gameplay canvases.
        ///
        /// CoteIvoireMapUI.HideGameplayCanvases() disables the UICanvas Canvas component
        /// when the map shows as hub. Nobody re-enables it when a level starts because the
        /// gameplay sections (Market, Kitchen) live under LevelFlowManager, not UICanvas.
        /// Without this fix, the results screen activates but the disabled Canvas prevents
        /// any rendering → black screen.
        /// </summary>
        private void EnsureResultsCanvasOnTop()
        {
            if (_resultsSection == null) return;

            // Walk up to the root Canvas hosting ResultsSection
            var parentCanvas = _resultsSection.GetComponentInParent<Canvas>(true);
            if (parentCanvas != null)
            {
                // Re-enable the Canvas component (disabled by HideGameplayCanvases)
                if (!parentCanvas.enabled)
                {
                    parentCanvas.enabled = true;
                    LogDebug($"Re-enabled disabled Canvas '{parentCanvas.name}'");
                }

                parentCanvas.sortingOrder = 110;
                LogDebug($"Results canvas '{parentCanvas.name}' sortingOrder set to 110");
            }

            // Also re-enable the GraphicRaycaster so buttons are clickable
            if (_resultsSection.transform.parent != null)
            {
                var raycaster = _resultsSection.GetComponentInParent<UnityEngine.UI.GraphicRaycaster>(true);
                if (raycaster != null && !raycaster.enabled)
                {
                    raycaster.enabled = true;
                    LogDebug($"Re-enabled GraphicRaycaster on '{raycaster.gameObject.name}'");
                }
            }

            // Hide gameplay HUD CanvasGroups to prevent bleed-through
            string[] hudCanvasNames = { "KitchenHud_Canvas", "MarketHud_Canvas" };
            var allCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var canvas in allCanvases)
            {
                foreach (var hudName in hudCanvasNames)
                {
                    if (canvas.gameObject.name == hudName)
                    {
                        var cg = canvas.GetComponent<CanvasGroup>();
                        if (cg != null)
                        {
                            cg.alpha = 0f;
                            cg.blocksRaycasts = false;
                        }
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// Restores a gameplay HUD canvas hidden by EnsureResultsCanvasOnTop
        /// (which sets alpha 0 / blocksRaycasts false on both HUD canvases).
        /// Called on every phase entry so retry/next-level never plays blind.
        /// </summary>
        private void RestoreHudCanvas(string canvasName)
        {
            var allCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var canvas in allCanvases)
            {
                if (canvas.gameObject.name != canvasName) continue;

                if (!canvas.gameObject.activeSelf)
                    canvas.gameObject.SetActive(true);
                if (!canvas.enabled)
                    canvas.enabled = true;

                var cg = canvas.GetComponent<CanvasGroup>();
                if (cg != null)
                {
                    cg.alpha = 1f;
                    cg.blocksRaycasts = true;
                }

                LogDebug($"Restored HUD canvas: {canvasName}");
                break;
            }
        }

        /// <summary>
        /// Restores the UICanvas sortingOrder to its default value (10) after
        /// the results screen is dismissed.
        /// </summary>
        private void ResetResultsCanvasSortOrder()
        {
            if (_resultsSection == null) return;

            var parentCanvas = _resultsSection.GetComponentInParent<Canvas>(true);
            if (parentCanvas != null)
            {
                parentCanvas.sortingOrder = 10;
            }
        }

        /// <summary>
        /// Ensures HUD canvases (KitchenHud, MarketHud) are active so their OnEnable()
        /// fires and events get subscribed. HUDs use CanvasGroup for visibility, not SetActive.
        /// Searches for canvases by name in case they were created inactive by Sprint11UISetup.
        /// </summary>
        private void EnsureHudCanvasesActive()
        {
            string[] hudCanvasNames = { "KitchenHud_Canvas", "MarketHud_Canvas", "MamieBubble_Canvas" };
            var allCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var canvas in allCanvases)
            {
                foreach (var name in hudCanvasNames)
                {
                    if (canvas.gameObject.name == name)
                    {
                        // Ensure GameObject is active so OnEnable subscribes to events
                        if (!canvas.gameObject.activeSelf)
                        {
                            canvas.gameObject.SetActive(true);
                            LogDebug($"Activated inactive HUD canvas: {name}");
                        }

                        // Re-enable Canvas component (may be disabled by MainMenuUI/CoteIvoireMapUI)
                        if (!canvas.enabled)
                        {
                            canvas.enabled = true;
                            LogDebug($"Re-enabled Canvas component: {name}");
                        }

                        // Fix canvases stuck at scale (0,0,0)
                        if (canvas.transform.localScale == Vector3.zero)
                        {
                            canvas.transform.localScale = Vector3.one;
                            LogDebug($"Rescaled HUD canvas from (0,0,0) to (1,1,1): {name}");
                        }

                        // Only reset CanvasGroup alpha for MarketHud (the first phase).
                        // KitchenHud manages its own visibility via GameStateChangedEvent.
                        if (name == "MarketHud_Canvas")
                        {
                            var cg = canvas.GetComponent<CanvasGroup>();
                            if (cg != null && cg.alpha < 0.01f)
                            {
                                cg.alpha = 1f;
                                cg.blocksRaycasts = true;
                                LogDebug($"Reset CanvasGroup alpha to 1: {name}");
                            }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Unsubscribes from all manager callbacks to prevent dangling references.
        /// </summary>
        private void UnsubscribeAll()
        {
            if (_marketManager != null)
            {
                _marketManager.OnMarketEnded -= OnMarketEnded;
                _marketManager.OnRecapContinueClicked -= OnRecapContinueClicked;
            }

            if (_kitchenManager != null)
            {
                _kitchenManager.OnKitchenEnded -= OnKitchenEnded;
            }

            // Defensive: MamieChallengeManager may hold callbacks
            if (_mamieManager != null)
            {
                _mamieManager.SendMessage("UnsubscribeAll", SendMessageOptions.DontRequireReceiver);
            }

        }

        /// <summary>
        /// Ensures the scene has an EventSystem with the correct input module.
        /// Fixes scenes created with the wrong module (reflection fallback).
        /// </summary>
        private void EnsureEventSystemInputModule()
        {
            var eventSystem = FindFirstObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                var go = new GameObject("EventSystem");
                eventSystem = go.AddComponent<EventSystem>();
            }

#if ENABLE_INPUT_SYSTEM
            // Remove legacy StandaloneInputModule if present (doesn't work with new Input System)
            var standalone = eventSystem.GetComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            if (standalone != null)
            {
                Debug.LogWarning("[LevelFlowManager] Removing StandaloneInputModule (incompatible with new Input System)");
                Destroy(standalone);
            }

            // Add InputSystemUIInputModule if missing
            if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
            {
                eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
                Debug.Log("[LevelFlowManager] Added InputSystemUIInputModule to EventSystem");
            }
#endif
        }

        /// <summary>
        /// Configures the TutorialManager with tutorial steps from SO_LevelConfig.
        /// Uses the new tutorialSteps list if populated, otherwise falls back to legacy string lists.
        /// </summary>
        private void SetupTutorialSteps()
        {
            if (_tutorialManager == null || _levelConfig == null) return;

            // Prefer the new rich TutorialStep list from SO
            if (_levelConfig.tutorialSteps != null && _levelConfig.tutorialSteps.Count > 0)
            {
                _tutorialManager.SetSteps(_levelConfig.tutorialSteps, _levelConfig.levelNumber);
                LogDebug($"Tutorial configured with {_levelConfig.tutorialSteps.Count} rich steps from SO");
                return;
            }

            // Try TutorialDataProvider (built-in data for levels 1-3)
            var providerSteps = TutorialDataProvider.GetStepsForLevel(_levelConfig.levelNumber);
            if (providerSteps.Count > 0)
            {
                _tutorialManager.SetSteps(providerSteps, _levelConfig.levelNumber);
                LogDebug($"Tutorial configured with {providerSteps.Count} steps from TutorialDataProvider");
                return;
            }

            // Legacy fallback: build steps from string message lists
            var steps = new System.Collections.Generic.List<TutorialStep>();

            foreach (var msg in _levelConfig.tutorialMarketMessages)
            {
                steps.Add(new TutorialStep
                {
                    message = msg,
                    phase = "Market",
                    highlightGrid = true,
                    showPointer = true,
                    requiredAction = TutorialActionType.None,
                    autoAdvance = false,
                    autoAdvanceDelay = 3f
                });
            }

            foreach (var msg in _levelConfig.tutorialKitchenMessages)
            {
                steps.Add(new TutorialStep
                {
                    message = msg,
                    phase = "Kitchen",
                    highlightGrid = true,
                    showPointer = false,
                    requiredAction = TutorialActionType.None,
                    autoAdvance = false,
                    autoAdvanceDelay = 3f
                });
            }

            _tutorialManager.SetSteps(steps, _levelConfig.levelNumber);
            LogDebug($"Tutorial configured with {steps.Count} legacy steps");
        }

        private void LogDebug(string message)
        {
            if (_enableDebugLogs)
            {
                Debug.Log($"[LevelFlowManager] {message}");
            }
        }

        #endregion
    }
}
