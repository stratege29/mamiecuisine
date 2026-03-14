using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;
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

        [Header("UI (optional)")]
        [SerializeField] private GameObject _recipeTrackerUIObject;
        [SerializeField] private GameObject _activeBonusUIObject;
        [SerializeField] private GameObject _fireGaugeUIObject;

        [Header("Derniere Chance")]
        [SerializeField] [Tooltip("Popup shown when fire extinguishes and player has Derniere Chance")]
        private GameObject _derniereChancePopup;

        #endregion

        #region Private State

        // Core systems
        private CascadeController _cascadeController;
        private GravitySystem _gravitySystem;
        private FireGaugeManager _fireGauge;
        private FillerEffectManager _fillerEffects;
        private DishProductionTracker _dishTracker;

        // Sprint 10 systems
        private ScoringManager _scoringManager;
        private StageStarTracker _starTracker;
        private DeadlockResolver _deadlockResolver;

        // Basket data (injected at runtime from Market, or built from test arrays)
        private Dictionary<TileType, int> _runtimeBasketData;

        // Power-up and legendary effect (set by LevelFlowManager before init)
        private IPowerUp _equippedPowerUp;
        private ILegendaryEffect _equippedLegendary;

        // Fire decay multiplier (configured externally by LevelFlowManager)
        private float _fireDecayMultiplier = 1f;

        // Whether this is a Mamie challenge stage (for scoring multiplier)
        private bool _isMamieChallenge;

        // State
        private bool _isKitchenActive;
        private bool _isProcessingCascade;
        private float _currentIngredientRarity;
        private int _cascadeDepth;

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
        /// Sets the equipped power-up before initialization.
        /// Called by LevelFlowManager after PowerUpSelection phase.
        /// </summary>
        public void SetEquippedPowerUp(IPowerUp powerUp)
        {
            _equippedPowerUp = powerUp;
        }

        /// <summary>
        /// Sets the equipped legendary effect before initialization.
        /// Called by LevelFlowManager after PowerUpSelection phase.
        /// </summary>
        public void SetEquippedLegendary(ILegendaryEffect legendary)
        {
            _equippedLegendary = legendary;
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

                    // Validate basket - log missing ingredients (no injection, market performance matters)
                    BasketToKitchenConverter.ValidateBasketForRecipe(basket, recipe, out _);

                    KitchenGridGenerator.GenerateKitchenGrid(gridData, basket, recipe);
                };
            }
        }

        private void Start()
        {
            if (_autoInitialize) InitializeKitchen();
        }

        private void Update()
        {
            if (!_isKitchenActive) return;
            if (_fireGauge == null) return;

            float dt = Time.deltaTime;

            // Update fire gauge
            _fireGauge.UpdateFire(dt);

            // Track fire value for star calculation
            _starTracker.RecordFireSample(_fireGauge.CurrentValue, dt);

            // Update filler effects (Piment countdown)
            _fillerEffects.UpdateEffects(dt);

            // Update legendary effect timer (Kankankan, Sel du Village)
            if (_equippedLegendary != null && _equippedLegendary.IsActive)
            {
                _equippedLegendary.Update(dt);
            }

            // Adjust ingredient rarity based on fire zone (rubber-banding)
            // When fire is low, boost ingredient spawn rate to help the player recover
            if (_fireGauge.CurrentValue < GameConstants.FIRE_ZONE_LOW)
            {
                // Danger zone: boost ingredient rarity toward max to help recovery
                float targetRarity = _ingredientRarityStart * 1.5f; // 50% above start value
                _currentIngredientRarity = Mathf.MoveTowards(
                    _currentIngredientRarity, targetRarity, 0.05f * dt);
            }
            else if (_currentIngredientRarity > _ingredientRarityMin)
            {
                // Normal: gradually decrease ingredient rarity over time
                _currentIngredientRarity -= _ingredientRarityDecayRate * dt;
                if (_currentIngredientRarity < _ingredientRarityMin)
                    _currentIngredientRarity = _ingredientRarityMin;
            }
        }

        private void OnDestroy()
        {
            CleanupSubscriptions();
        }

        #endregion

        #region Initialization

        /// <summary>
        /// Initializes all kitchen systems and starts the kitchen phase.
        /// </summary>
        public void InitializeKitchen()
        {
            Debug.Log("[KitchenGameManager] Initializing kitchen...");

            // Reset cascade state from previous level.
            // When the kitchen section is deactivated mid-cascade (e.g. dish target reached
            // during ProcessKitchenCascades), the coroutine is killed before cleanup runs.
            // Without this reset, OnSwapComplete would always return early on the next level.
            _isProcessingCascade = false;

            // Clean up any leftover subscriptions from previous level to prevent
            // duplicate handler accumulation (OnValidSwapComplete += is additive).
            if (_gridController != null)
            {
                _gridController.OnValidSwapComplete -= OnSwapComplete;
            }

            // Regenerate grid with current GridPopulator (set by ConfigureFromLevel).
            // Required because GridController.Start() only runs once in Unity's lifecycle,
            // so on level transitions the grid must be explicitly refreshed.
            if (_gridController != null)
            {
                _gridController.RefreshGrid();
            }

            _currentIngredientRarity = _ingredientRarityStart;
            _cascadeDepth = 0;

            // Create Sprint 10 systems
            _scoringManager = new ScoringManager(_isMamieChallenge);
            _starTracker = new StageStarTracker(_isMamieChallenge ? "Beverage" : "Kitchen");
            _deadlockResolver = new DeadlockResolver();

            // Create fire gauge
            _fireGauge = new FireGaugeManager();
            _fireGauge.Initialize(_fireStartValue);
            _fireGauge.DecayMultiplier = _fireDecayMultiplier;
            _fireGauge.OnFireExtinguished += OnFireExtinguished;

            // Apply passive power-up (e.g. AllumeFeu sets fire to 66)
            if (_equippedPowerUp != null && _equippedPowerUp.IsPassive)
            {
                var context = BuildPowerUpContext();
                _equippedPowerUp.Apply(context);
                Debug.Log($"[KitchenGameManager] Applied passive power-up: {_equippedPowerUp.DisplayName}");
            }

            // Activate legendary effect (e.g. Adjovan places wildcard, Kankankan locks fire)
            if (_equippedLegendary != null)
            {
                var context = BuildPowerUpContext();
                _equippedLegendary.Activate(context);
                Debug.Log($"[KitchenGameManager] Activated legendary: {_equippedLegendary.DisplayName}");

                GameEvents.Publish(new GameEvents.LegendaryActivatedEvent
                {
                    LegendaryType = _equippedLegendary.LegendaryType.ToString(),
                    Duration = _equippedLegendary.Duration
                });
            }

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

                // Create and cache gravity system with kitchen-style spawning
                _gravitySystem = new GravitySystem(
                    _gridController.GridData,
                    GetGridView(),
                    GetTilePoolManager()
                );
                _gravitySystem.SpawnTileFunc = (col, row) =>
                    KitchenGridGenerator.CreateKitchenSpawnTile(col, row, recipe, _currentIngredientRarity);

                _cascadeController = new CascadeController(
                    _gridController.GridData,
                    GetGridView(),
                    GetTilePoolManager(),
                    _gravitySystem
                );

                _gridController.OnValidSwapComplete += OnSwapComplete;
            }

            // Initialize recipe tracker UI
            if (_recipeTrackerUIObject != null)
            {
                _recipeTrackerUIObject.SendMessage("InitializeFromManager",
                    new object[] { _recipeIngredients, _dishName, _dishTargetCount },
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
            _isKitchenActive = true;
            _fireGauge.StartFire();

            Debug.Log("[KitchenGameManager] Kitchen started!");

            GameEvents.Publish(new GameEvents.StageStartedEvent
            {
                StageType = _isMamieChallenge ? "Beverage" : "Kitchen",
                LevelNumber = 0
            });
        }

        #endregion

        #region Swap and Cascade Processing

        private void OnSwapComplete(Vector2Int posA, Vector2Int posB)
        {
            if (_isProcessingCascade)
            {
                // BUGFIX: If already processing, unlock input to prevent permanent lock.
                // PerformSwap() locked input but won't unlock if we return early,
                // causing swaps to stop working for the rest of the session.
                _gridController.UnlockInput();
                return;
            }

            _fireGauge.ResetInactivityTimer();

            StartCoroutine(ProcessKitchenCascades());
        }

        /// <summary>
        /// Main cascade coroutine for the kitchen phase.
        /// Sprint 10: Integrates ScoringManager, cascade combo events, deadlock detection.
        /// </summary>
        private IEnumerator ProcessKitchenCascades()
        {
            _isProcessingCascade = true;
            _cascadeDepth = 0;

            _gridController.LockInput();

            int maxLoops = 20;
            int loopCount = 0;

            while (loopCount < maxLoops)
            {
                loopCount++;
                _cascadeDepth++;
                bool foundAnyMatch = false;

                // 1. Find recipe matches
                var recipeMatches = RecipeMatchDetector.FindRecipeMatches(
                    _gridController.GridData, _recipeIngredients);

                // 2. Find filler matches
                var fillerMatches = RecipeMatchDetector.FindFillerMatches(_gridController.GridData);

                if (recipeMatches.Count == 0 && fillerMatches.Count == 0)
                    break;

                foundAnyMatch = true;

                // 3. Process recipe matches (produce dishes, score, fire boost)
                foreach (var recipeMatch in recipeMatches)
                {
                    ProcessRecipeMatch(recipeMatch, _cascadeDepth > 1);
                }

                // 4. Process filler matches (activate effects, score)
                var allPositionsToDestroy = new HashSet<Vector2Int>();

                foreach (var recipeMatch in recipeMatches)
                {
                    for (int i = 0; i < recipeMatch.Positions.Length; i++)
                    {
                        allPositionsToDestroy.Add(recipeMatch.Positions[i]);
                    }
                }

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

                // 5. Destroy all matched tiles
                yield return DestroyPositions(allPositionsToDestroy);

                // 6. Apply gravity and spawn new tiles
                yield return ApplyKitchenGravity();

                // 7. Fire cascade boost if deep enough
                _fireGauge.BoostFromCascade(_cascadeDepth);

                // Small delay between cascade iterations for visual clarity
                yield return new WaitForSeconds(GameConstants.CASCADE_DELAY);

                if (!foundAnyMatch) break;
            }

            // Award cascade combo bonus after all cascades complete
            if (_cascadeDepth >= 3)
            {
                _scoringManager.ScoreCascadeCombo(_cascadeDepth);
                _starTracker.RecordCascade(_cascadeDepth);

                bool isMega = _cascadeDepth >= GameConstants.MEGA_COMBO_THRESHOLD;
                int bonusPoints = isMega ? GameConstants.COMBO_BONUS_5 : GameConstants.COMBO_BONUS_3;

                GameEvents.Publish(new GameEvents.CascadeComboEvent
                {
                    CascadeDepth = _cascadeDepth,
                    BonusPoints = bonusPoints,
                    IsMegaCombo = isMega
                });

                Debug.Log(isMega
                    ? $"[KitchenGameManager] DJAKOUADJO! Cascade x{_cascadeDepth} +{bonusPoints} pts"
                    : $"[KitchenGameManager] Combo x{_cascadeDepth} +{bonusPoints} pts");
            }

            if (loopCount >= maxLoops)
            {
                Debug.LogWarning("[KitchenGameManager] Reached max cascade loops.");
            }

            _isProcessingCascade = false;

            // Deadlock detection (Sprint 10)
            if (_isKitchenActive && !RecipeMatchDetector.HasAnyValidMove(
                    _gridController.GridData, _recipeIngredients))
            {
                Debug.Log("[KitchenGameManager] Deadlock detected! Attempting shuffle...");

                bool resolved = _deadlockResolver.TryResolve(_gridController.GridData, _recipeIngredients);

                if (!resolved)
                {
                    if (_deadlockResolver.IsExhausted)
                    {
                        Debug.Log("[KitchenGameManager] Deadlock unresolvable after max shuffles.");
                        EndKitchen(KitchenEndReason.NoMovesLeft);
                    }
                    else
                    {
                        // Try more shuffles
                        while (!resolved && !_deadlockResolver.IsExhausted)
                        {
                            resolved = _deadlockResolver.TryResolve(_gridController.GridData, _recipeIngredients);
                        }

                        if (!resolved)
                        {
                            EndKitchen(KitchenEndReason.NoMovesLeft);
                        }
                    }
                }

                // If resolved, update grid view
                if (resolved && _isKitchenActive)
                {
                    // The grid data has been shuffled; views need updating
                    // In production, animate the shuffle. For now, just unlock input.
                    Debug.Log("[KitchenGameManager] Deadlock resolved via shuffle.");
                }
            }

            // Unlock input and process any queued swipes
            if (_isKitchenActive)
            {
                _gridController.UnlockInput();
            }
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

                case FillerEffectType.Piment:
                    _fillerEffects.ActivatePiment();
                    break;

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

            foreach (var pos in positions)
            {
                if (!gridData.IsValidPosition(pos)) continue;

                var tile = gridData.GetTile(pos.x, pos.y);
                if (tile == null) continue;

                tile.IsMatched = true;

                var view = gridView.GetTileViewAt(pos);
                if (view != null)
                {
                    view.AnimateDestroy(GameConstants.MATCH_DISAPPEAR_DURATION);
                    hasAnimations = true;

                    gridData.ClearTile(pos.x, pos.y);
                    gridView.RemoveTileViewAt(pos);
                    poolManager.ReleaseTile(view);
                }
                else
                {
                    gridData.ClearTile(pos.x, pos.y);
                }
            }

            if (hasAnimations)
            {
                yield return new WaitForSeconds(GameConstants.MATCH_DISAPPEAR_DURATION);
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

            // Check if Derniere Chance rescue is available
            if (DerniereChanceManager.IsAvailable && _derniereChancePopup != null)
            {
                Debug.Log("[KitchenGameManager] Fire extinguished but Derniere Chance available. Showing rescue popup.");

                // Pause fire decay while popup is shown
                _fireGauge.PauseFire();
                _gridController.LockInput();

                // Show popup
                _derniereChancePopup.SetActive(true);
                _derniereChancePopup.BroadcastMessage("Configure",
                    new System.Action<bool>(OnDerniereChanceResult),
                    SendMessageOptions.DontRequireReceiver);
                return;
            }

            Debug.Log("[KitchenGameManager] Fire extinguished! Kitchen failed.");
            EndKitchen(KitchenEndReason.FireExtinguished);
        }

        /// <summary>
        /// Called when the player responds to the Derniere Chance popup.
        /// </summary>
        private void OnDerniereChanceResult(bool useRescue)
        {
            if (_derniereChancePopup != null)
                _derniereChancePopup.SetActive(false);

            if (useRescue)
            {
                bool rescued = DerniereChanceManager.UseRescue(_fireGauge);
                if (rescued)
                {
                    Debug.Log("[KitchenGameManager] Derniere Chance rescue successful! Resuming kitchen.");
                    _gridController.UnlockInput();
                    return;
                }
            }

            // Player declined or rescue failed - proceed with defeat
            Debug.Log("[KitchenGameManager] Derniere Chance declined. Kitchen failed.");
            EndKitchen(KitchenEndReason.FireExtinguished);
        }

        #endregion

        #region Power-Up Activation

        // Rate-limiting to prevent double-tap activation
        private float _lastPowerUpActivationTime = -1f;
        private const float POWERUP_ACTIVATION_COOLDOWN = 0.5f;

        /// <summary>
        /// Called when the player clicks the active power-up button.
        /// For targeting power-ups (Pilon, MainDeMamie), enters targeting mode.
        /// For non-targeting (Melangeur, OeilDeMamie), activates immediately.
        /// </summary>
        private void OnActivePowerUpClicked()
        {
            if (_equippedPowerUp == null || !_isKitchenActive) return;

            // Rate-limit activation to prevent double-tap
            if (Time.time - _lastPowerUpActivationTime < POWERUP_ACTIVATION_COOLDOWN) return;
            _lastPowerUpActivationTime = Time.time;

            if (_equippedPowerUp.RequiresTargeting)
            {
                // Enter targeting mode - player will tap tiles on the grid
                _gridController.EnterTargetingMode(
                    _equippedPowerUp.TargetCount,
                    OnTargetingComplete);

                Debug.Log($"[KitchenGameManager] Entering targeting mode for {_equippedPowerUp.DisplayName} ({_equippedPowerUp.TargetCount} target(s))");
            }
            else
            {
                // Non-targeting active power-up: activate immediately
                var context = BuildPowerUpContext();
                if (!context.Validate()) return;

                bool activated = _equippedPowerUp.Activate(context);

                if (activated)
                {
                    Debug.Log($"[KitchenGameManager] Activated power-up: {_equippedPowerUp.DisplayName}");
                    UpdateActivationUI();

                    // Highlight tiles for hint power-ups (Oeil de Mamie)
                    if (_equippedPowerUp.PowerUpType == PowerUpType.OeilDeMamie && _gridController != null)
                    {
                        var bestMove = OeilDeMamieEffect.GetLastHighlightPositions();
                        if (bestMove != null)
                        {
                            _gridController.HighlightTiles(bestMove, GameConstants.OEIL_DE_MAMIE_HIGHLIGHT_DURATION);
                        }
                    }

                    // Refresh sprites after Melangeur shuffle
                    if (_equippedPowerUp.PowerUpType == PowerUpType.Melangeur && _gridController != null)
                    {
                        _gridController.RefreshAllTileSprites();
                    }

                    // Publish event so HUD can refresh (BUG-02 fix: single source of truth)
                    GameEvents.Publish(new GameEvents.PowerUpActivatedEvent
                    {
                        PowerUpType = _equippedPowerUp.PowerUpType.ToString(),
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
                        PowerUpType = _equippedPowerUp.PowerUpType.ToString(),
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
            if (_equippedPowerUp == null) return;

            var context = BuildPowerUpContext();
            bool activated = _equippedPowerUp.ActivateWithTargets(context, targets);

            if (activated)
            {
                Debug.Log($"[KitchenGameManager] Targeting power-up {_equippedPowerUp.DisplayName} applied on {targets.Length} target(s).");
                UpdateActivationUI();

                // Sync visual state based on power-up type, then cascade
                if (_equippedPowerUp.PowerUpType == PowerUpType.Pilon)
                {
                    StartCoroutine(PilonPostActivation(targets[0]));
                }
                else if (_equippedPowerUp.PowerUpType == PowerUpType.MainDeMamie && targets.Length >= 2)
                {
                    StartCoroutine(MainDeMamiePostActivation(targets[0], targets[1]));
                }
                else
                {
                    StartCoroutine(ProcessKitchenCascades());
                }
            }
        }

        private IEnumerator PilonPostActivation(Vector2Int pos)
        {
            var coroutine = _gridController.DestroyTileView(pos);
            if (coroutine != null)
                yield return coroutine;
            yield return StartCoroutine(ProcessKitchenCascades());
        }

        private IEnumerator MainDeMamiePostActivation(Vector2Int posA, Vector2Int posB)
        {
            yield return StartCoroutine(_gridController.SwapTileViews(posA, posB));
            yield return StartCoroutine(ProcessKitchenCascades());
        }

        /// <summary>
        /// Updates the power-up slot badge after activation.
        /// </summary>
        private void UpdateActivationUI()
        {
            if (_activeBonusUIObject != null && _equippedPowerUp != null)
            {
                _activeBonusUIObject.SendMessage("UpdateSlotUses",
                    new int[] { 0, _equippedPowerUp.RemainingUses },
                    SendMessageOptions.DontRequireReceiver);
            }
        }

        /// <summary>
        /// Builds the 4-slot configuration for the PowerUpSlotsHUD.
        /// Slot 0 = equipped power-up, Slot 1 = equipped legendary, Slots 2-3 = empty.
        /// </summary>
        private PowerUpSlotsConfig BuildSlotsConfig()
        {
            var config = new PowerUpSlotsConfig { Slots = new SlotData[4] };

            // Slot 0: equipped power-up
            if (_equippedPowerUp != null)
            {
                config.Slots[0] = new SlotData
                {
                    Name = _equippedPowerUp.DisplayName,
                    Icon = Data.PowerUpTypeHelper.GetIcon(_equippedPowerUp.PowerUpType),
                    MaxUses = _equippedPowerUp.IsPassive ? 0 : _equippedPowerUp.RemainingUses,
                    IsActive = !_equippedPowerUp.IsPassive,
                    OnTap = OnActivePowerUpClicked
                };
            }

            // Slot 1: equipped legendary
            if (_equippedLegendary != null)
            {
                config.Slots[1] = new SlotData
                {
                    Name = _equippedLegendary.DisplayName,
                    Icon = Data.PowerUpTypeHelper.GetIcon(_equippedLegendary.LegendaryType),
                    MaxUses = 0,
                    IsActive = false,
                    OnTap = null
                };
            }

            // Slots 2-3: empty (null)
            return config;
        }

        #endregion

        #region End Conditions

        private void OnDishTargetReached()
        {
            if (!_isKitchenActive) return;

            Debug.Log("[KitchenGameManager] Dish target reached! Kitchen complete.");
            _starTracker.MarkObjectiveAchieved();
            EndKitchen(KitchenEndReason.DishTargetReached);
        }

        /// <summary>
        /// Ends the kitchen phase with the given reason.
        /// Sprint 10: Uses StageStarTracker for star calculation instead of score thresholds.
        /// </summary>
        private void EndKitchen(KitchenEndReason reason)
        {
            if (!_isKitchenActive) return;

            _isKitchenActive = false;
            _gridController.UnlockInput();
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

            // Clean up power-up and legendary
            _equippedPowerUp?.OnStageEnd();
            _equippedLegendary?.Deactivate();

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
                StageType = _isMamieChallenge ? "Beverage" : "Kitchen",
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
                    StageName = _isMamieChallenge ? "Beverage" : "Kitchen",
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
        public void ConfigureFromLevel(string dishName, int targetDishes, float fireStart, float fireDecayMult, TileType[] recipe)
        {
            // Disable auto-initialize so Start() doesn't run InitializeKitchen()
            // before LevelFlowManager has finished configuring everything.
            _autoInitialize = false;

            _dishName = dishName;
            _dishTargetCount = targetDishes;
            _fireStartValue = fireStart;
            _fireDecayMultiplier = fireDecayMult;
            _recipeIngredients = recipe;

            // Update GridPopulator with the new recipe (Awake() only runs once,
            // so the delegate must be refreshed on each level transition).
            if (_gridController != null)
            {
                TileType[] capturedRecipe = _recipeIngredients;
                _gridController.GridPopulator = (gridData) =>
                {
                    var basket = _runtimeBasketData ?? BuildBasketContents();
                    BasketToKitchenConverter.ValidateBasketForRecipe(basket, capturedRecipe, out _);
                    KitchenGridGenerator.GenerateKitchenGrid(gridData, basket, capturedRecipe);
                };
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

                    KitchenGridGenerator.GenerateKitchenGrid(gridData, basket, recipe);
                };
            }
            InitializeKitchen();
        }

        #endregion

        #region Helper Methods

        private GridView GetGridView()
        {
            return _gridController.GetComponent<GridView>();
        }

        private TilePoolManager GetTilePoolManager()
        {
            return _gridController.GetComponent<TilePoolManager>();
        }

        private GravitySystem GetGravitySystem()
        {
            return new GravitySystem(
                _gridController.GridData,
                GetGridView(),
                GetTilePoolManager()
            );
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
                if (rt.name != "PowerUpSlotsHUD") continue;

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
                FireGauge = _fireGauge,
                RecipeIngredients = _recipeIngredients,
                DishTracker = _dishTracker
            };
        }

        /// <summary>
        /// Injects basket data from the Market phase at runtime.
        /// </summary>
        public void SetBasketData(Dictionary<string, int> marketBasketData)
        {
            _runtimeBasketData = BasketToKitchenConverter.ConvertBasket(marketBasketData);
        }

        private Dictionary<TileType, int> BuildBasketContents()
        {
            return BasketToKitchenConverter.FromParallelArrays(_testBasketIngredients, _testBasketCounts);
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
                _gridController.SwapValidator = null;
                _gridController.GridPopulator = null;
            }
        }

        #endregion
    }
}
