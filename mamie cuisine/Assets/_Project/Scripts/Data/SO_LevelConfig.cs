using System.Collections.Generic;
using UnityEngine;

namespace MamieCuisine.Data
{
    /// <summary>
    /// ScriptableObject containing all configuration for a single level.
    /// Consumed by LevelFlowManager to drive the Intro -> Market -> Kitchen -> Results flow.
    ///
    /// Create one asset per level via: Assets > Create > Mamie Cuisine > Data > Level Config
    /// </summary>
    [CreateAssetMenu(fileName = "Level_001", menuName = "Mamie Cuisine/Data/Level Config")]
    public class SO_LevelConfig : ScriptableObject
    {
        [Header("Level Identity")]
        [Tooltip("Level number (1-based). Displayed in UI and used for session tracking.")]
        public int levelNumber = 1;

        [Tooltip("The dish to cook in this level. References an SO_DishData asset.")]
        public SO_DishData dish;

        [Header("Market Phase")]
        [Tooltip("Starting cauris budget for the market phase. Drains over time.")]
        public float marketBudget = 150f;

        [Header("Kitchen Phase")]
        [Tooltip("Number of dishes the player must produce to win.")]
        public int targetDishes = 5;

        [Tooltip("Starting value of the fire gauge (0 to 100).")]
        public float fireStartValue = 50f;

        [Tooltip("Multiplier applied to fire decay rate. Higher = harder. 1.0 = normal.")]
        public float fireDecayMultiplier = 1f;

        [Tooltip("Base fire decay speed override (units/second). 0 = use GameConstants default (2.0/s). Remote configurable.")]
        public float fireDecaySpeed;

        [Header("Kitchen Fillers")]
        [Tooltip("Active filler names for this level's kitchen grid (e.g. Charbon, Maggi, Eau, Ustensile). Empty = all fillers.")]
        public string[] activeFillerNames;

        [Header("Kitchen Advanced Tuning")]
        [Tooltip("Override ingredient spawn rarity for gravity refill (0-1). 0 = use default (0.20). Higher = more ingredients spawned during gravity.")]
        public float ingredientRarity;

        [Tooltip("Override kitchen grid columns. 0 = use default (6).")]
        public int kitchenCols;

        [Tooltip("Override kitchen grid rows. 0 = use default (7).")]
        public int kitchenRows;

        [Header("Star Thresholds (overrides GameConstants if > 0)")]
        [Tooltip("Score needed for 1 star. 0 = use GameConstants default.")]
        public int star1Threshold;

        [Tooltip("Score needed for 2 stars. 0 = use GameConstants default.")]
        public int star2Threshold;

        [Tooltip("Score needed for 3 stars. 0 = use GameConstants default.")]
        public int star3Threshold;

        [Header("Tutorial")]
        [Tooltip("If true, this level includes tutorial guidance.")]
        public bool isTutorialLevel;

        [Tooltip("Full tutorial steps for this level (market + kitchen phases). Replaces legacy string lists.")]
        public List<TutorialStep> tutorialSteps = new List<TutorialStep>();

        [Tooltip("(Legacy) Tutorial messages shown during the market phase. Use tutorialSteps instead.")]
        public List<string> tutorialMarketMessages = new List<string>();

        [Tooltip("(Legacy) Tutorial messages shown during the kitchen phase. Use tutorialSteps instead.")]
        public List<string> tutorialKitchenMessages = new List<string>();

        [Tooltip("Hardcoded kitchen grid for tutorial levels. One entry per row (top→bottom), comma-separated tile names per column (left→right). " +
                 "Tile names must match TileType enum values (e.g. Poisson, Attieke, Tomate, Charbon, Maggi, Eau, Ustensile, Piment). " +
                 "Row count must equal kitchen grid rows; column count must equal kitchen grid cols. Empty = use procedural generator.")]
        public string[] tutorialKitchenLayout;

        [Header("Market Phase - Sprint 19 Balance")]
        [Tooltip("Number of moves (swaps) allowed at market. 0 = use zone default.")]
        public int marketMoves;

        [Tooltip("Number of caisse obstacles on market grid. 0 = none.")]
        public int marketCaisseCount;

        [Tooltip("Health of each caisse (1 = one adjacent match to break, 2 = two). 0 = use zone default.")]
        public int marketCaisseHealth;

        [Tooltip("Number of parasite ingredient types added to market grid. 0 = none.")]
        public int marketParasiteCount;

        [Header("Difficulty Tuning")]
        [Tooltip("Number of tile types in market grid (fewer = easier). 0 = auto from recipe.")]
        public int marketTileTypes;

        [Tooltip("Skip Mamie challenge stage for this level.")]
        public bool skipMamieChallenge = true;

        [Header("Mamie Challenge (Stage 3)")]
        [Tooltip("The Mamie character for this level's boss challenge.")]
        public SO_MamieData mamie;

        [Tooltip("Type of constraint for the Mamie challenge.")]
        public MamieConstraintType mamieConstraintType = MamieConstraintType.None;

        [Tooltip("Number of obstacle tiles for 'Sans Maggi' constraint.")]
        public int mamieObstacleCount = 5;

        [Tooltip("Maximum moves for 'Commande Speciale' constraint. 0 = unlimited.")]
        public int mamieMoveLimit;

        [Tooltip("Target dishes for the Mamie challenge (overrides targetDishes if > 0).")]
        public int mamieTargetDishes;

        [Tooltip("Fire start value for Mamie challenge (overrides fireStartValue if > 0).")]
        public float mamieFireStartValue;

        [Tooltip("Ingredient names for the Mamie challenge recipe (overrides dish.requiredIngredients if not empty).")]
        public List<string> mamieRecipeOverride = new List<string>();
    }

    /// <summary>
    /// Types of Mamie challenge constraints.
    /// Each constraint modifies the kitchen gameplay in a unique way.
    /// </summary>
    public enum MamieConstraintType
    {
        /// <summary>No constraint (normal kitchen).</summary>
        None = 0,

        /// <summary>"Sans Maggi!" - Obstacle tiles block grid cells.</summary>
        SansMaggi = 1,

        /// <summary>"Vite vite!" - Fire gauge decays 2x faster.</summary>
        ViteVite = 2,

        /// <summary>"Avec les restes" - Very few ingredients, many fillers.</summary>
        AvecLesRestes = 3,

        /// <summary>"Plat VIP" - Recipe requires 4 different ingredients.</summary>
        PlatVIP = 4,

        /// <summary>"Commande speciale" - Limited moves, no fire gauge.</summary>
        CommandeSpeciale = 5,

        /// <summary>"Gout parfait" - Fire must stay in green zone 80% of the time.</summary>
        GoutParfait = 6
    }
}
