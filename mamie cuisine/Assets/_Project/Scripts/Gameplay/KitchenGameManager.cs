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

        [Header("Ingredient Purchase")]
        [SerializeField] [Tooltip("Popup shown when recipe ingredients are missing. Player can buy with cauris.")]
        private GameObject _ingredientPurchasePopup;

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

        // Raw basket data from market (unfiltered, kept for re-filtering when recipe changes)
        private Dictionary<string, int> _rawMarketBasketData;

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

        // Ingredient purchase tracking
        private int _ingredientPurchaseCount;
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
                    bool isRuntime = _runtimeBasketData != null;

                    Debug.Log($"[KitchenGameManager] GridPopulator: isRuntime={isRuntime}, basket has {basket.Count} type(s)");
                    foreach (var kvp in basket)
                        Debug.Log($"  [GridPopulator] {kvp.Key}: {kvp.Value}");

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

            // Note: ingredient rarity no longer applies since gravity spawns fillers only.
            // Ingredients come exclusively from the market basket or cauris purchases.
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
            _ingredientPurchaseCount = 0;

            // Create Sprint 10 systems
            _scoringManager = new ScoringManager(_isMamieChallenge);
            _starTracker = new StageStarTracker(_isMamieChallenge ? "Beverage" : "Kitchen");
            _deadlockResolver = new DeadlockResolver();

            // Create fire gauge
            _fireGauge = new FireGaugeManager();
            _fireGauge.Initialize(_fireStartValue);
            _fireGauge.DecayMultiplier = _fireDecayMultiplier;
            _fireGauge.OnFireExtinguished += OnFireExtinguished;

            // All power-ups are now player-activated via slot tap (no auto-apply)

            // Legendary effect is now player-activated via slot tap (not auto-activated)
            if (_equippedLegendary != null)
            {
                Debug.Log($"[KitchenGameManager] Legendary ready: {_equippedLegendary.DisplayName} (tap slot to activate)");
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

            // Initialize recipe tracker UI (ingredient icons only, no counter)
            if (_recipeTrackerUIObject != null)
            {
                _recipeTrackerUIObject.SendMessage("InitializeFromManager",
                    new object[] { _recipeIngredients, _dishName, _dishTargetCount },
                    SendMessageOptions.DontRequireReceiver);
            }

            // Also initialize the RecipeTrackerUI in the KitchenHud_Canvas (header bar)
            // so the ingredient icons there show the real recipe sprites.
            var kitchenHudCanvas = GameObject.Find("KitchenHud_Canvas");
            if (kitchenHudCanvas != null)
            {
                kitchenHudCanvas.BroadcastMessage("InitializeFromManager",
                    new object[] { _recipeIngredients, _dishName, _dishTargetCount },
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

            if (!_isKitchenActive) yield break;

            // --- Deadlock detection (two layers) ---

            // Layer 1: Full deadlock (no moves at all - neither recipe nor filler)
            if (!RecipeMatchDetector.HasAnyValidMove(
                    _gridController.GridData, _recipeIngredients))
            {
                Debug.Log("[KitchenGameManager] Full deadlock detected! Attempting shuffle...");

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
                    Debug.Log("[KitchenGameManager] Deadlock unresolvable after max shuffles.");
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
                        _fireGauge.PauseFire();
                        _gridController.LockInput();

                        int cost = GameConstants.KITCHEN_INGREDIENT_PURCHASE_COST;

                        // Store context for the callback
                        _pendingPurchaseMissingTypes = missingTypes;
                        _pendingPurchaseCost = cost;

                        // Move popup to scene root so it's not blocked by inactive parents
                        _ingredientPurchasePopup.transform.SetParent(null);
                        _ingredientPurchasePopup.SetActive(true);

                        Debug.Log($"[KitchenGameManager] Showing IngredientPurchasePopup. " +
                            $"Missing={string.Join(",", missingTypes)}, Cost={cost}");

                        _ingredientPurchasePopup.BroadcastMessage("Configure",
                            new System.Action<bool>(OnIngredientPurchaseCallback),
                            SendMessageOptions.DontRequireReceiver);
                        // Also send the display data
                        _ingredientPurchasePopup.BroadcastMessage("SetPurchaseInfo",
                            new object[] { missingTypes, cost },
                            SendMessageOptions.DontRequireReceiver);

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
            var viewsToRelease = new List<TileView>();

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
                    viewsToRelease.Add(view);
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

            // Return views to pool AFTER animation completes
            foreach (var view in viewsToRelease)
            {
                poolManager.ReleaseTile(view);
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

            // Only offer Derniere Chance if the player EQUIPPED it as their power-up
            bool hasDerniereChanceEquipped = _equippedPowerUp != null
                && _equippedPowerUp.PowerUpType == PowerUpType.DerniereChance
                && _equippedPowerUp.RemainingUses > 0;

            if (hasDerniereChanceEquipped && _derniereChancePopup != null
                && HasComponentInChildren(_derniereChancePopup, "DerniereChancePopupUI"))
            {
                Debug.Log("[KitchenGameManager] Fire extinguished but Derniere Chance equipped. Showing rescue popup.");

                _fireGauge.PauseFire();
                _gridController.LockInput();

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

        /// <summary>
        /// Called when the player responds to the ingredient purchase popup.
        /// If they buy, injects ingredients on the grid and resumes play.
        /// If they decline, resumes play without ingredients (fire will likely run out).
        /// </summary>
        private void OnIngredientPurchaseCallback(bool bought)
        {
            if (_ingredientPurchasePopup != null)
                _ingredientPurchasePopup.SetActive(false);

            if (bought && _pendingPurchaseMissingTypes != null
                && CaurisManager.Spend(_pendingPurchaseCost, "KitchenIngredientPurchase"))
            {
                _ingredientPurchaseCount++;

                Debug.Log($"[KitchenGameManager] Player purchased ingredients for {_pendingPurchaseCost} cauris. " +
                    $"Purchase {_ingredientPurchaseCount}/{GameConstants.KITCHEN_MAX_INGREDIENT_PURCHASES}");

                // Inject purchased ingredients onto the grid
                InjectPurchasedIngredients(_pendingPurchaseMissingTypes);

                // Refresh visuals after injection
                _gridController.RefreshAllTileSprites();
            }
            else
            {
                Debug.Log("[KitchenGameManager] Player declined ingredient purchase. Continuing without.");
            }

            // Clear pending state
            _pendingPurchaseMissingTypes = null;
            _pendingPurchaseCost = 0;

            // Resume fire and unlock input
            _fireGauge.ResumeFire();
            if (_isKitchenActive)
            {
                _gridController.UnlockInput();
            }
        }

        /// <summary>
        /// Injects purchased ingredients onto the grid by replacing filler tiles.
        /// Places KITCHEN_INGREDIENT_PURCHASE_COUNT tiles of each missing type.
        /// Tries to place them in positions that create potential recipe matches.
        /// </summary>
        private void InjectPurchasedIngredients(List<TileType> missingTypes)
        {
            var grid = _gridController.GridData;
            int countPerType = GameConstants.KITCHEN_INGREDIENT_PURCHASE_COUNT;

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
        /// Called when the player taps the legendary slot during kitchen gameplay.
        /// Activates the legendary effect (one-time use).
        /// </summary>
        private void OnActiveLegendaryClicked()
        {
            if (_equippedLegendary == null || !_isKitchenActive) return;

            // Already activated — ignore
            if (_equippedLegendary.IsActive) return;

            var context = BuildPowerUpContext();
            _equippedLegendary.Activate(context);

            Debug.Log($"[KitchenGameManager] Legendary activated by player: {_equippedLegendary.DisplayName}");

            GameEvents.Publish(new GameEvents.LegendaryActivatedEvent
            {
                LegendaryType = _equippedLegendary.LegendaryType.ToString(),
                Duration = _equippedLegendary.Duration
            });

            // Update slot to show depleted/passive state
            if (_activeBonusUIObject != null)
            {
                _activeBonusUIObject.SendMessage("UpdateSlotUses",
                    new int[] { 1, 0 }, // slot index 1, 0 remaining uses
                    SendMessageOptions.DontRequireReceiver);
            }
        }

        private static string GetPowerUpDescription(Data.PowerUpType type)
        {
            return type switch
            {
                Data.PowerUpType.AllumeFeu => "Feu en zone verte!",
                Data.PowerUpType.Melangeur => "Melange toutes les tuiles",
                Data.PowerUpType.OeilDeMamie => "Montre le meilleur coup",
                Data.PowerUpType.Pilon => "Detruit 1 tuile au choix",
                Data.PowerUpType.MainDeMamie => "Echange 2 tuiles",
                Data.PowerUpType.Sablier => "+15 feu!",
                Data.PowerUpType.DerniereChance => "Seconde chance si defaite",
                _ => $"{Data.PowerUpTypeHelper.GetDisplayName(type)} actif!"
            };
        }

        private static string GetLegendaryDescription(Data.LegendaryIngredientType type)
        {
            return type switch
            {
                Data.LegendaryIngredientType.Adjovan => "Joker! Remplace un ingredient",
                Data.LegendaryIngredientType.Kankankan => "Feu bloque au max 20s!",
                Data.LegendaryIngredientType.SelDuVillage => "Double les plats 15s!",
                _ => "Effet legendaire!"
            };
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
                    OnTap = OnActivePowerUpClicked,
                    EffectDescription = GetPowerUpDescription(_equippedPowerUp.PowerUpType)
                };
            }

            // Slot 1: equipped legendary (player-activated)
            if (_equippedLegendary != null)
            {
                config.Slots[1] = new SlotData
                {
                    Name = _equippedLegendary.DisplayName,
                    Icon = Data.PowerUpTypeHelper.GetIcon(_equippedLegendary.LegendaryType),
                    MaxUses = _equippedLegendary.IsActive ? 0 : 1,
                    IsActive = !_equippedLegendary.IsActive,
                    OnTap = OnActiveLegendaryClicked,
                    EffectDescription = GetLegendaryDescription(_equippedLegendary.LegendaryType)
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
            return _gridController.GridView;
        }

        private TilePoolManager GetTilePoolManager()
        {
            return _gridController.PoolManager;
        }

        private GravitySystem GetGravitySystem()
        {
            return new GravitySystem(
                _gridController.GridData,
                _gridController.GridView,
                _gridController.PoolManager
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
                FireGauge = _fireGauge,
                RecipeIngredients = _recipeIngredients,
                DishTracker = _dishTracker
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
                _gridController.SwapValidator = null;
                _gridController.GridPopulator = null;
            }

            _rawMarketBasketData = null;
        }

        #endregion
    }
}
