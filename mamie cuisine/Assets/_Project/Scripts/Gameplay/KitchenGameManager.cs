using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Economy;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Reason why the kitchen phase ended.
    /// </summary>
    public enum KitchenEndReason
    {
        DishTargetReached,  // Player produced enough dishes (success)
        FireExtinguished,   // Fire gauge hit 0 (failure)
        NoMovesLeft,        // No valid moves remain on the grid (failure)
        Manual              // Forced end (testing/debug)
    }

    /// <summary>
    /// Main orchestrator for the Kitchen phase gameplay.
    /// Manages the lifecycle: initialization -> active gameplay -> kitchen end.
    ///
    /// Sprint 10 integration:
    ///   - ScoringManager for centralized scoring with all multipliers
    ///   - StageStarTracker for fire average tracking and star calculation
    ///   - DeadlockResolver for detecting and resolving deadlocks with auto-shuffle
    ///   - Cascade combo events (x3 bonus, x5+ DJAKOUADJO!)
    ///
    /// Coordinates:
    ///   - GridController (grid display, swipe input, swap validation)
    ///   - CascadeController (match-destroy-gravity-spawn loop)
    ///   - FireGaugeManager (fire timer with decay/boost)
    ///   - FillerEffectManager (Charbon, Maggi, Piment, Eau, Ustensile effects)
    ///   - DishProductionTracker (dish count toward target)
    ///   - ScoringManager (centralized scoring)
    ///   - StageStarTracker (star criteria tracking)
    ///   - DeadlockResolver (deadlock detection + shuffle)
    /// </summary>
    public class KitchenGameManager : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Core Systems")]
        [SerializeField] private GridController _gridController;

        [Header("Dish Settings")]
        [SerializeField] private string _dishName = "Garba";
        [SerializeField] private int _dishTargetCount = 5;
        private Sprite _dishSprite;

        [Header("Fire Settings")]
        [SerializeField] private float _fireStartValue = 50f;

        [Header("Recipe")]
        [SerializeField] private TileType[] _recipeIngredients = new TileType[]
        {
            TileType.Tomate, TileType.Oignon, TileType.Ail
        };

        [Header("Ingredient Rarity")]
        [SerializeField] private float _ingredientRarityStart = 0.25f;
        [SerializeField] private float _ingredientRarityMin = 0.1f;
        [SerializeField] private float _ingredientRarityDecayRate = 0.001f;

        [Header("Test Basket (Editor prototype)")]
        [SerializeField] private string[] _testBasketIngredients = new string[] { "Tomate", "Oignon", "Ail" };
        [SerializeField] private int[] _testBasketCounts = new int[] { 5, 5, 5 };

        [Header("Initialization")]
        [SerializeField] private bool _autoInitialize = true;

        [Header("Start Countdown")]
        [Tooltip("Plays a 3-2-1-Prépare! intro before fire starts and input unlocks.")]
        [SerializeField] private bool _showStartCountdown = true;
        [Tooltip("Seconds each countdown beat (3, 2, 1) stays on screen.")]
        [SerializeField] private float _countdownBeatDuration = 0.6f;
        [Tooltip("Seconds the final 'PRÉPARE!' beat stays on screen before play starts.")]
        [SerializeField] private float _countdownFinalDuration = 0.7f;

        [Header("UI (optional)")]
        [SerializeField] private GameObject _recipeTrackerUIObject;
        [SerializeField] private GameObject _activeBonusUIObject;
        [SerializeField] private GameObject _fireGaugeUIObject;

        [Header("Derniere Chance")]
        [SerializeField] [Tooltip("Popup shown when fire extinguishes and player has Derniere Chance")]
        private GameObject _derniereChancePopup;

        [Header("Ingredient Purchase")]
        [SerializeField] [Tooltip("Popup shown when recipe ingredients are missing. Player can buy with cauris.")]
        private GameObject _ingredientPurchasePopup;

        [Header("Recipe Hint")]
        [SerializeField] private RecipeHintOverlay _recipeHintOverlay;

        [Header("Mid-Game Purchase")]
        [SerializeField] private GameObject _midGamePopupObject;

        #endregion

        #region Private State

        // Core systems
        private GravitySystem _gravitySystem;
        private FireGaugeManager _fireGauge;
        private FillerEffectManager _fillerEffects;
        private List<Vector2Int> _pendingUstensileCompactionCenters = new List<Vector2Int>();
        private DishProductionTracker _dishTracker;

        // Sprint 10 systems
        private ScoringManager _scoringManager;
        private StageStarTracker _starTracker;
        private DeadlockResolver _deadlockResolver;

        // Basket data (injected at runtime from Market, or built from test arrays)
        private Dictionary<TileType, int> _runtimeBasketData;

        // Raw basket data from market (unfiltered, kept for re-filtering when recipe changes)
        private Dictionary<string, int> _rawMarketBasketData;

        // Unified power-up slots (up to 4, set by LevelFlowManager before init)
        private IPowerUp[] _equippedPowerUps = new IPowerUp[Utils.GameConstants.POWERUP_SLOT_COUNT];

        // Fire decay multiplier (configured externally by LevelFlowManager)
        private float _fireDecayMultiplier = 1f;

        // Whether this is a Mamie challenge stage (for scoring multiplier)
        private bool _isMamieChallenge;

        // Active fillers for this level (null/empty = use all defaults)
        private TileType[] _activeFillers;
        private string[] _tutorialKitchenLayout;

        // Configured ingredient rarity override from level config (0 = use serialized default)
        private float _configuredIngredientRarity;

        // Popup timeouts
        private Coroutine _derniereChanceTimeout;
        private const float DERNIERE_CHANCE_TIMEOUT = 10f;
        private Coroutine _ingredientPopupTimeout;
        private const float INGREDIENT_POPUP_TIMEOUT = 15f;

        // State
        private bool _isKitchenActive;
        private bool _isProcessingCascade;
        private bool _isEndingKitchen;
        private bool _isGamePaused;
        private float _currentIngredientRarity;
        private int _cascadeDepth;
        private Coroutine _countdownCoroutine;

        // Input lock owners (see GridController.LockInput). Each system holds its
        // own token so releasing one never clobbers another's lock.
        private const string PauseLock = "Kitchen.Pause";
        private const string CountdownLock = "Kitchen.Countdown";
        private const string CascadeLock = "Kitchen.Cascade";
        private const string PopupLock = "Kitchen.IngredientPopup";
        private const string DerniereChanceLock = "Kitchen.DerniereChance";
        private const string MidGamePopupLock = "Kitchen.MidGamePopup";
        private const string CelebrationLock = "Kitchen.Celebration";
        private const string EndedLock = "Kitchen.Ended";

        // Star progress event throttle (publish at most every 0.5s to avoid per-frame overhead)
        private float _starProgressTimer;

        // Ingredient purchase tracking
        private int _ingredientPurchaseCount;
        private int _adWatchCount;
        private List<TileType> _pendingPurchaseMissingTypes;
        private int _pendingPurchaseCost;

        #endregion

        #region Public Properties

        /// <summary>Whether the kitchen phase is currently active.</summary>
        public bool IsKitchenActive => _isKitchenActive;

        /// <summary>The fire gauge manager instance.</summary>
        public FireGaugeManager FireGauge => _fireGauge;

        /// <summary>The filler effect manager instance.</summary>
        public FillerEffectManager FillerEffects => _fillerEffects;

        /// <summary>The dish production tracker instance.</summary>
        public DishProductionTracker DishTracker => _dishTracker;

        /// <summary>Current total score in the kitchen phase (via ScoringManager).</summary>
        public int CurrentScore => _scoringManager?.TotalScore ?? 0;

        /// <summary>The star tracker for this stage.</summary>
        public StageStarTracker StarTracker => _starTracker;

        /// <summary>Callback invoked when the kitchen phase ends (reason, score, stars).</summary>
        public System.Action<KitchenEndReason, int, int> OnKitchenEnded;

        /// <summary>
        /// Sets all equipped power-ups (up to 4 slots) before initialization.
        /// Called by LevelFlowManager after PowerUpSelection phase.
        /// </summary>
        public void SetEquippedPowerUps(IPowerUp[] powerUps)
        {
            for (int i = 0; i < _equippedPowerUps.Length; i++)
                _equippedPowerUps[i] = (powerUps != null && i < powerUps.Length) ? powerUps[i] : null;
        }

        /// <summary>
        /// Sets whether this kitchen stage is a Mamie challenge (applies x1.5 scoring).
        /// </summary>
        public void SetIsMamieChallenge(bool isMamie)
        {
            _isMamieChallenge = isMamie;
        }

        #endregion

        #region Unity Lifecycle

        /// <summary>
        /// Sets up the GridPopulator delegate BEFORE GridController.Start() runs.
        /// Validates basket contents and logs warnings for missing ingredients.
        /// </summary>
        private void Awake()
        {
            if (_gridController != null)
            {
                TileType[] recipe = _recipeIngredients;
                _gridController.GridPopulator = (gridData) =>
                {
                    var basket = _runtimeBasketData ?? BuildBasketContents();
                    bool isRuntime = _runtimeBasketData != null;

                    Debug.Log($"[KitchenGameManager] GridPopulator: isRuntime={isRuntime}, basket has {basket.Count} type(s)");
                    foreach (var kvp in basket)
                        Debug.Log($"  [GridPopulator] {kvp.Key}: {kvp.Value}");

                    // Validate basket - log missing ingredients (no injection, market performance matters)
                    BasketToKitchenConverter.ValidateBasketForRecipe(basket, recipe, out _);

                    if (_tutorialKitchenLayout != null && KitchenGridGenerator.TryGenerateFromLayout(gridData, _tutorialKitchenLayout))
                        return;
                    KitchenGridGenerator.GenerateKitchenGrid(gridData, basket, recipe);
                };
            }
        }

        private void Start()
        {
            if (_autoInitialize) InitializeKitchen();
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.PauseStateChangedEvent>(OnPauseStateChanged);
            GameEvents.Subscribe<GameEvents.TutorialPauseEvent>(OnTutorialPause);
            GameEvents.Subscribe<GameEvents.TutorialGridResetRequestedEvent>(OnTutorialGridResetRequested);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.PauseStateChangedEvent>(OnPauseStateChanged);
            GameEvents.Unsubscribe<GameEvents.TutorialPauseEvent>(OnTutorialPause);
            GameEvents.Unsubscribe<GameEvents.TutorialGridResetRequestedEvent>(OnTutorialGridResetRequested);
        }

        private void Update()
        {
            if (!_isKitchenActive) return;
            if (_fireGauge == null) return;

            float dt = Time.deltaTime;

            // Update fire gauge
            _fireGauge.UpdateFire(dt);

            // Track fire value for star calculation — but not while the gauge is
            // paused (modal popups) or stopped (celebration/rescue): sampling a
            // frozen value made the star rating depend on how long the player
            // read a popup.
            if (_fireGauge.IsActive && !_fireGauge.IsPaused)
                _starTracker.RecordFireSample(_fireGauge.CurrentValue, dt);

            // Publish star progress to HUD at 2 Hz (every 0.5s) to avoid per-frame overhead
            _starProgressTimer += dt;
            if (_starProgressTimer >= 0.5f)
            {
                _starProgressTimer = 0f;
                GameEvents.Publish(new GameEvents.StarProgressUpdatedEvent
                {
                    AverageFireValue = _starTracker.AverageFireValue,
                    CascadeX3Count   = _starTracker.CascadeX3Count
                });
            }

            // Update filler effects (Piment countdown)
            _fillerEffects.UpdateEffects(dt);

            // Update timed power-up effects each frame
            for (int i = 0; i < _equippedPowerUps.Length; i++)
            {
                if (_equippedPowerUps[i] != null && _equippedPowerUps[i].IsActive)
                    _equippedPowerUps[i].Update(dt);
            }

            // Note: ingredient rarity no longer applies since gravity spawns fillers only.
            // Ingredients come exclusively from the market basket or cauris purchases.
        }

        private void OnDestroy()
        {
            // Safety net: always restore timeScale in case the celebration
            // coroutine was interrupted (e.g. scene unload during slow-mo)
            Time.timeScale = 1f;

            CleanupSubscriptions();
            KitchenGridGenerator.ClearActiveFillers();
            KitchenGridGenerator.ClearSpawnGridRef();

            if (_recipeHintOverlay != null)
                _recipeHintOverlay.Cleanup();
        }

        #endregion

        #region Pause Handling

        private void OnPauseStateChanged(GameEvents.PauseStateChangedEvent evt)
        {
            // No _isKitchenActive gate: pause can arrive during the 3-2-1
            // countdown (before the kitchen is "active"), and the pause lock
            // must be held then too — otherwise BeginKitchenPlay unlocked the
            // grid behind the pause menu.
            _isGamePaused = evt.IsPaused;

            if (evt.IsPaused)
            {
                _fireGauge?.PauseFire(PauseLock);
                if (_gridController != null) _gridController.LockInput(PauseLock);
            }
            else
            {
                _fireGauge?.ResumeFire(PauseLock);
                if (_gridController != null) _gridController.UnlockInput(PauseLock);
            }
        }

        /// <summary>
        /// Pauses/resumes the fire gauge during tutorial reading steps so the feu
        /// doesn't drain while the player is reading Mamie's dialogue. Doesn't lock
        /// grid input — tutorial steps with required actions (swipe/match) need the
        /// player to interact with the grid.
        /// </summary>
        private void OnTutorialPause(GameEvents.TutorialPauseEvent evt)
        {
            if (!_isKitchenActive) return;

            if (evt.IsPaused)
                _fireGauge?.PauseFire("Tutorial");
            else
                _fireGauge?.ResumeFire("Tutorial");
        }

        /// <summary>
        /// Handler for TutorialGridResetRequestedEvent: rebuilds the kitchen grid from
        /// the current GridPopulator (which re-applies the tutorial layout when one is set).
        /// Resets cascade state so any in-flight cascades from the previous match are aborted.
        /// </summary>
        private void OnTutorialGridResetRequested(GameEvents.TutorialGridResetRequestedEvent evt)
        {
            if (!_isKitchenActive) return;
            if (_tutorialKitchenLayout == null) return;
            if (_gridController == null) return;

            Debug.Log("[KitchenGameManager] TutorialGridResetRequested: rebuilding kitchen grid from layout.");
            _isProcessingCascade = false;
            _gridController.RefreshGrid();
        }

        #endregion

        #region Initialization

        /// <summary>
        /// Initializes all kitchen systems and starts the kitchen phase.
        /// </summary>
        public void InitializeKitchen()
        {
            Debug.Log("[KitchenGameManager] Initializing kitchen...");

            // Reset cascade and ending state from previous level.
            // When the kitchen section is deactivated mid-cascade (e.g. dish target reached
            // during ProcessKitchenCascades), the coroutine is killed before cleanup runs.
            // Without this reset, OnSwapComplete would always return early on the next level.
            _isProcessingCascade = false;
            _isEndingKitchen = false;

            // Stop any in-flight 3-2-1 countdown from a previous init (fast retry):
            // a surviving countdown coroutine would call BeginKitchenPlay a second
            // time — double StartFire, double StageStartedEvent, early unlock.
            if (_countdownCoroutine != null)
            {
                StopCoroutine(_countdownCoroutine);
                _countdownCoroutine = null;
            }

            // Clean up any leftover subscriptions from previous level to prevent
            // duplicate handler accumulation (OnValidSwapComplete += is additive).
            if (_gridController != null)
            {
                _gridController.OnValidSwapComplete -= OnSwapComplete;
            }

            // Apply active fillers filter from level config (injected via ConfigureFromLevel).
            // When set, only these filler types appear in the kitchen grid and gravity spawns.
            if (_activeFillers != null && _activeFillers.Length > 0)
                KitchenGridGenerator.SetActiveFillers(_activeFillers);
            else
                KitchenGridGenerator.ClearActiveFillers();

            // Regenerate grid with current GridPopulator (set by ConfigureFromLevel).
            // Required because GridController.Start() only runs once in Unity's lifecycle,
            // so on level transitions the grid must be explicitly refreshed.
            if (_gridController != null)
            {
                _gridController.RefreshGrid();
            }

            // Use level config override if set, otherwise fall back to serialized default
            _currentIngredientRarity = _configuredIngredientRarity > 0f
                ? _configuredIngredientRarity
                : _ingredientRarityStart;
            _cascadeDepth = 0;
            _ingredientPurchaseCount = 0;
            _adWatchCount = 0;

            // Create Sprint 10 systems
            _scoringManager = new ScoringManager(_isMamieChallenge);
            _starTracker = new StageStarTracker(_isMamieChallenge ? "MamieChallenge" : "Kitchen");
            _deadlockResolver = new DeadlockResolver();

            // Create fire gauge
            _fireGauge = new FireGaugeManager();
            _fireGauge.Initialize(_fireStartValue);
            _fireGauge.DecayMultiplier = _fireDecayMultiplier;
            _fireGauge.OnFireExtinguished += OnFireExtinguished;

            // All power-ups are now player-activated via slot tap (no auto-apply)

            // Create filler effects manager
            _fillerEffects = new FillerEffectManager();

            // Create dish production tracker
            _dishTracker = new DishProductionTracker(_dishName, _dishTargetCount);
            _dishTracker.OnTargetReached += OnDishTargetReached;

            // Set up grid controller
            if (_gridController != null)
            {
                TileType[] recipe = _recipeIngredients;
                _gridController.SwapValidator = (grid, from, to) =>
                    RecipeMatchDetector.WouldCreateKitchenMatch(grid, from, to, recipe);

                // Bind gravity + spawn systems to the CURRENT GridData, and
                // re-bind automatically whenever the controller rebuilds it
                // (RefreshGrid/RegenerateGrid) — otherwise gravity and the
                // anti-cascade spawn checks operate on an orphaned grid.
                RebindGridSystems();
                _gridController.OnGridDataRebuilt -= RebindGridSystems;
                _gridController.OnGridDataRebuilt += RebindGridSystems;

                _gridController.OnValidSwapComplete += OnSwapComplete;
            }

            // Initialize recipe hint overlay (highlights adjacent recipe ingredient pairs)
            if (_recipeHintOverlay != null)
            {
                _recipeHintOverlay.Initialize(_gridController, _recipeIngredients);
            }

            // Initialize recipe tracker UI (ingredient icons only, no counter)
            if (_recipeTrackerUIObject != null)
            {
                _recipeTrackerUIObject.SendMessage("InitializeFromManager",
                    new object[] { _recipeIngredients, _dishName, _dishTargetCount, _dishSprite },
                    SendMessageOptions.DontRequireReceiver);
            }

            // Also initialize the RecipeTrackerUI in the KitchenHud_Canvas (header bar)
            // so the ingredient icons there show the real recipe sprites.
            var kitchenHudCanvas = GameObject.Find("KitchenHud_Canvas");
            if (kitchenHudCanvas != null)
            {
                kitchenHudCanvas.BroadcastMessage("InitializeFromManager",
                    new object[] { _recipeIngredients, _dishName, _dishTargetCount, _dishSprite },
                    SendMessageOptions.DontRequireReceiver);

                // Update header objective text: "GARBA 0/5"
                kitchenHudCanvas.BroadcastMessage("SetObjectiveFromManager",
                    new object[] { _dishName, _dishTargetCount },
                    SendMessageOptions.DontRequireReceiver);
            }

            // Configure power-up slots HUD (4 slots at bottom of grid)
            // Auto-find by name if not wired in Inspector
            if (_activeBonusUIObject == null)
            {
                _activeBonusUIObject = FindPowerUpSlotsHUDInParent("KitchenHud");
            }

            // Always configure slots (shows empty "+" slots if no power-up equipped)
            if (_activeBonusUIObject != null)
            {
                var slotsConfig = BuildSlotsConfig();
                int filled = 0;
                for (int i = 0; i < slotsConfig.Slots.Length; i++)
                    if (slotsConfig.Slots[i]?.Icon != null) filled++;
                Debug.Log($"[KitchenGameManager] Configuring PowerUpSlotsHUD on '{_activeBonusUIObject.name}': {filled} slots with icons, {slotsConfig.Slots.Length} total");

                _activeBonusUIObject.SendMessage("ConfigureSlots", slotsConfig,
                    SendMessageOptions.DontRequireReceiver);
            }
            else
            {
                Debug.LogWarning("[KitchenGameManager] PowerUpSlotsHUD not found. Run 'Mamie Cuisine > Setup PowerUp Slots HUD' in Editor.");
            }

            // Start kitchen
            StartKitchen();
        }

        private void StartKitchen()
        {
            if (_showStartCountdown)
            {
                // Lock the grid so the player can't swap during the 3-2-1 intro.
                // BeginKitchenPlay() releases this owner once the countdown finishes.
                if (_gridController != null) _gridController.LockInput(CountdownLock);
                _countdownCoroutine = StartCoroutine(StartCountdownThenBegin());
            }
            else
            {
                BeginKitchenPlay();
            }
        }

        private IEnumerator StartCountdownThenBegin()
        {
            // Use realtime so the countdown is unaffected by any lingering
            // timeScale (e.g. slow-mo cleanup after a celebration) — but hold
            // between beats while the game is paused, so the countdown cannot
            // finish (and start the fire / unlock the grid) under the pause menu.
            float beat  = Mathf.Max(0.05f, _countdownBeatDuration);
            float final = Mathf.Max(0.05f, _countdownFinalDuration);

            while (_isGamePaused) yield return null;
            GameEvents.Publish(new GameEvents.KitchenStartCountdownEvent { Step = "3" });
            yield return new WaitForSecondsRealtime(beat);

            while (_isGamePaused) yield return null;
            GameEvents.Publish(new GameEvents.KitchenStartCountdownEvent { Step = "2" });
            yield return new WaitForSecondsRealtime(beat);

            while (_isGamePaused) yield return null;
            GameEvents.Publish(new GameEvents.KitchenStartCountdownEvent { Step = "1" });
            yield return new WaitForSecondsRealtime(beat);

            while (_isGamePaused) yield return null;
            GameEvents.Publish(new GameEvents.KitchenStartCountdownEvent { Step = "PRÉPARE!", IsFinal = true });
            yield return new WaitForSecondsRealtime(final);

            // Empty payload tells the UI to fade out.
            GameEvents.Publish(new GameEvents.KitchenStartCountdownEvent { Step = string.Empty });

            while (_isGamePaused) yield return null;
            _countdownCoroutine = null;
            BeginKitchenPlay();
        }

        private void BeginKitchenPlay()
        {
            // The kitchen may have been torn down while the countdown ran.
            if (_isEndingKitchen) return;

            _isKitchenActive = true;
            _fireGauge.StartFire();

            if (_gridController != null)
                _gridController.UnlockInput(CountdownLock);

            Debug.Log("[KitchenGameManager] Kitchen started!");

            GameEvents.Publish(new GameEvents.StageStartedEvent
            {
                StageType = _isMamieChallenge ? "MamieChallenge" : "Kitchen",
                LevelNumber = 0
            });
        }

        /// <summary>
        /// (Re)creates the kitchen gravity system against the controller's CURRENT
        /// GridData, wires the fillers-only spawn delegate, updates the
        /// anti-cascade spawn grid ref, and hands the configured gravity to the
        /// GridController so debug/gravity paths (RemoveTileAt) cannot spawn free
        /// ingredients through the controller's own default GravitySystem.
        /// Subscribed to GridController.OnGridDataRebuilt.
        /// </summary>
        private void RebindGridSystems()
        {
            if (_gridController == null) return;

            TileType[] recipe = _recipeIngredients;
            _gravitySystem = new GravitySystem(
                _gridController.GridData,
                GetGridView(),
                GetTilePoolManager()
            );
            _gravitySystem.SpawnTileFunc = (col, row) =>
                KitchenGridGenerator.CreateKitchenSpawnTile(col, row, recipe, _currentIngredientRarity);

            KitchenGridGenerator.SetSpawnGridRef(_gridController.GridData);

            _gridController.SetGravitySystem(_gravitySystem);
        }

        #endregion

        #region Swap and Cascade Processing

        private void OnSwapComplete(Vector2Int posA, Vector2Int posB)
        {
            if (_isProcessingCascade)
            {
                // A cascade is already mutating the grid — drop this swap's
                // follow-up. PerformSwap released its own input lock, and the
                // cascade keeps its own token until it finishes, so no unlock
                // is needed here (the old unconditional UnlockInput let the
                // player swipe DURING cascades).
                return;
            }

            _fireGauge.ResetInactivityTimer();

            // Kitchen special detonation: PerformSwap accepts any swap involving
            // a SpecialTile as "always valid", but the kitchen pipeline (unlike
            // the market's CascadeController) never activated it — the special
            // just slid around forever as an unmatchable dead cell. Detonate it
            // here, destroying FILLERS ONLY (kitchen invariant), then cascade.
            var gridData = _gridController.GridData;
            var specialA = gridData.GetTile(posA.x, posA.y) as SpecialTile;
            var specialB = gridData.GetTile(posB.x, posB.y) as SpecialTile;
            if (specialA != null || specialB != null)
            {
                StartCoroutine(DetonateKitchenSpecialsThenCascade(specialA, specialB));
                return;
            }

            StartCoroutine(ProcessKitchenCascades());
        }

        private IEnumerator DetonateKitchenSpecialsThenCascade(SpecialTile specialA, SpecialTile specialB)
        {
            _gridController.LockInput(CascadeLock);

            var toDestroy = new HashSet<Vector2Int>();
            CollectKitchenSpecialBlast(specialA, toDestroy);
            CollectKitchenSpecialBlast(specialB, toDestroy);

            if (toDestroy.Count > 0)
            {
                yield return DestroyPositions(toDestroy);
                yield return ApplyKitchenGravity();
            }

            // ProcessKitchenCascades shares the same lock owner and releases it
            // when it finishes.
            yield return StartCoroutine(ProcessKitchenCascades());
        }

        /// <summary>
        /// Collects a kitchen special's blast into <paramref name="toDestroy"/>:
        /// the special itself plus every FILLER in its affected area. Ingredients
        /// and blockers are protected. Specials caught in the blast chain-detonate.
        /// </summary>
        private void CollectKitchenSpecialBlast(SpecialTile special, HashSet<Vector2Int> toDestroy)
        {
            if (special == null) return;

            var grid = _gridController.GridData;
            var pos = special.GridPosition;
            if (!toDestroy.Add(pos)) return; // already processed (chain loop guard)

            var affected = SpecialTileActivator.GetAffectedPositions(
                grid, special.SpecialType, pos, special.IsHorizontal);

            GameEvents.Publish(new GameEvents.PowerUpActivatedEvent
            {
                PowerUpType = SpecialTileFactory.GetSpecialName(special.SpecialType),
                Position = pos,
                AffectedPositions = affected,
                IsMegaCombo = false
            });

            for (int i = 0; i < affected.Length; i++)
            {
                var p = affected[i];
                if (!grid.IsValidPosition(p) || toDestroy.Contains(p)) continue;

                var matchable = grid.GetTile(p.x, p.y);
                if (matchable is SpecialTile chained)
                {
                    CollectKitchenSpecialBlast(chained, toDestroy);
                }
                else if (matchable is Tile t && TileTypeHelper.IsFiller(t.Type))
                {
                    toDestroy.Add(p);
                }
                // Ingredients, blockers and empty cells are protected.
            }
        }

        /// <summary>
        /// Main cascade coroutine for the kitchen phase.
        /// Sprint 10: Integrates ScoringManager, cascade combo events, deadlock detection.
        /// </summary>
        private IEnumerator ProcessKitchenCascades()
        {
            _isProcessingCascade = true;
            _cascadeDepth = 0;

            _gridController.LockInput(CascadeLock);

            // try-finally guarantees _isProcessingCascade is reset even if the
            // coroutine is killed (section deactivation) or an exception occurs.
            // Without this, a killed coroutine leaves _isProcessingCascade=true,
            // causing OnSwapComplete to never process matches again.
            try
            {

            int maxLoops = GameConstants.KITCHEN_MAX_CASCADE_LOOPS;
            int loopCount = 0;

            while (loopCount < maxLoops)
            {
                loopCount++;

                // 1. Find recipe matches
                var recipeMatches = RecipeMatchDetector.FindRecipeMatches(
                    _gridController.GridData, _recipeIngredients);

                // 2. Find filler matches
                var fillerMatches = RecipeMatchDetector.FindFillerMatches(_gridController.GridData);

                if (recipeMatches.Count == 0 && fillerMatches.Count == 0)
                    break;

                // Depth counts only iterations that actually matched: the old
                // pre-increment counted the empty exit iteration too, awarding
                // "Combo x3" for a 2-chain and DJAKOUADJO one step early.
                _cascadeDepth++;

                // Debug: log ingredient counts before destruction
                if (recipeMatches.Count > 0)
                {
                    var counts = RecipeMatchDetector.CountRecipeIngredientsOnGrid(
                        _gridController.GridData, _recipeIngredients);
                    Debug.Log($"[KitchenGameManager] Cascade {_cascadeDepth}: {recipeMatches.Count} recipe match(es), " +
                        $"{fillerMatches.Count} filler match(es). " +
                        $"Ingredients on grid: {string.Join(", ", counts)} | Dishes: {_dishTracker.CurrentCount}/{_dishTracker.TargetCount}");
                }

                // 3. Process recipe matches (produce dishes, score, fire boost)
                foreach (var recipeMatch in recipeMatches)
                {
                    ProcessRecipeMatch(recipeMatch, _cascadeDepth > 1);
                }

                // 4. Collect positions to destroy
                var allPositionsToDestroy = new HashSet<Vector2Int>();

                // Recipe match positions: ingredients consumed to produce a dish
                foreach (var recipeMatch in recipeMatches)
                {
                    for (int i = 0; i < recipeMatch.Positions.Length; i++)
                    {
                        allPositionsToDestroy.Add(recipeMatch.Positions[i]);
                    }
                }

                // Filler match positions
                foreach (var fillerMatch in fillerMatches)
                {
                    TileType fillerType = TileType.None;
                    if (fillerMatch.Tiles.Count > 0)
                    {
                        var firstTile = fillerMatch.Tiles[0] as Tile;
                        if (firstTile != null) fillerType = firstTile.Type;
                    }

                    ProcessFillerMatch(fillerMatch, fillerType, allPositionsToDestroy);
                }

                // 5. Protect ingredients: remove any ingredient position that was NOT
                // part of a recipe match. Ingredients can only be consumed by recipe matches,
                // never by filler blasts, Eau splash, or cascade collateral.
                var recipeMatchPositions = new HashSet<Vector2Int>();
                foreach (var recipeMatch in recipeMatches)
                {
                    for (int i = 0; i < recipeMatch.Positions.Length; i++)
                        recipeMatchPositions.Add(recipeMatch.Positions[i]);
                }

                allPositionsToDestroy.RemoveWhere(pos =>
                {
                    if (recipeMatchPositions.Contains(pos)) return false; // recipe match → consume
                    var tile = _gridController.GridData.GetTile(pos.x, pos.y) as Tile;
                    if (tile != null && TileTypeHelper.IsIngredient(tile.Type))
                    {
                        return true; // ingredient NOT in recipe match → protect
                    }
                    return false; // filler → destroy
                });

                // 6. Destroy matched tiles
                yield return DestroyPositions(allPositionsToDestroy);

                // 6b. Apply Ustensile horizontal compaction if any Ustensile was matched
                if (_pendingUstensileCompactionCenters.Count > 0)
                {
                    yield return ApplyUstensileCompaction();
                    _pendingUstensileCompactionCenters.Clear();
                }

                // 7. Apply gravity and spawn new tiles
                yield return ApplyKitchenGravity();

                // 7. Fire cascade boost if deep enough
                _fireGauge.BoostFromCascade(_cascadeDepth);

                // Small delay between cascade iterations for visual clarity
                yield return new WaitForSeconds(GameConstants.CASCADE_DELAY);
            }

            // Award cascade combo bonus after all cascades complete.
            // ScoreCascadeCombo publishes CascadeComboEvent (and ComboEvent) with
            // the multiplier-adjusted bonus — publishing a second copy here made
            // every combo VFX/SFX fire twice with a mismatched point value.
            if (_cascadeDepth >= 3)
            {
                _scoringManager.ScoreCascadeCombo(_cascadeDepth);
                _starTracker.RecordCascade(_cascadeDepth);

                bool isMega = _cascadeDepth >= GameConstants.MEGA_COMBO_THRESHOLD;
                Debug.Log(isMega
                    ? $"[KitchenGameManager] DJAKOUADJO! Cascade x{_cascadeDepth}"
                    : $"[KitchenGameManager] Combo x{_cascadeDepth}");
            }

            if (loopCount >= maxLoops)
            {
                Debug.LogWarning("[KitchenGameManager] Reached max cascade loops.");
            }

            } // end try
            finally
            {
                _isProcessingCascade = false;
            }

            if (!_isKitchenActive) yield break;

            // --- Deadlock detection (two layers) ---

            // Layer 1: Full deadlock (no moves at all - neither recipe nor filler)
            if (!RecipeMatchDetector.HasAnyValidMove(
                    _gridController.GridData, _recipeIngredients))
            {
                bool hasFreeShuffleAvailable = !_deadlockResolver.HasUsedFreeShuffle
                    && GameConstants.DEADLOCK_FREE_FIRST_SHUFFLE;
                Debug.Log(hasFreeShuffleAvailable
                    ? "[KitchenGameManager] Full deadlock detected! Coup de Main de Mamie..."
                    : "[KitchenGameManager] Full deadlock detected! Attempting paid shuffle...");

                bool resolved = false;
                while (!resolved && !_deadlockResolver.IsExhausted)
                {
                    resolved = _deadlockResolver.TryResolve(_gridController.GridData, _recipeIngredients);
                }

                if (resolved)
                {
                    Debug.Log("[KitchenGameManager] Deadlock resolved via shuffle.");
                    _gridController.RefreshAllTileSprites();
                }
                else
                {
                    Debug.Log("[KitchenGameManager] Deadlock unresolvable after max paid shuffles.");
                    _gridController.UnlockInput(CascadeLock);
                    EndKitchen(KitchenEndReason.NoMovesLeft);
                    yield break;
                }
            }

            // Layer 2: Recipe deadlock (filler moves exist, but no recipe match possible)
            // This means the player can't produce any more dishes.
            if (_isKitchenActive && !_dishTracker.IsComplete &&
                !RecipeMatchDetector.HasAnyRecipeMove(
                    _gridController.GridData, _recipeIngredients))
            {
                var missingTypes = RecipeMatchDetector.GetMissingRecipeTypes(
                    _gridController.GridData, _recipeIngredients);

                if (missingTypes.Count > 0)
                {
                    Debug.Log($"[KitchenGameManager] Recipe deadlock! Missing types: {string.Join(", ", missingTypes)}");

                    // Check if purchase is still allowed and popup component exists
                    bool hasPopupComponent = _ingredientPurchasePopup != null
                        && HasComponentInChildren(_ingredientPurchasePopup, "IngredientPurchasePopupUI");
                    bool canPurchase = _ingredientPurchaseCount < GameConstants.KITCHEN_MAX_INGREDIENT_PURCHASES
                        && hasPopupComponent;

                    if (canPurchase)
                    {
                        // Pause fire and show purchase popup
                        _fireGauge.PauseFire(PopupLock);
                        _gridController.LockInput(PopupLock);

                        // The cascade coroutine exits here (control resumes in
                        // OnIngredientPurchaseCallback), so run the IsMatched /
                        // cache cleanup now — skipping it left stale flags that
                        // blocked swap validation after the popup closed.
                        ResetMatchFlagsAndCaches();
                        _gridController.UnlockInput(CascadeLock);

                        int cost = GameConstants.KITCHEN_INGREDIENT_PURCHASE_COST;

                        // Store context for the callback
                        _pendingPurchaseMissingTypes = missingTypes;
                        _pendingPurchaseCost = cost;

                        // Activate popup (keep under its Canvas parent for raycasting)
                        _ingredientPurchasePopup.SetActive(true);

                        bool canWatchAd = _adWatchCount < GameConstants.KITCHEN_MAX_AD_WATCHES
#if UNITY_ADS
                            && AdManager.IsRewardedAdReady
#endif
                            ;

                        Debug.Log($"[KitchenGameManager] Showing IngredientPurchasePopup. " +
                            $"Missing={string.Join(",", missingTypes)}, Cost={cost}, CanWatchAd={canWatchAd}");

                        _ingredientPurchasePopup.BroadcastMessage("Configure",
                            new System.Action<int>(OnIngredientPurchaseCallback),
                            SendMessageOptions.DontRequireReceiver);
                        // Also send the display data (now includes canWatchAd flag)
                        _ingredientPurchasePopup.BroadcastMessage("SetPurchaseInfo",
                            new object[] { missingTypes, cost, canWatchAd },
                            SendMessageOptions.DontRequireReceiver);

                        // Fallback: auto-decline if popup never receives a response
                        _ingredientPopupTimeout = StartCoroutine(IngredientPopupTimeoutCoroutine());

                        // Control flow continues in OnIngredientPurchaseCallback
                        yield break;
                    }
                    else
                    {
                        if (_ingredientPurchasePopup == null)
                            Debug.LogWarning("[KitchenGameManager] Recipe deadlock but _ingredientPurchasePopup is NULL! Run 'Mamie Cuisine > Prefab Setup > Ingredient Purchase Popup' in Editor.");
                        else if (!hasPopupComponent)
                            Debug.LogWarning("[KitchenGameManager] Recipe deadlock but IngredientPurchasePopupUI component missing on popup GameObject!");
                        else
                            Debug.Log($"[KitchenGameManager] Max purchases ({GameConstants.KITCHEN_MAX_INGREDIENT_PURCHASES}) reached. Player must rely on filler matches.");
                    }
                }
            }

            // Safety: reset IsMatched on all surviving tiles to prevent stale flags
            // from blocking swap validation after cascades (e.g. post-Louche).
            ResetMatchFlagsAndCaches();

            // Release the cascade's own input lock. Other owners (pause menu,
            // popups, celebration) keep theirs, so this can no longer unlock
            // the grid behind a modal.
            _gridController.UnlockInput(CascadeLock);
        }

        /// <summary>
        /// Clears IsMatched on every surviving tile and invalidates the match
        /// detector caches. Must run on EVERY exit path of the cascade coroutine.
        /// </summary>
        private void ResetMatchFlagsAndCaches()
        {
            if (_gridController == null) return;

            var grid = _gridController.GridData;
            for (int c = 0; c < grid.Cols; c++)
            {
                for (int r = 0; r < grid.Rows; r++)
                {
                    var tile = grid.GetTile(c, r);
                    if (tile != null) tile.IsMatched = false;
                }
            }
            MatchDetector.MarkAllDirty();
        }

        /// <summary>
        /// Processes a single recipe match using ScoringManager.
        /// </summary>
        private void ProcessRecipeMatch(RecipeMatch match, bool fromCascade)
        {
            // Produce a dish
            _dishTracker.ProduceDish(fromCascade);

            // Boost fire gauge
            _fireGauge.BoostFromRecipeMatch();

            // Calculate score via ScoringManager
            float fireMultiplier = _fireGauge.ScoreMultiplier;
            float maggiMultiplier = _fillerEffects.ConsumeMaggiIfActive();
            float pimentMultiplier = _fillerEffects.GetCurrentMultiplier();

            int finalScore = _scoringManager.ScoreRecipeMatch(
                fireMultiplier, maggiMultiplier, pimentMultiplier, fromCascade);

            Debug.Log($"[KitchenGameManager] Recipe match! Score: +{finalScore} " +
                      $"(fire:{fireMultiplier:F1}x maggi:{maggiMultiplier:F1}x piment:{pimentMultiplier:F1}x) " +
                      $"Total: {_scoringManager.TotalScore}");

            // Publish match event
            var gridView = GetGridView();
            Vector3 worldCenter = Vector3.zero;
            if (match.Positions != null && match.Positions.Length > 0 && gridView != null)
            {
                Vector3 sum = Vector3.zero;
                for (int i = 0; i < match.Positions.Length; i++)
                    sum += gridView.GridToWorldPosition(match.Positions[i]);
                worldCenter = sum / match.Positions.Length;
            }
            GameEvents.Publish(new GameEvents.MatchDetectedEvent
            {
                MatchType = "RecipeMatch",
                TileCount = 3,
                MatchedPositions = match.Positions,
                WorldCenter = worldCenter,
                IsRecipeMatch = true,
                IsCascade = fromCascade,
                CascadeDepth = _cascadeDepth
            });
        }

        /// <summary>
        /// Processes a single filler match using ScoringManager.
        /// </summary>
        private void ProcessFillerMatch(Match match, TileType fillerType,
            HashSet<Vector2Int> positionsToDestroy)
        {
            foreach (var tile in match.Tiles)
            {
                if (tile != null)
                    positionsToDestroy.Add(tile.GridPosition);
            }

            FillerEffectType effectType = FillerEffectManager.GetEffectForTileType(fillerType);

            // Boost fire from filler match
            if (effectType == FillerEffectType.Charbon)
            {
                _fireGauge.BoostFromCharbonMatch();
                _fillerEffects.ActivateCharbon();
            }
            else
            {
                _fireGauge.BoostFromFillerMatch();
            }

            // Activate specific filler effect
            switch (effectType)
            {
                case FillerEffectType.Maggi:
                    _fillerEffects.ActivateMaggi();
                    break;

                // Note: FillerEffectType.Piment is unreachable — Piment was
                // promoted to an ingredient and GetEffectForTileType never
                // returns it. The x2 Piment multiplier mechanic is dormant.

                case FillerEffectType.Eau:
                    if (match.Tiles.Count > 0)
                    {
                        Vector2Int center = match.Tiles[0].GridPosition;
                        var eauPositions = FillerEffectManager.GetEauAffectedPositions(
                            _gridController.GridData, center);
                        foreach (var pos in eauPositions)
                        {
                            positionsToDestroy.Add(pos);
                        }
                    }
                    break;

                case FillerEffectType.Ustensile:
                    if (match.Tiles.Count > 0)
                    {
                        Vector2Int ustCenter = match.Tiles[0].GridPosition;
                        _pendingUstensileCompactionCenters.Add(ustCenter);
                    }
                    break;
            }

            // Award filler score via ScoringManager
            float pimentMultiplier = _fillerEffects.GetCurrentMultiplier();
            int finalFillerScore = _scoringManager.ScoreFillerMatch(effectType, pimentMultiplier);

            Debug.Log($"[KitchenGameManager] Filler match ({effectType}): +{finalFillerScore} pts. Total: {_scoringManager.TotalScore}");
        }

        #endregion

        #region Grid Operations

        private IEnumerator DestroyPositions(HashSet<Vector2Int> positions)
        {
            if (positions.Count == 0) yield break;

            var gridData = _gridController.GridData;
            var gridView = GetGridView();
            var poolManager = GetTilePoolManager();
            bool hasAnimations = false;
            var viewsToRelease = new List<TileView>();

            // --- JuiceBurst — single-phase Royal-Match-style destruction ---
            foreach (var pos in positions)
            {
                if (!gridData.IsValidPosition(pos)) continue;

                var tile = gridData.GetTile(pos.x, pos.y);
                if (tile == null) continue;

                tile.IsMatched = true;

                var view = gridView.GetTileViewAt(pos);
                if (view != null)
                {
                    view.AnimateMatchBurst(GameConstants.MATCH_BURST_DURATION);
                    hasAnimations = true;

                    gridData.ClearTile(pos.x, pos.y);
                    gridView.RemoveTileViewAt(pos);
                    viewsToRelease.Add(view);
                }
                else
                {
                    gridData.ClearTile(pos.x, pos.y);
                }
            }

            if (hasAnimations)
            {
                yield return new WaitForSeconds(GameConstants.MATCH_BURST_DURATION);
            }

            // Return views to pool AFTER animation completes
            foreach (var view in viewsToRelease)
            {
                poolManager.ReleaseTile(view);
            }
        }

        /// <summary>
        /// Applies the Ustensile "Aimant" horizontal compaction effect.
        /// Ingredients slide toward the center of each affected row; fillers are pushed to edges.
        /// </summary>
        private IEnumerator ApplyUstensileCompaction()
        {
            var gridData = _gridController.GridData;
            var gridView = GetGridView();

            // Collect all moves from all Ustensile match centers
            var allMoves = new List<(Vector2Int from, Vector2Int to)>();
            foreach (var center in _pendingUstensileCompactionCenters)
            {
                var moves = FillerEffectManager.GetUstensileCompactionMoves(gridData, center);
                allMoves.AddRange(moves);
            }

            if (allMoves.Count == 0) yield break;

            Debug.Log($"[KitchenGameManager] Ustensile compaction: {allMoves.Count} tile(s) moving.");

            // Phase 1: Detach all moving tiles from their current cells and store views
            var tileData = new List<(Vector2Int from, Vector2Int to, IMatchable tile, TileView view)>();
            var processed = new HashSet<Vector2Int>();

            foreach (var (from, to) in allMoves)
            {
                if (processed.Contains(from)) continue;
                processed.Add(from);

                var tile = gridData.GetTile(from.x, from.y);
                if (tile == null) continue;

                var view = gridView.GetTileViewAt(from);
                tileData.Add((from, to, tile, view));
            }

            // Phase 2: Clear all source cells in grid data
            foreach (var (from, to, tile, view) in tileData)
            {
                gridData.ClearTile(from.x, from.y);
                gridView.RemoveTileViewAt(from);
            }

            // Phase 3: Place tiles in destination cells and animate
            float duration = GameConstants.USTENSILE_COMPACTION_DURATION;
            bool hasAnimations = false;

            foreach (var (from, to, tile, view) in tileData)
            {
                gridData.SetTile(to.x, to.y, tile);
                gridView.SetTileViewAt(to, view);

                if (view != null)
                {
                    Vector3 targetWorld = gridView.GridToWorldPosition(to);
                    view.AnimateMoveTo(targetWorld, duration);
                    hasAnimations = true;
                }
            }

            // Wait for all animations to finish
            if (hasAnimations)
            {
                yield return new WaitForSeconds(duration);
            }
        }

        private IEnumerator ApplyKitchenGravity()
        {
            if (_gravitySystem != null && _gravitySystem.HasEmptyCells())
            {
                yield return _gravitySystem.ApplyGravity();
            }
        }

        #endregion

        #region End Conditions

        private void OnFireExtinguished()
        {
            if (!_isKitchenActive) return;

            // Derniere Chance is a standalone mechanic (not a power-up slot).
            // Offer the rescue only if the player actually OWNS one — the old
            // check ("does the popup GameObject exist") showed a dead-end prompt
            // to players with zero items.
            bool canOfferRescue = DerniereChanceManager.IsAvailable
                && _derniereChancePopup != null
                && HasComponentInChildren(_derniereChancePopup, "DerniereChancePopupUI");

            if (canOfferRescue)
            {
                Debug.Log("[KitchenGameManager] Fire extinguished but Derniere Chance available. Showing rescue popup.");

                _fireGauge.PauseFire(DerniereChanceLock);
                _gridController.LockInput(DerniereChanceLock);

                _derniereChancePopup.SetActive(true);
                _derniereChancePopup.BroadcastMessage("Configure",
                    new System.Action<bool>(OnDerniereChanceResult),
                    SendMessageOptions.DontRequireReceiver);

                // Fallback: auto-decline if popup never receives a response
                _derniereChanceTimeout = StartCoroutine(DerniereChanceTimeoutCoroutine());
                return;
            }

            Debug.Log("[KitchenGameManager] Fire extinguished! Kitchen failed.");
            EndKitchen(KitchenEndReason.FireExtinguished);
        }

        /// <summary>
        /// Called when the player responds to the Derniere Chance popup.
        /// </summary>
        private System.Collections.IEnumerator DerniereChanceTimeoutCoroutine()
        {
            yield return new WaitForSecondsRealtime(DERNIERE_CHANCE_TIMEOUT);
            Debug.LogWarning($"[KitchenGameManager] Derniere Chance popup timed out after {DERNIERE_CHANCE_TIMEOUT}s. Auto-declining.");
            OnDerniereChanceResult(false);
        }

        private void OnDerniereChanceResult(bool useRescue)
        {
            // Cancel timeout if it's still running
            if (_derniereChanceTimeout != null)
            {
                StopCoroutine(_derniereChanceTimeout);
                _derniereChanceTimeout = null;
            }

            if (_derniereChancePopup != null)
                _derniereChancePopup.SetActive(false);

            if (useRescue)
            {
                bool rescued = DerniereChanceManager.UseRescue(_fireGauge);
                if (rescued)
                {
                    Debug.Log("[KitchenGameManager] Derniere Chance rescue successful! Resuming kitchen.");
                    _fireGauge.ResumeFire(DerniereChanceLock);
                    _gridController.UnlockInput(DerniereChanceLock);
                    return;
                }
            }

            // Player declined or rescue failed - proceed with defeat
            Debug.Log("[KitchenGameManager] Derniere Chance declined. Kitchen failed.");
            _fireGauge.ResumeFire(DerniereChanceLock);
            _gridController.UnlockInput(DerniereChanceLock);
            EndKitchen(KitchenEndReason.FireExtinguished);
        }

        /// <summary>
        /// Called when the player responds to the ingredient purchase popup.
        /// Result maps to IngredientPopupResult: 0=Decline, 1=Buy, 2=WatchAd.
        /// </summary>
        private System.Collections.IEnumerator IngredientPopupTimeoutCoroutine()
        {
            yield return new WaitForSecondsRealtime(INGREDIENT_POPUP_TIMEOUT);
            Debug.LogWarning($"[KitchenGameManager] Ingredient popup timed out after {INGREDIENT_POPUP_TIMEOUT}s. Auto-declining.");
            OnIngredientPurchaseCallback(0); // 0 = Decline
        }

        private void OnIngredientPurchaseCallback(int resultCode)
        {
            // Cancel timeout if it's still running
            if (_ingredientPopupTimeout != null)
            {
                StopCoroutine(_ingredientPopupTimeout);
                _ingredientPopupTimeout = null;
            }

            if (_ingredientPurchasePopup != null)
                _ingredientPurchasePopup.SetActive(false);

            // Result codes: 0=Decline, 1=Buy, 2=WatchAd (matches IngredientPopupResult enum in UI assembly)
            switch (resultCode)
            {
                case 1: // Buy
                    if (_pendingPurchaseMissingTypes != null
                        && CaurisManager.Spend(_pendingPurchaseCost, "KitchenIngredientPurchase"))
                    {
                        _ingredientPurchaseCount++;

                        Debug.Log($"[KitchenGameManager] Player purchased ingredients for {_pendingPurchaseCost} cauris. " +
                            $"Purchase {_ingredientPurchaseCount}/{GameConstants.KITCHEN_MAX_INGREDIENT_PURCHASES}");

                        InjectPurchasedIngredients(_pendingPurchaseMissingTypes);
                        _gridController.RefreshAllTileSprites();
                    }
                    ResumeAfterPopup();
                    break;

                case 2: // WatchAd
                    _adWatchCount++;
                    Debug.Log($"[KitchenGameManager] Player chose to watch ad for ingredients. " +
                        $"Ad watch {_adWatchCount}/{GameConstants.KITCHEN_MAX_AD_WATCHES}");

                    // Subscribe to the ad reward event before showing ad
                    GameEvents.Subscribe<GameEvents.AdRewardIngredientsEvent>(OnAdRewardIngredients);

                    // Safety net: if the reward event never arrives (ad SDK
                    // failure, app backgrounded), resume without ingredients
                    // instead of leaving the kitchen locked + fire paused forever.
                    _ingredientPopupTimeout = StartCoroutine(AdRewardTimeoutCoroutine());

#if UNITY_ADS
                    AdManager.ShowRewardedAd(AdRewardType.Ingredients);
#else
                    // Editor fallback: simulate ad completion
                    Debug.Log("[KitchenGameManager] UNITY_ADS not defined. Simulating ad reward.");
                    OnAdRewardIngredients(new GameEvents.AdRewardIngredientsEvent());
#endif
                    // Flow continues in OnAdRewardIngredients (fire stays paused, input stays locked)
                    break;

                default: // Decline
                    Debug.Log("[KitchenGameManager] Player declined ingredient purchase. Continuing without.");
                    ResumeAfterPopup();
                    break;
            }
        }

        /// <summary>
        /// Called when the rewarded ad for ingredients completes.
        /// Injects free ingredients onto the grid and resumes play.
        /// </summary>
        /// <summary>
        /// Fallback for the WatchAd branch: resumes play if the ad reward event
        /// never arrives. Without it the kitchen hung forever with the grid
        /// locked and the fire paused.
        /// </summary>
        private System.Collections.IEnumerator AdRewardTimeoutCoroutine()
        {
            yield return new WaitForSecondsRealtime(INGREDIENT_POPUP_TIMEOUT * 2f);
            Debug.LogWarning("[KitchenGameManager] Ad reward never arrived. Resuming without ingredients.");
            GameEvents.Unsubscribe<GameEvents.AdRewardIngredientsEvent>(OnAdRewardIngredients);
            _ingredientPopupTimeout = null;
            ResumeAfterPopup();
        }

        private void OnAdRewardIngredients(GameEvents.AdRewardIngredientsEvent e)
        {
            GameEvents.Unsubscribe<GameEvents.AdRewardIngredientsEvent>(OnAdRewardIngredients);

            // Cancel the ad-reward fallback timeout
            if (_ingredientPopupTimeout != null)
            {
                StopCoroutine(_ingredientPopupTimeout);
                _ingredientPopupTimeout = null;
            }

            if (_pendingPurchaseMissingTypes != null)
            {
                Debug.Log($"[KitchenGameManager] Ad reward: injecting {GameConstants.KITCHEN_AD_INGREDIENT_COUNT} " +
                    $"of each missing ingredient type.");

                InjectPurchasedIngredients(_pendingPurchaseMissingTypes, GameConstants.KITCHEN_AD_INGREDIENT_COUNT);
                _gridController.RefreshAllTileSprites();
            }

            ResumeAfterPopup();
        }

        /// <summary>
        /// Clears pending purchase state and resumes fire + input after popup interaction.
        /// </summary>
        private void ResumeAfterPopup()
        {
            _pendingPurchaseMissingTypes = null;
            _pendingPurchaseCost = 0;

            _fireGauge.ResumeFire(PopupLock);
            _gridController.UnlockInput(PopupLock);
        }

        /// <summary>
        /// Injects ingredients onto the grid by replacing filler tiles.
        /// Places countPerType tiles of each missing type.
        /// Tries to place them in positions that create potential recipe matches.
        /// </summary>
        /// <param name="missingTypes">Ingredient types to inject.</param>
        /// <param name="overrideCount">If > 0, overrides the default KITCHEN_INGREDIENT_PURCHASE_COUNT.</param>
        private void InjectPurchasedIngredients(List<TileType> missingTypes, int overrideCount = 0)
        {
            var grid = _gridController.GridData;
            int countPerType = overrideCount > 0 ? overrideCount : GameConstants.KITCHEN_INGREDIENT_PURCHASE_COUNT;

            // Collect all filler positions
            var fillerPositions = new List<Vector2Int>();
            for (int col = 0; col < grid.Cols; col++)
            {
                for (int row = 0; row < grid.Rows; row++)
                {
                    var tile = grid.GetTile(col, row) as Tile;
                    if (tile != null && TileTypeHelper.IsFiller(tile.Type))
                        fillerPositions.Add(new Vector2Int(col, row));
                }
            }

            // Shuffle filler positions for random placement
            for (int i = fillerPositions.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                var temp = fillerPositions[i];
                fillerPositions[i] = fillerPositions[j];
                fillerPositions[j] = temp;
            }

            var gridView = GetGridView();
            int posIndex = 0;
            foreach (var type in missingTypes)
            {
                for (int i = 0; i < countPerType && posIndex < fillerPositions.Count; i++)
                {
                    var pos = fillerPositions[posIndex++];
                    var newTile = new Tile(type, pos);
                    grid.SetTile(pos.x, pos.y, newTile);

                    // Update the visual tile view to match the new data
                    if (gridView != null)
                    {
                        var view = gridView.GetTileViewAt(pos);
                        if (view != null)
                        {
                            var color = TileTypeHelper.GetColorForType(type);
                            view.Initialize(newTile, color, gridView.CellSize);
                            gridView.AssignSprite(view, type);
                        }
                    }

                    Debug.Log($"[KitchenGameManager] Injected {TileTypeHelper.ToDisplayName(type)} at ({pos.x},{pos.y})");
                }
            }
        }

        #endregion

        #region Power-Up Activation

        // Rate-limiting to prevent double-tap activation
        private float _lastPowerUpActivationTime = -1f;
        private const float POWERUP_ACTIVATION_COOLDOWN = 0.5f;

        // Index of the power-up slot currently being activated (for targeting callback)
        private int _activeSlotIndex = -1;

        /// <summary>
        /// Called when the player taps a power-up slot.
        /// For targeting power-ups (Pilon, MainDeMamie), enters targeting mode.
        /// For non-targeting (Melangeur, OeilDeMamie), activates immediately.
        /// </summary>
        private void OnPowerUpSlotTapped(int slotIndex)
        {
            if (!_isKitchenActive || _isProcessingCascade) return;
            if (slotIndex < 0 || slotIndex >= _equippedPowerUps.Length) return;

            var powerUp = _equippedPowerUps[slotIndex];
            if (powerUp == null || powerUp.RemainingUses <= 0) return;

            // Rate-limit activation to prevent double-tap
            if (Time.time - _lastPowerUpActivationTime < POWERUP_ACTIVATION_COOLDOWN) return;
            _lastPowerUpActivationTime = Time.time;

            _activeSlotIndex = slotIndex;

            if (powerUp.RequiresTargeting)
            {
                // Enter targeting mode - player will tap tiles on the grid
                _gridController.EnterTargetingMode(
                    powerUp.TargetCount,
                    OnTargetingComplete);

                Debug.Log($"[KitchenGameManager] Entering targeting mode for {powerUp.DisplayName} ({powerUp.TargetCount} target(s))");
            }
            else
            {
                // Non-targeting active power-up: activate immediately
                var context = BuildPowerUpContext();
                if (!context.Validate()) return;

                bool activated = powerUp.Activate(context);

                if (activated)
                {
                    Debug.Log($"[KitchenGameManager] Activated power-up: {powerUp.DisplayName}");
                    UpdateActivationUI(slotIndex);

                    if (powerUp.PowerUpType == PowerUpType.OeilDeMamie && _gridController != null)
                    {
                        // Pure hint power-up: highlight only, no grid mutation.
                        var bestMove = OeilDeMamieEffect.GetLastHighlightPositions();
                        if (bestMove != null)
                        {
                            _gridController.HighlightTiles(bestMove, GameConstants.OEIL_DE_MAMIE_HIGHLIGHT_DURATION);
                        }
                    }
                    else if (_gridController != null)
                    {
                        // EVERY other power-up may have mutated GridData (cleared
                        // Charbons, transformed fillers, spawned a special…).
                        // Refresh views, release views orphaned over emptied
                        // cells, apply gravity, then cascade resulting matches.
                        // The old code only did this for LoucheDeMamie, leaving
                        // ghost tiles over holes after Charbon Ardent and stale
                        // sprites after Piment Atomique / Maggi Secret.
                        StartCoroutine(PostPowerUpGridSync());
                    }

                    // Publish event so HUD can refresh (BUG-02 fix: single source of truth)
                    GameEvents.Publish(new GameEvents.PowerUpActivatedEvent
                    {
                        PowerUpType = powerUp.PowerUpType.ToString(),
                        Position = Vector2Int.zero,
                        AffectedPositions = null,
                        IsMegaCombo = false
                    });
                }
                else
                {
                    // Publish failure event for toast notification (UX-01)
                    GameEvents.Publish(new GameEvents.PowerUpActivationFailedEvent
                    {
                        PowerUpType = powerUp.PowerUpType.ToString(),
                        Reason = "Aucun coup disponible !"
                    });
                }
            }
        }

        /// <summary>
        /// Called when the player finishes selecting targets in targeting mode.
        /// Applies the targeting power-up effect and triggers cascades.
        /// </summary>
        private void OnTargetingComplete(Vector2Int[] targets)
        {
            if (_activeSlotIndex < 0 || _activeSlotIndex >= _equippedPowerUps.Length) return;
            int slotIndex = _activeSlotIndex;
            _activeSlotIndex = -1;
            var powerUp = _equippedPowerUps[slotIndex];
            if (powerUp == null) return;

            var context = BuildPowerUpContext();
            bool activated = powerUp.ActivateWithTargets(context, targets);

            if (activated)
            {
                Debug.Log($"[KitchenGameManager] Targeting power-up {powerUp.DisplayName} applied on {targets.Length} target(s).");
                UpdateActivationUI(slotIndex);

                // Sync visual state based on power-up type, then cascade
                if (powerUp.PowerUpType == PowerUpType.PilonDestructeur)
                {
                    StartCoroutine(PilonPostActivation(targets[0]));
                }
                else
                {
                    StartCoroutine(PostPowerUpGridSync());
                }
            }
            else
            {
                // Tell the player why nothing happened (the non-targeting branch
                // already did this; targeting failures were silent).
                GameEvents.Publish(new GameEvents.PowerUpActivationFailedEvent
                {
                    PowerUpType = powerUp.PowerUpType.ToString(),
                    Reason = "Activation impossible !"
                });
            }
        }

        private IEnumerator PilonPostActivation(Vector2Int center)
        {
            // Destroy all tile views in the 3x3 zone (PilonDestructeurEffect already cleared GridData)
            int radius = GameConstants.PILON_DESTRUCTEUR_RADIUS;
            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    var pos = new Vector2Int(center.x + dx, center.y + dy);
                    var coroutine = _gridController.DestroyTileView(pos);
                    if (coroutine != null)
                        yield return coroutine;
                }
            }
            // Fill the 3x3 hole before cascading: ProcessKitchenCascades only
            // applies gravity on iterations that found a match, so a Pilon that
            // produced no match left permanent holes in the board.
            yield return ApplyKitchenGravity();
            yield return StartCoroutine(ProcessKitchenCascades());
        }

        /// <summary>
        /// Generic post-power-up synchronization: refresh every tile view to the
        /// current GridData (handles type changes and specials), release views
        /// left orphaned over cells the effect emptied, fill holes via gravity,
        /// then process any resulting matches.
        /// </summary>
        private IEnumerator PostPowerUpGridSync()
        {
            if (_gridController == null) yield break;

            MatchDetector.MarkAllDirty();
            _gridController.RefreshAllTileSprites();

            yield return ReleaseOrphanViewsForEmptyCells();
            yield return ApplyKitchenGravity();
            yield return StartCoroutine(ProcessKitchenCascades());
        }

        /// <summary>
        /// Releases (with a burst animation) any TileView still mapped to a cell
        /// whose GridData is empty — the state Charbon Ardent left behind by
        /// clearing data without touching views.
        /// </summary>
        private IEnumerator ReleaseOrphanViewsForEmptyCells()
        {
            var grid = _gridController.GridData;
            var gridView = GetGridView();
            var poolManager = GetTilePoolManager();
            if (grid == null || gridView == null || poolManager == null) yield break;

            var viewsToRelease = new List<TileView>();
            for (int c = 0; c < grid.Cols; c++)
            {
                for (int r = 0; r < grid.Rows; r++)
                {
                    var cell = grid.GetCell(c, r);
                    if (cell == null || !cell.IsEmpty) continue;

                    var pos = new Vector2Int(c, r);
                    var view = gridView.GetTileViewAt(pos);
                    if (view == null) continue;

                    view.AnimateMatchBurst(GameConstants.MATCH_BURST_DURATION);
                    gridView.RemoveTileViewAt(pos);
                    viewsToRelease.Add(view);
                }
            }

            if (viewsToRelease.Count == 0) yield break;

            yield return new WaitForSeconds(GameConstants.MATCH_BURST_DURATION);
            foreach (var view in viewsToRelease)
                poolManager.ReleaseTile(view);
        }

        private IEnumerator MainDeMamiePostActivation(Vector2Int posA, Vector2Int posB)
        {
            yield return StartCoroutine(_gridController.SwapTileViews(posA, posB));
            yield return StartCoroutine(ProcessKitchenCascades());
        }

        /// <summary>
        /// Updates the power-up slot badge after activation.
        /// </summary>
        private void UpdateActivationUI(int slotIndex)
        {
            if (_activeBonusUIObject == null) return;

            // Clear depleted powerup so slot reverts to empty
            if (slotIndex >= 0 && slotIndex < _equippedPowerUps.Length
                && _equippedPowerUps[slotIndex] != null
                && _equippedPowerUps[slotIndex].RemainingUses <= 0)
            {
                _equippedPowerUps[slotIndex] = null;
            }

            // Full reconfigure so depleted slots become purchasable empty
            var slotsConfig = BuildSlotsConfig();
            _activeBonusUIObject.SendMessage("ConfigureSlots", slotsConfig,
                SendMessageOptions.DontRequireReceiver);
        }

        private static string GetPowerUpDescription(Data.PowerUpType type)
        {
            return Data.PowerUpTypeHelper.GetDescription(type);
        }

        /// <summary>
        /// Builds the 4-slot configuration for the PowerUpSlotsHUD.
        /// Each slot maps to the corresponding entry in _equippedPowerUps.
        /// </summary>
        private PowerUpSlotsConfig BuildSlotsConfig()
        {
            var config = new PowerUpSlotsConfig { Slots = new SlotData[Utils.GameConstants.POWERUP_SLOT_COUNT] };

            for (int i = 0; i < _equippedPowerUps.Length; i++)
            {
                if (_equippedPowerUps[i] != null)
                {
                    var pu = _equippedPowerUps[i];
                    // Capture loop variable for closure
                    int slotIndex = i;
                    config.Slots[i] = new SlotData
                    {
                        Name = pu.DisplayName,
                        Icon = Data.PowerUpTypeHelper.GetIcon(pu.PowerUpType),
                        MaxUses = pu.RemainingUses,
                        IsActive = pu.RemainingUses > 0,
                        OnTap = () => OnPowerUpSlotTapped(slotIndex),
                        EffectDescription = GetPowerUpDescription(pu.PowerUpType),
                        BackgroundColor = Data.PowerUpTypeHelper.GetSlotBackgroundColor(pu.PowerUpType)
                    };
                }
            }

            // Fill remaining empty slots with purchasable placeholders
            for (int i = 0; i < config.Slots.Length; i++)
            {
                if (config.Slots[i] != null) continue;
                config.Slots[i] = new SlotData { OnEmptySlotTap = OnEmptySlotTapped };
            }

            return config;
        }

        #endregion

        #region Mid-Game Power-Up Purchase

        private void OnEmptySlotTapped(int slotIndex)
        {
            if (!_isKitchenActive || _isProcessingCascade) return;

            Debug.Log($"[KitchenGameManager] Empty slot {slotIndex} tapped. Opening mid-game popup...");

            if (_midGamePopupObject == null)
                _midGamePopupObject = FindMidGamePopupInParent("KitchenHud");

            if (_midGamePopupObject == null)
            {
                var canvas = _activeBonusUIObject != null
                    ? _activeBonusUIObject.GetComponentInParent<Canvas>()
                    : FindAnyObjectByType<Canvas>();
                if (canvas != null)
                    _midGamePopupObject = MidGamePopupFactory.CreateRuntimePopup(canvas.transform);
            }

            if (_midGamePopupObject == null)
            {
                Debug.LogWarning("[KitchenGameManager] Cannot create MidGamePowerUpPopup — no Canvas found.");
                return;
            }

            // Lock input + pause fire ONLY after popup is confirmed available
            if (_gridController != null) _gridController.LockInput(MidGamePopupLock);
            _fireGauge?.PauseFire(MidGamePopupLock);

            // Activate first — SendMessage doesn't work on inactive GameObjects
            _midGamePopupObject.SetActive(true);

            var args = new MidGamePopupArgs("Kitchen", slotIndex, OnMidGamePurchaseComplete, OnMidGamePopupClosed);
            _midGamePopupObject.SendMessage("Show", args, SendMessageOptions.DontRequireReceiver);

            Debug.Log($"[KitchenGameManager] Mid-game popup opened for slot {slotIndex}");
        }

        private void OnMidGamePurchaseComplete(Data.PowerUpType type, int slotIndex)
        {
            var newPowerUp = PowerUpFactory.Create(type);
            if (newPowerUp == null)
            {
                // The popup already spent the cauris — refund instead of
                // silently eating the purchase.
                int cost = Data.PowerUpTypeHelper.GetMidGameCost(type);
                CaurisManager.Earn(cost, $"Refund_MidGamePurchase_{type}");
                Debug.LogError($"[KitchenGameManager] PowerUpFactory returned null for {type}. Refunded {cost} cauris.");
                return;
            }

            // Place mid-game purchase in the requested slot
            if (slotIndex >= 0 && slotIndex < _equippedPowerUps.Length)
                _equippedPowerUps[slotIndex] = newPowerUp;

            if (_activeBonusUIObject != null)
            {
                var slotsConfig = BuildSlotsConfig();
                _activeBonusUIObject.SendMessage("ConfigureSlots", slotsConfig,
                    SendMessageOptions.DontRequireReceiver);
            }

            // Trigger "PowerUpAchat" Mamie dialogue
            GameEvents.Publish(new GameEvents.PowerUpActivatedEvent
            {
                PowerUpType = "MidGamePurchase_" + type,
                Position = Vector2Int.zero,
                AffectedPositions = null,
                IsMegaCombo = false
            });

            Debug.Log($"[KitchenGameManager] Mid-game equipped: {newPowerUp.DisplayName} (slot {slotIndex})");
        }

        private void OnMidGamePopupClosed()
        {
            if (_gridController != null) _gridController.UnlockInput(MidGamePopupLock);
            _fireGauge?.ResumeFire(MidGamePopupLock);
        }

        private GameObject FindMidGamePopupInParent(string canvasNamePrefix)
        {
            var allTransforms = FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var rt in allTransforms)
            {
                if (rt.name != "MidGamePowerUpPopup") continue;
                Transform parent = rt.parent;
                while (parent != null)
                {
                    if (parent.name.Contains(canvasNamePrefix))
                        return rt.gameObject;
                    parent = parent.parent;
                }
            }
            return null;
        }

        #endregion

        #region End Conditions

        private void OnDishTargetReached()
        {
            if (!_isKitchenActive || _isEndingKitchen) return;

            Debug.Log("[KitchenGameManager] Dish target reached! Starting celebration.");
            _isEndingKitchen = true;
            _starTracker.MarkObjectiveAchieved();

            // The outcome is decided: stop the timer and freeze input NOW.
            // The gauge kept draining during the ~2.5s celebration, so a win
            // with a cold gauge could flip into a FireExtinguished defeat —
            // victory animation followed by a defeat screen and a lost life.
            _fireGauge?.StopFire();
            _gridController?.LockInput(CelebrationLock);

            StartCoroutine(PlayLastDishCelebration());
        }

        /// <summary>
        /// Cinematic celebration when the last dish is produced. Two-phase pacing:
        ///
        /// Phase 1 (normal speed, ~1s real): The last recipe match's Plongeon
        ///   Royal animation plays at full speed — ingredients fly to the marmite,
        ///   marmite punches at the impact. Just like any other dish.
        ///
        /// Phase 2 (slow-mo 0.5×, ~1.5s real ≈ 0.75s perceived): The
        ///   <see cref="GameEvents.DishTargetCelebrationEvent"/> fires now,
        ///   triggering <c>DishRevealTransition</c> which makes the finished dish
        ///   sprite emerge from the marmite + a "VICTOIRE !" text. Slow-mo makes
        ///   this moment cinematic.
        ///
        /// Both phases use unscaled time so the durations are real-second budgets.
        /// </summary>
        private IEnumerator PlayLastDishCelebration()
        {
            // ── Phase 1: Normal speed — let the Plongeon Royal finish naturally ──
            float t1 = 0f;
            while (t1 < GameConstants.LAST_DISH_NORMAL_PHASE_DURATION)
            {
                t1 += Time.unscaledDeltaTime;
                yield return null;
            }

            // ── Phase 2: Slow-mo + dish reveal ──
            // Never touch timeScale while paused: the pause menu owns it, and
            // overwriting it un-froze the game behind the pause overlay.
            if (!_isGamePaused)
                Time.timeScale = GameConstants.LAST_DISH_SLOW_MOTION_SCALE;

            // Publish celebration event NOW — DishRevealTransition reacts to this
            // by emerging the finished dish from the marmite. The Plongeon Royal
            // has just impacted (or is finishing its impact), so the dish appears
            // right after the ingredients land — clean narrative order.
            GameEvents.Publish(new GameEvents.DishTargetCelebrationEvent
            {
                DishName = _dishName,
                FinalScore = _scoringManager?.TotalScore ?? 0
            });

            float t2 = 0f;
            while (t2 < GameConstants.LAST_DISH_SLOW_MOTION_DURATION)
            {
                t2 += Time.unscaledDeltaTime;
                yield return null;
            }

            // Restore normal time before ending — unless the player paused
            // mid-celebration; GameManager restores timeScale on resume.
            if (!_isGamePaused)
                Time.timeScale = 1f;

            // End the kitchen → publishes StageEndedEvent → victory screen flow
            EndKitchen(KitchenEndReason.DishTargetReached);
        }

        /// <summary>
        /// Ends the kitchen phase with the given reason.
        /// Sprint 10: Uses StageStarTracker for star calculation instead of score thresholds.
        /// </summary>
        private void EndKitchen(KitchenEndReason reason)
        {
            if (!_isKitchenActive) return;

            // A stage can end while paused (Dernière Chance timeout runs on
            // realtime). Close the pause first so the results flow starts from
            // a live game state instead of stacking under the pause menu.
            if (GameManager.HasInstance && GameManager.Instance.IsPaused)
                GameManager.Instance.ResumeGame();

            _isKitchenActive = false;

            // Release this manager's transient locks, then hold the grid: the
            // stage is over, so the board must NOT stay swipeable behind the
            // results screen. The next InitializeKitchen clears all owners via
            // RefreshGrid → ForceUnlockAllInput.
            _gridController.UnlockInput(CelebrationLock);
            _gridController.LockInput(EndedLock);

            _fireGauge.StopFire();
            _fillerEffects.ResetAllEffects();

            // Exit targeting mode if active
            if (_gridController.IsTargetingMode)
                _gridController.ExitTargetingMode();

            // Hide power-up slots HUD
            if (_activeBonusUIObject != null)
            {
                _activeBonusUIObject.SendMessage("HideAll", null, SendMessageOptions.DontRequireReceiver);
            }

            // Clean up power-ups
            for (int i = 0; i < _equippedPowerUps.Length; i++)
            {
                _equippedPowerUps[i]?.Deactivate();
                _equippedPowerUps[i]?.OnStageEnd();
            }

            bool isSuccess = reason == KitchenEndReason.DishTargetReached;

            // Finalize star tracker
            _starTracker.StageScore = _scoringManager.TotalScore;
            if (isSuccess) _starTracker.MarkObjectiveAchieved();
            int stars = _starTracker.FinalizeAndPublish();

            Debug.Log($"[KitchenGameManager] Kitchen ended: {reason}. " +
                      $"Score: {_scoringManager.TotalScore}. Stars: {stars}. " +
                      $"Dishes: {_dishTracker.CurrentCount}/{_dishTracker.TargetCount}");

            // Publish stage ended event
            GameEvents.Publish(new GameEvents.StageEndedEvent
            {
                StageType = _isMamieChallenge ? "MamieChallenge" : "Kitchen",
                IsSuccess = isSuccess,
                StarsEarned = stars,
                Score = _scoringManager.TotalScore
            });

            // Publish level failed event if not successful
            if (!isSuccess)
            {
                GameEvents.Publish(new GameEvents.LevelFailedEvent
                {
                    LevelNumber = 0,
                    StageName = _isMamieChallenge ? "MamieChallenge" : "Kitchen",
                    FailReason = reason.ToString()
                });
            }

            OnKitchenEnded?.Invoke(reason, _scoringManager.TotalScore, stars);
        }

        /// <summary>
        /// Manually triggers kitchen end (for testing/debugging).
        /// </summary>
        public void ForceEndKitchen()
        {
            EndKitchen(KitchenEndReason.Manual);
        }

        /// <summary>
        /// Configures kitchen parameters from an external LevelFlowManager before initialization.
        /// Call this before InitializeKitchen().
        /// </summary>
        public void ConfigureFromLevel(string dishName, int targetDishes, float fireStart, float fireDecayMult, TileType[] recipe, TileType[] activeFillers = null, float ingredientRarity = 0f, string[] tutorialKitchenLayout = null, Sprite dishSprite = null)
        {
            // Disable auto-initialize so Start() doesn't run InitializeKitchen()
            // before LevelFlowManager has finished configuring everything.
            _autoInitialize = false;

            _dishName = dishName;
            _dishSprite = dishSprite;
            _dishTargetCount = targetDishes;
            _fireStartValue = fireStart;
            _fireDecayMultiplier = fireDecayMult;
            _recipeIngredients = recipe;
            _activeFillers = activeFillers;
            _configuredIngredientRarity = ingredientRarity;
            _tutorialKitchenLayout = (tutorialKitchenLayout != null && tutorialKitchenLayout.Length > 0) ? tutorialKitchenLayout : null;

            // Re-filter basket data with the CORRECT recipe now that we have it.
            // SetBasketData() may have been called before ConfigureFromLevel with
            // the default recipe, so the filtering needs to be redone here.
            if (_rawMarketBasketData != null)
            {
                _runtimeBasketData = BasketToKitchenConverter.ConvertBasketRecipeOnly(
                    _rawMarketBasketData, _recipeIngredients);

                Debug.Log($"[KitchenGameManager] Re-filtered basket for recipe [{string.Join(", ", _recipeIngredients)}]: " +
                    $"{_runtimeBasketData.Count} ingredient type(s)");
                foreach (var kvp in _runtimeBasketData)
                    Debug.Log($"  {kvp.Key}: {kvp.Value}");
            }

            // Update GridPopulator with the new recipe (Awake() only runs once,
            // so the delegate must be refreshed on each level transition).
            if (_gridController != null)
            {
                TileType[] capturedRecipe = _recipeIngredients;
                string[] capturedLayout = _tutorialKitchenLayout;
                _gridController.GridPopulator = (gridData) =>
                {
                    var basket = _runtimeBasketData ?? BuildBasketContents();
                    BasketToKitchenConverter.ValidateBasketForRecipe(basket, capturedRecipe, out _);
                    if (capturedLayout != null && KitchenGridGenerator.TryGenerateFromLayout(gridData, capturedLayout))
                        return;
                    KitchenGridGenerator.GenerateKitchenGrid(gridData, basket, capturedRecipe);
                };
            }
        }

        /// <summary>
        /// Overrides the kitchen grid dimensions. Must be called before InitializeKitchen().
        /// </summary>
        public void SetGridSize(int cols, int rows)
        {
            if (_gridController != null)
            {
                _gridController.SetGridSize(cols, rows);
            }
        }

        /// <summary>
        /// Resets the kitchen and restarts from scratch (used for retry).
        /// </summary>
        public void ResetAndRestart()
        {
            _isKitchenActive = false;
            CleanupSubscriptions();
            if (_gridController != null)
            {
                TileType[] recipe = _recipeIngredients;
                _gridController.GridPopulator = (gridData) =>
                {
                    var basket = _runtimeBasketData ?? BuildBasketContents();

                    // Validate basket - log missing ingredients (no injection)
                    BasketToKitchenConverter.ValidateBasketForRecipe(basket, recipe, out _);

                    if (_tutorialKitchenLayout != null && KitchenGridGenerator.TryGenerateFromLayout(gridData, _tutorialKitchenLayout))
                        return;
                    KitchenGridGenerator.GenerateKitchenGrid(gridData, basket, recipe);
                };
            }
            InitializeKitchen();
        }

        #endregion

        #region Helper Methods

        private GridView GetGridView()
        {
            return _gridController.GridView;
        }

        private TilePoolManager GetTilePoolManager()
        {
            return _gridController.PoolManager;
        }

        /// <summary>
        /// Searches the scene for a GameObject named "PowerUpSlotsHUD"
        /// whose parent hierarchy contains a Canvas named with the given prefix.
        /// Used to auto-wire _activeBonusUIObject without UI assembly dependency.
        /// </summary>
        private GameObject FindPowerUpSlotsHUDInParent(string canvasNamePrefix)
        {
            var allTransforms = FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var rt in allTransforms)
            {
                if (rt.name != "PowerUpSlotsHUD" && rt.name != "PowerUpSlotsBar") continue;

                // Walk up the hierarchy to check if it belongs to the correct HUD canvas
                Transform parent = rt.parent;
                while (parent != null)
                {
                    if (parent.name.Contains(canvasNamePrefix))
                    {
                        Debug.Log($"[KitchenGameManager] Auto-found PowerUpSlotsHUD under {parent.name}.");
                        return rt.gameObject;
                    }
                    parent = parent.parent;
                }
            }
            return null;
        }

        private PowerUpContext BuildPowerUpContext()
        {
            return new PowerUpContext
            {
                GridController = _gridController,
                GridData = _gridController != null ? _gridController.GridData : null,
                GridView = _gridController != null ? _gridController.GridView : null,
                FireGauge = _fireGauge,
                RecipeIngredients = _recipeIngredients,
                DishTracker = _dishTracker,
                // Effects branch on this to pick kitchen vs market rules
                // (LoucheDeMamie validated its shuffle with MARKET matching when
                // this was left null).
                CurrentStageType = "Kitchen"
            };
        }

        /// <summary>
        /// Injects basket data from the Market phase at runtime.
        /// Stores the raw data; recipe filtering is deferred to grid population time
        /// (after ConfigureFromLevel sets the correct _recipeIngredients).
        /// </summary>
        public void SetBasketData(Dictionary<string, int> marketBasketData)
        {
            _rawMarketBasketData = marketBasketData;
            // Convert immediately with current recipe (may be default).
            // Will be re-filtered in ConfigureFromLevel when the real recipe is set.
            _runtimeBasketData = BasketToKitchenConverter.ConvertBasketRecipeOnly(
                marketBasketData, _recipeIngredients);
        }

        private Dictionary<TileType, int> BuildBasketContents()
        {
            return BasketToKitchenConverter.FromParallelArrays(_testBasketIngredients, _testBasketCounts);
        }

        /// <summary>
        /// Checks if a GameObject (or its children) has a MonoBehaviour with the given type name.
        /// Used to avoid cross-assembly type references (Gameplay cannot reference UI assembly).
        /// </summary>
        private static bool HasComponentInChildren(GameObject go, string typeName)
        {
            if (go == null) return false;
            var components = go.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < components.Length; i++)
            {
                if (components[i] != null && components[i].GetType().Name == typeName)
                    return true;
            }
            return false;
        }

        private void CleanupSubscriptions()
        {
            if (_fireGauge != null)
            {
                _fireGauge.OnFireExtinguished -= OnFireExtinguished;
            }

            if (_dishTracker != null)
            {
                _dishTracker.OnTargetReached -= OnDishTargetReached;
            }

            if (_gridController != null)
            {
                _gridController.OnValidSwapComplete -= OnSwapComplete;
                _gridController.OnGridDataRebuilt -= RebindGridSystems;
                _gridController.SwapValidator = null;
                _gridController.GridPopulator = null;
            }

            _rawMarketBasketData = null;

            // Safety: unsubscribe from ad reward event in case kitchen ended while waiting for ad
            GameEvents.Unsubscribe<GameEvents.AdRewardIngredientsEvent>(OnAdRewardIngredients);
        }

        #endregion
    }
}
