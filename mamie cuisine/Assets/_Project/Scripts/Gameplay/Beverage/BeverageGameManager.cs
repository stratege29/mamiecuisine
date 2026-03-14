using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay.Beverage
{
    public class BeverageGameManager : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] private SO_BeverageData _beverageData;

        private FaucetController _faucet;
        private LiquidLevelManager _liquidLevel;
        private RecipeTracker _recipeTracker;
        private IceCubeEffect _iceCubeEffect;
        private BeverageScoringManager _scoring;
        private GridData _gridData;

        private bool _isActive;
        private float _elapsedTime;

        public bool IsActive => _isActive;
        public SO_BeverageData CurrentBeverage => _beverageData;
        public LiquidLevelManager LiquidLevel => _liquidLevel;
        public FaucetController Faucet => _faucet;
        public RecipeTracker Recipe => _recipeTracker;
        public BeverageScoringManager Scoring => _scoring;
        public GridData Grid => _gridData;

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.StageStartedEvent>(OnStageStarted);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.StageStartedEvent>(OnStageStarted);
            _isActive = false;
        }

        private void OnStageStarted(GameEvents.StageStartedEvent evt)
        {
            if (evt.StageType == "Beverage")
            {
                Initialize();
            }
        }

        public void Initialize()
        {
            if (_beverageData == null)
            {
                Debug.LogError("[BeverageGameManager] No beverage data assigned!");
                return;
            }

            var container = _beverageData.container;

            _gridData = BeverageGridAdapter.CreateShapedGrid(container);
            _liquidLevel = new LiquidLevelManager(container.maxRows);
            _faucet = new FaucetController(
                _beverageData.faucetBaseSpeed,
                _beverageData.faucetAcceleration,
                _beverageData.faucetMaxSpeed
            );
            _recipeTracker = new RecipeTracker();
            _recipeTracker.Initialize(_beverageData.ingredients);
            _iceCubeEffect = new IceCubeEffect();
            _scoring = new BeverageScoringManager();
            _scoring.Reset();

            _elapsedTime = 0f;
            _isActive = true;
            Debug.Log($"[BeverageGameManager] Initialized OK: {_beverageData.beverageName}, grid={_gridData != null}, faucet={_faucet != null}");
        }

        public void SetBeverageData(SO_BeverageData data)
        {
            Debug.Log($"[BeverageGameManager] SetBeverageData called: {(data != null ? data.beverageName : "NULL")}");
            _beverageData = data;
        }

        private void Update()
        {
            if (!_isActive || _faucet == null) return;

            _elapsedTime += Time.deltaTime;
            _faucet.Update(Time.deltaTime, _elapsedTime, _liquidLevel);

            if (_liquidLevel.IsOverflowing)
            {
                EndStage(false, 0);
                return;
            }

            if (_recipeTracker.IsRecipeComplete)
            {
                int stars = _scoring.CalculateStars(_liquidLevel.CurrentLevel);
                _scoring.AddRecipeCompleteBonus();

                GameEvents.Publish(new GameEvents.BeverageRecipeCompleteEvent
                {
                    BeverageName = _beverageData.beverageName,
                    LiquidLevelAtCompletion = _liquidLevel.CurrentLevel
                });

                EndStage(true, stars);
            }
        }

        public void OnMatchDetected(TileType matchedType, int matchCount, int cascadeDepth)
        {
            if (!_isActive) return;

            bool isIceCube = TileTypeHelper.IsIceCube(matchedType);
            _scoring.AddMatchScore(matchCount, cascadeDepth, isIceCube);

            if (isIceCube)
            {
                _iceCubeEffect.OnIceCubeMatched(matchCount, _liquidLevel, _faucet);
            }
            else
            {
                _liquidLevel.LowerLevel(GameConstants.BEVERAGE_LIQUID_DROP_PER_MATCH);
            }

            GameEvents.Publish(new GameEvents.BeverageScoreChangedEvent { NewScore = _scoring.TotalScore });
        }

        public void OnSpecialCombo(string specialType)
        {
            if (!_isActive) return;
            _iceCubeEffect.OnSpecialCombo(specialType, _liquidLevel, _faucet);
        }

        public void OnIngredientMatched(TileType type, int count)
        {
            if (!_isActive) return;
            _recipeTracker.OnIngredientMatched(type, count);
        }

        private void EndStage(bool success, int stars)
        {
            _isActive = false;

            GameEvents.Publish(new GameEvents.StageEndedEvent
            {
                StageType = "Beverage",
                IsSuccess = success,
                StarsEarned = stars,
                Score = _scoring.TotalScore
            });
        }
    }
}
