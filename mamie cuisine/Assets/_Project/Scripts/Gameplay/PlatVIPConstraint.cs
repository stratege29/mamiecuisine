using MamieCuisine.Data;
using MamieCuisine.Utils;
using UnityEngine;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// "Plat VIP" constraint.
    /// Extends the recipe to require 4 different ingredients instead of 3.
    /// Picks a 4th ingredient not already in the current recipe from the
    /// available ingredient pool, then updates context.RecipeIngredients.
    ///
    /// Apply: Adds a 4th ingredient to the recipe.
    /// Validate: Always returns true (recipe matching handles the rest).
    /// </summary>
    public class PlatVIPConstraint : IMamieConstraint
    {
        private TileType[] _originalRecipe;

        public MamieConstraintType ConstraintType => MamieConstraintType.PlatVIP;

        public string DisplayName => "Plat VIP";

        public void Apply(MamieChallengeContext context)
        {
            if (context.RecipeIngredients == null || context.RecipeIngredients.Length == 0)
            {
                Debug.LogError("[PlatVIPConstraint] RecipeIngredients is null or empty, cannot extend recipe.");
                return;
            }

            // Store original recipe for reference
            _originalRecipe = new TileType[context.RecipeIngredients.Length];
            System.Array.Copy(context.RecipeIngredients, _originalRecipe, context.RecipeIngredients.Length);

            // Already at or above target count
            if (context.RecipeIngredients.Length >= GameConstants.MAMIE_PLAT_VIP_INGREDIENTS)
            {
                Debug.Log($"[PlatVIPConstraint] Recipe already has {context.RecipeIngredients.Length} ingredients, no extension needed.");
                return;
            }

            // Find a 4th ingredient not already in the recipe
            TileType fourthIngredient = FindNewIngredient(context.RecipeIngredients);

            if (fourthIngredient == TileType.None)
            {
                Debug.LogWarning("[PlatVIPConstraint] Could not find a 4th ingredient not already in the recipe.");
                return;
            }

            // Build the extended recipe array
            var extendedRecipe = new TileType[GameConstants.MAMIE_PLAT_VIP_INGREDIENTS];
            for (int i = 0; i < context.RecipeIngredients.Length; i++)
            {
                extendedRecipe[i] = context.RecipeIngredients[i];
            }
            extendedRecipe[GameConstants.MAMIE_PLAT_VIP_INGREDIENTS - 1] = fourthIngredient;

            context.RecipeIngredients = extendedRecipe;

            Debug.Log($"[PlatVIPConstraint] Recipe extended to {GameConstants.MAMIE_PLAT_VIP_INGREDIENTS} ingredients. " +
                      $"Added: {TileTypeHelper.ToDisplayName(fourthIngredient)}. " +
                      $"Full recipe: [{FormatRecipe(extendedRecipe)}].");
        }

        public bool Validate(MamieChallengeContext context, float deltaTime)
        {
            // Recipe matching system handles the extended ingredient requirement
            return true;
        }

        public void OnChallengeEnd()
        {
            _originalRecipe = null;
        }

        /// <summary>
        /// Finds an ingredient type that is not already in the current recipe.
        /// Iterates through all available ingredient types and picks one randomly
        /// from those not present.
        /// </summary>
        private TileType FindNewIngredient(TileType[] currentRecipe)
        {
            // Collect candidates: all ingredient types not in the current recipe
            int candidateCount = 0;

            // Pre-sized array to avoid allocation; max 7 ingredients in the game
            var candidates = new TileType[TileTypeHelper.IngredientCount];

            for (int i = 0; i < TileTypeHelper.IngredientCount; i++)
            {
                TileType candidate = TileTypeHelper.GetIngredientByIndex(i);
                bool alreadyInRecipe = false;

                for (int j = 0; j < currentRecipe.Length; j++)
                {
                    if (currentRecipe[j] == candidate)
                    {
                        alreadyInRecipe = true;
                        break;
                    }
                }

                if (!alreadyInRecipe)
                {
                    candidates[candidateCount] = candidate;
                    candidateCount++;
                }
            }

            if (candidateCount == 0)
                return TileType.None;

            // Pick a random candidate
            return candidates[Random.Range(0, candidateCount)];
        }

        /// <summary>
        /// Formats a recipe array as a comma-separated display string for logging.
        /// </summary>
        private string FormatRecipe(TileType[] recipe)
        {
            // Only used in Debug.Log, not in Update loop, so string concat is acceptable
            var sb = new System.Text.StringBuilder(64);
            for (int i = 0; i < recipe.Length; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(TileTypeHelper.ToDisplayName(recipe[i]));
            }
            return sb.ToString();
        }
    }
}
