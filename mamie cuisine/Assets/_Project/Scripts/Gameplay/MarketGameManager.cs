using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Economy;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Main orchestrator for the Market phase gameplay.
    /// Sprint 19: Move-based budget, caisse obstacles, parasite ingredients.
    /// Manages the lifecycle: initialization → active gameplay → market end.
    /// Coordinates: GridController, CascadeController, BasketManager, BudgetManager.
    /// </summary>
    public class MarketGameManager : MonoBehaviour
    {
        [Header("Core Systems")]
        [SerializeField] private GridController _gridController;

        [Header("UI")]
        [SerializeField] private GameObject _basketUIObject;
        [SerializeField] private GameObject _budgetUIObject;
        [SerializeField] private GameObject _recapScreen;
        [SerializeField] private GameObject _flyAnimatorObject;
        [SerializeField] private GameObject _activeBonusUIObject;
        [SerializeField] private GameObject _midGamePopupObject;

        [Header("Market Settings")]
        [SerializeField] private bool _autoInitialize = true;
        [SerializeField] private float _startingBudget = 25f; // Moves (Sprint 19)
        [SerializeField] private int _numTileTypes = 3;

        // Recipe-specific ingredient types for the market grid
        private TileType[] _recipeIngredients;

        // Sprint 19: Parasite ingredients (non-recipe types that dilute the grid)
        private TileType[] _parasiteIngredients;

        // Sprint 19: Caisse obstacles config
        private int _caisseCount;
        private int _caisseHealth = 1;

        // Core systems
        private CascadeController _cascadeController;
        private BasketManager _basketManager;
        private BudgetManager _budgetManager;

        // Power-ups (4 unified slots, no legendaries)
        private IPowerUp[] _equippedPowerUps = new IPowerUp[Utils.GameConstants.POWERUP_SLOT_COUNT];

        // Deadlock
        private int _shuffleCount;
        private bool _hasUsedFreeShuffle;

        // State
        private bool _isMarketActive;
        private bool _isProcessingCascade;

        // Input lock owners (see GridController.LockInput)
        private const string PauseLock = "Market.Pause";
        private const string TutorialLock = "Market.Tutorial";
        private const string CascadeLock = "Market.Cascade";
        private const string MidGamePopupLock = "Market.MidGamePopup";
        private const string EndedLock = "Market.Ended";

        // Deferred recap: when market ends mid-cascade, defer showing recap until cascade completes
        private bool _pendingRecap;
        private MarketEndReason _pendingRecapReason;

        // Per-move cauris spending
        private int _caurisBudget;
        private int _caurisSpentTotal;
        private int _maxMovesForCauris;

        public bool IsMarketActive => _isMarketActive;
        public BasketManager BasketManager => _basketManager;
        public BudgetManager BudgetManager => _budgetManager;

        public System.Action<MarketEndReason> OnMarketEnded;
        public System.Action OnRecapContinueClicked;

        /// <summary>
        /// Sets the equipped power-ups before initialization (4 unified slots, no legendaries).
        /// Called by LevelFlowManager after PowerUpSelection phase.
        /// </summary>
        public void SetEquippedPowerUps(IPowerUp[] powerUps)
        {
            for (int i = 0; i < _equippedPowerUps.Length; i++)
                _equippedPowerUps[i] = (powerUps != null && i < powerUps.Length) ? powerUps[i] : null;
        }

        private void Start()
        {
            if (_autoInitialize) InitializeMarket();
        }

        private bool _tutorialPaused;

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.PauseStateChangedEvent>(OnPauseStateChanged);
            GameEvents.Subscribe<GameEvents.TutorialPauseEvent>(OnTutorialPause);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.PauseStateChangedEvent>(OnPauseStateChanged);
            GameEvents.Unsubscribe<GameEvents.TutorialPauseEvent>(OnTutorialPause);
        }

        private void OnPauseStateChanged(GameEvents.PauseStateChangedEvent evt)
        {
            if (!_isMarketActive) return;

            if (evt.IsPaused)
            {
                if (_gridController != null) _gridController.LockInput(PauseLock);
            }
            else
            {
                if (_gridController != null) _gridController.UnlockInput(PauseLock);
            }
        }

        private void OnTutorialPause(GameEvents.TutorialPauseEvent evt)
        {
            _tutorialPaused = evt.IsPaused;

            if (!_isMarketActive) return;

            if (evt.IsPaused)
            {
                if (_gridController != null) _gridController.LockInput(TutorialLock);
            }
            else
            {
                if (_gridController != null) _gridController.UnlockInput(TutorialLock);
            }
        }

        /// <summary>
        /// Configures market parameters from an external LevelFlowManager before initialization.
        /// Sprint 19: accepts moves, caisses, and parasites.
        /// Call this before InitializeMarket() when _autoInitialize is false.
        /// </summary>
        public void ConfigureFromLevel(float moves, int tileTypes, TileType[] recipeIngredients = null,
            TileType[] parasiteIngredients = null, int caisseCount = 0, int caisseHealth = 1,
            int caurisBudget = 0)
        {
            // Disable auto-initialize so Start() doesn't run InitializeMarket()
            // before LevelFlowManager has finished configuring everything.
            _autoInitialize = false;

            _startingBudget = moves;
            _numTileTypes = tileTypes;
            _recipeIngredients = recipeIngredients;
            _parasiteIngredients = parasiteIngredients;
            _caisseCount = caisseCount;
            _caisseHealth = Mathf.Max(1, caisseHealth);

            // Per-move cauris spending setup
            _caurisBudget = caurisBudget;
            _caurisSpentTotal = 0;
            _maxMovesForCauris = Mathf.RoundToInt(moves);
            Debug.Log($"[MarketGameManager] ConfigureFromLevel: caurisBudget={_caurisBudget}, maxMoves={_maxMovesForCauris}, caurisPerMove≈{(_maxMovesForCauris > 0 ? _caurisBudget / _maxMovesForCauris : 0)}");

            // Set up grid populator to use recipe + parasite ingredients.
            if (_gridController != null && _recipeIngredients != null && _recipeIngredients.Length > 0)
            {
                TileType[] recipe = _recipeIngredients;
                TileType[] parasites = _parasiteIngredients;
                int caisses = _caisseCount;
                int health = _caisseHealth;

                _gridController.GridPopulator = (gridData) =>
                {
                    // Place caisses FIRST on empty grid (PlaceCaisses skips occupied cells)
                    if (caisses > 0)
                    {
                        GridGenerator.PlaceCaisses(gridData, caisses, health);
                    }

                    // Then fill remaining cells with recipe + parasite types
                    // (FillGrid/FillGridWithParasites skip cells occupied by blockers)
                    if (parasites != null && parasites.Length > 0)
                    {
                        GridGenerator.FillGridWithParasites(gridData, recipe, parasites,
                            Utils.GameConstants.MARKET_PARASITE_RATIO);
                    }
                    else
                    {
                        GridGenerator.FillGrid(gridData, recipe);
                    }
                };
            }
        }

        /// <summary>
        /// Initializes all market systems and starts the market phase.
        /// </summary>
        public void InitializeMarket()
        {
            Debug.Log("[MarketGameManager] Initializing market...");

            // Regenerate grid with current GridPopulator (set by ConfigureFromLevel).
            if (_gridController != null)
            {
                _gridController.RefreshGrid();
            }

            // Ensure fly animator exists for basket fly-in animation
            EnsureFlyAnimator();

            // Create managers
            _basketManager = new BasketManager();
            _budgetManager = new BudgetManager();

            // Initialize budget (now move-based)
            _budgetManager.Initialize(_startingBudget);

            // All power-ups are now player-activated via slot tap (no auto-apply)

            // Configure power-up slots HUD (4 slots at bottom of grid)
            if (_activeBonusUIObject == null)
            {
                _activeBonusUIObject = FindPowerUpSlotsHUDInParent("MarketHud");
            }

            if (_activeBonusUIObject != null)
            {
                var slotsConfig = BuildSlotsConfig();
                int filled = 0;
                for (int i = 0; i < slotsConfig.Slots.Length; i++)
                    if (slotsConfig.Slots[i]?.Icon != null) filled++;
                Debug.Log($"[MarketGameManager] Configuring PowerUpSlotsHUD on '{_activeBonusUIObject.name}': {filled} slots with icons, {slotsConfig.Slots.Length} total");

                _activeBonusUIObject.SendMessage("ConfigureSlots", slotsConfig,
                    SendMessageOptions.DontRequireReceiver);
            }
            else
            {
                Debug.LogWarning("[MarketGameManager] PowerUpSlotsHUD not found. Run 'Mamie Cuisine > Setup PowerUp Slots HUD' in Editor.");
            }

            // Subscribe to basket events
            _basketManager.OnBasketFull += OnBasketFull;

            // Budget depletion no longer ends the market — basket full is the only end condition.

            // Create cascade controller
            if (_gridController != null)
            {
                _cascadeController = new CascadeController(
                    _gridController.GridData,
                    GetGridView(),
                    GetTilePoolManager(),
                    GetGravitySystem()
                );

                // Subscribe to cascade events
                _cascadeController.OnTilesDestroyed += OnTilesDestroyed;
                _cascadeController.OnCascadeComplete += OnCascadeComplete;

                // Unsubscribe first to prevent handler accumulation across levels
                // (EndMarket does not unsubscribe, so without this, each level
                // adds another handler → duplicate cascade processing → grid corruption)
                _gridController.OnValidSwapComplete -= OnSwapComplete;
                _gridController.OnValidSwapComplete += OnSwapComplete;
            }

            // Initialize UI (using SendMessage to avoid assembly dependency)
            if (_basketUIObject != null)
            {
                _basketUIObject.SendMessage("Initialize", _basketManager, SendMessageOptions.DontRequireReceiver);
            }

            if (_budgetUIObject != null)
            {
                _budgetUIObject.SendMessage("Initialize", _budgetManager, SendMessageOptions.DontRequireReceiver);
            }

            // Hide recap screen
            if (_recapScreen != null)
                _recapScreen.SetActive(false);

            // Start market
            StartMarket();
        }

        /// <summary>
        /// Starts the market phase.
        /// </summary>
        private void StartMarket()
        {
            _isMarketActive = true;
            _budgetManager.StartCountdown();

            GameEvents.Publish(new GameEvents.StageStartedEvent
            {
                StageType = "Market"
            });

            Debug.Log("[MarketGameManager] Market started!");
        }

        private void Update()
        {
            if (!_isMarketActive || _budgetManager == null) return;

            // Move-based: UpdateCountdown is a no-op but kept for API compatibility
            _budgetManager.UpdateCountdown(Time.deltaTime);

            // Tick timed power-ups each frame
            for (int i = 0; i < _equippedPowerUps.Length; i++)
            {
                if (_equippedPowerUps[i] != null && _equippedPowerUps[i].IsActive)
                    _equippedPowerUps[i].Update(Time.deltaTime);
            }
        }

        /// <summary>
        /// Called after a successful swap. Consumes a move and processes cascades.
        /// </summary>
        public void OnSwapComplete(Vector2Int posA, Vector2Int posB)
        {
            Debug.Log($"[MarketGameManager] OnSwapComplete({posA}, {posB}). _isProcessingCascade={_isProcessingCascade}, _isMarketActive={_isMarketActive}");
            if (_isProcessingCascade)
            {
                // A cascade is already mutating the grid — drop this swap's
                // follow-up. PerformSwap released its own input lock and the
                // cascade keeps its own token, so no unlock is needed here
                // (the old unconditional UnlockInput let the player swipe
                // during cascades).
                return;
            }

            // No moves consumed — market ends only when basket is full.
            // Cauris are spent per swap proportionally to the cauris budget,
            // with two guards the old code lacked:
            //  - per-swap cost is at least 1 (integer division made any level
            //    with budget < moves completely free while still paying the
            //    full victory reward);
            //  - total spend is capped at the level's budget (swaps are
            //    unlimited, so spending was unbounded and could silently
            //    drain the player's whole wallet).
            if (_caurisBudget > 0 && _maxMovesForCauris > 0)
            {
                int perSwap = Mathf.Max(1, _caurisBudget / _maxMovesForCauris);
                int remainingBudget = _caurisBudget - _caurisSpentTotal;
                int toSpend = Mathf.Min(perSwap, remainingBudget);
                if (toSpend > 0 && CaurisManager.Spend(toSpend, "MarketSwap"))
                {
                    _caurisSpentTotal += toSpend;
                    Debug.Log($"[MarketGameManager] Cauris spent: -{toSpend} ({_caurisSpentTotal}/{_caurisBudget})");
                }
            }

            // If the player swapped against a SpecialTile, queue its activation.
            // The special now sits at one of the swapped positions (or both, if combo).
            QueueSpecialActivationsFromSwap(posA, posB);

            StartCoroutine(ProcessSwapCascades());
        }

        /// <summary>
        /// Inspects the two swapped positions for SpecialTiles and queues them
        /// for activation on the next cascade pass. Handles single and combo cases.
        /// </summary>
        private void QueueSpecialActivationsFromSwap(Vector2Int posA, Vector2Int posB)
        {
            if (_gridController == null || _cascadeController == null) return;

            var grid = _gridController.GridData;
            if (grid == null) return;

            var tileA = grid.GetTile(posA.x, posA.y) as SpecialTile;
            var tileB = grid.GetTile(posB.x, posB.y) as SpecialTile;

            if (tileA != null && tileB != null)
            {
                // Combo: both swapped tiles are specials. Detonate at posB (the
                // destination of the player's drag) for predictable VFX framing.
                _cascadeController.QueueComboActivation(tileA, tileB, posB);
            }
            else if (tileA != null)
            {
                _cascadeController.QueueExternalActivation(tileA);
            }
            else if (tileB != null)
            {
                _cascadeController.QueueExternalActivation(tileB);
            }
        }

        /// <summary>
        /// Processes all cascades after a swap.
        /// </summary>
        private IEnumerator ProcessSwapCascades()
        {
            _isProcessingCascade = true;

            // Lock input during cascade processing (queues will buffer swipes)
            _gridController.LockInput(CascadeLock);

            try
            {
                // Process cascades (destroy → gravity → spawn → repeat)
                yield return StartCoroutine(_cascadeController.ProcessCascades());
            }
            finally
            {
                _isProcessingCascade = false;
            }

            // If market ended mid-cascade (e.g. basket full), show the deferred recap now
            if (_pendingRecap)
            {
                _pendingRecap = false;
                Debug.Log("[MarketGameManager] Cascade finished — showing deferred recap screen.");
                _gridController.UnlockInput(CascadeLock);
                ShowRecapScreen(_pendingRecapReason);
                yield break; // Market is over (EndMarket holds its own lock)
            }

            // Deadlock detection after cascades
            if (_isMarketActive && _gridController != null &&
                !MatchDetector.HasAnyValidMove(_gridController.GridData))
            {
                Debug.Log("[MarketGameManager] Deadlock detected! Shuffling...");
                yield return StartCoroutine(ResolveMarketDeadlock());
            }

            // Release only this cascade's token; pause/tutorial/popup owners keep theirs
            _gridController.UnlockInput(CascadeLock);
        }

        /// <summary>
        /// Cascade coroutine specific to Louche de Mamie activation.
        /// Same as ProcessSwapCascades but with diagnostic logging to trace
        /// post-shuffle grid state and deadlock detection.
        /// </summary>
        private IEnumerator ProcessLoucheCascade()
        {
            _isProcessingCascade = true;
            _gridController.LockInput(CascadeLock);

            // Log pre-cascade match count
            var preMatches = MatchDetector.FindAllMatches(_gridController.GridData);
            Debug.Log($"[MarketGameManager] Louche cascade START: {preMatches.Count} matches found on grid.");

            // Re-invalidate since FindAllMatches just cached
            MatchDetector.MarkAllDirty();

            // Disable Caisse spawning during Louche cascade — the Louche is meant
            // to help the player, not flood the grid with more blockers.
            float savedCaisseRatio = _cascadeController.Gravity.CaisseSpawnRatio;
            _cascadeController.Gravity.CaisseSpawnRatio = 0f;

            try
            {
                yield return StartCoroutine(_cascadeController.ProcessCascades());
            }
            finally
            {
                _isProcessingCascade = false;
                _cascadeController.Gravity.CaisseSpawnRatio = savedCaisseRatio;
            }

            // If market ended mid-cascade (e.g. basket full), show the deferred recap now
            if (_pendingRecap)
            {
                _pendingRecap = false;
                Debug.Log("[MarketGameManager] Louche cascade finished — showing deferred recap screen.");
                ShowRecapScreen(_pendingRecapReason);
                yield break;
            }

            // Log post-cascade grid state
            MatchDetector.MarkAllDirty(); // Ensure fresh scan for deadlock check
            bool hasValidMove = MatchDetector.HasAnyValidMove(_gridController.GridData);

            // Log the first valid move so we can verify visually
            if (hasValidMove)
            {
                var grid = _gridController.GridData;
                bool found = false;
                for (int c = 0; c < grid.Cols && !found; c++)
                {
                    for (int r = 0; r < grid.Rows && !found; r++)
                    {
                        var tile = grid.GetTile(c, r);
                        if (tile == null || !tile.CanMatch()) continue;
                        var tObj = tile as Tile;
                        if (tObj != null && tObj.IsBlocker) continue;
                        // Check right
                        if (c + 1 < grid.Cols)
                        {
                            var rt = grid.GetTile(c + 1, r);
                            if (rt != null && rt.CanMatch() && MatchDetector.WouldCreateMatch(grid, new Vector2Int(c, r), new Vector2Int(c + 1, r)))
                            {
                                Debug.Log($"[MarketGameManager] Louche cascade END: hasValidMove=True — e.g. swap ({c},{r})↔({c+1},{r})");
                                found = true;
                            }
                        }
                        // Check up
                        if (!found && r + 1 < grid.Rows)
                        {
                            var ut = grid.GetTile(c, r + 1);
                            if (ut != null && ut.CanMatch() && MatchDetector.WouldCreateMatch(grid, new Vector2Int(c, r), new Vector2Int(c, r + 1)))
                            {
                                Debug.Log($"[MarketGameManager] Louche cascade END: hasValidMove=True — e.g. swap ({c},{r})↔({c},{r+1})");
                                found = true;
                            }
                        }
                    }
                }
            }
            else
            {
                Debug.Log($"[MarketGameManager] Louche cascade END: hasValidMove=False");
            }

            if (_isMarketActive && _gridController != null && !hasValidMove)
            {
                Debug.Log("[MarketGameManager] Post-Louche deadlock detected! Shuffling...");
                yield return StartCoroutine(ResolveMarketDeadlock());
            }

            // Safety: reset IsMatched on all surviving tiles to prevent stale flags
            // from blocking swap validation after the Louche cascade.
            if (_gridController != null)
            {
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

                // Debug: dump grid + sprite state to detect data/view desync
                var sb = new System.Text.StringBuilder();
                sb.AppendLine("[MarketGameManager] POST-LOUCHE GRID (data vs view):");
                var gv = _gridController.GridView;
                for (int r = grid.Rows - 1; r >= 0; r--)
                {
                    sb.Append($"  R{r}: ");
                    for (int c = 0; c < grid.Cols; c++)
                    {
                        var matchable = grid.GetTile(c, r);
                        var v = gv != null ? gv.GetTileViewAt(new UnityEngine.Vector2Int(c, r)) : null;
                        string dataType;
                        if (matchable is Tile tData)
                            dataType = tData.Type.ToString();
                        else if (matchable is SpecialTile sp)
                            dataType = $"Special:{sp.SpecialType}";
                        else
                            dataType = "null";
                        string viewType = v != null ? v.TileType.ToString() : "noView";
                        // SpecialTile companion views use TileType like "Explosion" — match loosely
                        bool isSynced = dataType == viewType
                            || (matchable is SpecialTile s2 && viewType == s2.SpecialType.ToString());
                        if (!isSynced)
                            sb.Append($"[!!{dataType}/{viewType}] ");
                        else
                            sb.Append($"[{dataType}] ");
                    }
                    sb.AppendLine();
                }
                Debug.Log(sb.ToString());
            }

            _gridController.UnlockInput(CascadeLock);
        }

        /// <summary>
        /// Called when tiles are destroyed in a cascade.
        /// Collects ingredients into the basket and damages adjacent caisses.
        /// </summary>
        private void OnTilesDestroyed(List<Match> matches, int cascadeMultiplier)
        {
            // Sprint 19: Collect positions of destroyed tiles for caisse damage
            var destroyedPositions = new HashSet<Vector2Int>();

            foreach (var match in matches)
            {
                if (match.Tiles == null || match.Tiles.Count == 0) continue;

                // Collect destroyed positions
                foreach (var tile in match.Tiles)
                {
                    if (tile != null)
                        destroyedPositions.Add(tile.GridPosition);
                }

                // Build positions array for VFX
                var positions = new Vector2Int[match.Tiles.Count];
                for (int i = 0; i < match.Tiles.Count; i++)
                    positions[i] = match.Tiles[i].GridPosition;

                // Publish match event for SFX/haptics/VFX
                Vector3 matchCenter = CalculateMatchCenter(match);
                GameEvents.Publish(new GameEvents.MatchDetectedEvent
                {
                    MatchType = match.Type.ToString(),
                    TileCount = match.Tiles.Count,
                    MatchedPositions = positions,
                    WorldCenter = matchCenter,
                    IsRecipeMatch = false
                });

                // Collect FIRST so the basket row is created (needed for fly target position)
                string ingredientName = match.Tiles[0].TileType;
                int bonusAmount = SpecialTileFactory.GetIngredientBonusForMatch(match.Type);
                _basketManager.CollectFromMatch(match);

                // THEN spawn fly-to-basket animation (row now exists as target)
                if (_flyAnimatorObject != null)
                {
                    Vector3 center = CalculateMatchCenter(match);
                    var data = new FlyingIconData
                    {
                        IngredientName = ingredientName,
                        WorldPosition = center,
                        Count = bonusAmount
                    };
                    _flyAnimatorObject.SendMessage("SpawnFlyingIcons", data, SendMessageOptions.DontRequireReceiver);
                }
            }

            // Sprint 19: Damage caisses adjacent to destroyed tiles
            DamageAdjacentCaisses(destroyedPositions);

            Debug.Log($"[MarketGameManager] Cascade x{cascadeMultiplier}: Collected from {matches.Count} matches. Basket: {_basketManager.GetTotalCount()}/24");
        }

        /// <summary>
        /// Sprint 19: Damages caisses that are orthogonally adjacent to any destroyed tile.
        /// If a caisse's health reaches 0, it is removed from the grid.
        /// </summary>
        private void DamageAdjacentCaisses(HashSet<Vector2Int> destroyedPositions)
        {
            if (_gridController == null || _gridController.GridData == null) return;

            var gridData = _gridController.GridData;
            var gridView = GetGridView();
            var damagedCaisses = new HashSet<Vector2Int>();

            Vector2Int[] directions = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

            foreach (var pos in destroyedPositions)
            {
                foreach (var dir in directions)
                {
                    var adjacent = pos + dir;
                    if (!gridData.IsValidPosition(adjacent)) continue;
                    if (damagedCaisses.Contains(adjacent)) continue;

                    var tile = gridData.GetTile(adjacent.x, adjacent.y) as Tile;
                    if (tile == null || !tile.IsCaisse) continue;

                    damagedCaisses.Add(adjacent);
                    bool destroyed = tile.DamageCaisse();

                    if (destroyed)
                    {
                        // Remove caisse from grid
                        gridData.ClearTile(adjacent.x, adjacent.y);

                        // Remove view
                        var view = gridView.GetTileViewAt(adjacent);
                        if (view != null)
                        {
                            gridView.RemoveTileViewAt(adjacent);
                            GetTilePoolManager().ReleaseTile(view);
                        }

                        Debug.Log($"[MarketGameManager] Caisse destroyed at {adjacent}");

                        GameEvents.Publish(new GameEvents.MatchDetectedEvent
                        {
                            MatchType = "CaisseDestroyed",
                            TileCount = 1,
                            MatchedPositions = new[] { adjacent },
                            WorldCenter = GetGridView().GridToWorldPosition(adjacent),
                            IsRecipeMatch = false
                        });
                    }
                    else
                    {
                        Debug.Log($"[MarketGameManager] Caisse damaged at {adjacent}. Health: {tile.CaisseHealth}");
                        // TODO: Update caisse sprite to show damage (cracked texture)
                    }
                }
            }
        }

        /// <summary>
        /// Calculates the average world position of all tiles in a match.
        /// </summary>
        private Vector3 CalculateMatchCenter(Match match)
        {
            if (match.Tiles == null || match.Tiles.Count == 0)
                return Vector3.zero;

            var gridView = GetGridView();
            Vector3 sum = Vector3.zero;
            int count = 0;

            foreach (var tile in match.Tiles)
            {
                if (tile != null)
                {
                    sum += gridView.GridToWorldPosition(tile.GridPosition);
                    count++;
                }
            }

            return count > 0 ? sum / count : Vector3.zero;
        }

        /// <summary>
        /// Called when all cascades complete.
        /// Sprint 19: No more cascade bonuses (move-based budget).
        /// </summary>
        private void OnCascadeComplete(int totalCascades)
        {
            // Publish cascade event for SFX/haptics
            if (totalCascades >= 2)
            {
                GameEvents.Publish(new GameEvents.CascadeComboEvent
                {
                    CascadeDepth = totalCascades,
                    IsMegaCombo = totalCascades >= 5
                });
            }

            // Sprint 19: No cascade bonus for move-based budget.
            // Cascades are free - that's the reward (more tiles cleared per move).
        }

        #region Power-Up Activation

        /// <summary>Currently activated slot index (for targeting callbacks).</summary>
        private int _activeSlotIndex = -1;

        private void OnPowerUpSlotClicked(int slotIndex)
        {
            if (!_isMarketActive || _isProcessingCascade || slotIndex < 0 || slotIndex >= _equippedPowerUps.Length) return;

            var powerUp = _equippedPowerUps[slotIndex];
            if (powerUp == null) return;

            if (powerUp.RequiresTargeting)
            {
                _activeSlotIndex = slotIndex;
                _gridController.EnterTargetingMode(
                    powerUp.TargetCount,
                    OnTargetingComplete);

                Debug.Log($"[MarketGameManager] Entering targeting mode for {powerUp.DisplayName} (slot {slotIndex}, {powerUp.TargetCount} target(s))");
            }
            else
            {
                var context = BuildMarketPowerUpContext();
                bool activated = powerUp.Activate(context);

                if (activated)
                {
                    Debug.Log($"[MarketGameManager] Activated power-up: {powerUp.DisplayName} (slot {slotIndex})");
                    UpdateActivationUI();

                    // Highlight tiles for hint power-ups (Oeil de Mamie)
                    if (powerUp.PowerUpType == PowerUpType.OeilDeMamie && _gridController != null)
                    {
                        var bestMove = OeilDeMamieEffect.GetLastHighlightPositions();
                        if (bestMove != null)
                        {
                            _gridController.HighlightTiles(bestMove, GameConstants.OEIL_DE_MAMIE_HIGHLIGHT_DURATION);
                        }
                    }

                    // Refresh sprites after CoupDePouceDeMamie special tile spawns
                    if (powerUp.PowerUpType == PowerUpType.CoupDePouceDeMamie && _gridController != null)
                    {
                        _gridController.RefreshAllTileSprites();
                    }

                    // Refresh sprites after LoucheDeMamie shuffle, then cascade
                    // the pre-existing matches the shuffle guaranteed on the grid.
                    // Without this, matches sit unprocessed and WouldCreateMatch
                    // only checks swap positions, so all swaps appear invalid.
                    if (powerUp.PowerUpType == PowerUpType.LoucheDeMamie && _gridController != null)
                    {
                        // Force-invalidate all MatchDetector caches so the cascade
                        // does a fresh full scan instead of using the stale cache
                        // left by LoucheDeMamieEffect.Activate()'s FindAllMatches call.
                        MatchDetector.MarkAllDirty();
                        _gridController.RefreshAllTileSprites();
                        StartCoroutine(ProcessLoucheCascade());
                    }
                }
            }
        }

        private void OnTargetingComplete(Vector2Int[] targets)
        {
            if (_activeSlotIndex < 0 || _activeSlotIndex >= _equippedPowerUps.Length) return;

            var powerUp = _equippedPowerUps[_activeSlotIndex];
            if (powerUp == null) return;

            var context = BuildMarketPowerUpContext();
            bool activated = powerUp.ActivateWithTargets(context, targets);

            if (activated)
            {
                Debug.Log($"[MarketGameManager] Targeting power-up {powerUp.DisplayName} (slot {_activeSlotIndex}) applied on {targets.Length} target(s).");
                UpdateActivationUI();

                // Sync visual state based on power-up type
                if (powerUp.PowerUpType == PowerUpType.PilonDestructeur)
                {
                    // PilonDestructeur: destroy tile view, then cascade
                    StartCoroutine(PilonPostActivation(targets[0]));
                }
                else
                {
                    StartCoroutine(ProcessSwapCascades());
                }
            }

            _activeSlotIndex = -1;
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
            yield return StartCoroutine(ProcessSwapCascades());
        }

        private IEnumerator MainDeMamiePostActivation(Vector2Int posA, Vector2Int posB)
        {
            yield return StartCoroutine(_gridController.SwapTileViews(posA, posB));
            yield return StartCoroutine(ProcessSwapCascades());
        }

        /// <summary>
        /// Finds the best IngredientFlyAnimator in the scene.
        /// Prefers one under the MarketHud canvas with a wired BasketUI.
        /// </summary>
        private void EnsureFlyAnimator()
        {
            // Search all IngredientFlyAnimator components (including inactive objects)
            var allGOs = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            MonoBehaviour bestCandidate = null;
            MonoBehaviour fallback = null;

            foreach (var mb in allGOs)
            {
                if (mb.GetType().Name != "IngredientFlyAnimator") continue;

                // Prefer the one under MarketHud canvas (properly wired)
                Transform parent = mb.transform.parent;
                while (parent != null)
                {
                    if (parent.name.Contains("MarketHud") || parent.name.Contains("Hud"))
                    {
                        bestCandidate = mb;
                        break;
                    }
                    parent = parent.parent;
                }

                if (bestCandidate != null) break;
                if (fallback == null) fallback = mb;
            }

            var chosen = bestCandidate ?? fallback;
            if (chosen != null)
            {
                _flyAnimatorObject = chosen.gameObject;
                Debug.Log($"[MarketGameManager] Using IngredientFlyAnimator on '{chosen.gameObject.name}' (parent: {chosen.transform.parent?.name ?? "root"}).");
            }
            else
            {
                Debug.LogWarning("[MarketGameManager] IngredientFlyAnimator not found in scene. Fly-in animation disabled.");
            }
        }

        private GameObject FindPowerUpSlotsHUDInParent(string canvasNamePrefix)
        {
            var allTransforms = FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var rt in allTransforms)
            {
                if (rt.name != "PowerUpSlotsHUD" && rt.name != "PowerUpSlotsBar") continue;

                Transform parent = rt.parent;
                while (parent != null)
                {
                    if (parent.name.Contains(canvasNamePrefix))
                    {
                        Debug.Log($"[MarketGameManager] Auto-found PowerUpSlotsHUD under {parent.name}.");
                        return rt.gameObject;
                    }
                    parent = parent.parent;
                }
            }
            return null;
        }

        private PowerUpContext BuildMarketPowerUpContext()
        {
            return new PowerUpContext
            {
                GridController = _gridController,
                GridData = _gridController != null ? _gridController.GridData : null,
                GridView = _gridController != null ? _gridController.GetComponent<GridView>() : null,
                BudgetManager = _budgetManager,
                BasketManager = _basketManager,
                CurrentStageType = "Market"
            };
        }

        private void UpdateActivationUI()
        {
            if (_activeBonusUIObject == null) return;

            // Clear depleted powerups so slots revert to empty
            for (int i = 0; i < _equippedPowerUps.Length; i++)
            {
                if (_equippedPowerUps[i] != null && _equippedPowerUps[i].RemainingUses <= 0)
                    _equippedPowerUps[i] = null;
            }

            // Full reconfigure so depleted slots become purchasable empty
            var slotsConfig = BuildSlotsConfig();
            _activeBonusUIObject.SendMessage("ConfigureSlots", slotsConfig,
                SendMessageOptions.DontRequireReceiver);
        }

        private PowerUpSlotsConfig BuildSlotsConfig()
        {
            var config = new PowerUpSlotsConfig { Slots = new SlotData[Utils.GameConstants.POWERUP_SLOT_COUNT] };

            for (int i = 0; i < _equippedPowerUps.Length; i++)
            {
                if (_equippedPowerUps[i] != null)
                {
                    var pu = _equippedPowerUps[i];
                    int slotIdx = i;
                    config.Slots[i] = new SlotData
                    {
                        Name = pu.DisplayName,
                        Icon = Data.PowerUpTypeHelper.GetIcon(pu.PowerUpType),
                        MaxUses = pu.RemainingUses,
                        IsActive = pu.RemainingUses > 0,
                        OnTap = () => OnPowerUpSlotClicked(slotIdx),
                        EffectDescription = Data.PowerUpTypeHelper.GetDescription(pu.PowerUpType),
                        BackgroundColor = Data.PowerUpTypeHelper.GetSlotBackgroundColor(pu.PowerUpType)
                    };
                }
                else
                {
                    int slotIdx = i;
                    config.Slots[i] = new SlotData { OnEmptySlotTap = (idx) => OnEmptySlotTapped(slotIdx) };
                }
            }

            return config;
        }

        private static string GetPowerUpDescription(Data.PowerUpType type)
        {
            return Data.PowerUpTypeHelper.GetDescription(type);
        }

        #endregion

        #region Mid-Game Power-Up Purchase

        /// <summary>
        /// Called when the player taps an empty power-up slot during gameplay.
        /// Pauses the market, shows the purchase popup, and resumes on close.
        /// </summary>
        private void OnEmptySlotTapped(int slotIndex)
        {
            if (!_isMarketActive || _isProcessingCascade) return;

            Debug.Log($"[MarketGameManager] Empty slot {slotIndex} tapped. Opening mid-game popup...");

            // Find or auto-create the popup
            if (_midGamePopupObject == null)
                _midGamePopupObject = FindMidGamePopupInParent("MarketHud");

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
                Debug.LogWarning("[MarketGameManager] Cannot create MidGamePowerUpPopup — no Canvas found.");
                return;
            }

            // Lock input ONLY after popup is confirmed available
            if (_gridController != null) _gridController.LockInput(MidGamePopupLock);

            var popup = _midGamePopupObject.GetComponent<MonoBehaviour>();
            if (popup == null)
            {
                Debug.LogError("[MarketGameManager] MidGamePowerUpPopupUI component missing on popup object!");
                if (_gridController != null) _gridController.UnlockInput(MidGamePopupLock);
                return;
            }

            // Activate first — SendMessage doesn't work on inactive GameObjects
            _midGamePopupObject.SetActive(true);

            var args = new MidGamePopupArgs("Market", slotIndex, OnMidGamePurchaseComplete, OnMidGamePopupClosed);
            _midGamePopupObject.SendMessage("Show", args, SendMessageOptions.DontRequireReceiver);

            Debug.Log($"[MarketGameManager] Mid-game popup opened for slot {slotIndex}");
        }

        private void OnMidGamePurchaseComplete(Data.PowerUpType type, int slotIndex)
        {
            // Create and equip the purchased power-up
            var newPowerUp = PowerUpFactory.Create(type);
            if (newPowerUp == null) return;

            if (slotIndex >= 0 && slotIndex < _equippedPowerUps.Length)
                _equippedPowerUps[slotIndex] = newPowerUp;

            // Reconfigure HUD to show the newly equipped power-up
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

            Debug.Log($"[MarketGameManager] Mid-game equipped: {newPowerUp.DisplayName} (slot {slotIndex})");
        }

        private void OnMidGamePopupClosed()
        {
            // Release only this popup's token; other owners keep theirs
            if (_gridController != null)
                _gridController.UnlockInput(MidGamePopupLock);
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

        /// <summary>
        /// Resolves a market deadlock by shuffling all movable tiles.
        /// Free first shuffle (Coup de Main de Mamie), then paid shuffles up to max.
        /// </summary>
        private IEnumerator ResolveMarketDeadlock()
        {
            bool resolved = false;
            int maxAttempts = GameConstants.DEADLOCK_MAX_SHUFFLES + 1; // +1 for free shuffle

            while (!resolved && _isMarketActive)
            {
                bool isFreeShuffle = GameConstants.DEADLOCK_FREE_FIRST_SHUFFLE && !_hasUsedFreeShuffle;

                if (!isFreeShuffle && _shuffleCount >= GameConstants.DEADLOCK_MAX_SHUFFLES)
                {
                    Debug.LogWarning("[MarketGameManager] Max shuffles exhausted. Ending market.");
                    EndMarket(MarketEndReason.Manual);
                    yield break;
                }

                if (isFreeShuffle)
                {
                    _hasUsedFreeShuffle = true;
                    Debug.Log("[MarketGameManager] Free shuffle (Coup de Main de Mamie!)");
                }
                else
                {
                    _shuffleCount++;
                    Debug.Log($"[MarketGameManager] Paid shuffle {_shuffleCount}/{GameConstants.DEADLOCK_MAX_SHUFFLES}");
                }

                // Publish event for SFX/UI
                GameEvents.Publish(new GameEvents.DeadlockShuffleEvent
                {
                    ShuffleCount = _shuffleCount,
                    MaxShuffles = GameConstants.DEADLOCK_MAX_SHUFFLES,
                    IsFreeShuffle = isFreeShuffle,
                    IsLastChance = !isFreeShuffle && _shuffleCount >= GameConstants.DEADLOCK_MAX_SHUFFLES
                });

                // Shuffle all movable tiles
                ShuffleMarketGrid(_gridController.GridData);
                MatchDetector.MarkAllDirty(); // Full grid shuffle invalidates all caches
                _gridController.RefreshAllTileSprites();

                // Brief pause for visual feedback
                yield return new WaitForSeconds(GameConstants.DEADLOCK_SHUFFLE_DURATION);

                resolved = MatchDetector.HasAnyValidMove(_gridController.GridData);

                if (!resolved)
                    Debug.LogWarning("[MarketGameManager] Still deadlocked after shuffle.");
            }

            if (resolved)
                Debug.Log("[MarketGameManager] Deadlock resolved!");
        }

        /// <summary>
        /// Fisher-Yates shuffle of all movable (non-blocker) tiles on the grid.
        /// Does not inject new tiles, only rearranges existing ones.
        /// </summary>
        private static void ShuffleMarketGrid(GridData grid)
        {
            var tiles = new List<Tile>();
            var positions = new List<Vector2Int>();

            for (int col = 0; col < grid.Cols; col++)
            {
                for (int row = 0; row < grid.Rows; row++)
                {
                    var tile = grid.GetTile(col, row) as Tile;
                    if (tile == null) continue;
                    if (tile.IsBlocker) continue;

                    tiles.Add(tile);
                    positions.Add(new Vector2Int(col, row));
                }
            }

            if (tiles.Count <= 1) return;

            // Fisher-Yates shuffle of tile list
            for (int i = tiles.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                var temp = tiles[i];
                tiles[i] = tiles[j];
                tiles[j] = temp;
            }

            // Write shuffled tiles back to grid
            for (int i = 0; i < positions.Count; i++)
            {
                var pos = positions[i];
                tiles[i].GridPosition = pos;
                grid.SetTile(pos.x, pos.y, tiles[i]);
            }

            Debug.Log($"[MarketGameManager] Shuffled {tiles.Count} tiles across {positions.Count} positions.");
        }

        private void OnBasketFull()
        {
            Debug.Log("[MarketGameManager] Basket full! Ending market...");
            EndMarket(MarketEndReason.BasketFull);
        }

        private void EndMarket(MarketEndReason reason)
        {
            if (!_isMarketActive) return;

            _isMarketActive = false;
            _budgetManager.StopCountdown();

            if (_gridController != null && _gridController.IsTargetingMode)
                _gridController.ExitTargetingMode();

            if (_activeBonusUIObject != null)
                _activeBonusUIObject.SendMessage("HideAll", null, SendMessageOptions.DontRequireReceiver);

            if (_gridController != null)
            {
                _gridController.LockInput(EndedLock);
                _gridController.OnValidSwapComplete -= OnSwapComplete;
            }

            // Check if we're mid-cascade BEFORE resetting the flag
            bool wasCascading = _isProcessingCascade;
            _isProcessingCascade = false;

            // Stop ongoing cascades so they don't continue over the recap screen
            if (_cascadeController != null)
                _cascadeController.AbortCascades();

            Debug.Log($"[MarketGameManager] Market ended: {reason}. wasCascading={wasCascading}");
            Debug.Log(_basketManager.GetSummary());

            GameEvents.Publish(new GameEvents.StageEndedEvent
            {
                StageType = "Market",
                IsSuccess = reason == MarketEndReason.BasketFull
            });

            // If a cascade coroutine is still running, defer showing the recap
            // until the coroutine finishes. Otherwise the recap UI can be hidden
            // by ongoing gravity/spawn visuals or UnlockInput() calls.
            if (wasCascading)
            {
                Debug.Log("[MarketGameManager] Cascade in progress — deferring recap screen.");
                _pendingRecap = true;
                _pendingRecapReason = reason;
            }
            else
            {
                ShowRecapScreen(reason);
            }
            OnMarketEnded?.Invoke(reason);
        }

        private void ShowRecapScreen(MarketEndReason reason)
        {
            if (_recapScreen != null)
            {
                Debug.Log("[MarketGameManager] Showing recap screen...");

                // Re-enable parent CanvasGroups if hidden by HideGameplayCanvases()
                // (UICanvas CanvasGroup gets alpha=0, blocksRaycasts=false when map shows)
                // Walk ALL parents, not just the closest one (recap screen itself has a CG too)
                var parentCGs = _recapScreen.GetComponentsInParent<CanvasGroup>(true);
                foreach (var cg in parentCGs)
                {
                    if (cg.gameObject == _recapScreen) continue; // skip self
                    if (cg.alpha < 0.01f)
                    {
                        cg.alpha = 1f;
                        cg.blocksRaycasts = true;
                        Debug.Log($"[MarketGameManager] Re-enabled parent CanvasGroup '{cg.gameObject.name}'");
                    }
                }

                // Also re-enable parent Canvas component if disabled
                var parentCanvas = _recapScreen.GetComponentInParent<Canvas>(true);
                if (parentCanvas != null)
                {
                    if (!parentCanvas.enabled)
                    {
                        parentCanvas.enabled = true;
                        Debug.Log($"[MarketGameManager] Re-enabled parent Canvas '{parentCanvas.gameObject.name}'");
                    }
                    // Ensure parent canvas renders above gameplay
                    parentCanvas.sortingOrder = Mathf.Max(parentCanvas.sortingOrder, 90);
                }

                // Re-enable GraphicRaycaster on parent if disabled
                var parentRaycaster = _recapScreen.GetComponentInParent<GraphicRaycaster>(true);
                if (parentRaycaster != null && !parentRaycaster.enabled)
                {
                    parentRaycaster.enabled = true;
                    Debug.Log($"[MarketGameManager] Re-enabled parent GraphicRaycaster '{parentRaycaster.gameObject.name}'");
                }

                _recapScreen.SetActive(true);
                // Build recipe ingredient name list for recap UI
                List<string> recipeNames = null;
                if (_recipeIngredients != null && _recipeIngredients.Length > 0)
                {
                    recipeNames = new List<string>();
                    foreach (var ri in _recipeIngredients)
                        recipeNames.Add(ri.ToString());
                }
                var recapData = new MarketRecapData(_basketManager, reason, recipeNames);
                _recapScreen.SendMessage("ShowRecap", recapData, SendMessageOptions.DontRequireReceiver);
            }
            else
            {
                // No recap screen assigned — skip directly to continue callback
                Debug.LogWarning("[MarketGameManager] _recapScreen is NULL. Skipping recap, invoking OnRecapContinueClicked directly.");
                OnRecapContinueClicked?.Invoke();
            }
        }

        public void ForceEndMarket()
        {
            EndMarket(MarketEndReason.Manual);
        }

        public void ResetMarket()
        {
            _isMarketActive = false;
            _isProcessingCascade = false;
            _pendingRecap = false;

            if (_basketManager != null)
                _basketManager.OnBasketFull -= OnBasketFull;

            if (_budgetManager != null)
                _budgetManager.StopCountdown();

            if (_cascadeController != null)
            {
                _cascadeController.OnTilesDestroyed -= OnTilesDestroyed;
                _cascadeController.OnCascadeComplete -= OnCascadeComplete;
            }

            if (_gridController != null)
                _gridController.OnValidSwapComplete -= OnSwapComplete;

            for (int i = 0; i < _equippedPowerUps.Length; i++)
            {
                _equippedPowerUps[i]?.Deactivate();
                _equippedPowerUps[i]?.OnStageEnd();
                _equippedPowerUps[i] = null;
            }

            _shuffleCount = 0;
            _hasUsedFreeShuffle = false;

            _recipeIngredients = null;
            _parasiteIngredients = null;
            _caisseCount = 0;
            _caurisBudget = 0;
            _caurisSpentTotal = 0;
            _maxMovesForCauris = 0;

            if (_gridController != null)
                _gridController.GridPopulator = null;

            _basketManager = null;
            _budgetManager = null;
            _cascadeController = null;

            if (_recapScreen != null)
                _recapScreen.SetActive(false);

            Debug.Log("[MarketGameManager] Market reset. Ready for re-initialization.");
        }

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
            var gravity = new GravitySystem(
                _gridController.GridData,
                _gridController.GridView,
                _gridController.PoolManager
            );

            // Sprint 19: Build combined tile types for gravity spawning (recipe + parasites)
            if (_recipeIngredients != null && _recipeIngredients.Length > 0)
            {
                if (_parasiteIngredients != null && _parasiteIngredients.Length > 0)
                {
                    // Gravity spawns both recipe and parasite types
                    var allTypes = new TileType[_recipeIngredients.Length + _parasiteIngredients.Length];
                    _recipeIngredients.CopyTo(allTypes, 0);
                    _parasiteIngredients.CopyTo(allTypes, _recipeIngredients.Length);
                    gravity.RecipeIngredients = allTypes;
                }
                else
                {
                    gravity.RecipeIngredients = _recipeIngredients;
                }
            }
            else
            {
                gravity.NumTileTypes = _numTileTypes;
            }

            // Configure caisse spawning during gravity refill (same ratio as initial grid)
            if (_caisseCount > 0 && _gridController.GridData != null)
            {
                int totalCells = _gridController.GridData.Cols * _gridController.GridData.Rows;
                gravity.CaisseSpawnRatio = (float)_caisseCount / totalCells;
                gravity.CaisseSpawnHealth = _caisseHealth;
            }

            return gravity;
        }

        private void OnDestroy()
        {
            if (_basketManager != null)
                _basketManager.OnBasketFull -= OnBasketFull;

            if (_cascadeController != null)
            {
                _cascadeController.OnTilesDestroyed -= OnTilesDestroyed;
                _cascadeController.OnCascadeComplete -= OnCascadeComplete;
            }

            if (_gridController != null)
                _gridController.OnValidSwapComplete -= OnSwapComplete;
        }
    }

    /// <summary>
    /// Reason why the market phase ended.
    /// </summary>
    public enum MarketEndReason
    {
        BudgetDepleted,  // Moves exhausted
        BasketFull,      // Collected 24 ingredients
        Manual           // Forced end (testing)
    }

    /// <summary>
    /// Data holder for flying icon animation.
    /// </summary>
    public class FlyingIconData
    {
        public string IngredientName;
        public Vector3 WorldPosition;
        public int Count;
    }

    /// <summary>
    /// Data holder for market recap display.
    /// </summary>
    public class MarketRecapData
    {
        public BasketManager BasketManager { get; set; }
        public MarketEndReason EndReason { get; set; }
        /// <summary>
        /// Recipe ingredient names (e.g. "Tomate", "Viande"). Null if unknown.
        /// Used by recap UI to distinguish recipe ingredients from waste.
        /// </summary>
        public List<string> RecipeIngredients { get; set; }

        public MarketRecapData(BasketManager basketManager, MarketEndReason endReason,
            List<string> recipeIngredients = null)
        {
            BasketManager = basketManager;
            EndReason = endReason;
            RecipeIngredients = recipeIngredients;
        }
    }
}
