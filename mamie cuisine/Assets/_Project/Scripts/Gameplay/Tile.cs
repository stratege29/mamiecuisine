using UnityEngine;
using MamieCuisine.Core;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Data model for a single tile. Implements IMatchable for match detection integration.
    /// </summary>
    public class Tile : IMatchable
    {
        private TileType _type;

        public Tile(TileType type, Vector2Int gridPosition)
        {
            _type = type;
            GridPosition = gridPosition;
            IsMatched = false;
        }

        /// <summary>The TileType enum value.</summary>
        public TileType Type => _type;

        /// <summary>
        /// Changes the tile type at runtime. Used by power-ups (Melangeur shuffle)
        /// and legendary effects (Adjovan wildcard placement).
        /// </summary>
        /// <param name="newType">The new tile type to assign.</param>
        public void SetType(TileType newType)
        {
            _type = newType;
        }

        // IMatchable implementation
        public string TileType => TileTypeHelper.ToDisplayName(_type);
        public Vector2Int GridPosition { get; set; }
        public bool IsMatched { get; set; }

        public bool CanMatch()
        {
            return _type != Gameplay.TileType.None && !IsMatched;
        }
    }
}
