using UnityEngine;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Panier d'Avance power-up: pre-collects 1 of each recipe ingredient.
    /// Active power-up with 1 use. Player taps to activate.
    /// Cost: 50 cauris. Effect: each recipe ingredient gets +1 in the basket.
    /// </summary>
    public class PanierDAvanceEffect : IPowerUp
    {
        private int _remainingUses = 1;

        public PowerUpType PowerUpType => PowerUpType.PanierDAvance;
        public string DisplayName => PowerUpTypeHelper.GetDisplayName(PowerUpType.PanierDAvance);
        public bool IsPassive => false;
        public int RemainingUses => _remainingUses;
        public bool RequiresTargeting => false;
        public int TargetCount => 0;

        public void Apply(PowerUpContext context) { }

        public bool Activate(PowerUpContext context)
        {
            if (_remainingUses <= 0) return false;

            if (context.BasketManager == null)
            {
                Debug.LogWarning("[PanierDAvanceEffect] BasketManager is null, cannot apply.");
                return false;
            }

            if (context.RecipeIngredients == null || context.RecipeIngredients.Length == 0)
            {
                Debug.LogWarning("[PanierDAvanceEffect] No recipe ingredients configured.");
                return false;
            }

            int count = GameConstants.PANIER_DAVANCE_COUNT_PER_INGREDIENT;
            for (int i = 0; i < context.RecipeIngredients.Length; i++)
            {
                string ingredientName = TileTypeHelper.ToDisplayName(context.RecipeIngredients[i]);
                context.BasketManager.CollectIngredient(ingredientName, count);
                Debug.Log($"[PanierDAvanceEffect] Pre-collected {count}x {ingredientName}");
            }

            _remainingUses--;
            Debug.Log($"[PanierDAvanceEffect] Activated: {context.RecipeIngredients.Length} ingredients collected. Remaining: {_remainingUses}");
            return true;
        }

        public bool ActivateWithTargets(PowerUpContext context, Vector2Int[] targets) => false;
        public void OnStageEnd() { }
    }
}
