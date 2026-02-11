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

        /// <summary>
        /// Returns the ingredient type at the given index (0-based).
        /// Clamped to valid range.
        /// </summary>
        public static TileType GetIngredientByIndex(int index)
        {
            int i = Mathf.Clamp(index, 0, _ingredientTypes.Length - 1);
            return _ingredientTypes[i];
        }

        /// <summary>
        /// Returns the number of available ingredient types.
        /// </summary>
        public static int IngredientCount => _ingredientTypes.Length;

        /// <summary>
        /// Returns the prototype display color for a given tile type.
        /// Used for development visualization before final sprites are available.
        /// </summary>
        public static Color GetColorForType(TileType type)
        {
            return type switch
            {
                TileType.Tomate => new Color(0.906f, 0.298f, 0.235f),
                TileType.Oignon => new Color(0.608f, 0.349f, 0.714f),
                TileType.Ail => new Color(0.961f, 0.961f, 0.863f),
                TileType.Poisson => new Color(0.204f, 0.596f, 0.859f),
                TileType.Viande => new Color(0.545f, 0.271f, 0.075f),
                TileType.BananePlantain => new Color(0.945f, 0.769f, 0.059f),
                TileType.Attieke => new Color(0.902f, 0.494f, 0.133f),
                TileType.Charbon => new Color(0.396f, 0.263f, 0.129f),
                TileType.Maggi => new Color(1f, 0.843f, 0f),
                TileType.Piment => new Color(1f, 0.271f, 0f),
                TileType.Eau => new Color(0.529f, 0.808f, 0.922f),
                TileType.Ustensile => new Color(0.753f, 0.753f, 0.753f),
                TileType.Elan => new Color(0f, 0.808f, 0.820f),
                TileType.Tornade => new Color(0.541f, 0.169f, 0.886f),
                TileType.Explosion => new Color(1f, 0.388f, 0.278f),
                _ => Color.gray
            };
        }
    }
}
