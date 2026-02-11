namespace MamieCuisine.Utils
{
    /// <summary>
    /// Central repository for all game constants derived from the GDD.
    /// All balancing values, grid dimensions, timings, and thresholds live here.
    ///
    /// Values that may need server-side override (via Firebase Remote Config)
    /// are marked with a comment. For MVP, all values are hardcoded.
    /// </summary>
    public static class GameConstants
    {
        #region Grid Dimensions

        /// <summary>Number of rows in the market grid.</summary>
        public const int MARKET_ROWS = 8;

        /// <summary>Number of columns in the market grid.</summary>
        public const int MARKET_COLS = 7;

        /// <summary>Total cells in the market grid (56).</summary>
        public const int MARKET_TOTAL_CELLS = MARKET_ROWS * MARKET_COLS;

        /// <summary>Number of rows in the kitchen/Mamie challenge grid.</summary>
        public const int KITCHEN_ROWS = 7;

        /// <summary>Number of columns in the kitchen/Mamie challenge grid.</summary>
        public const int KITCHEN_COLS = 6;

        /// <summary>Total cells in the kitchen grid (42).</summary>
        public const int KITCHEN_TOTAL_CELLS = KITCHEN_ROWS * KITCHEN_COLS;

        #endregion

        #region Tile Types

        /// <summary>Maximum number of different ingredient types in a single level recipe.</summary>
        public const int MAX_RECIPE_INGREDIENTS = 3;

        /// <summary>Maximum number of ingredient types across the entire game.</summary>
        public const int MAX_INGREDIENTS = 7;

        /// <summary>Number of filler types used in the kitchen grid.</summary>
        public const int FILLER_TYPES = 5;

        /// <summary>Ingredient names (for reference; actual data should come from level config).</summary>
        public static readonly string[] INGREDIENT_NAMES = new string[]
        {
            "Tomate",
            "Oignon",
            "Ail",
            "Poisson",
            "Viande",
            "BananePlantain",
            "Attieke"
        };

        /// <summary>Filler names used in the kitchen grid.</summary>
        public static readonly string[] FILLER_NAMES = new string[]
        {
            "Charbon",
            "Maggi",
            "Piment",
            "Eau",
            "Ustensile"
        };

        #endregion

        #region Market Stage

        /// <summary>Number of ingredient slots on the market grid (always 3 per recipe).</summary>
        public const int MARKET_INGREDIENT_SLOTS = 3;

        /// <summary>Maximum units of a single ingredient that can be collected at the market.</summary>
        public const int MARKET_CAP_PER_INGREDIENT = 8;

        /// <summary>Maximum total ingredients collectible at the market.</summary>
        public const int MARKET_CAP_TOTAL = 24;

        /// <summary>Budget drain rate at the market (cauris per second). Remote configurable.</summary>
        public const float MARKET_BUDGET_DRAIN_RATE = 1f;

        #endregion

        #region Market Budgets by Zone (Remote Configurable)

        /// <summary>Market budget for levels 1-10 (Abidjan zone).</summary>
        public const int MARKET_BUDGET_ZONE_1 = 150;

        /// <summary>Market budget for levels 11-20 (Bouake, Yamoussoukro).</summary>
        public const int MARKET_BUDGET_ZONE_2 = 200;

        /// <summary>Market budget for levels 21-30 (Man, Korhogo).</summary>
        public const int MARKET_BUDGET_ZONE_3 = 250;

        /// <summary>Market budget for levels 31+ (advanced).</summary>
        public const int MARKET_BUDGET_ZONE_4 = 300;

        #endregion

        #region Fire Gauge

        /// <summary>Maximum value of the fire gauge.</summary>
        public const float FIRE_MAX = 100f;

        /// <summary>Fire gauge threshold: below this is "Cold/Tepid" zone (danger).</summary>
        public const float FIRE_ZONE_LOW = 33f;

        /// <summary>Fire gauge threshold: above this is "Good/Hot" zone (bonus).</summary>
        public const float FIRE_ZONE_MEDIUM = 66f;

        /// <summary>Fire gauge boost from producing a dish (recipe match).</summary>
        public const float FIRE_BOOST_DISH = 20f;

        /// <summary>Fire gauge boost from matching any filler.</summary>
        public const float FIRE_BOOST_FILLER = 5f;

        /// <summary>Fire gauge boost from matching charbon specifically.</summary>
        public const float FIRE_BOOST_CHARBON = 15f;

        /// <summary>Fire gauge boost from a cascade of 3+ steps.</summary>
        public const float FIRE_BOOST_CASCADE = 10f;

        /// <summary>Seconds of inactivity before fire starts declining.</summary>
        public const float FIRE_INACTIVITY_DELAY = 2f;

        /// <summary>Base fire decay rate per second (increases over time).</summary>
        public const float FIRE_DECAY_BASE_RATE = 2f;

        #endregion

        #region Fire Zone Multipliers

        /// <summary>Score multiplier when fire is in "Cold" zone.</summary>
        public const float FIRE_MULTIPLIER_COLD = 0f;

        /// <summary>Score multiplier when fire is in "Tepid" zone.</summary>
        public const float FIRE_MULTIPLIER_TEPID = 0.5f;

        /// <summary>Score multiplier when fire is in "OK" zone.</summary>
        public const float FIRE_MULTIPLIER_OK = 1f;

        /// <summary>Score multiplier when fire is in "Good" zone.</summary>
        public const float FIRE_MULTIPLIER_GOOD = 2f;

        /// <summary>Score multiplier when fire is in "Hot" zone.</summary>
        public const float FIRE_MULTIPLIER_HOT = 3f;

        #endregion

        #region Scoring

        /// <summary>Base points for producing one dish (before multiplier).</summary>
        public const int BASE_MATCH_SCORE = 100;

        /// <summary>Bonus points for a dish produced by cascade (automatic).</summary>
        public const int CASCADE_DISH_BONUS = 50;

        /// <summary>Points for matching charbon filler.</summary>
        public const int SCORE_CHARBON = 10;

        /// <summary>Points for matching Maggi filler.</summary>
        public const int SCORE_MAGGI = 20;

        /// <summary>Points for matching piment filler.</summary>
        public const int SCORE_PIMENT = 15;

        /// <summary>Points for matching eau filler.</summary>
        public const int SCORE_EAU = 10;

        /// <summary>Points for matching ustensile filler.</summary>
        public const int SCORE_USTENSILE = 5;

        /// <summary>Bonus points for a cascade of 3 steps.</summary>
        public const int COMBO_BONUS_3 = 200;

        /// <summary>Bonus points for a cascade of 5+ steps (DJAKOUADJO!).</summary>
        public const int COMBO_BONUS_5 = 500;

        /// <summary>Mamie challenge global score multiplier.</summary>
        public const float MAMIE_SCORE_MULTIPLIER = 1.5f;

        #endregion

        #region Star Thresholds

        /// <summary>Minimum score for 1 star.</summary>
        public const int STAR_1_THRESHOLD = 1000;

        /// <summary>Minimum score for 2 stars.</summary>
        public const int STAR_2_THRESHOLD = 2500;

        /// <summary>Minimum score for 3 stars.</summary>
        public const int STAR_3_THRESHOLD = 5000;

        #endregion

        #region Animation Timings

        /// <summary>Duration of a tile swap animation (seconds).</summary>
        public const float SWAP_DURATION = 0.25f;

        /// <summary>Duration of a tile disappearance animation (seconds).</summary>
        public const float MATCH_DISAPPEAR_DURATION = 0.15f;

        /// <summary>Delay between cascade steps (seconds).</summary>
        public const float CASCADE_DELAY = 0.15f;

        /// <summary>Speed of tile falling (units per second).</summary>
        public const float TILE_FALL_SPEED = 12f;

        /// <summary>Duration of the dish production celebration animation (seconds).</summary>
        public const float DISH_PRODUCTION_DURATION = 1.0f;

        /// <summary>Duration of the Elan (line clear) effect animation (seconds).</summary>
        public const float ELAN_EFFECT_DURATION = 0.30f;

        /// <summary>Duration of the Explosion (3x3) effect animation (seconds).</summary>
        public const float EXPLOSION_EFFECT_DURATION = 0.35f;

        /// <summary>Duration of the Tornade (color clear) effect animation (seconds).</summary>
        public const float TORNADE_EFFECT_DURATION = 0.50f;

        /// <summary>Duration of a mega-combo (two specials combined) animation (seconds).</summary>
        public const float MEGA_COMBO_DURATION = 0.80f;

        #endregion

        #region Special Tiles

        /// <summary>Elan: clears an entire line (horizontal or vertical). Created by match of 4.</summary>
        public const string ELAN_LINE_CLEAR = "Elan";

        /// <summary>Tornade: clears all tiles of a chosen type. Created by match of 5.</summary>
        public const string TORNADE_COLOR_CLEAR = "Tornade";

        /// <summary>Explosion: clears a 3x3 area. Created by L-shape match.</summary>
        public const string EXPLOSION_3X3 = "Explosion";

        /// <summary>Radius of the explosion effect (3x3 means 1 cell in each direction).</summary>
        public const int EXPLOSION_RADIUS = 1;

        /// <summary>Radius of the eau filler destruction effect (2 cells in each direction).</summary>
        public const int EAU_EFFECT_RADIUS = 2;

        #endregion

        #region Currency and Economy

        /// <summary>Base cauris reward per level completion.</summary>
        public const int CAURIS_PER_LEVEL_BASE = 50;

        /// <summary>Cauris rewarded for completing a full level (all 3 stages).</summary>
        public const int CAURIS_LEVEL_COMPLETE_BONUS = 100;

        /// <summary>Cauris rewarded for beating the Mamie challenge.</summary>
        public const int CAURIS_MAMIE_BONUS = 150;

        /// <summary>Cauris rewarded for replaying a level with 3 stars.</summary>
        public const int CAURIS_REPLAY_3_STARS = 30;

        /// <summary>Starting cauris for new players (welcome gift).</summary>
        public const int CAURIS_WELCOME_GIFT = 500;

        /// <summary>Balance threshold that triggers the "Credit Mamie" safety net.</summary>
        public const int CAURIS_SAFETY_NET_THRESHOLD = 100;

        /// <summary>Amount of cauris given by Credit Mamie (once per day).</summary>
        public const int CAURIS_CREDIT_MAMIE = 200;

        /// <summary>Cauris rewarded for watching a rewarded ad.</summary>
        public const int CAURIS_AD_REWARD = 50;

        #endregion

        #region Power-Up Costs (Remote Configurable)

        /// <summary>Cost of Pousse-Pousse power-up (market: +5 seconds budget).</summary>
        public const int COST_POUSSE_POUSSE = 30;

        /// <summary>Cost of Allume-Feu power-up (kitchen: fire starts in green zone).</summary>
        public const int COST_ALLUME_FEU = 30;

        /// <summary>Cost of Melangeur power-up (kitchen: shuffle all tiles once).</summary>
        public const int COST_MELANGEUR = 40;

        /// <summary>Cost of Oeil de Mamie power-up (hint: highlight best move).</summary>
        public const int COST_OEIL_DE_MAMIE = 25;

        /// <summary>Cost of Panier d'Avance power-up (market: start with 3 ingredients).</summary>
        public const int COST_PANIER_DAVANCE = 50;

        #endregion

        #region Lives System

        /// <summary>Maximum number of lives (cooking energy).</summary>
        public const int MAX_LIVES = 5;

        /// <summary>Time in seconds to regenerate one life (30 minutes).</summary>
        public const float LIFE_REGEN_TIME = 1800f;

        #endregion

        #region Touch and Input

        /// <summary>Minimum swipe distance in points to register as a valid swipe.</summary>
        public const float SWIPE_DEAD_ZONE = 5f;

        /// <summary>Minimum tile size in points for market on budget phones.</summary>
        public const float TILE_SIZE_MARKET_MIN = 46f;

        /// <summary>Minimum tile size in points for kitchen on budget phones.</summary>
        public const float TILE_SIZE_KITCHEN_MIN = 53f;

        #endregion

        #region Daily Login Rewards

        /// <summary>Daily login rewards indexed by consecutive day (0-based). Day 7 resets to day 1.</summary>
        public static readonly int[] DAILY_LOGIN_CAURIS = new int[]
        {
            25,  // Day 1
            35,  // Day 2
            50,  // Day 3
            50,  // Day 4 (+ Oeil de Mamie power-up)
            75,  // Day 5
            75,  // Day 6 (+ Melangeur power-up)
            100  // Day 7 (+ random legendary ingredient)
        };

        #endregion

        #region Cascade Effects

        /// <summary>Budget time bonus (seconds) for a cascade of 2 matches at the market.</summary>
        public const float CASCADE_2_MARKET_BONUS_SECONDS = 2f;

        /// <summary>Budget time bonus (seconds) for a cascade of 3 matches at the market.</summary>
        public const float CASCADE_3_MARKET_BONUS_SECONDS = 4f;

        /// <summary>Budget time bonus (seconds) for a cascade of 5+ matches at the market.</summary>
        public const float CASCADE_5_MARKET_BONUS_SECONDS = 8f;

        /// <summary>Number of cascade steps that trigger the "DJAKOUADJO!" mega celebration.</summary>
        public const int MEGA_COMBO_THRESHOLD = 5;

        #endregion

        #region Filler Effects

        /// <summary>Duration of Piment score multiplier effect (seconds).</summary>
        public const float PIMENT_EFFECT_DURATION = 8f;

        /// <summary>Piment score multiplier value.</summary>
        public const float PIMENT_MULTIPLIER = 2f;

        /// <summary>Maggi effect: next dish multiplier value.</summary>
        public const float MAGGI_NEXT_DISH_MULTIPLIER = 2f;

        #endregion

        #region Mamie Challenge

        /// <summary>Fire decay speed multiplier for "Vite Vite" challenge.</summary>
        public const float MAMIE_VITE_VITE_FIRE_MULTIPLIER = 2f;

        /// <summary>Number of ingredients required for "Plat VIP" challenge (4 instead of 3).</summary>
        public const int MAMIE_PLAT_VIP_INGREDIENTS = 4;

        /// <summary>Minimum fire zone quality percentage for "Gout Parfait" challenge.</summary>
        public const float MAMIE_GOUT_PARFAIT_THRESHOLD = 0.80f;

        #endregion

        #region Performance

        /// <summary>Target frame rate for the game.</summary>
        public const int TARGET_FRAME_RATE = 60;

        /// <summary>Target frame rate for budget phones (performance mode).</summary>
        public const int TARGET_FRAME_RATE_BUDGET = 30;

        /// <summary>Maximum RAM usage target in MB for budget phones.</summary>
        public const int MAX_RAM_BUDGET_MB = 300;

        /// <summary>Maximum APK size target in MB.</summary>
        public const int MAX_APK_SIZE_MB = 80;

        #endregion
    }
}
