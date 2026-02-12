using System.Collections;
using UnityEngine;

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

        [Header("Market Settings")]
        [SerializeField] private float _startingBudget = 100f; // Cauris
        [SerializeField] private int _numTileTypes = 3;

        // Core systems
        private CascadeController _cascadeController;
        private BasketManager _basketManager;
        private BudgetManager _budgetManager;

        // State
        private bool _isMarketActive;
        private bool _isProcessingCascade;

        public bool IsMarketActive => _isMarketActive;
        public BasketManager BasketManager => _basketManager;
        public BudgetManager BudgetManager => _budgetManager;

        private void Start()
        {
            InitializeMarket();
        }

        /// <summary>
        /// Initializes all market systems and starts the market phase.
        /// </summary>
        private void InitializeMarket()
        {
            Debug.Log("[MarketGameManager] Initializing market...");

            // Create managers
            _basketManager = new BasketManager();
            _budgetManager = new BudgetManager();

            // Initialize budget
            _budgetManager.Initialize(_startingBudget);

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

            Debug.Log("[MarketGameManager] Market started!");
        }

        private void Update()
        {
            if (!_isMarketActive) return;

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
            // Collect ingredients from all matches
            foreach (var match in matches)
            {
                _basketManager.CollectFromMatch(match);
            }

            Debug.Log($"[MarketGameManager] Cascade x{cascadeMultiplier}: Collected from {matches.Count} matches");
        }

        /// <summary>
        /// Called when all cascades complete.
        /// Adds time bonus to budget.
        /// </summary>
        private void OnCascadeComplete(int totalCascades)
        {
            if (totalCascades > 1)
            {
                _budgetManager.AddCascadeBonus(totalCascades);
                Debug.Log($"[MarketGameManager] Cascade complete: x{totalCascades}");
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

            Debug.Log($"[MarketGameManager] Market ended: {reason}");
            Debug.Log(_basketManager.GetSummary());

            // Show recap screen
            ShowRecapScreen(reason);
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
            return new GravitySystem(
                _gridController.GridData,
                GetGridView(),
                GetTilePoolManager()
            );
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
