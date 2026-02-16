using System.Collections;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Main orchestrator for the Market phase gameplay.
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

        [Header("Market Settings")]
        [SerializeField] private bool _autoInitialize = true;
        [SerializeField] private float _startingBudget = 100f; // Cauris
        [SerializeField] private int _numTileTypes = 3;

        // Recipe-specific ingredient types for the market grid
        private TileType[] _recipeIngredients;

        // Core systems
        private CascadeController _cascadeController;
        private BasketManager _basketManager;
        private BudgetManager _budgetManager;

        // Power-up
        private IPowerUp _equippedPowerUp;

        // State
        private bool _isMarketActive;
        private bool _isProcessingCascade;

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
        /// Call this before InitializeMarket() when _autoInitialize is false.
        /// </summary>
        public void ConfigureFromLevel(float budget, int tileTypes, TileType[] recipeIngredients = null)
        {
            // Disable auto-initialize so Start() doesn't run InitializeMarket()
            // before LevelFlowManager has finished configuring everything.
            _autoInitialize = false;

            _startingBudget = budget;
            _numTileTypes = tileTypes;
            _recipeIngredients = recipeIngredients;

            // Set up grid populator to use recipe-specific ingredients.
            // This must happen before the section is activated so GridController.Start()
            // uses the correct ingredient types instead of the first N by index.
            if (_gridController != null && _recipeIngredients != null && _recipeIngredients.Length > 0)
            {
                TileType[] recipe = _recipeIngredients;
                _gridController.GridPopulator = (gridData) =>
                {
                    GridGenerator.FillGrid(gridData, recipe);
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
            // Required because GridController.Start() only runs once in Unity's lifecycle,
            // so on level transitions the grid must be explicitly refreshed.
            if (_gridController != null)
            {
                _gridController.RefreshGrid();
            }

            // Create managers
            _basketManager = new BasketManager();
            _budgetManager = new BudgetManager();

            // Initialize budget
            _budgetManager.Initialize(_startingBudget);

            // Apply passive power-up (e.g. Pousse-pousse adds time, Panier d'avance pre-collects)
            if (_equippedPowerUp != null && _equippedPowerUp.IsPassive)
            {
                var context = new PowerUpContext
                {
                    GridController = _gridController,
                    GridData = _gridController != null ? _gridController.GridData : null,
                    BudgetManager = _budgetManager,
                    BasketManager = _basketManager
                };
                _equippedPowerUp.Apply(context);
                Debug.Log($"[MarketGameManager] Applied passive power-up: {_equippedPowerUp.DisplayName}");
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

            // Initialize UI (using GetComponent to avoid assembly dependency)
            if (_basketUIObject != null)
            {
                // Use reflection-style access to avoid UI assembly reference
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
        /// Starts the market phase (begins budget countdown).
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

            // Update budget countdown
            _budgetManager.UpdateCountdown(Time.deltaTime);
        }

        /// <summary>
        /// Called after a successful swap. Processes cascades and collects ingredients.
        /// </summary>
        public void OnSwapComplete(Vector2Int posA, Vector2Int posB)
        {
            if (_isProcessingCascade) return;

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
        /// Collects ingredients into the basket.
        /// </summary>
        private void OnTilesDestroyed(System.Collections.Generic.List<Match> matches, int cascadeMultiplier)
        {
            foreach (var match in matches)
            {
                if (match.Tiles == null || match.Tiles.Count == 0) continue;

                // Publish match event for SFX/haptics
                GameEvents.Publish(new GameEvents.MatchDetectedEvent
                {
                    MatchType = match.Type.ToString(),
                    TileCount = match.Tiles.Count,
                    IsRecipeMatch = false // Market doesn't have recipe matches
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

            Debug.Log($"[MarketGameManager] Cascade x{cascadeMultiplier}: Collected from {matches.Count} matches. Basket: {_basketManager.GetTotalCount()}/24");
        }

        /// <summary>
        /// Calculates the average world position of all tiles in a match.
        /// Used as the spawn point for flying icon animations.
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
        /// Adds time bonus to budget.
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

            // Only give bonus for cascades of 3+ iterations.
            // On a 3-type grid, cascades of 2 are extremely common (almost every swap),
            // making the budget never deplete if we reward at 2+.
            if (totalCascades > 2)
            {
                _budgetManager.AddCascadeBonus(totalCascades);
                Debug.Log($"[MarketGameManager] Cascade bonus: x{totalCascades}");
            }
        }

        /// <summary>
        /// Called when the basket reaches 24 total ingredients.
        /// Ends the market immediately.
        /// </summary>
        private void OnBasketFull()
        {
            Debug.Log("[MarketGameManager] Basket full! Ending market...");
            EndMarket(MarketEndReason.BasketFull);
        }

        /// <summary>
        /// Called when the budget reaches 0.
        /// Ends the market immediately.
        /// </summary>
        private void OnBudgetDepleted()
        {
            Debug.Log("[MarketGameManager] Budget depleted! Ending market...");
            EndMarket(MarketEndReason.BudgetDepleted);
        }

        /// <summary>
        /// Ends the market phase and shows the recap screen.
        /// </summary>
        private void EndMarket(MarketEndReason reason)
        {
            if (!_isMarketActive) return;

            _isMarketActive = false;
            _budgetManager.StopCountdown();

            // Lock grid to prevent further swipes during recap
            if (_gridController != null)
                _gridController.LockInput();

            Debug.Log($"[MarketGameManager] Market ended: {reason}");
            Debug.Log(_basketManager.GetSummary());

            GameEvents.Publish(new GameEvents.StageEndedEvent
            {
                StageType = "Market",
                IsSuccess = reason == MarketEndReason.BasketFull
            });

            // Show recap screen
            ShowRecapScreen(reason);

            OnMarketEnded?.Invoke(reason);
        }

        /// <summary>
        /// Shows the recap screen with basket contents.
        /// </summary>
        private void ShowRecapScreen(MarketEndReason reason)
        {
            if (_recapScreen != null)
            {
                _recapScreen.SetActive(true);

                // Create data holder and send via message to avoid UI assembly dependency
                var recapData = new MarketRecapData(_basketManager, reason);
                _recapScreen.SendMessage("ShowRecap", recapData, SendMessageOptions.DontRequireReceiver);
            }
        }

        /// <summary>
        /// Manually triggers market end (for testing/debugging).
        /// </summary>
        public void ForceEndMarket()
        {
            EndMarket(MarketEndReason.Manual);
        }

        /// <summary>
        /// Cleans up all subscriptions and resets managers so the market can be re-initialized.
        /// Call this before ConfigureFromLevel() + InitializeMarket() on retry.
        /// </summary>
        public void ResetMarket()
        {
            _isMarketActive = false;
            _isProcessingCascade = false;

            // Unsubscribe from basket events
            if (_basketManager != null)
            {
                _basketManager.OnBasketFull -= OnBasketFull;
            }

            // Unsubscribe from budget events
            if (_budgetManager != null)
            {
                _budgetManager.OnBudgetDepleted -= OnBudgetDepleted;
                _budgetManager.StopCountdown();
            }

            // Unsubscribe from cascade events
            if (_cascadeController != null)
            {
                _cascadeController.OnTilesDestroyed -= OnTilesDestroyed;
                _cascadeController.OnCascadeComplete -= OnCascadeComplete;
            }

            // Unsubscribe from grid events
            if (_gridController != null)
            {
                _gridController.OnValidSwapComplete -= OnSwapComplete;
            }

            // Clean up power-up
            _equippedPowerUp?.OnStageEnd();
            _equippedPowerUp = null;

            // Clear grid populator and recipe ingredients
            _recipeIngredients = null;
            if (_gridController != null)
                _gridController.GridPopulator = null;

            // Null out managers so InitializeMarket() creates fresh instances
            _basketManager = null;
            _budgetManager = null;
            _cascadeController = null;

            // Hide recap screen
            if (_recapScreen != null)
                _recapScreen.SetActive(false);

            Debug.Log("[MarketGameManager] Market reset. Ready for re-initialization.");
        }

        // Helper methods to access GridController components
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
            // GravitySystem is created internally by GridController
            // We need to expose it or create it here
            // For now, create a new one (not ideal, but works for prototype)
            var gravity = new GravitySystem(
                _gridController.GridData,
                GetGridView(),
                GetTilePoolManager()
            );

            // Pass recipe ingredients so gravity spawns the correct types
            if (_recipeIngredients != null && _recipeIngredients.Length > 0)
            {
                gravity.RecipeIngredients = _recipeIngredients;
            }
            else
            {
                gravity.NumTileTypes = _numTileTypes;
            }

            return gravity;
        }

        private void OnDestroy()
        {
            if (_basketManager != null)
            {
                _basketManager.OnBasketFull -= OnBasketFull;
            }

            if (_budgetManager != null)
            {
                _budgetManager.OnBudgetDepleted -= OnBudgetDepleted;
            }

            if (_cascadeController != null)
            {
                _cascadeController.OnTilesDestroyed -= OnTilesDestroyed;
                _cascadeController.OnCascadeComplete -= OnCascadeComplete;
            }

            if (_gridController != null)
            {
                _gridController.OnValidSwapComplete -= OnSwapComplete;
            }
        }
    }

    /// <summary>
    /// Reason why the market phase ended.
    /// </summary>
    public enum MarketEndReason
    {
        BudgetDepleted,  // Budget reached 0
        BasketFull,      // Collected 24 ingredients
        Manual           // Forced end (testing)
    }

    /// <summary>
    /// Data holder for flying icon animation.
    /// Used to pass data via SendMessage to IngredientFlyAnimator (avoids UI assembly dependency).
    /// </summary>
    public class FlyingIconData
    {
        public string IngredientName;
        public Vector3 WorldPosition;
        public int Count;
    }

    /// <summary>
    /// Data holder for market recap display.
    /// Used to pass data to UI without assembly dependency.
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
