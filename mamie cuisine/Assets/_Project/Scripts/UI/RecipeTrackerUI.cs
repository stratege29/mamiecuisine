using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Utils;
using DG.Tweening;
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
        [SerializeField] private TextMeshProUGUI _dishCounterText;
        [SerializeField] private TextMeshProUGUI _dishNameText;

        [Header("Dish Display")]
        [SerializeField] [Tooltip("Image displaying the dish icon/sprite")]
        private Image _dishIcon;

        /// <summary>
        /// The current recipe's finished-dish sprite. Used by DishRevealTransition
        /// to animate the dish emerging from the marmite when the kitchen is won.
        /// Returns null if the tracker hasn't been initialized yet.
        /// </summary>
        public Sprite CurrentDishSprite => _dishIcon != null ? _dishIcon.sprite : null;

        [Header("Animation")]
        [SerializeField] private float _punchStrength = 0.3f;
        [SerializeField] private float _punchDuration  = 0.35f;

        #endregion

        #region Private State

        private int   _targetCount;
        private Tween _punchTween;

        #endregion

        #region Unity Lifecycle

        private void Awake() { }

        private void Start()
        {
            GameEvents.Subscribe<GameEvents.DishProducedEvent>(OnDishProduced);
        }

        private void OnDestroy()
        {
            _punchTween?.Kill();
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
            Initialize(recipeIngredients, dishName, targetCount, null);
        }

        /// <summary>
        /// Initializes the recipe tracker with recipe data and an optional dish sprite.
        /// </summary>
        public void Initialize(TileType[] recipeIngredients, string dishName, int targetCount, Sprite dishSprite)
        {
            _targetCount = targetCount;

            // Set dish name (kept for backwards compat, but header now shows this)
            if (_dishNameText != null)
                _dishNameText.text = dishName;

            // Hide counter in recipe panel — dish count is now shown in the header
            if (_dishCounterText != null)
                _dishCounterText.gameObject.SetActive(false);

            // Set ingredient icon sprites (or fallback to color)
            if (recipeIngredients != null && recipeIngredients.Length >= 3)
            {
                SetIconSprite(_ingredientIcon0, recipeIngredients[0]);
                SetIconSprite(_ingredientIcon1, recipeIngredients[1]);
                SetIconSprite(_ingredientIcon2, recipeIngredients[2]);
            }

            // Set dish icon sprite if available
            if (_dishIcon != null && dishSprite != null)
            {
                _dishIcon.sprite = dishSprite;
                _dishIcon.color = Color.white;
                _dishIcon.gameObject.SetActive(true);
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
            Sprite dishSprite = args.Length >= 4 ? args[3] as Sprite : null;

            Initialize(recipeIngredients, dishName, targetCount, dishSprite);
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
        /// DOTween punch-scale animation on the counter text when a dish is produced.
        /// </summary>
        private void StartPunchAnimation()
        {
            if (_dishCounterText == null) return;

            _punchTween?.Kill();
            _dishCounterText.transform.localScale = Vector3.one;
            _punchTween = _dishCounterText.transform
                .DOPunchScale(Vector3.one * _punchStrength, _punchDuration, 1, 0.5f)
                .SetAutoKill(true);
        }

        #endregion
    }
}
