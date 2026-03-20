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

        /// <summary>Maximum number of ingredient types across the entire game (7 original + 17 Sprint 13).</summary>
        public const int MAX_INGREDIENTS = 24;

        /// <summary>Number of filler types used in the kitchen grid.</summary>
        public const int FILLER_TYPES = 5;

        /// <summary>Ingredient names (for reference; actual data should come from level config).</summary>
        public static readonly string[] INGREDIENT_NAMES = new string[]
        {
            "Tomate", "Oignon", "Ail", "Poisson", "Viande", "BananePlantain", "Attieke",
            "Poulet", "Aubergine", "Igname", "Riz", "GrainePalme", "Gombo", "Epices",
            "Huile", "Thon", "Placali", "FarineMais", "Sucre", "FarineMil", "PoissonFume",
            "Crabe", "Arachide", "Sauce"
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

        /// <summary>Market budget for levels 26-35 (Nord-Est zone).</summary>
        public const int MARKET_BUDGET_ZONE_4 = 300;

        /// <summary>Market budget for levels 36-50 (Advanced zone).</summary>
        public const int MARKET_BUDGET_ZONE_5 = 300;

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

        #region Star Thresholds (Legacy - see StageStarTracker for Sprint 10 criteria)

        /// <summary>Minimum score for 1 star (legacy, kept for backward compat).</summary>
        public const int STAR_1_THRESHOLD = 1000;

        /// <summary>Minimum score for 2 stars (legacy, kept for backward compat).</summary>
        public const int STAR_2_THRESHOLD = 2500;

        /// <summary>Minimum score for 3 stars (legacy, kept for backward compat).</summary>
        public const int STAR_3_THRESHOLD = 5000;

        #endregion

        #region Sprint 10 - Star Criteria

        /// <summary>Minimum average fire zone value for 2-star rating ("Good" zone = 50+).</summary>
        public const float STAR_2_MIN_FIRE_AVERAGE = 50f;

        /// <summary>Minimum average fire zone value for 3-star rating ("Hot" zone = 66+).</summary>
        public const float STAR_3_MIN_FIRE_AVERAGE = 66f;

        /// <summary>Minimum number of cascade x3+ chains required for 3-star rating.</summary>
        public const int STAR_3_MIN_CASCADE_X3 = 2;

        #endregion

        #region Sprint 10 - Deadlock

        /// <summary>Maximum number of automatic shuffles before declaring stage failure.</summary>
        public const int DEADLOCK_MAX_SHUFFLES = 3;

        /// <summary>Duration of the shuffle animation in seconds.</summary>
        public const float DEADLOCK_SHUFFLE_DURATION = 0.5f;

        #endregion

        #region Sprint 10 - Score Feedback

        /// <summary>Duration of floating score popup in seconds.</summary>
        public const float SCORE_POPUP_DURATION = 1.0f;

        /// <summary>Duration of combo text display in seconds.</summary>
        public const float COMBO_TEXT_DURATION = 1.5f;

        /// <summary>Duration of DJAKOUADJO mega combo celebration in seconds.</summary>
        public const float DJAKOUADJO_DURATION = 2.5f;

        /// <summary>Screen shake intensity for DJAKOUADJO effect.</summary>
        public const float DJAKOUADJO_SHAKE_INTENSITY = 0.15f;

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

        /// <summary>Cauris reward as fraction of level cost for 1 star (50% = slight loss).</summary>
        public const float CAURIS_REWARD_RATIO_1_STAR = 0.50f;

        /// <summary>Cauris reward as fraction of level cost for 2 stars (80% = small loss).</summary>
        public const float CAURIS_REWARD_RATIO_2_STAR = 0.80f;

        /// <summary>Cauris reward as fraction of level cost for 3 stars (110% = slight profit).</summary>
        public const float CAURIS_REWARD_RATIO_3_STAR = 1.10f;

        /// <summary>Flat cauris bonus for beating the Mamie challenge (on top of star reward).</summary>
        public const int CAURIS_MAMIE_BONUS = 150;

        /// <summary>Cauris rewarded for replaying a level with 3 stars (reduced for replay).</summary>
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

        /// <summary>Cost of Pilon power-up (both: destroy 1 tile of choice).</summary>
        public const int COST_PILON = 60;

        /// <summary>Cost of Main de Mamie power-up (both: swap any 2 tiles freely).</summary>
        public const int COST_MAIN_DE_MAMIE = 50;

        /// <summary>Cost of Sablier power-up (kitchen: +15 fire at start).</summary>
        public const int COST_SABLIER = 35;

        /// <summary>Cost of Derniere Chance power-up (kitchen: rescue on defeat).</summary>
        public const int COST_DERNIERE_CHANCE = 40;

        #endregion

        #region Power-Up Progression

        /// <summary>Cooldown in hours for the free chest.</summary>
        public const float FREE_CHEST_COOLDOWN_HOURS = 4f;

        /// <summary>Max rewarded ads per day for power-up rewards.</summary>
        public const int MAX_REWARDED_ADS_PER_DAY = 5;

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

        /// <summary>Default number of obstacle tiles for "Sans Maggi" challenge.</summary>
        public const int MAMIE_SANS_MAGGI_OBSTACLES = 5;

        /// <summary>Default ingredient ratio for "Avec les Restes" challenge (low ingredients).</summary>
        public const float MAMIE_RESTES_INGREDIENT_RATIO = 0.15f;

        /// <summary>Default move limit for "Commande Speciale" challenge.</summary>
        public const int MAMIE_COMMANDE_SPECIALE_MOVES = 15;

        /// <summary>Mamie challenge: free retry (no life consumed, no cauris spent).</summary>
        public const bool MAMIE_FREE_RETRY = true;

        /// <summary>Duration of the Mamie dialogue banner display (seconds).</summary>
        public const float MAMIE_BANNER_DURATION = 3f;

        /// <summary>Speed of text scrolling in Mamie dialogue (characters per second).</summary>
        public const float MAMIE_DIALOGUE_CHARS_PER_SECOND = 30f;

        /// <summary>Cauris reward for Mamie challenge victory.</summary>
        public const int MAMIE_VICTORY_CAURIS = 150;

        /// <summary>Ingredient spawn rarity for kitchen/Mamie gravity refill (20% ingredients, 80% fillers).</summary>
        public const float KITCHEN_INGREDIENT_RARITY = 0.20f;

        /// <summary>Cost in cauris to purchase one batch of missing ingredients during kitchen.</summary>
        public const int KITCHEN_INGREDIENT_PURCHASE_COST = 80;

        /// <summary>Number of ingredient tiles injected per purchase (per missing type).</summary>
        public const int KITCHEN_INGREDIENT_PURCHASE_COUNT = 3;

        /// <summary>Maximum number of ingredient purchases allowed per kitchen stage.</summary>
        public const int KITCHEN_MAX_INGREDIENT_PURCHASES = 3;

        #endregion

        #region Beverage Stage

        public const float BEVERAGE_LIQUID_DROP_PER_MATCH = 0.05f;
        public const float BEVERAGE_LIQUID_DROP_ICECUBE = 0.15f;
        public const float BEVERAGE_FREEZE_DURATION = 3f;
        public const float BEVERAGE_FREEZE_ELAN_COMBO = 5f;
        public const float BEVERAGE_FREEZE_TORNADE_COMBO = 8f;
        public const float BEVERAGE_LIQUID_DROP_EXPLOSION_COMBO = 0.30f;

        public const float FAUCET_SPEED_VERY_SLOW = 0.008f;
        public const float FAUCET_SPEED_SLOW = 0.012f;
        public const float FAUCET_SPEED_MEDIUM = 0.018f;
        public const float FAUCET_SPEED_FAST = 0.025f;
        public const float FAUCET_SPEED_VERY_FAST = 0.035f;

        public const int BEVERAGE_MATCH_3_SCORE = 10;
        public const int BEVERAGE_MATCH_4_SCORE = 25;
        public const int BEVERAGE_MATCH_5_SCORE = 50;
        public const int BEVERAGE_ICECUBE_BONUS = 15;
        public const int BEVERAGE_RECIPE_COMPLETE_BONUS = 200;
        public const float BEVERAGE_CASCADE_MULTIPLIER = 1.5f;

        public const float BEVERAGE_STAR_2_LIQUID_THRESHOLD = 0.60f;
        public const float BEVERAGE_STAR_3_LIQUID_THRESHOLD = 0.40f;

        public const float BEVERAGE_BONUS_1_STAR = 0.10f;
        public const float BEVERAGE_BONUS_2_STAR = 0.20f;
        public const float BEVERAGE_BONUS_3_STAR = 0.35f;
        public const float BEVERAGE_BONUS_FAIL = 0.05f;

        public const float ICECUBE_SPAWN_EASY = 0.20f;
        public const float ICECUBE_SPAWN_NORMAL = 0.14f;
        public const float ICECUBE_SPAWN_HARD = 0.11f;
        public const float ICECUBE_SPAWN_EXPERT = 0.08f;

        public const float BEVERAGE_SCORE_MULTIPLIER = MAMIE_SCORE_MULTIPLIER;
        public const int CAURIS_BEVERAGE_BONUS = 150;

        #endregion

        #region Tutorial

        /// <summary>Number of levels that include tutorial guidance (levels 1-3).</summary>
        public const int TUTORIAL_LEVELS_COUNT = 3;

        /// <summary>Speed of the animated tutorial pointer bounce (cycles per second).</summary>
        public const float TUTORIAL_POINTER_ANIM_SPEED = 1.5f;

        /// <summary>Alpha of the dark overlay behind tutorial spotlight.</summary>
        public const float TUTORIAL_OVERLAY_ALPHA = 0.7f;

        /// <summary>Delay in seconds before showing the next tutorial step.</summary>
        public const float TUTORIAL_STEP_DELAY = 0.5f;

        #endregion

        #region Power-Up Settings

        /// <summary>Pousse-Pousse: bonus seconds added to market budget.</summary>
        public const float POUSSE_POUSSE_BONUS_SECONDS = 5f;

        /// <summary>Allume-Feu: fire gauge start value (Good zone = 66).</summary>
        public const float ALLUME_FEU_START_VALUE = 66f;

        /// <summary>Oeil de Mamie: number of uses per stage.</summary>
        public const int OEIL_DE_MAMIE_USES = 2;

        /// <summary>Oeil de Mamie: highlight duration in seconds.</summary>
        public const float OEIL_DE_MAMIE_HIGHLIGHT_DURATION = 3f;

        /// <summary>Panier d'Avance: count of each recipe ingredient pre-collected.</summary>
        public const int PANIER_DAVANCE_COUNT_PER_INGREDIENT = 1;

        /// <summary>Pilon: number of uses per stage.</summary>
        public const int PILON_USES = 1;

        /// <summary>Main de Mamie: number of uses per stage.</summary>
        public const int MAIN_DE_MAMIE_USES = 1;

        /// <summary>Sablier: fire gauge boost at kitchen start.</summary>
        public const float SABLIER_FIRE_BOOST = 15f;

        /// <summary>Derniere Chance: fire gauge boost on rescue.</summary>
        public const float DERNIERE_CHANCE_FIRE_BOOST = 20f;

        #endregion

        #region Legendary Ingredient Settings

        /// <summary>Cost to purchase Adjovan legendary ingredient.</summary>
        public const int COST_LEGENDARY_ADJOVAN = 100;

        /// <summary>Cost to purchase Kankankan legendary ingredient.</summary>
        public const int COST_LEGENDARY_KANKANKAN = 150;

        /// <summary>Cost to purchase Sel du Village legendary ingredient.</summary>
        public const int COST_LEGENDARY_SEL_DU_VILLAGE = 120;

        /// <summary>Kankankan: duration of fire lock effect in seconds.</summary>
        public const float KANKANKAN_DURATION = 20f;

        /// <summary>Kankankan: dish production multiplier while active.</summary>
        public const int KANKANKAN_DISH_MULTIPLIER = 3;

        /// <summary>Sel du Village: duration of double dish effect in seconds.</summary>
        public const float SEL_DU_VILLAGE_DURATION = 15f;

        /// <summary>Sel du Village: dish production multiplier while active.</summary>
        public const int SEL_DU_VILLAGE_DISH_MULTIPLIER = 2;

        #endregion

        #region Sprint 11 - UI

        /// <summary>Duration of screen transitions in seconds (target < 1s).</summary>
        public const float TRANSITION_DURATION = 0.6f;

        /// <summary>Duration of the loading screen minimum display.</summary>
        public const float LOADING_SCREEN_MIN_DURATION = 0.8f;

        /// <summary>Resume countdown duration per digit (3-2-1).</summary>
        public const float PAUSE_COUNTDOWN_INTERVAL = 0.8f;

        /// <summary>Duration of cauris count-up animation.</summary>
        public const float CAURIS_ANIM_DURATION = 0.5f;

        /// <summary>Duration of basket fill animation per tick.</summary>
        public const float BASKET_FILL_ANIM_DURATION = 0.3f;

        /// <summary>Duration of "PLEIN" indicator bounce.</summary>
        public const float PLEIN_INDICATOR_DURATION = 1.0f;

        /// <summary>Minimum screen width in points for responsive layout.</summary>
        public const float SCREEN_MIN_WIDTH_PT = 320f;

        /// <summary>Maximum screen width in points for responsive layout.</summary>
        public const float SCREEN_MAX_WIDTH_PT = 430f;

        /// <summary>Duration of popup appear animation (scale 0->1).</summary>
        public const float POPUP_APPEAR_DURATION = 0.25f;

        /// <summary>Duration of popup disappear animation (scale 1->0).</summary>
        public const float POPUP_DISAPPEAR_DURATION = 0.15f;

        /// <summary>Duration of level unlocked celebration animation.</summary>
        public const float LEVEL_UNLOCKED_ANIM_DURATION = 1.5f;

        /// <summary>Duration of new record score climb animation.</summary>
        public const float NEW_RECORD_CLIMB_DURATION = 1.0f;

        /// <summary>Default music volume (0-1).</summary>
        public const float DEFAULT_MUSIC_VOLUME = 0.7f;

        /// <summary>Default SFX volume (0-1).</summary>
        public const float DEFAULT_SFX_VOLUME = 1.0f;

        /// <summary>Default Mamie voice volume (0-1).</summary>
        public const float DEFAULT_VOICE_VOLUME = 1.0f;

        /// <summary>App version string.</summary>
        public const string APP_VERSION = "0.18.0";

        #endregion

        #region Sprint 13 - Map & Progression

        /// <summary>Total number of configured levels.</summary>
        public const int TOTAL_LEVELS = 50;

        /// <summary>Number of zones on the CI map.</summary>
        public const int TOTAL_ZONES = 5;

        /// <summary>Zone 1 name.</summary>
        public const string ZONE_1_NAME = "Abidjan";

        /// <summary>Zone 2 name.</summary>
        public const string ZONE_2_NAME = "Interieur";

        /// <summary>Zone 3 name (Centre-Ouest: San-Pedro, Gagnoa, Divo, Soubre).</summary>
        public const string ZONE_3_NAME = "Centre-Ouest";

        /// <summary>Zone 4 name (Nord-Est: Odienne, Boundiali, Ferkessedougou).</summary>
        public const string ZONE_4_NAME = "Nord-Est";

        /// <summary>Zone 5 name (Avance: mix of all cities).</summary>
        public const string ZONE_5_NAME = "Avance";

        /// <summary>First level in Zone 1 (Abidjan).</summary>
        public const int ZONE_1_START = 1;

        /// <summary>Last level in Zone 1 (Abidjan).</summary>
        public const int ZONE_1_END = 10;

        /// <summary>First level in Zone 2 (Interieur).</summary>
        public const int ZONE_2_START = 11;

        /// <summary>Last level in Zone 2 (Interieur).</summary>
        public const int ZONE_2_END = 15;

        /// <summary>First level in Zone 3 (Centre-Ouest).</summary>
        public const int ZONE_3_START = 16;

        /// <summary>Last level in Zone 3 (Centre-Ouest).</summary>
        public const int ZONE_3_END = 25;

        /// <summary>First level in Zone 4 (Nord-Est).</summary>
        public const int ZONE_4_START = 26;

        /// <summary>Last level in Zone 4 (Nord-Est).</summary>
        public const int ZONE_4_END = 35;

        /// <summary>First level in Zone 5 (Avance).</summary>
        public const int ZONE_5_START = 36;

        /// <summary>Last level in Zone 5 (Avance).</summary>
        public const int ZONE_5_END = 50;

        /// <summary>Map scroll speed (units per second) for pinch/pan.</summary>
        public const float MAP_SCROLL_SPEED = 500f;

        /// <summary>Map minimum zoom scale.</summary>
        public const float MAP_ZOOM_MIN = 0.5f;

        /// <summary>Map maximum zoom scale.</summary>
        public const float MAP_ZOOM_MAX = 2.0f;

        /// <summary>Duration of auto-zoom to current level (seconds).</summary>
        public const float MAP_AUTO_ZOOM_DURATION = 0.5f;

        /// <summary>Duration of node unlock animation (seconds).</summary>
        public const float MAP_NODE_UNLOCK_DURATION = 0.6f;

        /// <summary>Duration of recipe book page flip animation (seconds).</summary>
        public const float RECIPE_BOOK_FLIP_DURATION = 0.3f;

        #endregion

        #region Sprint 12 - Mamie 5 Couches

        /// <summary>Minimum cooldown between voice comments (seconds).</summary>
        public const float VOICE_COOLDOWN_MIN = 15f;

        /// <summary>Maximum cooldown between voice comments (seconds).</summary>
        public const float VOICE_COOLDOWN_MAX = 20f;

        /// <summary>Inactivity threshold before Mamie comments (seconds).</summary>
        public const float VOICE_INACTIVITY_THRESHOLD = 3f;

        /// <summary>Combo threshold to trigger "Combo" voice comment.</summary>
        public const int VOICE_COMBO_THRESHOLD = 3;

        /// <summary>Fire gauge threshold below which "Feu qui baisse" voice triggers.</summary>
        public const float VOICE_FIRE_LOW_THRESHOLD = 25f;

        /// <summary>Duration of hostess screen display before auto-skip (seconds).</summary>
        public const float HOSTESS_SCREEN_DURATION = 5f;

        /// <summary>Duration of text typing animation for hostess dialogue (chars/sec).</summary>
        public const float HOSTESS_TYPING_SPEED = 40f;

        /// <summary>Duration of Mamie banner slide-in animation (seconds).</summary>
        public const float BANNER_SLIDE_IN_DURATION = 0.3f;

        /// <summary>Duration of Mamie banner fade-out animation (seconds).</summary>
        public const float BANNER_FADE_OUT_DURATION = 0.5f;

        /// <summary>Duration of saturation filter during Mamie challenge.</summary>
        public const float MAMIE_TENSION_SATURATION = 1.15f;

        /// <summary>Duration of subtitle display for voice comments (seconds).</summary>
        public const float SUBTITLE_DEFAULT_DURATION = 3f;

        /// <summary>Number of Mamies in the game.</summary>
        public const int TOTAL_MAMIES = 6;

        /// <summary>Gallery entry reveal animation duration (seconds).</summary>
        public const float GALLERY_REVEAL_DURATION = 1.0f;

        #endregion

        #region Sprint 14 - Audio, Haptics & Animation Polish

        /// <summary>Number of pooled SFX AudioSources.</summary>
        public const int SFX_POOL_SIZE = 12;

        /// <summary>Music crossfade duration in seconds.</summary>
        public const float MUSIC_CROSSFADE_DURATION = 1.5f;

        /// <summary>Music ducking volume when voice plays (fraction of current).</summary>
        public const float MUSIC_DUCK_VOLUME = 0.3f;

        /// <summary>Music ducking fade duration in seconds.</summary>
        public const float MUSIC_DUCK_FADE_DURATION = 0.3f;

        /// <summary>Music ducking restore duration in seconds.</summary>
        public const float MUSIC_RESTORE_FADE_DURATION = 0.5f;

        /// <summary>Haptic duration: light tap (ms).</summary>
        public const int HAPTIC_LIGHT_MS = 10;

        /// <summary>Haptic duration: medium impact (ms).</summary>
        public const int HAPTIC_MEDIUM_MS = 30;

        /// <summary>Haptic duration: heavy impact (ms).</summary>
        public const int HAPTIC_HEAVY_MS = 80;

        /// <summary>Haptic duration: mega combo (ms).</summary>
        public const int HAPTIC_MEGA_MS = 150;

        /// <summary>Screen shake intensity for special tile activation.</summary>
        public const float SCREEN_SHAKE_SPECIAL = 0.08f;

        /// <summary>Screen shake intensity for mega combo.</summary>
        public const float SCREEN_SHAKE_MEGA = 0.15f;

        /// <summary>Screen shake duration in seconds.</summary>
        public const float SCREEN_SHAKE_DURATION = 0.3f;

        /// <summary>Elastic swap overshoot amount (fraction of distance).</summary>
        public const float SWAP_ELASTIC_OVERSHOOT = 0.15f;

        /// <summary>Gravity fall bounce height (fraction of cell size).</summary>
        public const float GRAVITY_BOUNCE_HEIGHT = 0.12f;

        /// <summary>Gravity fall bounce duration in seconds.</summary>
        public const float GRAVITY_BOUNCE_DURATION = 0.1f;

        #endregion

        #region Market Balance (Sprint 19 - Move-Based + Caisses + Parasites)

        /// <summary>Market moves for levels 1-10 (Abidjan zone - tutorial, generous).</summary>
        public const int MARKET_MOVES_ZONE_1 = 30;

        /// <summary>Market moves for levels 11-15 (Bouake, Yamoussoukro).</summary>
        public const int MARKET_MOVES_ZONE_2 = 25;

        /// <summary>Market moves for levels 16-25 (Centre-Ouest).</summary>
        public const int MARKET_MOVES_ZONE_3 = 22;

        /// <summary>Market moves for levels 26-35 (Nord-Est).</summary>
        public const int MARKET_MOVES_ZONE_4 = 20;

        /// <summary>Market moves for levels 36-50 (Avance).</summary>
        public const int MARKET_MOVES_ZONE_5 = 18;

        /// <summary>Number of caisse obstacles for Zone 1 (none - tutorial).</summary>
        public const int MARKET_CAISSES_ZONE_1 = 0;

        /// <summary>Number of caisse obstacles for Zone 2.</summary>
        public const int MARKET_CAISSES_ZONE_2 = 2;

        /// <summary>Number of caisse obstacles for Zone 3.</summary>
        public const int MARKET_CAISSES_ZONE_3 = 4;

        /// <summary>Number of caisse obstacles for Zone 4.</summary>
        public const int MARKET_CAISSES_ZONE_4 = 5;

        /// <summary>Number of caisse obstacles for Zone 5.</summary>
        public const int MARKET_CAISSES_ZONE_5 = 6;

        /// <summary>Default caisse health (1 adjacent match to break).</summary>
        public const int MARKET_CAISSE_HEALTH_DEFAULT = 1;

        /// <summary>Hard caisse health (2 adjacent matches to break).</summary>
        public const int MARKET_CAISSE_HEALTH_HARD = 2;

        /// <summary>Number of parasite ingredient types for Zone 1 (none).</summary>
        public const int MARKET_PARASITES_ZONE_1 = 0;

        /// <summary>Number of parasite ingredient types for Zone 2.</summary>
        public const int MARKET_PARASITES_ZONE_2 = 1;

        /// <summary>Number of parasite ingredient types for Zone 3.</summary>
        public const int MARKET_PARASITES_ZONE_3 = 1;

        /// <summary>Number of parasite ingredient types for Zone 4.</summary>
        public const int MARKET_PARASITES_ZONE_4 = 2;

        /// <summary>Number of parasite ingredient types for Zone 5.</summary>
        public const int MARKET_PARASITES_ZONE_5 = 2;

        /// <summary>Ratio of parasite tiles in the grid (0.3 = 30% parasites, 70% recipe).</summary>
        public const float MARKET_PARASITE_RATIO = 0.3f;

        #endregion

        #region Face Animation

        /// <summary>Duration of blink animation in seconds.</summary>
        public const float BLINK_DURATION = 0.15f;

        /// <summary>Minimum interval between blinks in seconds.</summary>
        public const float BLINK_INTERVAL_MIN = 3f;

        /// <summary>Maximum interval between blinks in seconds.</summary>
        public const float BLINK_INTERVAL_MAX = 5f;

        /// <summary>Amplitude of breathing animation in pixels.</summary>
        public const float BREATH_AMPLITUDE = 3f;

        /// <summary>Period of breathing cycle in seconds.</summary>
        public const float BREATH_PERIOD = 3f;

        /// <summary>Mouth animation speed in cycles per second for talking.</summary>
        public const float MOUTH_ANIM_SPEED = 8f;

        /// <summary>Duration of expression transition in seconds.</summary>
        public const float EXPRESSION_TRANSITION = 0.3f;

        /// <summary>Range of pupil drift movement in pixels.</summary>
        public const float PUPIL_DRIFT_RANGE = 5f;

        /// <summary>Face size for gameplay display in pixels.</summary>
        public const float GAMEPLAY_FACE_SIZE = 100f;

        /// <summary>Duration of reaction animation in seconds.</summary>
        public const float REACTION_DURATION = 1.5f;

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

        #region VFX

        /// <summary>Number of pre-warmed instances per VFX type in the pool.</summary>
        public const int VFX_POOL_SIZE_PER_TYPE = 5;

        /// <summary>Maximum total particles on screen (budget limit).</summary>
        public const int VFX_MAX_PARTICLES_ON_SCREEN = 200;

        /// <summary>Number of particles in a match burst effect.</summary>
        public const int VFX_MATCH_BURST_COUNT = 10;

        /// <summary>Duration of match burst particles fade out.</summary>
        public const float VFX_MATCH_BURST_DURATION = 0.4f;

        /// <summary>Duration of cascade sparkle trail.</summary>
        public const float VFX_CASCADE_SPARKLE_DURATION = 0.6f;

        /// <summary>Duration of Elan line clear VFX.</summary>
        public const float VFX_ELAN_LINE_DURATION = 0.3f;

        /// <summary>Duration of Explosion shockwave VFX.</summary>
        public const float VFX_EXPLOSION_DURATION = 0.35f;

        /// <summary>Duration of Tornade spiral VFX.</summary>
        public const float VFX_TORNADE_DURATION = 0.5f;

        /// <summary>Number of confetti particles for dish complete celebration.</summary>
        public const int VFX_DISH_CONFETTI_COUNT = 50;

        /// <summary>Duration of dish complete celebration VFX.</summary>
        public const float VFX_DISH_COMPLETE_DURATION = 1.5f;

        /// <summary>Screen flash alpha peak for mega combo / dish complete.</summary>
        public const float VFX_SCREEN_FLASH_ALPHA = 0.3f;

        /// <summary>Screen flash fade out duration.</summary>
        public const float VFX_SCREEN_FLASH_DURATION = 0.1f;

        /// <summary>Camera zoom amount during cascades (orthographic size reduction).</summary>
        public const float VFX_CAMERA_ZOOM_AMOUNT = 0.2f;

        /// <summary>Camera zoom duration.</summary>
        public const float VFX_CAMERA_ZOOM_DURATION = 0.3f;

        /// <summary>Floating text popup duration.</summary>
        public const float VFX_FLOATING_TEXT_DURATION = 1.0f;

        /// <summary>Floating text float distance in world units.</summary>
        public const float VFX_FLOATING_TEXT_DISTANCE = 0.8f;

        /// <summary>Pool size for floating text instances.</summary>
        public const int VFX_FLOATING_TEXT_POOL_SIZE = 8;

        /// <summary>Budget phone particle reduction factor (50% fewer particles).</summary>
        public const float VFX_BUDGET_PARTICLE_FACTOR = 0.5f;

        #endregion
    }
}
