using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Core;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Manages ingredient collection in the Market phase.
    /// Tracks quantities per ingredient with caps:
    /// - Individual cap: 8 per ingredient
    /// - Global cap: 24 total ingredients
    ///
    /// When an ingredient reaches 8/8, its tiles become non-matchable (greyed out).
    /// Market ends when either budget reaches 0 or total cap (24) is reached.
    /// </summary>
    public class BasketManager
    {
        private readonly Dictionary<string, int> _ingredientCounts;
        // Aliases of the canonical balance constants — tuning MARKET_CAP_* in
        // GameConstants now actually changes the enforced caps (the old local
        // literals silently ignored it).
        private const int INGREDIENT_CAP = Utils.GameConstants.MARKET_CAP_PER_INGREDIENT;
        private const int TOTAL_CAP = Utils.GameConstants.MARKET_CAP_TOTAL;

        /// <summary>
        /// Fired when an ingredient is collected.
        /// Parameters: (ingredientName, newCount, isCapped)
        /// </summary>
        public System.Action<string, int, bool> OnIngredientCollected;

        /// <summary>
        /// Fired when an ingredient reaches its individual cap (8/8).
        /// Parameters: (ingredientName)
        /// </summary>
        public System.Action<string> OnIngredientCapped;

        /// <summary>
        /// Fired when the total basket cap (24) is reached.
        /// Market should end immediately.
        /// </summary>
        public System.Action OnBasketFull;

        public BasketManager()
        {
            _ingredientCounts = new Dictionary<string, int>();
        }

        /// <summary>
        /// Returns the current count for an ingredient (0 if not in basket).
        /// </summary>
        public int GetCount(string ingredientName)
        {
            return _ingredientCounts.TryGetValue(ingredientName, out int count) ? count : 0;
        }

        /// <summary>
        /// Returns true if the ingredient has reached its individual cap (8/8).
        /// </summary>
        public bool IsIngredientCapped(string ingredientName)
        {
            return GetCount(ingredientName) >= INGREDIENT_CAP;
        }

        /// <summary>
        /// Returns true if the total basket is full (24 total ingredients).
        /// </summary>
        public bool IsBasketFull()
        {
            return GetTotalCount() >= TOTAL_CAP;
        }

        /// <summary>
        /// Returns the total number of ingredients collected across all types.
        /// </summary>
        public int GetTotalCount()
        {
            int total = 0;
            foreach (var count in _ingredientCounts.Values)
                total += count;
            return total;
        }

        /// <summary>
        /// Collects ingredients from a match.
        /// Amount depends on match type:
        /// - Match3: +1
        /// - Match4: +2
        /// - Match5: +3
        /// - MatchL: +2
        /// </summary>
        public void CollectFromMatch(Match match)
        {
            if (match == null || match.Tiles == null || match.Tiles.Count == 0)
                return;

            // Determine collection bonus
            int bonusPerTile = SpecialTileFactory.GetIngredientBonusForMatch(match.Type);

            // Extract ingredient type from first tile in match
            // All tiles in a match should be the same type
            var firstTile = match.Tiles[0];
            if (firstTile == null) return;

            string ingredientName = firstTile.TileType;

            // Collect the bonus amount
            CollectIngredient(ingredientName, bonusPerTile);
        }

        /// <summary>
        /// Collects ingredients from a list of tiles (e.g., special tile activation).
        /// Each tile adds +1 ingredient.
        /// </summary>
        public void CollectFromTiles(List<Core.IMatchable> tiles)
        {
            if (tiles == null) return;

            // Count by ingredient type
            var collectionCounts = new Dictionary<string, int>();

            foreach (var tile in tiles)
            {
                if (tile == null) continue;

                string ingredientName = tile.TileType;

                // Only count ingredient tiles (not specials or fillers)
                if (IsIngredientType(ingredientName))
                {
                    if (!collectionCounts.ContainsKey(ingredientName))
                        collectionCounts[ingredientName] = 0;

                    collectionCounts[ingredientName]++;
                }
            }

            // Collect each ingredient type
            foreach (var kvp in collectionCounts)
            {
                CollectIngredient(kvp.Key, kvp.Value);
            }
        }

        /// <summary>
        /// Collects a specific amount of an ingredient.
        /// Respects individual and total caps.
        /// </summary>
        public void CollectIngredient(string ingredientName, int amount)
        {
            if (amount <= 0) return;
            if (IsBasketFull()) return; // Basket already full

            // Initialize if new ingredient
            if (!_ingredientCounts.ContainsKey(ingredientName))
                _ingredientCounts[ingredientName] = 0;

            int currentCount = _ingredientCounts[ingredientName];

            // Check individual cap
            if (currentCount >= INGREDIENT_CAP)
            {
                Debug.Log($"[BasketManager] {ingredientName} already capped at {INGREDIENT_CAP}");
                return;
            }

            // Calculate how much can be added (respect both caps)
            int spaceInIngredient = INGREDIENT_CAP - currentCount;
            int spaceInBasket = TOTAL_CAP - GetTotalCount();
            int canAdd = Mathf.Min(amount, Mathf.Min(spaceInIngredient, spaceInBasket));

            if (canAdd <= 0) return;

            // Add to basket
            _ingredientCounts[ingredientName] += canAdd;
            int newCount = _ingredientCounts[ingredientName];

            // Fire collection event
            bool isCapped = (newCount >= INGREDIENT_CAP);
            OnIngredientCollected?.Invoke(ingredientName, newCount, isCapped);

            // Publish global event for HUD
            GameEvents.Publish(new GameEvents.IngredientCollectedEvent
            {
                IngredientName = ingredientName,
                CurrentCount = newCount,
                MaxCount = INGREDIENT_CAP,
                TotalCollected = GetTotalCount(),
                IsMaxed = isCapped
            });

            // Check if ingredient reached cap
            if (isCapped)
            {
                Debug.Log($"[BasketManager] {ingredientName} reached cap: {INGREDIENT_CAP}/{INGREDIENT_CAP}");
                OnIngredientCapped?.Invoke(ingredientName);
            }

            // Check if basket is now full
            if (IsBasketFull())
            {
                Debug.Log($"[BasketManager] Basket full: {TOTAL_CAP} total ingredients");
                OnBasketFull?.Invoke();
            }
        }

        /// <summary>
        /// Returns all ingredient names currently in the basket.
        /// </summary>
        public List<string> GetCollectedIngredients()
        {
            return new List<string>(_ingredientCounts.Keys);
        }

        /// <summary>
        /// Returns a copy of all ingredient counts.
        /// </summary>
        public Dictionary<string, int> GetAllCounts()
        {
            return new Dictionary<string, int>(_ingredientCounts);
        }

        /// <summary>
        /// Clears the basket (for resetting between levels).
        /// </summary>
        public void Clear()
        {
            _ingredientCounts.Clear();
        }

        /// <summary>
        /// Checks if a tile type is an ingredient (not special or filler).
        /// </summary>
        private bool IsIngredientType(string tileType)
        {
            // Special tiles
            if (tileType.StartsWith("Special_")) return false;

            // Parse TileType enum
            if (System.Enum.TryParse<TileType>(tileType, out TileType type))
            {
                return TileTypeHelper.IsIngredient(type);
            }

            return false;
        }

        /// <summary>
        /// Returns a summary string for debugging.
        /// </summary>
        public string GetSummary()
        {
            var summary = $"Basket: {GetTotalCount()}/{TOTAL_CAP} total\n";
            foreach (var kvp in _ingredientCounts)
            {
                summary += $"  {kvp.Key}: {kvp.Value}/{INGREDIENT_CAP}\n";
            }
            return summary;
        }
    }
}
