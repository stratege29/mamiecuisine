using System;
using UnityEngine;

namespace MamieCuisine.Data
{
    /// <summary>
    /// Maps tile type names to their visual configuration (sprite + fallback color).
    /// Uses string-based tile names to avoid cross-assembly dependency on Gameplay.
    /// </summary>
    [CreateAssetMenu(fileName = "TileSpriteConfig", menuName = "MamieCuisine/Tile Sprite Config")]
    public class SO_TileSpriteConfig : ScriptableObject
    {
        [Serializable]
        public struct TileVisualConfig
        {
            public string TileName;
            public Sprite Sprite;
            public Color FallbackColor;
        }

        [Header("Ingredients (7 types)")]
        [SerializeField] private TileVisualConfig[] _ingredientConfigs = new TileVisualConfig[]
        {
            new() { TileName = "Tomate",         FallbackColor = new Color(0.906f, 0.298f, 0.235f) },
            new() { TileName = "Oignon",         FallbackColor = new Color(0.608f, 0.349f, 0.714f) },
            new() { TileName = "Ail",            FallbackColor = new Color(0.961f, 0.961f, 0.863f) },
            new() { TileName = "Poisson",        FallbackColor = new Color(0.204f, 0.596f, 0.859f) },
            new() { TileName = "Viande",         FallbackColor = new Color(0.545f, 0.271f, 0.075f) },
            new() { TileName = "BananePlantain", FallbackColor = new Color(0.945f, 0.769f, 0.059f) },
            new() { TileName = "Attieke",        FallbackColor = new Color(0.902f, 0.494f, 0.133f) },
        };

        [Header("Fillers (5 types)")]
        [SerializeField] private TileVisualConfig[] _fillerConfigs = new TileVisualConfig[]
        {
            new() { TileName = "Charbon",   FallbackColor = new Color(0.396f, 0.263f, 0.129f) },
            new() { TileName = "Maggi",     FallbackColor = new Color(1f, 0.843f, 0f) },
            new() { TileName = "Piment",    FallbackColor = new Color(1f, 0.271f, 0f) },
            new() { TileName = "Eau",       FallbackColor = new Color(0.529f, 0.808f, 0.922f) },
            new() { TileName = "Ustensile", FallbackColor = new Color(0.753f, 0.753f, 0.753f) },
        };

        [Header("Specials (3 types)")]
        [SerializeField] private TileVisualConfig[] _specialConfigs = new TileVisualConfig[]
        {
            new() { TileName = "Elan",      FallbackColor = new Color(0f, 0.808f, 0.820f) },
            new() { TileName = "Tornade",   FallbackColor = new Color(0.541f, 0.169f, 0.886f) },
            new() { TileName = "Explosion", FallbackColor = new Color(1f, 0.388f, 0.278f) },
        };

        /// <summary>
        /// Finds the visual config for a tile by name. Searches all categories.
        /// </summary>
        public TileVisualConfig GetConfig(string tileName)
        {
            foreach (var cfg in _ingredientConfigs)
                if (cfg.TileName == tileName) return cfg;
            foreach (var cfg in _fillerConfigs)
                if (cfg.TileName == tileName) return cfg;
            foreach (var cfg in _specialConfigs)
                if (cfg.TileName == tileName) return cfg;

            return new TileVisualConfig { TileName = tileName, FallbackColor = Color.white };
        }

        /// <summary>
        /// Returns the fallback color for a tile type, or white if not found.
        /// </summary>
        public Color GetColorForTile(string tileName)
        {
            return GetConfig(tileName).FallbackColor;
        }

        /// <summary>
        /// Returns the sprite for a tile type, or null if not assigned.
        /// </summary>
        public Sprite GetSpriteForTile(string tileName)
        {
            return GetConfig(tileName).Sprite;
        }
    }
}
