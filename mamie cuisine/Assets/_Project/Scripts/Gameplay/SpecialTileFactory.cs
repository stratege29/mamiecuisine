using UnityEngine;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Factory for creating special tiles from match patterns.
    /// Converts Match4 → Élan, Match5 → Tornade, MatchL → Explosion.
    /// </summary>
    public static class SpecialTileFactory
    {
        /// <summary>
        /// Creates a special tile based on the match type and position.
        /// Returns null if the match type doesn't create a special tile (Match3).
        /// </summary>
        public static SpecialTile CreateFromMatch(Match match)
        {
            if (match == null || match.Type == MatchType.Match3 || match.Type == MatchType.None)
                return null;

            Vector2Int position = match.SpecialTilePosition;

            switch (match.Type)
            {
                case MatchType.Match4:
                    // Élan: line/column clear
                    // Orientation based on match direction
                    bool isHorizontal = match.IsHorizontal;
                    return new SpecialTile(SpecialTileType.Elan, position, isHorizontal);

                case MatchType.Match5:
                    // Tornade: color bomb (clears all of selected type)
                    return new SpecialTile(SpecialTileType.Tornade, position);

                case MatchType.MatchL:
                    // Explosion: 3x3 area clear
                    return new SpecialTile(SpecialTileType.Explosion, position);

                default:
                    return null;
            }
        }

        /// <summary>
        /// Creates a special tile of a specific type at a position.
        /// Used for power-ups purchased from the shop or Mamie challenges.
        /// </summary>
        public static SpecialTile CreateSpecial(SpecialTileType type, Vector2Int position, bool isHorizontal = true)
        {
            return new SpecialTile(type, position, isHorizontal);
        }

        /// <summary>
        /// Returns true if the given match type creates a special tile.
        /// </summary>
        public static bool MatchCreatesSpecial(MatchType matchType)
        {
            return matchType == MatchType.Match4 || matchType == MatchType.Match5 || matchType == MatchType.MatchL;
        }

        /// <summary>
        /// Gets the TileType enum value for a special tile.
        /// Used for visual representation.
        /// </summary>
        public static TileType GetTileTypeForSpecial(SpecialTileType specialType)
        {
            return specialType switch
            {
                SpecialTileType.Elan => TileType.Elan,
                SpecialTileType.Tornade => TileType.Tornade,
                SpecialTileType.Explosion => TileType.Explosion,
                _ => TileType.None
            };
        }

        /// <summary>
        /// Returns a descriptive name for the special tile type.
        /// Used for UI and debugging.
        /// </summary>
        public static string GetSpecialName(SpecialTileType specialType)
        {
            return specialType switch
            {
                SpecialTileType.Elan => "Élan",
                SpecialTileType.Tornade => "Tornade",
                SpecialTileType.Explosion => "Explosion",
                _ => "Unknown"
            };
        }

        /// <summary>
        /// Returns the ingredient count bonus for a special tile creation.
        /// Match4 → +2, Match5 → +3, MatchL → +2
        /// </summary>
        public static int GetIngredientBonusForMatch(MatchType matchType)
        {
            return matchType switch
            {
                MatchType.Match4 => 2,
                MatchType.Match5 => 3,
                MatchType.MatchL => 2,
                MatchType.Match3 => 1,
                _ => 0
            };
        }
    }
}
