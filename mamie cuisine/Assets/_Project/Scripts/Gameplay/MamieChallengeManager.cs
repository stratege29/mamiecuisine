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
    /// Reason why the Mamie challenge ended.
    /// </summary>
    public enum MamieChallengeEndReason
    {
        DishTargetReached,    // Player produced enough dishes (success)
        FireExtinguished,     // Fire gauge hit 0 (failure)
        NoMovesLeft,          // No valid moves remain (failure)
        MoveLimitReached,     // "Commande Speciale" move limit reached (failure)
        ConstraintFailed,     // Constraint validation failed (e.g., "Gout Parfait")
        Manual                // Forced end (testing/debug)
    }

    /// <summary>
    /// Orchestrator for Stage 3 "Defi Mamie" (Boss Challenge).
    ///
    /// Similar to KitchenGameManager but with:
    ///   - Pregenerated grid (not from market basket)
    ///   - A constraint system (IMamieConstraint) modifying gameplay rules
    ///   - Global score multiplier (x1.5)
    ///   - Free retry on failure (no life consumed, no cauris spent)
    ///   - Mamie dialogue sequences (intro, victory, defeat)
    ///   - Mamie Stars + legendary ingredient rewards
    ///
    /// Flow: MamieIntroDialogue -> Apply Constraint -> Gameplay -> Results -> MamieResultDialogue
    ///
    /// Attached to a child of the LevelPlay scene, activated by LevelFlowManager.
    /// </summary>
    public class MamieChallengeManager : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Core Systems")]
        [SerializeField] private GridController _gridController;

        [Header("Dish Settings")]
        [SerializeField] private string _dishName = "Garba";
        [SerializeField] private int _dishTargetCount = 3;

        [Header("Fire Settings")]
        [SerializeField] private float _fireStartValue = 50f;

        [Header("Recipe")]
        [SerializeField] private TileType[] _recipeIngredients = new TileType[]
        {
            TileType.Tomate, TileType.Oignon, TileType.Ail
        };

        [Header("Initialization")]
        [SerializeField] private bool _autoInitialize;

        [Header("UI (optional)")]
        [SerializeField] private GameObject _recipeTrackerUIObject;
        [SerializeField] private GameObject _fireGaugeUIObject;
        [SerializeField] private GameObject _moveCounterUIObject;
        [SerializeField] private GameObject _mamieDialogueUIObject;
        [SerializeField] private GameObject _mamieBannerUIObject;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs = true;

        #endregion

        #region Private State

        // Core systems
        private GravitySystem _gravitySystem;
        private FireGaugeManager _fireGauge;
        private FillerEffectManager _fillerEffects;
        private DishProductionTracker _dishTracker;
        private readonly List<Vector2Int> _pendingUstensileCompactionCenters = new List<Vector2Int>();

        // Input lock owners (see GridController.LockInput)
        private const string CascadeLock = "Mamie.Cascade";
        private const string PauseLock = "Mamie.Pause";
        private const string EndedLock = "Mamie.Ended";

        // Constraint
        private IMamieConstraint _constraint;
        private MamieChallengeContext _context;

        // Config (set externally)
        private SO_LevelConfig _levelConfig;
        private SO_MamieData _mamieData;
        private MamieConstraintType _constraintType;
        private int _obstacleCount;
        private int _moveLimit;

        // State
        private bool _isChallengeActive;
        private bool _isProcessingCascade;
        private int _currentScore;
        private int _cascadeDepth;
        private float _fireDecayMultiplier = 1f;

        #endregion

        #region Public Properties

        /// <summary>Whether the Mamie challenge is currently active.</summary>
        public bool IsChallengeActive => _isChallengeActive;

        /// <summary>Current score in the challenge (before Mamie multiplier).</summary>
        public int CurrentScore => _currentScore;

        /// <summary>Final score with Mamie multiplier applied.</summary>
        public int FinalScore => Mathf.RoundToInt(_currentScore * GameConstants.MAMIE_SCORE_MULTIPLIER);

        /// <summary>The active constraint, if any.</summary>
        public IMamieConstraint ActiveConstraint => _constraint;

        /// <summary>The challenge context.</summary>
        public MamieChallengeContext Context => _context;

        /// <summary>Callback invoked when the challenge ends (reason, finalScore, stars).</summary>
        public System.Action<MamieChallengeEndReason, int, int> OnChallengeEnded;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_gridController != null)
            {
                TileType[] recipe = _recipeIngredients;
                _gridController.GridPopulator = (gridData) =>
                {
                    // For Mamie challenge, generate a pregenerated kitchen grid
                    // (not tied to market basket)
                    var defaultBasket = BuildDefaultBasket(recipe);
                    KitchenGridGenerator.GenerateKitchenGrid(gridData, defaultBasket, recipe);
                };
            }
        }

        private void Start()
        {
            if (_autoInitialize) InitializeChallenge();
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.PauseStateChangedEvent>(OnPauseStateChanged);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.PauseStateChangedEvent>(OnPauseStateChanged);
        }

        /// <summary>
        /// The boss stage had NO pause handling at all: the grid stayed
        /// swipeable behind the pause menu (grid input runs off the Input
        /// System, unaffected by timeScale) and the gauge only froze because
        /// GameManager zeroes timeScale.
        /// </summary>
        private void OnPauseStateChanged(GameEvents.PauseStateChangedEvent evt)
        {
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

        private void Update()
        {
            if (!_isChallengeActive) return;

            float dt = Time.deltaTime;

            // Update fire gauge (unless disabled by constraint)
            if (_fireGauge != null && _fireGauge.IsActive)
            {
                _fireGauge.UpdateFire(dt);
            }

            // Update filler effects
            _fillerEffects.UpdateEffects(dt);

            // Update constraint
            if (_constraint != null && _context != null)
            {
                _context.ChallengeElapsedTime += dt;
                bool valid = _constraint.Validate(_context, dt);
                if (!valid)
                {
                    LogDebug("Constraint validation failed!");
                    EndChallenge(MamieChallengeEndReason.ConstraintFailed);
                }
            }
        }

        private void OnDestroy()
        {
            CleanupSubscriptions();
        }

        #endregion

        #region Configuration

        /// <summary>
        /// Configures the Mamie challenge from level config.
        /// Call this before InitializeChallenge().
        /// </summary>
        public void ConfigureFromLevel(SO_LevelConfig levelConfig)
        {
            _autoInitialize = false;
            _levelConfig = levelConfig;
            _mamieData = levelConfig.mamie;
            _constraintType = levelConfig.mamieConstraintType;

            // Use Mamie-specific overrides or fall back to kitchen values
            _dishName = levelConfig.dish.dishName;
            _dishTargetCount = levelConfig.mamieTargetDishes > 0
                ? levelConfig.mamieTargetDishes
                : levelConfig.targetDishes;
            _fireStartValue = levelConfig.mamieFireStartValue > 0
                ? levelConfig.mamieFireStartValue
                : levelConfig.fireStartValue;
            _fireDecayMultiplier = levelConfig.fireDecayMultiplier;
            _obstacleCount = levelConfig.mamieObstacleCount;
            _moveLimit = levelConfig.mamieMoveLimit;

            // Recipe override
            if (levelConfig.mamieRecipeOverride != null && levelConfig.mamieRecipeOverride.Count > 0)
            {
                _recipeIngredients = new TileType[levelConfig.mamieRecipeOverride.Count];
                for (int i = 0; i < levelConfig.mamieRecipeOverride.Count; i++)
                {
                    if (System.Enum.TryParse<TileType>(levelConfig.mamieRecipeOverride[i], out var tt))
                        _recipeIngredients[i] = tt;
                }
            }
            else
            {
                // Use dish recipe
                var ingredients = levelConfig.dish.requiredIngredients;
                _recipeIngredients = new TileType[ingredients.Count];
                for (int i = 0; i < ingredients.Count; i++)
                {
                    if (System.Enum.TryParse<TileType>(ingredients[i], out var tt))
                        _recipeIngredients[i] = tt;
                }
            }

            // Update GridPopulator with correct recipe (Awake only runs once)
            if (_gridController != null)
            {
                TileType[] capturedRecipe = _recipeIngredients;
                _gridController.GridPopulator = (gridData) =>
                {
                    var defaultBasket = BuildDefaultBasket(capturedRecipe);
                    KitchenGridGenerator.GenerateKitchenGrid(gridData, defaultBasket, capturedRecipe);
                };
            }

            LogDebug($"Configured for level {levelConfig.levelNumber}: " +
                     $"dish={_dishName}, target={_dishTargetCount}, " +
                     $"constraint={_constraintType}, mamie={_mamieData?.mamieName ?? "none"}");
        }

        #endregion

        #region Initialization

        /// <summary>
        /// Initializes all challenge systems and starts gameplay.
        /// </summary>
        public void InitializeChallenge()
        {
            LogDebug("Initializing Mamie challenge...");

            // Reset cascade state: if the section was deactivated mid-cascade,
            // the killed coroutine left _isProcessingCascade=true and every
            // subsequent swap early-returned — the challenge became unplayable.
            _isProcessingCascade = false;
            _pendingUstensileCompactionCenters.Clear();

            // Prevent duplicate handler accumulation on re-init (each duplicate
            // multiplied MovesUsed per swap, burning the Commande Spéciale limit).
            if (_gridController != null)
            {
                _gridController.OnValidSwapComplete -= OnSwapComplete;
            }

            // Refresh grid for level transitions (Start() only runs once)
            if (_gridController != null)
            {
                _gridController.RefreshGrid();
            }

            _currentScore = 0;
            _cascadeDepth = 0;

            // Create fire gauge
            _fireGauge = new FireGaugeManager();
            _fireGauge.Initialize(_fireStartValue);
            _fireGauge.DecayMultiplier = _fireDecayMultiplier;
            _fireGauge.OnFireExtinguished += OnFireExtinguished;

            // Create filler effects
            _fillerEffects = new FillerEffectManager();

            // Create dish tracker
            _dishTracker = new DishProductionTracker(_dishName, _dishTargetCount);
            _dishTracker.OnTargetReached += OnDishTargetReached;

            // Build the challenge context
            _context = new MamieChallengeContext
            {
                FireGauge = _fireGauge,
                RecipeIngredients = _recipeIngredients,
                TargetDishes = _dishTargetCount,
                ObstacleCount = _obstacleCount,
                MoveLimit = _moveLimit,
                MovesUsed = 0,
                ChallengeElapsedTime = 0f,
                GreenZoneTime = 0f
            };

            // Set up grid controller
            if (_gridController != null)
            {
                TileType[] recipe = _recipeIngredients;
                _gridController.SwapValidator = (grid, from, to) =>
                    RecipeMatchDetector.WouldCreateKitchenMatch(grid, from, to, recipe);

                _gridController.GridPopulator = (gridData) =>
                {
                    var defaultBasket = BuildDefaultBasket(recipe);
                    KitchenGridGenerator.GenerateKitchenGrid(gridData, defaultBasket, recipe);
                };

                // Create and cache gravity system with kitchen-style spawning,
                // and hand it to the controller so its own gravity paths use
                // the same fillers-only spawn rules.
                _gravitySystem = new GravitySystem(
                    _gridController.GridData,
                    GetGridView(),
                    GetTilePoolManager()
                );
                _gravitySystem.SpawnTileFunc = (col, row) =>
                    KitchenGridGenerator.CreateKitchenSpawnTile(col, row, recipe, GameConstants.KITCHEN_INGREDIENT_RARITY);
                _gridController.SetGravitySystem(_gravitySystem);

                _gridController.OnValidSwapComplete += OnSwapComplete;

                // Set GridData on context after grid is initialized
                _context.GridData = _gridController.GridData;
            }

            // Create and apply constraint
            _constraint = MamieConstraintFactory.Create(_constraintType);
            if (_constraint != null)
            {
                LogDebug($"Applying constraint: {_constraint.DisplayName}");
                _constraint.Apply(_context);
            }

            // Initialize UI
            if (_recipeTrackerUIObject != null)
            {
                _recipeTrackerUIObject.SendMessage("InitializeFromManager",
                    new object[] { _recipeIngredients, _dishName, _dishTargetCount },
                    SendMessageOptions.DontRequireReceiver);
            }

            // Show move counter if in move-limited mode
            if (_constraintType == MamieConstraintType.CommandeSpeciale && _moveCounterUIObject != null)
            {
                _moveCounterUIObject.SendMessage("Show", _moveLimit,
                    SendMessageOptions.DontRequireReceiver);
            }

            // Start the challenge
            StartChallenge();
        }

        private void StartChallenge()
        {
            _isChallengeActive = true;

            // Start fire gauge (unless "Commande Speciale" disabled it)
            if (_constraintType != MamieConstraintType.CommandeSpeciale)
            {
                _fireGauge.StartFire();
            }

            LogDebug("Mamie challenge started!");

            // Publish event
            GameEvents.Publish(new GameEvents.StageStartedEvent
            {
                StageType = "MamieChallenge",
                LevelNumber = _levelConfig?.levelNumber ?? 0
            });

            GameEvents.Publish(new GameEvents.MamieChallengeStartedEvent
            {
                MamieName = _mamieData?.mamieName ?? "",
                ConstraintType = _constraintType.ToString(),
                LevelNumber = _levelConfig?.levelNumber ?? 0
            });

            // Show banner
            if (_mamieBannerUIObject != null && _mamieData != null)
            {
                _mamieBannerUIObject.SendMessage("ShowBanner",
                    new object[] { _mamieData, _mamieData.constraintAnnouncement },
                    SendMessageOptions.DontRequireReceiver);
            }
        }

        #endregion

        #region Swap and Cascade Processing

        private void OnSwapComplete(Vector2Int posA, Vector2Int posB)
        {
            if (_isProcessingCascade) return;

            // Track moves for "Commande Speciale"
            if (_context != null)
            {
                _context.MovesUsed++;
            }

            // Reset inactivity timer
            if (_fireGauge != null && _fireGauge.IsActive)
            {
                _fireGauge.ResetInactivityTimer();
            }

            StartCoroutine(ProcessChallengeCascades());
        }

        private IEnumerator ProcessChallengeCascades()
        {
            _isProcessingCascade = true;
            _cascadeDepth = 0;

            _gridController.LockInput(CascadeLock);

            // try-finally mirrors KitchenGameManager: without it, a coroutine
            // killed mid-cascade (section deactivated) left the flag true and
            // every later swap early-returned — permanent swap lockout.
            try
            {

            int maxLoops = GameConstants.KITCHEN_MAX_CASCADE_LOOPS;
            int loopCount = 0;

            while (loopCount < maxLoops)
            {
                loopCount++;

                // Find recipe matches
                var recipeMatches = RecipeMatchDetector.FindRecipeMatches(
                    _gridController.GridData, _recipeIngredients);

                // Find filler matches
                var fillerMatches = RecipeMatchDetector.FindFillerMatches(_gridController.GridData);

                if (recipeMatches.Count == 0 && fillerMatches.Count == 0)
                    break;

                // Depth counts only iterations that actually matched (the old
                // pre-increment inflated combos by one step).
                _cascadeDepth++;

                // Process recipe matches
                foreach (var recipeMatch in recipeMatches)
                {
                    ProcessRecipeMatch(recipeMatch, _cascadeDepth > 1);
                }

                // Collect positions to destroy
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

                // Check for obstacles destroyed by adjacent special tiles
                CheckObstacleDestruction(allPositionsToDestroy);

                // Protect ingredients (same invariant as the kitchen): only a
                // recipe match may consume an ingredient — never Eau splash or
                // cascade collateral. The boss stage was missing this pass, so
                // an Eau match could vaporise the player's last recipe tile.
                var recipeMatchPositions = new HashSet<Vector2Int>();
                foreach (var recipeMatch in recipeMatches)
                {
                    for (int i = 0; i < recipeMatch.Positions.Length; i++)
                        recipeMatchPositions.Add(recipeMatch.Positions[i]);
                }

                allPositionsToDestroy.RemoveWhere(pos =>
                {
                    if (recipeMatchPositions.Contains(pos)) return false;
                    var tile = _gridController.GridData.GetTile(pos.x, pos.y) as Tile;
                    return tile != null && TileTypeHelper.IsIngredient(tile.Type);
                });

                // Destroy tiles
                yield return DestroyPositions(allPositionsToDestroy);

                // Apply Ustensile compaction (was missing in the boss stage:
                // the filler matched and vanished but its effect never fired)
                if (_pendingUstensileCompactionCenters.Count > 0)
                {
                    yield return ApplyUstensileCompaction();
                    _pendingUstensileCompactionCenters.Clear();
                }

                // Apply gravity
                yield return ApplyGravity();

                // Fire cascade boost
                if (_fireGauge != null && _fireGauge.IsActive)
                {
                    _fireGauge.BoostFromCascade(_cascadeDepth);
                }

                yield return new WaitForSeconds(GameConstants.CASCADE_DELAY);
            }

            } // end try
            finally
            {
                _isProcessingCascade = false;
            }

            // Check end conditions
            if (_isChallengeActive)
            {
                // Check move limit (Commande Speciale)
                if (_constraintType == MamieConstraintType.CommandeSpeciale &&
                    _context.MovesUsed >= _context.MoveLimit)
                {
                    if (!_dishTracker.IsComplete)
                    {
                        _gridController.UnlockInput(CascadeLock);
                        EndChallenge(MamieChallengeEndReason.MoveLimitReached);
                        yield break;
                    }
                }

                // Check for no valid moves
                if (!RecipeMatchDetector.HasAnyValidMove(
                        _gridController.GridData, _recipeIngredients))
                {
                    LogDebug("No valid moves remaining!");
                    _gridController.UnlockInput(CascadeLock);
                    EndChallenge(MamieChallengeEndReason.NoMovesLeft);
                    yield break;
                }
            }

            _gridController.UnlockInput(CascadeLock);
        }

        /// <summary>
        /// Applies the Ustensile "Aimant" horizontal compaction (same effect as
        /// the kitchen): ingredients slide toward each affected row's center.
        /// </summary>
        private IEnumerator ApplyUstensileCompaction()
        {
            var gridData = _gridController.GridData;
            var gridView = GetGridView();

            var allMoves = new List<(Vector2Int from, Vector2Int to)>();
            foreach (var center in _pendingUstensileCompactionCenters)
            {
                var moves = FillerEffectManager.GetUstensileCompactionMoves(gridData, center);
                allMoves.AddRange(moves);
            }

            if (allMoves.Count == 0) yield break;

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

            foreach (var (from, to, tile, view) in tileData)
            {
                gridData.ClearTile(from.x, from.y);
                gridView.RemoveTileViewAt(from);
            }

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

            if (hasAnimations)
            {
                yield return new WaitForSeconds(duration);
            }
        }

        private void ProcessRecipeMatch(RecipeMatch match, bool fromCascade)
        {
            _dishTracker.ProduceDish(fromCascade);

            if (_fireGauge != null && _fireGauge.IsActive)
            {
                _fireGauge.BoostFromRecipeMatch();
            }

            // Calculate score with Mamie multiplier
            float fireMultiplier = (_fireGauge != null && _fireGauge.IsActive)
                ? _fireGauge.ScoreMultiplier : 1f;
            float maggiMultiplier = _fillerEffects.ConsumeMaggiIfActive();
            float pimentMultiplier = _fillerEffects.GetCurrentMultiplier();
            int baseScore = GameConstants.BASE_MATCH_SCORE;
            if (fromCascade) baseScore += GameConstants.CASCADE_DISH_BONUS;

            int finalScore = Mathf.RoundToInt(baseScore * fireMultiplier * maggiMultiplier * pimentMultiplier);
            _currentScore += finalScore;

            LogDebug($"Recipe match! Score: +{finalScore} Total: {_currentScore} (FinalWithMamie: {FinalScore})");

            GameEvents.Publish(new GameEvents.ScoreChangedEvent
            {
                PreviousScore = _currentScore - finalScore,
                NewScore = _currentScore,
                Delta = finalScore
            });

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
                TileCount = match.Positions.Length,
                MatchedPositions = match.Positions,
                WorldCenter = worldCenter,
                IsRecipeMatch = true,
                IsCascade = fromCascade,
                CascadeDepth = _cascadeDepth
            });
        }

        private void ProcessFillerMatch(Match match, TileType fillerType,
            HashSet<Vector2Int> positionsToDestroy)
        {
            foreach (var tile in match.Tiles)
            {
                if (tile != null)
                    positionsToDestroy.Add(tile.GridPosition);
            }

            FillerEffectType effectType = FillerEffectManager.GetEffectForTileType(fillerType);

            if (_fireGauge != null && _fireGauge.IsActive)
            {
                if (effectType == FillerEffectType.Charbon)
                {
                    _fireGauge.BoostFromCharbonMatch();
                    _fillerEffects.ActivateCharbon();
                }
                else
                {
                    _fireGauge.BoostFromFillerMatch();
                }
            }

            switch (effectType)
            {
                case FillerEffectType.Maggi:
                    _fillerEffects.ActivateMaggi();
                    break;
                // FillerEffectType.Piment is unreachable (Piment is now an
                // ingredient) — see KitchenGameManager.ProcessFillerMatch.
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
                        _pendingUstensileCompactionCenters.Add(match.Tiles[0].GridPosition);
                    }
                    break;
            }

            int baseFillerScore = FillerEffectManager.GetFillerScore(effectType);
            float pimentMultiplier = _fillerEffects.GetCurrentMultiplier();
            int finalFillerScore = Mathf.RoundToInt(baseFillerScore * pimentMultiplier);
            _currentScore += finalFillerScore;

            if (finalFillerScore > 0)
            {
                GameEvents.Publish(new GameEvents.ScoreChangedEvent
                {
                    PreviousScore = _currentScore - finalFillerScore,
                    NewScore = _currentScore,
                    Delta = finalFillerScore
                });
            }
        }

        /// <summary>
        /// Checks if any obstacles are adjacent to destroyed special tile positions
        /// and adds them to the destruction set.
        /// </summary>
        private void CheckObstacleDestruction(HashSet<Vector2Int> positionsToDestroy)
        {
            if (_gridController == null || _gridController.GridData == null) return;

            var gridData = _gridController.GridData;
            var obstaclesToDestroy = new List<Vector2Int>();

            // Check all positions being destroyed for adjacent obstacles
            foreach (var pos in positionsToDestroy)
            {
                var tile = gridData.GetTile(pos.x, pos.y);
                if (tile is Tile t && TileTypeHelper.IsSpecial(t.Type))
                {
                    // Check all 4 neighbors for obstacles
                    Vector2Int[] neighbors = new Vector2Int[]
                    {
                        new Vector2Int(pos.x - 1, pos.y),
                        new Vector2Int(pos.x + 1, pos.y),
                        new Vector2Int(pos.x, pos.y - 1),
                        new Vector2Int(pos.x, pos.y + 1)
                    };

                    foreach (var neighbor in neighbors)
                    {
                        if (!gridData.IsValidPosition(neighbor)) continue;

                        var neighborTile = gridData.GetTile(neighbor.x, neighbor.y);
                        if (neighborTile is Tile nt && TileTypeHelper.IsObstacle(nt.Type))
                        {
                            obstaclesToDestroy.Add(neighbor);
                        }
                    }
                }
            }

            // Also check for Explosion (3x3 area) destroying obstacles
            foreach (var pos in positionsToDestroy)
            {
                var tile = gridData.GetTile(pos.x, pos.y);
                if (tile is Tile et && et.Type == TileType.Explosion)
                {
                    for (int dx = -GameConstants.EXPLOSION_RADIUS; dx <= GameConstants.EXPLOSION_RADIUS; dx++)
                    {
                        for (int dy = -GameConstants.EXPLOSION_RADIUS; dy <= GameConstants.EXPLOSION_RADIUS; dy++)
                        {
                            var target = new Vector2Int(pos.x + dx, pos.y + dy);
                            if (!gridData.IsValidPosition(target)) continue;

                            var targetTile = gridData.GetTile(target.x, target.y);
                            if (targetTile is Tile tt && TileTypeHelper.IsObstacle(tt.Type))
                            {
                                obstaclesToDestroy.Add(target);
                            }
                        }
                    }
                }
            }

            // Add obstacles to destroy set
            foreach (var obstaclePos in obstaclesToDestroy)
            {
                positionsToDestroy.Add(obstaclePos);
                LogDebug($"Obstacle destroyed at ({obstaclePos.x}, {obstaclePos.y})");
            }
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

        private IEnumerator ApplyGravity()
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
            if (!_isChallengeActive) return;

            LogDebug("Fire extinguished! Challenge failed.");
            EndChallenge(MamieChallengeEndReason.FireExtinguished);
        }

        private void OnDishTargetReached()
        {
            if (!_isChallengeActive) return;

            LogDebug("Dish target reached! Challenge complete.");

            // For "Gout Parfait", check quality ratio before declaring victory
            if (_constraint is GoutParfaitConstraint goutParfait)
            {
                if (!goutParfait.CheckQualityRatio(_context))
                {
                    LogDebug("Gout Parfait quality check failed!");
                    EndChallenge(MamieChallengeEndReason.ConstraintFailed);
                    return;
                }
            }

            EndChallenge(MamieChallengeEndReason.DishTargetReached);
        }

        private void EndChallenge(MamieChallengeEndReason reason)
        {
            if (!_isChallengeActive) return;

            // Close a live pause before ending so the results flow does not
            // stack under the pause menu (see KitchenGameManager.EndKitchen).
            if (GameManager.HasInstance && GameManager.Instance.IsPaused)
                GameManager.Instance.ResumeGame();

            _isChallengeActive = false;

            // The stage is over: hold the grid locked (the next
            // InitializeChallenge clears all owners via RefreshGrid).
            if (_gridController != null)
                _gridController.LockInput(EndedLock);
            if (_fireGauge != null)
                _fireGauge.StopFire();
            _fillerEffects.ResetAllEffects();
            _constraint?.OnChallengeEnd();

            bool isSuccess = reason == MamieChallengeEndReason.DishTargetReached;
            int finalScore = FinalScore;
            int stars = CalculateStars(finalScore);

            // A victory always pays at least 1 star: with the default score
            // thresholds a low-fire win could land under STAR_1_THRESHOLD and
            // pay zero cauris despite IsVictory=true.
            if (isSuccess && stars < 1) stars = 1;

            LogDebug($"Challenge ended: {reason}. Score: {_currentScore} -> Final: {finalScore}. Stars: {stars}");

            // Calculate and apply rewards
            int caurisReward = 0;
            int mamieStarsEarned = 0;
            if (isSuccess && stars > 0)
            {
                var reward = MamieStarsManager.CalculateReward(stars);
                caurisReward = reward.CaurisEarned;
                mamieStarsEarned = reward.MamieStarsEarned;

                // Apply rewards through the transactional API (the deprecated
                // CaurisBalance setter did an unlogged read-modify-write that
                // raced with server balance syncs).
                CaurisManager.Earn(caurisReward, "MamieChallengeReward");
                MamieStarsManager.AwardMamieStar();

                if (reward.LegendaryIngredient != null)
                {
                    // Actually grant it — it was previously only logged.
                    string granted = MamieStarsManager.AwardRandomLegendaryIngredient();
                    LogDebug($"Legendary ingredient awarded: {granted}");
                }
            }

            // Hide move counter
            if (_moveCounterUIObject != null)
            {
                _moveCounterUIObject.SendMessage("Hide", SendMessageOptions.DontRequireReceiver);
            }

            // Publish events
            GameEvents.Publish(new GameEvents.StageEndedEvent
            {
                StageType = "MamieChallenge",
                IsSuccess = isSuccess,
                StarsEarned = stars,
                Score = finalScore
            });

            GameEvents.Publish(new GameEvents.MamieChallengeEndedEvent
            {
                MamieName = _mamieData?.mamieName ?? "",
                IsVictory = isSuccess,
                Score = finalScore,
                Stars = stars,
                CaurisReward = caurisReward,
                MamieStarsEarned = mamieStarsEarned
            });

            OnChallengeEnded?.Invoke(reason, finalScore, stars);
        }

        private int CalculateStars(int score)
        {
            // Use level-specific thresholds if set, otherwise defaults
            int t3 = (_levelConfig != null && _levelConfig.star3Threshold > 0)
                ? _levelConfig.star3Threshold : GameConstants.STAR_3_THRESHOLD;
            int t2 = (_levelConfig != null && _levelConfig.star2Threshold > 0)
                ? _levelConfig.star2Threshold : GameConstants.STAR_2_THRESHOLD;
            int t1 = (_levelConfig != null && _levelConfig.star1Threshold > 0)
                ? _levelConfig.star1Threshold : GameConstants.STAR_1_THRESHOLD;

            if (score >= t3) return 3;
            if (score >= t2) return 2;
            if (score >= t1) return 1;
            return 0;
        }

        #endregion

        #region Public API

        /// <summary>
        /// Resets and restarts the challenge (free retry).
        /// </summary>
        public void ResetAndRestart()
        {
            _isChallengeActive = false;
            CleanupSubscriptions();

            if (_gridController != null)
            {
                TileType[] recipe = _recipeIngredients;
                _gridController.GridPopulator = (gridData) =>
                {
                    var defaultBasket = BuildDefaultBasket(recipe);
                    KitchenGridGenerator.GenerateKitchenGrid(gridData, defaultBasket, recipe);
                };
            }

            InitializeChallenge();
        }

        /// <summary>
        /// Force ends the challenge (for testing/debug).
        /// </summary>
        public void ForceEndChallenge()
        {
            EndChallenge(MamieChallengeEndReason.Manual);
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// Builds a default basket for the pregenerated grid (equal amounts of each recipe ingredient).
        /// </summary>
        private Dictionary<TileType, int> BuildDefaultBasket(TileType[] recipe)
        {
            var basket = new Dictionary<TileType, int>();
            foreach (var ingredient in recipe)
            {
                basket[ingredient] = GameConstants.MARKET_CAP_PER_INGREDIENT;
            }
            return basket;
        }

        private GridView GetGridView()
        {
            return _gridController.GridView;
        }

        private TilePoolManager GetTilePoolManager()
        {
            return _gridController.PoolManager;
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

        private void LogDebug(string message)
        {
            if (_enableDebugLogs)
            {
                Debug.Log($"[MamieChallengeManager] {message}");
            }
        }

        #endregion
    }
}
