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
            CaisseHealth = 0;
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
            IsMatched = false;
        }

        /// <summary>
        /// Health points for Caisse tiles. When reduced to 0, the caisse is destroyed.
        /// Ignored for non-Caisse tiles.
        /// </summary>
        public int CaisseHealth { get; set; }

        /// <summary>
        /// Returns true if this tile is a caisse obstacle.
        /// </summary>
        public bool IsCaisse => TileTypeHelper.IsCaisse(_type);

        /// <summary>
        /// Returns true if this tile blocks swapping (caisse or obstacle).
        /// </summary>
        public bool IsBlocker => TileTypeHelper.IsBlocker(_type);

        // IMatchable implementation
        public string TileType => TileTypeHelper.ToDisplayName(_type);
        public Vector2Int GridPosition { get; set; }
        public bool IsMatched { get; set; }

        public bool CanMatch()
        {
            // Caisses and obstacles cannot participate in matches
            if (TileTypeHelper.IsBlocker(_type)) return false;
            return _type != Gameplay.TileType.None && !IsMatched;
        }

        /// <summary>
        /// Creates a Caisse tile with the specified health.
        /// </summary>
        public static Tile CreateCaisse(Vector2Int gridPosition, int health)
        {
            var tile = new Tile(Gameplay.TileType.Caisse, gridPosition);
            tile.CaisseHealth = health;
            return tile;
        }

        /// <summary>
        /// Damages this caisse. Returns true if it is destroyed (health <= 0).
        /// </summary>
        public bool DamageCaisse()
        {
            if (!IsCaisse) return false;
            CaisseHealth--;
            return CaisseHealth <= 0;
        }
    }
}
