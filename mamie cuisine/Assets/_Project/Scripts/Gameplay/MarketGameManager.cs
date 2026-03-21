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

        // Power-up
        private IPowerUp _equippedPowerUp;

        // State
        private bool _isMarketActive;
        private bool _isProcessingCascade;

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
        /// Sets the equipped power-up before initialization.
        /// Called by LevelFlowManager after PowerUpSelection phase.
        /// </summary>
        public void SetEquippedPowerUp(IPowerUp powerUp)
        {
            _equippedPowerUp = powerUp;
        }

        private void Start()
        {
            if (_autoInitialize) InitializeMarket();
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
                _activeBonusUIObject.SendMessage("ConfigureSlots", slotsConfig,
                    SendMessageOptions.DontRequireReceiver);
            }
            else
            {
                Debug.LogWarning("[MarketGameManager] PowerUpSlotsHUD not found. Run 'Mamie Cuisine > Setup PowerUp Slots HUD' in Editor.");
            }

            // Subscribe to basket events
            _basketManager.OnBasketFull += OnBasketFull;

            // Subscribe to budget events
            _budgetManager.OnBudgetDepleted += OnBudgetDepleted;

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

                // Subscribe to swap events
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
        }

        /// <summary>
        /// Called after a successful swap. Consumes a move and processes cascades.
        /// </summary>
        public void OnSwapComplete(Vector2Int posA, Vector2Int posB)
        {
            if (_isProcessingCascade)
            {
                // BUGFIX: If already processing, unlock input to prevent permanent lock.
                // PerformSwap() locked input but won't unlock if we return early.
                _gridController.UnlockInput();
                return;
            }

            // Sprint 19: Consume one move per valid swap
            _budgetManager.ConsumeMove();

            // Spend cauris proportionally to moves consumed
            if (_caurisBudget > 0 && _maxMovesForCauris > 0)
            {
                int movesConsumed = _maxMovesForCauris - _budgetManager.GetBudgetInt();
                int expectedTotal = (_caurisBudget * movesConsumed) / _maxMovesForCauris;
                int toSpend = expectedTotal - _caurisSpentTotal;
                if (toSpend > 0)
                {
                    CaurisManager.Spend(toSpend, "MarketMove");
                    _caurisSpentTotal += toSpend;
                    Debug.Log($"[MarketGameManager] Cauris spent: -{toSpend} (total spent: {_caurisSpentTotal}/{_caurisBudget})");
                }
            }
            else
            {
                Debug.LogWarning($"[MarketGameManager] Per-move spending SKIPPED: caurisBudget={_caurisBudget}, maxMoves={_maxMovesForCauris}");
            }

            // Publish budget change event for HUD
            GameEvents.Publish(new GameEvents.MarketBudgetChangedEvent
            {
                RemainingBudget = _budgetManager.GetBudgetInt(),
                StartingBudget = Mathf.RoundToInt(_budgetManager.MaxBudget),
                NormalizedRemaining = _budgetManager.GetBudgetPercent()
            });

            // If moves exhausted, BudgetManager fires OnBudgetDepleted → EndMarket.
            // Don't start cascade processing if market just ended.
            if (!_isMarketActive) return;

            StartCoroutine(ProcessSwapCascades());
        }

        /// <summary>
        /// Processes all cascades after a swap.
        /// </summary>
        private IEnumerator ProcessSwapCascades()
        {
            _isProcessingCascade = true;

            // Lock input during cascade processing (queues will buffer swipes)
            _gridController.LockInput();

            // Process cascades (destroy → gravity → spawn → repeat)
            yield return StartCoroutine(_cascadeController.ProcessCascades());

            _isProcessingCascade = false;

            // Unlock input and process any queued swipes
            _gridController.UnlockInput();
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

        private void OnActivePowerUpClicked()
        {
            if (_equippedPowerUp == null || !_isMarketActive) return;

            if (_equippedPowerUp.RequiresTargeting)
            {
                _gridController.EnterTargetingMode(
                    _equippedPowerUp.TargetCount,
                    OnTargetingComplete);

                Debug.Log($"[MarketGameManager] Entering targeting mode for {_equippedPowerUp.DisplayName} ({_equippedPowerUp.TargetCount} target(s))");
            }
            else
            {
                var context = BuildMarketPowerUpContext();
                bool activated = _equippedPowerUp.Activate(context);

                if (activated)
                {
                    Debug.Log($"[MarketGameManager] Activated power-up: {_equippedPowerUp.DisplayName}");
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
                }
            }
        }

        private void OnTargetingComplete(Vector2Int[] targets)
        {
            if (_equippedPowerUp == null) return;

            var context = BuildMarketPowerUpContext();
            bool activated = _equippedPowerUp.ActivateWithTargets(context, targets);

            if (activated)
            {
                Debug.Log($"[MarketGameManager] Targeting power-up {_equippedPowerUp.DisplayName} applied on {targets.Length} target(s).");
                UpdateActivationUI();

                // Sync visual state based on power-up type
                if (_equippedPowerUp.PowerUpType == PowerUpType.Pilon)
                {
                    // Pilon: destroy tile view, then cascade
                    StartCoroutine(PilonPostActivation(targets[0]));
                }
                else if (_equippedPowerUp.PowerUpType == PowerUpType.MainDeMamie && targets.Length >= 2)
                {
                    // MainDeMamie: animate swap, then cascade
                    StartCoroutine(MainDeMamiePostActivation(targets[0], targets[1]));
                }
                else
                {
                    StartCoroutine(ProcessSwapCascades());
                }
            }
        }

        private IEnumerator PilonPostActivation(Vector2Int pos)
        {
            var coroutine = _gridController.DestroyTileView(pos);
            if (coroutine != null)
                yield return coroutine;
            yield return StartCoroutine(ProcessSwapCascades());
        }

        private IEnumerator MainDeMamiePostActivation(Vector2Int posA, Vector2Int posB)
        {
            yield return StartCoroutine(_gridController.SwapTileViews(posA, posB));
            yield return StartCoroutine(ProcessSwapCascades());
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
                BudgetManager = _budgetManager,
                BasketManager = _basketManager
            };
        }

        private void UpdateActivationUI()
        {
            if (_activeBonusUIObject != null && _equippedPowerUp != null)
            {
                _activeBonusUIObject.SendMessage("UpdateSlotUses",
                    new int[] { 0, _equippedPowerUp.RemainingUses },
                    SendMessageOptions.DontRequireReceiver);
            }
        }

        private PowerUpSlotsConfig BuildSlotsConfig()
        {
            var config = new PowerUpSlotsConfig { Slots = new SlotData[4] };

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

            return config;
        }

        private static string GetPowerUpDescription(Data.PowerUpType type)
        {
            return type switch
            {
                Data.PowerUpType.PoussePousse => $"+{Utils.GameConstants.POUSSE_POUSSE_BONUS_SECONDS} moves!",
                Data.PowerUpType.PanierDAvance => "+1 de chaque ingredient!",
                Data.PowerUpType.OeilDeMamie => "Montre le meilleur coup",
                Data.PowerUpType.Pilon => "Detruit 1 tuile au choix",
                Data.PowerUpType.MainDeMamie => "Echange 2 tuiles",
                _ => $"{Data.PowerUpTypeHelper.GetDisplayName(type)} actif!"
            };
        }

        #endregion

        private void OnBasketFull()
        {
            Debug.Log("[MarketGameManager] Basket full! Ending market...");
            EndMarket(MarketEndReason.BasketFull);
        }

        private void OnBudgetDepleted()
        {
            Debug.Log("[MarketGameManager] Moves exhausted! Ending market...");
            EndMarket(MarketEndReason.BudgetDepleted);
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
                _gridController.LockInput();

            Debug.Log($"[MarketGameManager] Market ended: {reason}");
            Debug.Log(_basketManager.GetSummary());

            GameEvents.Publish(new GameEvents.StageEndedEvent
            {
                StageType = "Market",
                IsSuccess = reason == MarketEndReason.BasketFull
            });

            ShowRecapScreen(reason);
            OnMarketEnded?.Invoke(reason);
        }

        private void ShowRecapScreen(MarketEndReason reason)
        {
            if (_recapScreen != null)
            {
                _recapScreen.SetActive(true);
                var recapData = new MarketRecapData(_basketManager, reason);
                _recapScreen.SendMessage("ShowRecap", recapData, SendMessageOptions.DontRequireReceiver);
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

            if (_basketManager != null)
                _basketManager.OnBasketFull -= OnBasketFull;

            if (_budgetManager != null)
            {
                _budgetManager.OnBudgetDepleted -= OnBudgetDepleted;
                _budgetManager.StopCountdown();
            }

            if (_cascadeController != null)
            {
                _cascadeController.OnTilesDestroyed -= OnTilesDestroyed;
                _cascadeController.OnCascadeComplete -= OnCascadeComplete;
            }

            if (_gridController != null)
                _gridController.OnValidSwapComplete -= OnSwapComplete;

            _equippedPowerUp?.OnStageEnd();
            _equippedPowerUp = null;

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

            if (_budgetManager != null)
                _budgetManager.OnBudgetDepleted -= OnBudgetDepleted;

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

        public MarketRecapData(BasketManager basketManager, MarketEndReason endReason)
        {
            BasketManager = basketManager;
            EndReason = endReason;
        }
    }
}
