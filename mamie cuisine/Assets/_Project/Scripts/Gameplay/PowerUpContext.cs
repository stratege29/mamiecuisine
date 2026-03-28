using UnityEngine;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Shared context passed to power-up effect implementations.
    /// Constructed once per stage by the game manager and reused across all power-ups.
    /// </summary>
    public class PowerUpContext
    {
        /// <summary>Grid controller (swap animations, input locking).</summary>
        public GridController GridController;

        /// <summary>Grid data (tile access, positions).</summary>
        public GridData GridData;

        /// <summary>Grid view (visual refresh after tile changes).</summary>
        public GridView GridView;

        /// <summary>Fire gauge manager (kitchen stage).</summary>
        public FireGaugeManager FireGauge;

        /// <summary>Budget manager (market stage).</summary>
        public BudgetManager BudgetManager;

        /// <summary>Basket manager (ingredient collection).</summary>
        public BasketManager BasketManager;

        /// <summary>The 3 TileTypes required by the current recipe.</summary>
        public TileType[] RecipeIngredients;

        /// <summary>Dish production tracker (kitchen stage).</summary>
        public DishProductionTracker DishTracker;

        /// <summary>"Market" or "Kitchen" — used by dual-effect power-ups like PimentAtomique.</summary>
        public string CurrentStageType;

        public bool Validate()
        {
            bool valid = true;

            if (GridController == null)
            {
                Debug.LogError("[PowerUpContext] GridController is null.");
                valid = false;
            }

            if (GridData == null)
            {
                Debug.LogError("[PowerUpContext] GridData is null.");
                valid = false;
            }

            if (RecipeIngredients == null || RecipeIngredients.Length == 0)
            {
                Debug.LogError("[PowerUpContext] RecipeIngredients is null or empty.");
                valid = false;
            }

            return valid;
        }
    }
}
