using System;
using System.Collections.Generic;
using UnityEngine;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Converts BasketManager output (Dictionary&lt;string, int&gt;) to
    /// KitchenGridGenerator input (Dictionary&lt;TileType, int&gt;).
    /// Filters out non-ingredient types during conversion.
    /// Validates that all recipe ingredients are present before kitchen starts.
    /// </summary>
    public static class BasketToKitchenConverter
    {
        /// <summary>
        /// Converts ingredient names and counts from the basket to typed TileType keys.
        /// Only includes entries that parse to a valid ingredient TileType.
        /// </summary>
        public static Dictionary<TileType, int> ConvertBasket(Dictionary<string, int> basketData)
        {
            var result = new Dictionary<TileType, int>();

            if (basketData == null) return result;

            foreach (var kvp in basketData)
            {
                if (Enum.TryParse<TileType>(kvp.Key, out TileType type) &&
                    TileTypeHelper.IsIngredient(type) &&
                    kvp.Value > 0)
                {
                    result[type] = kvp.Value;
                }
            }

            return result;
        }

        /// <summary>
        /// Converts basket data but keeps ONLY ingredients that belong to the recipe.
        /// Filters out "parasite" ingredients collected at market that aren't in the recipe.
        /// This ensures the kitchen grid only contains relevant ingredients.
        /// </summary>
        public static Dictionary<TileType, int> ConvertBasketRecipeOnly(
            Dictionary<string, int> basketData, TileType[] recipeIngredients)
        {
            var result = new Dictionary<TileType, int>();

            if (basketData == null || recipeIngredients == null) return result;

            var recipeSet = new HashSet<TileType>(recipeIngredients);

            foreach (var kvp in basketData)
            {
                if (Enum.TryParse<TileType>(kvp.Key, out TileType type) &&
                    TileTypeHelper.IsIngredient(type) &&
                    recipeSet.Contains(type) &&
                    kvp.Value > 0)
                {
                    result[type] = kvp.Value;
                }
            }

            int filtered = 0;
            foreach (var kvp in basketData)
            {
                if (Enum.TryParse<TileType>(kvp.Key, out TileType type) &&
                    TileTypeHelper.IsIngredient(type) &&
                    !recipeSet.Contains(type) &&
                    kvp.Value > 0)
                {
                    filtered += kvp.Value;
                }
            }

            if (filtered > 0)
                Debug.Log($"[BasketToKitchenConverter] Filtered out {filtered} non-recipe ingredient(s) from basket.");

            return result;
        }

        /// <summary>
        /// Validates that the basket contains at least 1 unit of each recipe ingredient.
        /// Returns true if all recipe ingredients are present, false otherwise.
        /// </summary>
        /// <param name="basket">Converted basket contents.</param>
        /// <param name="recipeIngredients">The recipe's required ingredient types.</param>
        /// <param name="missingIngredients">Output list of missing ingredient types (for error reporting).</param>
        public static bool ValidateBasketForRecipe(
            Dictionary<TileType, int> basket,
            TileType[] recipeIngredients,
            out List<TileType> missingIngredients)
        {
            missingIngredients = new List<TileType>();

            if (basket == null || recipeIngredients == null)
            {
                Debug.LogError("[BasketToKitchenConverter] Null basket or recipe.");
                return false;
            }

            foreach (var ingredient in recipeIngredients)
            {
                if (!basket.ContainsKey(ingredient) || basket[ingredient] <= 0)
                {
                    missingIngredients.Add(ingredient);
                }
            }

            if (missingIngredients.Count > 0)
            {
                foreach (var missing in missingIngredients)
                {
                    Debug.LogWarning($"[BasketToKitchenConverter] Missing recipe ingredient: {TileTypeHelper.ToDisplayName(missing)}");
                }
                return false;
            }

            return true;
        }

        /// <summary>
        /// Builds a Dictionary&lt;TileType, int&gt; from parallel arrays (for Unity serialization).
        /// </summary>
        public static Dictionary<TileType, int> FromParallelArrays(string[] names, int[] counts)
        {
            var result = new Dictionary<TileType, int>();

            if (names == null || counts == null) return result;

            int len = Math.Min(names.Length, counts.Length);
            for (int i = 0; i < len; i++)
            {
                if (string.IsNullOrEmpty(names[i]) || counts[i] <= 0) continue;

                if (Enum.TryParse<TileType>(names[i], out TileType type) &&
                    TileTypeHelper.IsIngredient(type))
                {
                    result[type] = counts[i];
                }
            }

            return result;
        }
    }
}
