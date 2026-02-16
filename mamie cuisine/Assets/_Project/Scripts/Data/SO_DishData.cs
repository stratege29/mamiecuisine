using System.Collections.Generic;
using UnityEngine;

namespace MamieCuisine.Data
{
    /// <summary>
    /// ScriptableObject describing a dish (recipe) in the game.
    /// Contains the dish display name, city of origin, and the list of
    /// required ingredient names used to produce the dish in the kitchen.
    ///
    /// Ingredient names are stored as strings (e.g., "BananePlantain", "Tomate")
    /// to avoid a dependency on the Gameplay assembly where TileType lives.
    /// Conversion to TileType is done at runtime by LevelFlowManager.
    /// </summary>
    [CreateAssetMenu(fileName = "NewDish", menuName = "Mamie Cuisine/Data/Dish Data")]
    public class SO_DishData : ScriptableObject
    {
        [Header("Dish Info")]
        [Tooltip("Display name of the dish (e.g., Garba, Alloco, Kedjenou)")]
        public string dishName;

        [Tooltip("City or region where the dish originates (e.g., Adjame, Bouake)")]
        public string cityName;

        [Header("Recipe")]
        [Tooltip("Ingredient names required for this recipe (typically 3). Must match TileType enum names.")]
        public List<string> requiredIngredients = new List<string>();
    }
}
