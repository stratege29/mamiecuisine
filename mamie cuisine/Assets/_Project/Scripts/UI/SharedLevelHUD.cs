using UnityEngine;
using MamieCuisine.Core;

namespace MamieCuisine.UI
{
    /// <summary>
    /// DEPRECATED — Header and footer now live directly inside MarketHud_Canvas
    /// and KitchenHud_Canvas. This stub exists only for backwards compatibility.
    /// The SharedLevelHud_Canvas can be safely deleted from the scene.
    /// </summary>
    public class SharedLevelHUD : MonoBehaviour
    {
        [SerializeField] private RecipeTrackerUI _recipeTrackerUI;
        [SerializeField] private PowerUpSlotsHUD _powerUpSlotsHUD;

        public RecipeTrackerUI RecipeTracker => _recipeTrackerUI;
        public PowerUpSlotsHUD PowerUpSlots => _powerUpSlotsHUD;

        public void Show() { }
        public void Hide() { }
        public void ShowIngredientStrip(bool show) { }
    }
}
