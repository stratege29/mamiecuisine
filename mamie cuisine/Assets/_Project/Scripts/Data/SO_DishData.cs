using System.Collections.Generic;
using UnityEngine;

namespace MamieCuisine.Data
{
    /// <summary>
    /// ScriptableObject describing a dish (recipe) in the game.
    /// Contains the dish display name, city of origin, the list of
    /// required ingredient names used to produce the dish in the kitchen,
    /// and Mamie dialogue lines tied specifically to this dish.
    ///
    /// Ingredient names are stored as strings (e.g., "BananePlantain", "Tomate")
    /// to avoid a dependency on the Gameplay assembly where TileType lives.
    /// Conversion to TileType is done at runtime by LevelFlowManager.
    ///
    /// Dish-specific dialogues take priority over the generic Mamie dialogues
    /// at runtime (see MamieHostessUI / VoiceManager). All dialogue lists are
    /// optional — when empty, the consumer falls back to SO_MamieData lines.
    /// </summary>
    [CreateAssetMenu(fileName = "NewDish", menuName = "Mamie Cuisine/Data/Dish Data")]
    public class SO_DishData : ScriptableObject
    {
        [Header("Dish Info")]
        [Tooltip("Display name of the dish (e.g., Garba, Alloco, Kedjenou)")]
        public string dishName;

        [Tooltip("City or region where the dish originates (e.g., Adjame, Bouake)")]
        public string cityName;

        [Tooltip("Sprite displayed in the level info popup (photo or illustration of the dish)")]
        public Sprite dishSprite;

        [Header("Recipe")]
        [Tooltip("Ingredient names required for this recipe (typically 3). Must match TileType enum names.")]
        public List<string> requiredIngredients = new List<string>();

        // ─────────────────────────────────────────────────────────────────────
        // Mamie dialogues tied to this dish. Optional — empty lists fall back
        // to the generic dialogues defined on SO_MamieData.
        // ─────────────────────────────────────────────────────────────────────

        [Header("Mamie Dialogue - Hostess Screens")]
        [Tooltip("Pre-market hostess lines: Mamie announces the dish before shopping.")]
        public List<string> preMarketDialogues = new List<string>();

        [Tooltip("Pre-kitchen hostess lines: Mamie inspects the basket before cooking.")]
        public List<string> preKitchenDialogues = new List<string>();

        [Tooltip("Post-kitchen line when basket quality is Good.")]
        public List<string> basketGoodDialogues = new List<string>();

        [Tooltip("Post-kitchen line when basket quality is Average.")]
        public List<string> basketAverageDialogues = new List<string>();

        [Tooltip("Post-kitchen line when basket quality is Poor.")]
        public List<string> basketPoorDialogues = new List<string>();

        [Header("Mamie Dialogue - Outcomes")]
        [Tooltip("Lines after a 1-star victory (mediocre).")]
        public List<string> victory1StarDialogues = new List<string>();

        [Tooltip("Lines after a 2-star victory (good).")]
        public List<string> victory2StarDialogues = new List<string>();

        [Tooltip("Lines after a 3-star victory (perfect).")]
        public List<string> victory3StarDialogues = new List<string>();

        [Tooltip("Lines after a defeat on this dish.")]
        public List<string> defeatDialogues = new List<string>();

        [Header("Mamie Voice - In-Game")]
        [Tooltip("Phrases triggered when a dish is produced (Couche 1).")]
        public List<string> platProduitPhrases = new List<string>();

        // ─────────────────────────────────────────────────────────────────────
        // Helpers
        // ─────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Returns the dish-specific victory dialogue list for the given star
        /// count, or null if none configured (caller should fall back).
        /// </summary>
        public List<string> GetVictoryDialogues(int stars)
        {
            return stars switch
            {
                3 => victory3StarDialogues,
                2 => victory2StarDialogues,
                _ => victory1StarDialogues
            };
        }

        /// <summary>
        /// Returns the dish-specific basket dialogue list for the given quality,
        /// or null if none configured (caller should fall back).
        /// </summary>
        public List<string> GetBasketDialogues(string quality)
        {
            return quality switch
            {
                "Good" => basketGoodDialogues,
                "Poor" => basketPoorDialogues,
                _ => basketAverageDialogues
            };
        }

        /// <summary>
        /// Picks a random line from the list, or null if empty.
        /// </summary>
        public static string PickRandom(List<string> lines)
        {
            if (lines == null || lines.Count == 0) return null;
            return lines[Random.Range(0, lines.Count)];
        }
    }
}
