using UnityEngine;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Panier d'Avance power-up: pre-collects 1 of each recipe ingredient at market start.
    /// Passive effect applied at market stage start.
    /// Cost: 50 cauris. Effect: each recipe ingredient starts with 1 unit in the basket.
    /// </summary>
    public class PanierDAvanceEffect : IPowerUp
    {
        public PowerUpType PowerUpType => PowerUpType.PanierDAvance;
        public string DisplayName => PowerUpTypeHelper.GetDisplayName(PowerUpType.PanierDAvance);
        public bool IsPassive => true;
        public int RemainingUses => 0;
        public bool RequiresTargeting => false;
        public int TargetCount => 0;

        /// <summary>
        /// Pre-collects PANIER_DAVANCE_COUNT_PER_INGREDIENT (1) of each recipe ingredient
        /// into the basket, giving the player a head start at the market.
        /// </summary>
        public void Apply(PowerUpContext context)
        {
            if (context.BasketManager == null)
            {
                Debug.LogWarning("[PanierDAvanceEffect] BasketManager is null, cannot apply.");
                return;
            }

            if (context.RecipeIngredients == null || context.RecipeIngredients.Length == 0)
            {
                Debug.LogWarning("[PanierDAvanceEffect] No recipe ingredients configured.");
                return;
            }

            int count = GameConstants.PANIER_DAVANCE_COUNT_PER_INGREDIENT;

            for (int i = 0; i < context.RecipeIngredients.Length; i++)
            {
                string ingredientName = TileTypeHelper.ToDisplayName(context.RecipeIngredients[i]);
                context.BasketManager.CollectIngredient(ingredientName, count);
                Debug.Log($"[PanierDAvanceEffect] Pre-collected {count}x {ingredientName}");
            }

            Debug.Log($"[PanierDAvanceEffect] Applied: {context.RecipeIngredients.Length} ingredients pre-collected");
        }

        /// <summary>
        /// Passive power-up: cannot be activated manually.
        /// </summary>
        public bool Activate(PowerUpContext context)
        {
            return false;
        }

        public bool ActivateWithTargets(PowerUpContext context, Vector2Int[] targets)
        {
            return false;
        }

        public void OnStageEnd()
        {
            // No cleanup needed
        }
    }
}
