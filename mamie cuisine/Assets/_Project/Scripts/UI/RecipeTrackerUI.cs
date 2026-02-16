using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Gameplay;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Displays the current recipe and dish production progress above the kitchen grid.
    ///
    /// Shows:
    ///   - 3 ingredient icons colored by TileTypeHelper.GetColorForType
    ///   - Dish name label (e.g. "Garba")
    ///   - Dish counter (e.g. "3/5")
    ///
    /// Subscribes to GameEvents.DishProducedEvent to update the counter in real-time.
    /// Plays a punch-scale animation (1.3x -> 1x over 0.3s) on the counter when a dish is produced.
    /// </summary>
    public class RecipeTrackerUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Sprite Config")]
        [SerializeField] private SO_TileSpriteConfig _tileSpriteConfig;

        [Header("Ingredient Icons")]
        [SerializeField] private Image _ingredientIcon0;
        [SerializeField] private Image _ingredientIcon1;
        [SerializeField] private Image _ingredientIcon2;

        [Header("Labels")]
        [SerializeField] private Text _dishCounterText;
        [SerializeField] private Text _dishNameText;

        [Header("Dish Display")]
        [SerializeField] [Tooltip("Image displaying the dish icon/sprite")]
        private Image _dishIcon;

        [Header("Animation")]
        [SerializeField] private float _punchScale = 1.3f;
        [SerializeField] private float _punchDuration = 0.3f;

        #endregion

        #region Private State

        private int _targetCount;
        private bool _isAnimating;
        private float _animTimer;
        private Vector3 _counterOriginalScale;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_dishCounterText != null)
                _counterOriginalScale = _dishCounterText.transform.localScale;
        }

        private void Start()
        {
            GameEvents.Subscribe<GameEvents.DishProducedEvent>(OnDishProduced);
        }

        private void Update()
        {
            if (!_isAnimating) return;

            // Punch scale animation: scale from punchScale back to 1x
            _animTimer += Time.deltaTime;
            float t = _animTimer / _punchDuration;

            if (t >= 1f)
            {
                // Animation complete
                if (_dishCounterText != null)
                    _dishCounterText.transform.localScale = _counterOriginalScale;
                _isAnimating = false;
            }
            else
            {
                // Lerp from punch scale back to original
                float scale = Mathf.Lerp(_punchScale, 1f, t);
                if (_dishCounterText != null)
                    _dishCounterText.transform.localScale = _counterOriginalScale * scale;
            }
        }

        private void OnDestroy()
        {
            GameEvents.Unsubscribe<GameEvents.DishProducedEvent>(OnDishProduced);
        }

        #endregion

        #region Public API

        /// <summary>
        /// Initializes the recipe tracker display with recipe data.
        /// Sets ingredient icon colors and initial counter text.
        /// </summary>
        /// <param name="recipeIngredients">The 3 TileTypes in the recipe.</param>
        /// <param name="dishName">Display name of the dish (e.g. "Garba").</param>
        /// <param name="targetCount">Number of dishes to produce to complete the stage.</param>
        public void Initialize(TileType[] recipeIngredients, string dishName, int targetCount)
        {
            _targetCount = targetCount;

            // Set dish name
            if (_dishNameText != null)
                _dishNameText.text = dishName;

            // Set counter
            if (_dishCounterText != null)
                _dishCounterText.text = $"0/{targetCount}";

            // Set ingredient icon sprites (or fallback to color)
            if (recipeIngredients != null && recipeIngredients.Length >= 3)
            {
                SetIconSprite(_ingredientIcon0, recipeIngredients[0]);
                SetIconSprite(_ingredientIcon1, recipeIngredients[1]);
                SetIconSprite(_ingredientIcon2, recipeIngredients[2]);
            }

            Debug.Log($"[RecipeTrackerUI] Initialized: {dishName} ({targetCount} dishes)");
        }

        /// <summary>
        /// SendMessage-compatible entry point (avoids overload ambiguity).
        /// Receives a single object[] with [TileType[] recipe, string dishName, int targetCount].
        /// </summary>
        public void InitializeFromManager(object[] args)
        {
            if (args == null || args.Length < 3) return;

            var recipeIngredients = args[0] as TileType[];
            string dishName = args[1] as string;
            int targetCount = (int)args[2];

            Initialize(recipeIngredients, dishName, targetCount);
        }

        #endregion

        #region Event Handlers

        /// <summary>
        /// Handles the DishProducedEvent: updates counter text and triggers punch animation.
        /// </summary>
        private void OnDishProduced(GameEvents.DishProducedEvent evt)
        {
            // Update counter text
            if (_dishCounterText != null)
                _dishCounterText.text = $"{evt.TotalProduced}/{evt.TargetCount}";

            // Start punch scale animation
            StartPunchAnimation();
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Sets the sprite of an ingredient icon Image based on TileType.
        /// Uses cooked sprites for kitchen phase. Falls back to color if no sprite found.
        /// </summary>
        private void SetIconSprite(Image icon, TileType type)
        {
            if (icon == null) return;

            if (_tileSpriteConfig != null)
            {
                string key = TileTypeHelper.GetSpriteKey(type, true);
                Sprite sprite = key != null ? _tileSpriteConfig.GetSprite(key) : null;
                if (sprite != null)
                {
                    icon.sprite = sprite;
                    icon.color = Color.white;
                    return;
                }
            }

            // Fallback to color
            icon.color = TileTypeHelper.GetColorForType(type);
        }

        /// <summary>
        /// Starts the punch-scale animation on the counter text.
        /// The counter scales up to punchScale then lerps back to 1x over punchDuration.
        /// </summary>
        private void StartPunchAnimation()
        {
            if (_dishCounterText == null) return;

            _isAnimating = true;
            _animTimer = 0f;

            // Set initial punch scale
            _dishCounterText.transform.localScale = _counterOriginalScale * _punchScale;
        }

        #endregion
    }
}
