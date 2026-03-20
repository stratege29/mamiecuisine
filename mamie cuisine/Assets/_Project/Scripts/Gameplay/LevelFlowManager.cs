using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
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
        /// <summary>"Beverage" when defeat comes from the beverage stage; empty otherwise.</summary>
        public string StageName;
    }

    /// <summary>
    /// Central orchestrator for the complete level flow:
    ///   Intro → Market → Kitchen → Beverage → Victory / Defeat
    ///
    /// Attached to the root GameObject of the LevelPlay scene.
    /// Coordinates MarketGameManager, KitchenGameManager, BeverageGameManager,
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
            Intro,
            PowerUpSelection,
            Market,
            MarketRecap,
            Kitchen,
            Beverage,
            Victory,
            Defeat
        }

        #endregion

        #region Serialized Fields

        [Header("Level Configuration")]
        [SerializeField] private SO_LevelConfig _levelConfig;

        [Header("Section Root GameObjects")]
        [SerializeField] private GameObject _introSection;
        [SerializeField] private GameObject _marketSection;
        [SerializeField] private GameObject _kitchenSection;
        [SerializeField] private GameObject _beverageSection;
        [SerializeField] private GameObject _mamieSection;
        [SerializeField] private GameObject _resultsSection;

        [Header("Result Screens (children of ResultsSection)")]
        [SerializeField] private GameObject _victoryScreen;
        [SerializeField] private GameObject _defeatScreen;

        [Header("Beverage Stage")]
        [SerializeField] private GameObject _beverageHudCanvas;

        [Header("Managers")]
        [SerializeField] private MarketGameManager _marketManager;
        [SerializeField] private KitchenGameManager _kitchenManager;

        [Header("Mamie")]
        [SerializeField] private MamieChallengeManager _mamieManager;
        [SerializeField] private GameObject _mamieDialogueUIObject;
        [SerializeField] private VoiceManager _voiceManager;
        [SerializeField] private GameObject _mamieHostessUIObject;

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
        [SerializeField] private bool _skipIntro;
        [SerializeField] private bool _enableDebugLogs = true;
        [SerializeField] [Tooltip("Auto-equip a power-up for testing (Editor/Dev only)")]
        private PowerUpType _debugAutoEquipPowerUp = PowerUpType.None;
        [SerializeField] [Tooltip("Auto-equip a legendary for testing (Editor/Dev only)")]
        private LegendaryIngredientType _debugAutoEquipLegendary = LegendaryIngredientType.None;

        #endregion

        #region Private State

        private FlowState _currentFlowState = FlowState.Idle;
        private Dictionary<string, int> _basketData;
        private int _kitchenScore;
        private int _kitchenStars;
        private int _beverageScore;
        private int _beverageStars;

        // Sprint 10: Level-wide score aggregation (weakest link rule)
        private LevelScoreManager _levelScoreManager;

        // Power-up / legendary selections for the current level
        private PowerUpType _equippedPowerUpType = PowerUpType.None;
        private LegendaryIngredientType _equippedLegendaryType = LegendaryIngredientType.None;
        private IPowerUp _equippedPowerUp;
        private ILegendaryEffect _equippedLegendary;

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

            // Deactivate all sections at startup to ensure a clean slate
            SetSectionActive(_introSection, false);
            SetSectionActive(_powerUpSelectionSection, false);
            SetSectionActive(_marketSection, false);
            SetSectionActive(_kitchenSection, false);
            SetSectionActive(_mamieSection, false);
            SetSectionActive(_beverageSection, false);
            SetSectionActive(_resultsSection, false);

            // If GameManager exists, check if a level was pre-selected from the map.
            // If so, start that level directly (scene was reloaded for a clean slate).
            // Otherwise, show the map and wait for the player to pick a level.
            if (GameManager.Instance != null)
            {
                if (LevelManager.HasInstance && LevelManager.SelectedLevelNumber > 0)
                {
                    LogDebug($"Pre-selected level {LevelManager.SelectedLevelNumber}. Starting directly.");
                    GameManager.Instance.ChangeState(GameState.Loading);
                    ResolveAndStartLevel();
                    return;
                }

                GameManager.Instance.OnBootComplete();
                LogDebug("Boot complete -> MainMenu. Waiting for level selection.");
                return;
            }

            // Fallback: no GameManager, start level directly (editor testing)
            LogDebug("No GameManager found. Auto-starting level for testing.");
            ResolveAndStartLevel();
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);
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
            if (evt.NewState == GameState.Loading && evt.PreviousState == GameState.MainMenu)
            {
                // Clean up any stale sections from a previous level session
                UnsubscribeAll();
                SetSectionActive(_introSection, false);
                SetSectionActive(_powerUpSelectionSection, false);
                SetSectionActive(_marketSection, false);
                SetSectionActive(_kitchenSection, false);
                SetSectionActive(_mamieSection, false);
                SetSectionActive(_beverageSection, false);
                SetSectionActive(_resultsSection, false);
                _currentFlowState = FlowState.Idle;

                ResolveAndStartLevel();
            }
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
            _beverageScore = 0;
            _beverageStars = 0;
            _levelScoreManager = new LevelScoreManager();
            _equippedPowerUpType = PowerUpType.None;
            _equippedLegendaryType = LegendaryIngredientType.None;
            _equippedPowerUp = null;
            _equippedLegendary = null;

            // Set current Mamie for voice manager
            if (_voiceManager != null && _levelConfig.mamie != null)
            {
                _voiceManager.SetCurrentMamie(_levelConfig.mamie);
            }

            if (_skipIntro)
            {
                if (_powerUpSelectionSection != null)
                    StartPowerUpSelectionPhase();
                else
                    StartMarketPhase();
            }
            else
            {
                StartIntroPhase();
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
            SetSectionActive(_introSection, false);
            SetSectionActive(_powerUpSelectionSection, false);
            SetSectionActive(_marketSection, false);
            SetSectionActive(_kitchenSection, false);
            SetSectionActive(_mamieSection, false);
            SetSectionActive(_beverageSection, false);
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

        #region Intro Phase

        private void StartIntroPhase()
        {
            _currentFlowState = FlowState.Intro;
            LogDebug("Phase: Intro");

            SetSectionActive(_introSection, true);

            // Configure the intro UI via SendMessage (matches existing UI patterns)
            if (_introSection != null)
            {
                _introSection.SendMessage("Configure", _levelConfig, SendMessageOptions.DontRequireReceiver);
                _introSection.SendMessage("SetOnContinue",
                    new System.Action(OnIntroContinue), SendMessageOptions.DontRequireReceiver);
            }
        }

        /// <summary>
        /// Called when the player dismisses the intro screen.
        /// Sprint 12: Shows pre-market hostess screen, then routes to power-up selection or market.
        /// </summary>
        private void OnIntroContinue()
        {
            SetSectionActive(_introSection, false);

            if (_mamieHostessUIObject != null && _levelConfig.mamie != null)
            {
                string dishName = _levelConfig.dish != null ? _levelConfig.dish.dishName : "un bon plat";
                _mamieHostessUIObject.SendMessage("ShowPreMarketSM",
                    new object[] { _levelConfig.mamie, dishName, new System.Action(OnPreMarketHostessComplete) },
                    SendMessageOptions.DontRequireReceiver);
            }
            else
            {
                OnPreMarketHostessComplete();
            }
        }

        private void OnPreMarketHostessComplete()
        {
            // Debug auto-equip: skip selection UI and equip directly
            if ((_debugAutoEquipPowerUp != PowerUpType.None || _debugAutoEquipLegendary != LegendaryIngredientType.None)
                && _equippedPowerUp == null && _equippedLegendary == null)
            {
                LogDebug($"[DEBUG] Auto-equipping PowerUp={_debugAutoEquipPowerUp}, Legendary={_debugAutoEquipLegendary}");
                ApplyDebugAutoEquip();
                StartMarketPhase();
                return;
            }

            if (_powerUpSelectionSection != null)
            {
                StartPowerUpSelectionPhase();
            }
            else
            {
                StartMarketPhase();
            }
        }

        /// <summary>
        /// Debug helper: auto-equips power-up and legendary without consuming inventory.
        /// Set _debugAutoEquipPowerUp / _debugAutoEquipLegendary in Inspector to test.
        /// </summary>
        private void ApplyDebugAutoEquip()
        {
            if (_debugAutoEquipPowerUp != PowerUpType.None)
            {
                _equippedPowerUpType = _debugAutoEquipPowerUp;
                _equippedPowerUp = PowerUpFactory.Create(_debugAutoEquipPowerUp);
                LogDebug($"[DEBUG] Equipped power-up: {PowerUpTypeHelper.GetDisplayName(_debugAutoEquipPowerUp)}");
            }

            if (_debugAutoEquipLegendary != LegendaryIngredientType.None)
            {
                _equippedLegendaryType = _debugAutoEquipLegendary;
                _equippedLegendary = LegendaryEffectFactory.Create(_debugAutoEquipLegendary);
                LogDebug($"[DEBUG] Equipped legendary: {PowerUpTypeHelper.GetDisplayName(_debugAutoEquipLegendary)}");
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
                    new System.Action<PowerUpType, LegendaryIngredientType>(OnPowerUpSelected),
                    SendMessageOptions.DontRequireReceiver);
            }
        }

        /// <summary>
        /// Called when the player confirms their power-up and legendary selection.
        /// Creates the effect instances and proceeds to the market phase.
        /// </summary>
        private void OnPowerUpSelected(PowerUpType powerUpType, LegendaryIngredientType legendaryType)
        {
            _equippedPowerUpType = powerUpType;
            _equippedLegendaryType = legendaryType;

            // Create power-up instance
            if (powerUpType != PowerUpType.None)
            {
                _equippedPowerUp = PowerUpFactory.Create(powerUpType);
                // Consume from inventory
                InventoryManager.ConsumePowerUp(powerUpType);
                LogDebug($"Equipped power-up: {PowerUpTypeHelper.GetDisplayName(powerUpType)}");
            }

            // Create legendary instance
            if (legendaryType != LegendaryIngredientType.None)
            {
                _equippedLegendary = LegendaryEffectFactory.Create(legendaryType);
                // Consume from inventory
                InventoryManager.ConsumeLegendary(legendaryType);
                LogDebug($"Equipped legendary: {PowerUpTypeHelper.GetDisplayName(legendaryType)}");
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
                GameManager.Instance.ChangeState(GameState.MainMenu);
            }
        }

        #endregion

        #region Market Phase

        private void StartMarketPhase()
        {
            _currentFlowState = FlowState.Market;
            LogDebug("Phase: Market");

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

                _marketManager.ConfigureFromLevel(moves, GetMarketTileTypes(), marketRecipe,
                    parasites, caisseCount, caisseHealth);

                // Pass equipped power-up if it targets Market stage
                if (_equippedPowerUp != null)
                {
                    string stage = PowerUpTypeHelper.GetTargetStage(_equippedPowerUpType);
                    if (stage == "Market" || stage == "Both")
                    {
                        _marketManager.SetEquippedPowerUp(_equippedPowerUp);
                    }
                }

                // Disable auto-initialize so we control the timing
                // MarketGameManager._autoInitialize is serialized; we rely on it being false
                // when driven by LevelFlowManager. We subscribe before activating.
                _marketManager.OnMarketEnded += OnMarketEnded;
                _marketManager.OnRecapContinueClicked += OnRecapContinueClicked;
            }

            // Start tutorial for market phase if this is a tutorial level
            if (_levelConfig.isTutorialLevel && _tutorialManager != null)
            {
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
                string qualityComment = EvaluateBasketQuality();
                _mamieHostessUIObject.SendMessage("ShowPreKitchenSM",
                    new object[] { _levelConfig.mamie, qualityComment, new System.Action(StartKitchenPhase) },
                    SendMessageOptions.DontRequireReceiver);
            }
            else
            {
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
                _kitchenManager.ConfigureFromLevel(
                    _levelConfig.dish.dishName,
                    _levelConfig.targetDishes,
                    _levelConfig.fireStartValue,
                    _levelConfig.fireDecayMultiplier,
                    recipeTiles
                );

                // Pass equipped power-up if it targets Kitchen stage
                if (_equippedPowerUp != null)
                {
                    string stage = PowerUpTypeHelper.GetTargetStage(_equippedPowerUpType);
                    if (stage == "Kitchen" || stage == "Both")
                    {
                        _kitchenManager.SetEquippedPowerUp(_equippedPowerUp);
                    }
                }

                // Pass equipped legendary effect
                if (_equippedLegendary != null)
                {
                    _kitchenManager.SetEquippedLegendary(_equippedLegendary);
                }

                // Subscribe to kitchen end event
                _kitchenManager.OnKitchenEnded += OnKitchenEnded;
            }

            // Start tutorial for kitchen phase if this is a tutorial level
            if (_levelConfig.isTutorialLevel && _tutorialManager != null)
            {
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
                if (_levelConfig.beverageData != null)
                    ShowPreBeverageHostess();
                else
                    EnterVictory(_levelScoreManager.TotalScore, _levelScoreManager.LevelStars);
            }
            else
            {
                EnterDefeat(reason, score);
            }
        }

        #endregion

        #region Beverage Phase

        /// <summary>
        /// Shows the pre-beverage Mamie hostess screen, then starts the beverage phase.
        /// </summary>
        private void ShowPreBeverageHostess()
        {
            string beverageName = _levelConfig.beverageData != null
                ? _levelConfig.beverageData.beverageName
                : "boisson";

            if (_mamieHostessUIObject != null && _levelConfig.mamie != null)
            {
                _mamieHostessUIObject.SendMessage("ShowPreBeverageSM",
                    new object[] { _levelConfig.mamie, beverageName, new System.Action(StartBeveragePhase) },
                    SendMessageOptions.DontRequireReceiver);
            }
            else
            {
                StartBeveragePhase();
            }
        }

        private void StartBeveragePhase()
        {
            if (_beverageSection == null)
            {
                Debug.LogWarning("[LevelFlowManager] _beverageSection is NULL. Skipping Beverage stage -> Victory.");
                EnterVictory(_levelScoreManager.TotalScore, _levelScoreManager.LevelStars);
                return;
            }

            _currentFlowState = FlowState.Beverage;
            LogDebug("Phase: Beverage");

            // Transition game state — force through Loading if not in Kitchen
            var currentState = GameManager.Instance.CurrentState;
            Debug.Log($"[LevelFlowManager] Beverage: current GameState={currentState}");
            if (currentState != GameState.Kitchen)
            {
                bool toLoading = GameManager.Instance.ChangeState(GameState.Loading);
                Debug.Log($"[LevelFlowManager] Beverage: {currentState}->Loading = {toLoading}");
            }
            bool toBeverage = GameManager.Instance.ChangeState(GameState.Beverage);
            Debug.Log($"[LevelFlowManager] Beverage: ->Beverage = {toBeverage}, final state={GameManager.Instance.CurrentState}");

            // Subscribe to stage end event
            GameEvents.Subscribe<GameEvents.StageEndedEvent>(OnBeverageStageEnded);

            // Activate beverage section, configure data, then initialize
            StartCoroutine(ActivateAndInitializeBeverage());
        }

        private System.Collections.IEnumerator ActivateAndInitializeBeverage()
        {
            Debug.Log($"[LevelFlowManager] ActivateAndInitializeBeverage: section={_beverageSection?.name}, beverageData={_levelConfig.beverageData?.beverageName}");

            // Step 1: Activate the HUD canvas FIRST so BeverageHudUI.OnEnable fires
            // and subscribes to events BEFORE any game objects are activated.
            // This must happen before BeverageSection activates (which publishes nothing yet).
            GameObject hudCanvas = FindBeverageHudCanvas();
            if (hudCanvas != null && !hudCanvas.activeSelf)
            {
                hudCanvas.SetActive(true);
                Debug.Log($"[LevelFlowManager] BeverageHudCanvas activated first: {hudCanvas.name}");
            }

            // Step 2: Activate the section
            SetSectionActive(_beverageSection, true);

            // Step 3: Configure beverage manager with data
            _beverageSection.BroadcastMessage("SetBeverageData", _levelConfig.beverageData,
                SendMessageOptions.DontRequireReceiver);

            // Step 4: Wait TWO frames — first frame lets Awake/Start run,
            // second frame lets OnEnable subscriptions fully settle.
            yield return null;
            yield return null;

            Debug.Log("[LevelFlowManager] ActivateAndInitializeBeverage: publishing StageStartedEvent(Beverage)");
            GameEvents.Publish(new GameEvents.StageStartedEvent
            {
                StageType = "Beverage",
                LevelNumber = _levelConfig.levelNumber
            });

            // Fallback: if BeverageHudUI missed the event, call Show() directly via BroadcastMessage
            yield return null;
            if (hudCanvas != null)
            {
                hudCanvas.BroadcastMessage("Show", SendMessageOptions.DontRequireReceiver);
                Debug.Log("[LevelFlowManager] BeverageHudCanvas Show() called directly as fallback.");
            }
        }

        /// <summary>
        /// Finds the BeverageHud canvas: uses _beverageHudCanvas field if assigned,
        /// otherwise searches by name "BeverageHud_Canvas" among all canvases.
        /// </summary>
        private GameObject FindBeverageHudCanvas()
        {
            try
            {
                if (_beverageHudCanvas != null)
                    return _beverageHudCanvas;
            }
            catch (System.Exception) { /* stale reference — fall through */ }

            var allCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var canvas in allCanvases)
            {
                if (canvas.gameObject.name == "BeverageHud_Canvas")
                    return canvas.gameObject;
            }
            Debug.LogWarning("[LevelFlowManager] BeverageHud_Canvas not found in scene.");
            return null;
        }

        private void OnBeverageStageEnded(GameEvents.StageEndedEvent evt)
        {
            if (evt.StageType != "Beverage") return;

            LogDebug($"Beverage ended: Success={evt.IsSuccess}, Stars={evt.StarsEarned}, Score={evt.Score}");

            _beverageScore = evt.Score;
            _beverageStars = evt.StarsEarned;

            // Record beverage stage result in LevelScoreManager
            _levelScoreManager.RecordStageResult("Beverage", evt.Score, evt.StarsEarned);

            // Unsubscribe
            GameEvents.Unsubscribe<GameEvents.StageEndedEvent>(OnBeverageStageEnded);

            // Deactivate beverage section
            SetSectionActive(_beverageSection, false);

            if (evt.IsSuccess)
            {
                EnterVictory(_levelScoreManager.TotalScore, _levelScoreManager.LevelStars);
            }
            else
            {
                EnterBeverageDefeat();
            }
        }

        private void EnterBeverageDefeat()
        {
            _currentFlowState = FlowState.Defeat;
            LogDebug("Phase: Defeat (Beverage - overflow)");

            // Transition game state
            GameManager.Instance.ChangeState(GameState.Results);

            // Beverage failure: free retry (same as Mamie challenge)
            GameEvents.Publish(new GameEvents.LevelFailedEvent
            {
                LevelNumber = _levelConfig.levelNumber,
                StageName = "Beverage",
                FailReason = "LiquidOverflow"
            });

            var defeatData = new DefeatData
            {
                Reason = KitchenEndReason.Manual,
                DishName = _levelConfig.dish.dishName,
                Score = _kitchenScore,
                StageName = "Beverage"
            };

            ShowResultsScreen(defeatData);
        }

        /// <summary>
        /// Retries just the beverage stage (free retry).
        /// Called by DefeatScreenUI "Recommencer la Boisson" button.
        /// </summary>
        public void OnRetryBeverage()
        {
            LogDebug("Retrying beverage stage (free retry)...");
            SetSectionActive(_resultsSection, false);
            StartBeveragePhase();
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

            // Complete tutorial if this was the last tutorial level
            if (_levelConfig.isTutorialLevel && _tutorialManager != null)
            {
                if (_levelConfig.levelNumber >= GameConstants.TUTORIAL_LEVELS_COUNT)
                {
                    _tutorialManager.CompleteTutorial();
                }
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
                BonusPowerUpName = bonusPowerUpName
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
                Score = score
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

            SetSectionActive(_resultsSection, true);
            SetSectionActive(_defeatScreen, true);
            SetSectionActive(_victoryScreen, false);

            _defeatScreen.BroadcastMessage("ShowDefeat", data, SendMessageOptions.DontRequireReceiver);
        }

        #endregion

        #region SendMessage Handlers (called by UI via SendMessage)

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
            SetSectionActive(_resultsSection, false);
            UnsubscribeAll();
            _currentFlowState = FlowState.Idle;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.ChangeState(GameState.MainMenu);
            }
        }

        /// <summary>
        /// Called by DefeatScreenUI "Recommencer la Cuisine" button via SendMessage.
        /// Retries the kitchen phase only, keeping the saved basket data.
        /// </summary>
        public void OnRetryKitchen()
        {
            LogDebug("Retrying kitchen with saved basket...");
            SetSectionActive(_resultsSection, false);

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
            SetSectionActive(_resultsSection, false);
            UnsubscribeAll();
            _currentFlowState = FlowState.Idle;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.ChangeState(GameState.MainMenu);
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
                GameManager.Instance.ChangeState(GameState.MainMenu);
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
            // marketCaisseCount is 0 by default → use zone default
            if (_levelConfig.marketCaisseCount > 0)
                return _levelConfig.marketCaisseCount;

            int lvl = _levelConfig.levelNumber;
            if (lvl <= 10) return GameConstants.MARKET_CAISSES_ZONE_1;
            if (lvl <= 15) return GameConstants.MARKET_CAISSES_ZONE_2;
            if (lvl <= 25) return GameConstants.MARKET_CAISSES_ZONE_3;
            if (lvl <= 35) return GameConstants.MARKET_CAISSES_ZONE_4;
            return GameConstants.MARKET_CAISSES_ZONE_5;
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
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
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
        /// Ensures HUD canvases (KitchenHud, MarketHud) are active so their OnEnable()
        /// fires and events get subscribed. HUDs use CanvasGroup for visibility, not SetActive.
        /// Searches for canvases by name in case they were created inactive by Sprint11UISetup.
        /// </summary>
        private void EnsureHudCanvasesActive()
        {
            string[] hudCanvasNames = { "KitchenHud_Canvas", "MarketHud_Canvas", "BeverageHud_Canvas" };
            var allCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var canvas in allCanvases)
            {
                foreach (var name in hudCanvasNames)
                {
                    if (canvas.gameObject.name == name && !canvas.gameObject.activeSelf)
                    {
                        canvas.gameObject.SetActive(true);
                        LogDebug($"Activated inactive HUD canvas: {name}");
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

            // Beverage stage uses event bus, unsubscribe defensively
            GameEvents.Unsubscribe<GameEvents.StageEndedEvent>(OnBeverageStageEnded);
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
        /// Creates TutorialStep objects from the level config's tutorial messages
        /// and assigns them to the TutorialManager.
        /// </summary>
        private void SetupTutorialSteps()
        {
            if (_tutorialManager == null || _levelConfig == null) return;

            var steps = new System.Collections.Generic.List<TutorialStep>();

            // Market phase steps
            foreach (var msg in _levelConfig.tutorialMarketMessages)
            {
                steps.Add(new TutorialStep
                {
                    message = msg,
                    phase = "Market",
                    highlightGrid = true,
                    showPointer = true,
                    waitForMatch = false,
                    autoAdvance = false,
                    autoAdvanceDelay = 3f
                });
            }

            // Kitchen phase steps
            foreach (var msg in _levelConfig.tutorialKitchenMessages)
            {
                steps.Add(new TutorialStep
                {
                    message = msg,
                    phase = "Kitchen",
                    highlightGrid = true,
                    showPointer = false,
                    waitForMatch = false,
                    autoAdvance = false,
                    autoAdvanceDelay = 3f
                });
            }

            _tutorialManager.SetSteps(steps);
            LogDebug($"Tutorial configured with {steps.Count} steps");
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
