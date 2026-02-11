using System.Collections.Generic;
using UnityEngine;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// All possible tile types: Ingredients (1-7), Fillers (10-14), Specials (20-22).
    /// </summary>
    public enum TileType
    {
        None = 0,

        // Ingredients
        Tomate = 1,
        Oignon = 2,
        Ail = 3,
        Poisson = 4,
        Viande = 5,
        BananePlantain = 6,
        Attieke = 7,

        // Fillers (kitchen only)
        Charbon = 10,
        Maggi = 11,
        Piment = 12,
        Eau = 13,
        Ustensile = 14,

        // Special tiles
        Elan = 20,
        Tornade = 21,
        Explosion = 22
    }

    /// <summary>
    /// Static helpers for TileType classification, conversion, and random selection.
    /// </summary>
    public static class TileTypeHelper
    {
        private static readonly Dictionary<TileType, string> _displayNames = new()
        {
            { TileType.None, "None" },
            { TileType.Tomate, "Tomate" },
            { TileType.Oignon, "Oignon" },
            { TileType.Ail, "Ail" },
            { TileType.Poisson, "Poisson" },
            { TileType.Viande, "Viande" },
            { TileType.BananePlantain, "BananePlantain" },
            { TileType.Attieke, "Attieke" },
            { TileType.Charbon, "Charbon" },
            { TileType.Maggi, "Maggi" },
            { TileType.Piment, "Piment" },
            { TileType.Eau, "Eau" },
            { TileType.Ustensile, "Ustensile" },
            { TileType.Elan, "Elan" },
            { TileType.Tornade, "Tornade" },
            { TileType.Explosion, "Explosion" }
        };

        private static readonly Dictionary<string, TileType> _nameToType = new()
        {
            { "Tomate", TileType.Tomate },
            { "Oignon", TileType.Oignon },
            { "Ail", TileType.Ail },
            { "Poisson", TileType.Poisson },
            { "Viande", TileType.Viande },
            { "BananePlantain", TileType.BananePlantain },
            { "Attieke", TileType.Attieke },
            { "Charbon", TileType.Charbon },
            { "Maggi", TileType.Maggi },
            { "Piment", TileType.Piment },
            { "Eau", TileType.Eau },
            { "Ustensile", TileType.Ustensile },
            { "Elan", TileType.Elan },
            { "Tornade", TileType.Tornade },
            { "Explosion", TileType.Explosion }
        };

        private static readonly TileType[] _ingredientTypes =
        {
            TileType.Tomate, TileType.Oignon, TileType.Ail,
            TileType.Poisson, TileType.Viande, TileType.BananePlantain, TileType.Attieke
        };

        public static string ToDisplayName(TileType type)
        {
            return _displayNames.TryGetValue(type, out string name) ? name : "Unknown";
        }

        public static bool IsIngredient(TileType type)
        {
            int v = (int)type;
            return v >= 1 && v <= 7;
        }

        public static bool IsFiller(TileType type)
        {
            int v = (int)type;
            return v >= 10 && v <= 14;
        }

        public static bool IsSpecial(TileType type)
        {
            int v = (int)type;
            return v >= 20 && v <= 22;
        }

        public static TileType FromName(string name)
        {
            if (name != null && _nameToType.TryGetValue(name, out TileType type))
                return type;
            return TileType.None;
        }

        /// <summary>
        /// Returns a random ingredient limited to the first maxTypes types.
        /// maxTypes=3 gives Tomate, Oignon, Ail.
        /// </summary>
        public static TileType GetRandomIngredient(int maxTypes)
        {
            int max = Mathf.Clamp(maxTypes, 1, _ingredientTypes.Length);
            return _ingredientTypes[Random.Range(0, max)];
        }
    }
}
