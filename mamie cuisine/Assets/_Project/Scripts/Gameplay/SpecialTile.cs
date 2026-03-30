using UnityEngine;
using MamieCuisine.Core;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Types of special tiles created from matches.
    /// - Élan (match 4): Destroys entire line/column
    /// - Tornade (match 5+): Destroys all tiles of selected type
    /// - Explosion (L-match): Destroys 3x3 area
    /// </summary>
    public enum SpecialTileType
    {
        None,
        Elan,      // Line/column clear (match 4)
        Tornade,   // Color bomb (match 5+)
        Explosion  // 3x3 area clear (L-match)
    }

    /// <summary>
    /// Represents a special tile that can be activated to produce area effects.
    /// Created when specific match patterns occur (match 4, 5, L-shape).
    /// </summary>
    public class SpecialTile : IMatchable
    {
        private readonly SpecialTileType _specialType;
        private readonly bool _isHorizontal; // For Élan: true = row clear, false = column clear

        public SpecialTile(SpecialTileType specialType, Vector2Int gridPosition, bool isHorizontal = true)
        {
            _specialType = specialType;
            GridPosition = gridPosition;
            _isHorizontal = isHorizontal;
            IsMatched = false;
        }

        // IMatchable implementation
        public string TileType => $"Special_{_specialType}";
        public Vector2Int GridPosition { get; set; }
        public bool IsMatched { get; set; }

        public bool CanMatch()
        {
            // Special tiles can be swapped but don't match with other tiles
            // They only activate when tapped or when matched with another special
            return false;
        }

        // Special tile properties
        public SpecialTileType SpecialType => _specialType;
        public bool IsHorizontal => _isHorizontal;

        /// <summary>
        /// Activates the special tile effect on the grid.
        /// Actual destruction logic is handled by SpecialTileActivator.
        /// </summary>
        public void Activate(IGridCell[,] grid, Vector2Int activationPosition)
        {
            // Activation logic handled by SpecialTileActivator
        }

        /// <summary>
        /// Returns all positions affected by this special tile's activation.
        /// </summary>
        public Vector2Int[] GetAffectedPositions(IGridCell[,] grid, Vector2Int activationPosition)
        {
            return SpecialTileActivator.GetAffectedPositions(grid, _specialType, activationPosition, _isHorizontal);
        }

        /// <summary>
        /// Returns true if this special tile is orientation-dependent (Élan).
        /// </summary>
        public bool HasOrientation => _specialType == SpecialTileType.Elan;
    }

    /// <summary>
    /// Static helper class for activating special tiles and calculating their effects.
    /// </summary>
    public static class SpecialTileActivator
    {
        /// <summary>
        /// Returns all grid positions that would be affected by activating a special tile.
        /// </summary>
        public static Vector2Int[] GetAffectedPositions(IGridCell[,] grid, SpecialTileType type,
            Vector2Int position, bool isHorizontal)
        {
            var affected = new System.Collections.Generic.List<Vector2Int>();
            int cols = grid.GetLength(0);
            int rows = grid.GetLength(1);

            switch (type)
            {
                case SpecialTileType.Elan:
                    // Line/column clear
                    if (isHorizontal)
                    {
                        // Clear entire row
                        for (int c = 0; c < cols; c++)
                            affected.Add(new Vector2Int(c, position.y));
                    }
                    else
                    {
                        // Clear entire column
                        for (int r = 0; r < rows; r++)
                            affected.Add(new Vector2Int(position.x, r));
                    }
                    break;

                case SpecialTileType.Tornade:
                    // This requires target selection - return all positions for now
                    // Actual implementation will filter by tile type
                    for (int c = 0; c < cols; c++)
                        for (int r = 0; r < rows; r++)
                            affected.Add(new Vector2Int(c, r));
                    break;

                case SpecialTileType.Explosion:
                    // 3x3 area around activation position
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            int c = position.x + dx;
                            int r = position.y + dy;
                            if (c >= 0 && c < cols && r >= 0 && r < rows)
                                affected.Add(new Vector2Int(c, r));
                        }
                    }
                    break;
            }

            return affected.ToArray();
        }

        /// <summary>
        /// Returns all grid positions affected by activating a special tile.
        /// Overload that works with GridData instead of raw IGridCell[,] array.
        /// </summary>
        public static Vector2Int[] GetAffectedPositions(GridData grid, SpecialTileType type,
            Vector2Int position, bool isHorizontal)
        {
            var affected = new System.Collections.Generic.List<Vector2Int>();

            switch (type)
            {
                case SpecialTileType.Elan:
                    if (isHorizontal)
                    {
                        for (int c = 0; c < grid.Cols; c++)
                            affected.Add(new Vector2Int(c, position.y));
                    }
                    else
                    {
                        for (int r = 0; r < grid.Rows; r++)
                            affected.Add(new Vector2Int(position.x, r));
                    }
                    break;

                case SpecialTileType.Tornade:
                    // Tornade destroys all tiles of a random type present on the grid.
                    // Caller should use GetTornadeAffectedPositions for type-targeted activation.
                    // Fallback: return all occupied positions.
                    for (int c = 0; c < grid.Cols; c++)
                        for (int r = 0; r < grid.Rows; r++)
                            if (grid.GetTile(c, r) != null)
                                affected.Add(new Vector2Int(c, r));
                    break;

                case SpecialTileType.Explosion:
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            int c = position.x + dx;
                            int r = position.y + dy;
                            if (grid.IsValidPosition(c, r))
                                affected.Add(new Vector2Int(c, r));
                        }
                    }
                    break;
            }

            return affected.ToArray();
        }

        /// <summary>
        /// Returns all positions affected by Tornade activation for a specific tile type.
        /// </summary>
        public static Vector2Int[] GetTornadeAffectedPositions(GridData grid, string targetTileType)
        {
            var affected = new System.Collections.Generic.List<Vector2Int>();

            for (int c = 0; c < grid.Cols; c++)
            {
                for (int r = 0; r < grid.Rows; r++)
                {
                    var tile = grid.GetTile(c, r);
                    if (tile != null && tile.TileType == targetTileType)
                    {
                        affected.Add(new Vector2Int(c, r));
                    }
                }
            }

            return affected.ToArray();
        }

        /// <summary>
        /// Handles combo activations when two special tiles are swapped or matched.
        /// Returns positions to destroy based on the combo type.
        /// </summary>
        public static Vector2Int[] GetComboAffectedPositions(GridData grid, SpecialTileType type1,
            SpecialTileType type2, Vector2Int position)
        {
            var affected = new System.Collections.Generic.List<Vector2Int>();

            // Élan + Élan = Cross (full row + full column)
            if (type1 == SpecialTileType.Elan && type2 == SpecialTileType.Elan)
            {
                // Clear entire row
                for (int c = 0; c < grid.Cols; c++)
                    affected.Add(new Vector2Int(c, position.y));
                // Clear entire column
                for (int r = 0; r < grid.Rows; r++)
                    affected.Add(new Vector2Int(position.x, r));
            }
            // Élan + Explosion = Triple line (3 parallel lines)
            else if ((type1 == SpecialTileType.Elan && type2 == SpecialTileType.Explosion) ||
                     (type1 == SpecialTileType.Explosion && type2 == SpecialTileType.Elan))
            {
                // Clear 3 rows centered on position
                for (int dy = -1; dy <= 1; dy++)
                {
                    int row = position.y + dy;
                    if (row >= 0 && row < grid.Rows)
                    {
                        for (int c = 0; c < grid.Cols; c++)
                            affected.Add(new Vector2Int(c, row));
                    }
                }
            }
            // Élan + Tornade = Mega line (clears all + spawns multiple Élans)
            else if ((type1 == SpecialTileType.Elan && type2 == SpecialTileType.Tornade) ||
                     (type1 == SpecialTileType.Tornade && type2 == SpecialTileType.Elan))
            {
                // Clear entire grid
                for (int c = 0; c < grid.Cols; c++)
                    for (int r = 0; r < grid.Rows; r++)
                        affected.Add(new Vector2Int(c, r));
            }
            // Explosion + Explosion = Mega explosion (5x5 area)
            else if (type1 == SpecialTileType.Explosion && type2 == SpecialTileType.Explosion)
            {
                // 5x5 area around position
                for (int dx = -2; dx <= 2; dx++)
                {
                    for (int dy = -2; dy <= 2; dy++)
                    {
                        int c = position.x + dx;
                        int r = position.y + dy;
                        if (c >= 0 && c < grid.Cols && r >= 0 && r < grid.Rows)
                            affected.Add(new Vector2Int(c, r));
                    }
                }
            }
            // Explosion + Tornade = Multiple explosions (3x3 at multiple locations)
            else if ((type1 == SpecialTileType.Explosion && type2 == SpecialTileType.Tornade) ||
                     (type1 == SpecialTileType.Tornade && type2 == SpecialTileType.Explosion))
            {
                // Large 7x7 area
                for (int dx = -3; dx <= 3; dx++)
                {
                    for (int dy = -3; dy <= 3; dy++)
                    {
                        int c = position.x + dx;
                        int r = position.y + dy;
                        if (c >= 0 && c < grid.Cols && r >= 0 && r < grid.Rows)
                            affected.Add(new Vector2Int(c, r));
                    }
                }
            }
            // Tornade + Tornade = Mega tornade (clears entire grid)
            else if (type1 == SpecialTileType.Tornade && type2 == SpecialTileType.Tornade)
            {
                // Clear entire grid
                for (int c = 0; c < grid.Cols; c++)
                    for (int r = 0; r < grid.Rows; r++)
                        affected.Add(new Vector2Int(c, r));
            }

            return affected.ToArray();
        }
    }
}
