using UnityEngine;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Shared context passed to power-up and legendary effect implementations.
    /// Contains references to the game systems that power-ups need to interact with.
    /// Constructed once per stage by the game manager and reused across all power-ups.
    /// </summary>
    public class PowerUpContext
    {
        /// <summary>Reference to the grid controller (swap animations, input locking).</summary>
        public GridController GridController;

        /// <summary>Reference to the grid data (tile access, positions).</summary>
        public GridData GridData;

        /// <summary>Reference to the fire gauge manager (kitchen stage).</summary>
        public FireGaugeManager FireGauge;

        /// <summary>Reference to the budget manager (market stage).</summary>
        public BudgetManager BudgetManager;

        /// <summary>Reference to the basket manager (ingredient collection).</summary>
        public BasketManager BasketManager;

        /// <summary>The 3 TileTypes required by the current recipe.</summary>
        public TileType[] RecipeIngredients;

        /// <summary>Reference to the dish production tracker (kitchen stage).</summary>
        public DishProductionTracker DishTracker;

        /// <summary>
        /// Validates that all required fields are initialized.
        /// Returns true if the context is valid, false otherwise.
        /// </summary>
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
