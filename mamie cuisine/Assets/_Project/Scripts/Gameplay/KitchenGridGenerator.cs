using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Generates the initial kitchen grid (6x7) from market basket contents and fillers.
    ///
    /// Kitchen grid composition:
    ///   - Basket ingredients: placed randomly from the basket contents collected at market
    ///   - Fillers: weighted random fill for remaining cells
    ///     Charbon 25%, Maggi 25%, Eau 20%, Ustensile 30%
    ///
    /// Match prevention rules:
    ///   - No initial recipe matches (3 different recipe ingredients aligned)
    ///   - No initial filler matches (3+ same fillers aligned)
    ///   - At least 1 valid move must exist after generation
    ///
    /// Also provides CreateKitchenSpawnTile for gravity refill during gameplay.
    /// </summary>
    public static class KitchenGridGenerator
    {
        private const int MAX_RETRIES = 50;
        private const int MAX_GRID_RETRIES = 50;

        // Default filler weights: Charbon 25%, Maggi 25%, Eau 20%, Ustensile 30%
        private static readonly TileType[] _fillerTypes =
        {
            TileType.Charbon,
            TileType.Maggi,
            TileType.Eau,
            TileType.Ustensile
        };

        private static readonly float[] _fillerWeights = { 0.25f, 0.25f, 0.20f, 0.30f };

        // Pre-computed cumulative weights to avoid allocation in hot path
        private static readonly float[] _fillerCumulativeWeights;

        // Active filler override: when set, only these fillers are used (equal weight each).
        // Set via SetActiveFillers() from KitchenGameManager based on SO_LevelConfig.activeFillerNames.
        private static TileType[] _activeFillerOverride;
        private static float[] _activeFillerCumulativeWeights;

        static KitchenGridGenerator()
        {
            _fillerCumulativeWeights = new float[_fillerWeights.Length];
            float sum = 0f;
            for (int i = 0; i < _fillerWeights.Length; i++)
            {
                sum += _fillerWeights[i];
                _fillerCumulativeWeights[i] = sum;
            }
        }

        /// <summary>
        /// Sets a filtered subset of fillers for this level. Each active filler gets
        /// equal weight (e.g., 3 fillers = 33.3% each). Only these fillers will appear
        /// in the kitchen grid and gravity spawns.
        /// </summary>
        /// <param name="fillers">Non-empty array of filler TileTypes to use.</param>
        public static void SetActiveFillers(TileType[] fillers)
        {
            if (fillers == null || fillers.Length == 0)
            {
                ClearActiveFillers();
                return;
            }

            _activeFillerOverride = fillers;

            // Build equal-weight cumulative distribution (no allocation in hot path later)
            _activeFillerCumulativeWeights = new float[fillers.Length];
            float weight = 1f / fillers.Length;
            float cumulative = 0f;
            for (int i = 0; i < fillers.Length; i++)
            {
                cumulative += weight;
                _activeFillerCumulativeWeights[i] = cumulative;
            }
            // Ensure last entry is exactly 1.0 to avoid floating-point edge cases
            _activeFillerCumulativeWeights[fillers.Length - 1] = 1f;

            Debug.Log($"[KitchenGridGenerator] Active fillers set: [{string.Join(", ", fillers)}] ({fillers.Length} types, equal weight)");
        }

        /// <summary>
        /// Clears the active filler override, reverting to the default weighted distribution.
        /// </summary>
        public static void ClearActiveFillers()
        {
            _activeFillerOverride = null;
            _activeFillerCumulativeWeights = null;
        }

        /// <summary>
        /// Populates the grid from a hardcoded layout (used for tutorial levels).
        /// Each entry of <paramref name="layoutRows"/> describes one row, top→bottom.
        /// Each row is a comma-separated list of TileType names, left→right.
        /// Returns true on success; false (and leaves the grid untouched) on any validation error.
        /// Whitespace around tokens is trimmed; empty tokens are rejected.
        /// </summary>
        public static bool TryGenerateFromLayout(GridData grid, string[] layoutRows)
        {
            if (grid == null || layoutRows == null || layoutRows.Length == 0)
                return false;

            if (layoutRows.Length != grid.Rows)
            {
                Debug.LogError($"[KitchenGridGenerator] Layout row count {layoutRows.Length} does not match grid rows {grid.Rows}.");
                return false;
            }

            // Parse + validate everything before mutating the grid.
            var parsed = new TileType[grid.Cols, grid.Rows];
            for (int r = 0; r < grid.Rows; r++)
            {
                if (string.IsNullOrWhiteSpace(layoutRows[r]))
                {
                    Debug.LogError($"[KitchenGridGenerator] Layout row {r} is empty.");
                    return false;
                }

                var tokens = layoutRows[r].Split(',');
                if (tokens.Length != grid.Cols)
                {
                    Debug.LogError($"[KitchenGridGenerator] Layout row {r} has {tokens.Length} tokens, expected {grid.Cols}.");
                    return false;
                }

                for (int c = 0; c < grid.Cols; c++)
                {
                    string name = tokens[c].Trim();
                    TileType type = TileTypeHelper.FromName(name);
                    if (type == TileType.None)
                    {
                        Debug.LogError($"[KitchenGridGenerator] Unknown tile name '{name}' at row {r}, col {c}.");
                        return false;
                    }

                    // A tile that is neither ingredient, filler, nor obstacle
                    // (e.g. Ail before it joined the ingredient list, Epices,
                    // Huile, Sauce, Adjovan) can never join ANY kitchen match:
                    // it sits on the board as a permanently unmatchable cell.
                    if (!TileTypeHelper.IsIngredient(type)
                        && !TileTypeHelper.IsFiller(type)
                        && !TileTypeHelper.IsObstacle(type))
                    {
                        Debug.LogError($"[KitchenGridGenerator] Tile '{name}' at row {r}, col {c} is neither an ingredient nor a filler — it would be unmatchable. Fix the layout.");
                        return false;
                    }

                    parsed[c, r] = type;
                }
            }

            // Apply parsed layout. Layout row 0 = top of the grid as authored;
            // grid Y axis is consumed as-is by GridView (orientation can be flipped at view level if needed).
            for (int c = 0; c < grid.Cols; c++)
            {
                for (int r = 0; r < grid.Rows; r++)
                {
                    var tile = new Tile(parsed[c, r], new Vector2Int(c, r));
                    grid.SetTile(c, r, tile);
                }
            }

            Debug.Log($"[KitchenGridGenerator] Tutorial layout applied ({grid.Cols}x{grid.Rows}).");
            return true;
        }

        /// <summary>
        /// Generates the kitchen grid by placing basket ingredients randomly
        /// and filling the rest with weighted fillers. Prevents initial matches
        /// and guarantees at least 1 valid move.
        /// </summary>
        /// <param name="grid">The grid data to populate (should be KITCHEN_COLS x KITCHEN_ROWS).</param>
        /// <param name="basketContents">Ingredients collected at market, keyed by type with quantity.</param>
        /// <param name="recipeIngredients">The 3 TileTypes required by the current recipe.</param>
        public static void GenerateKitchenGrid(GridData grid, Dictionary<TileType, int> basketContents, TileType[] recipeIngredients)
        {
            if (grid == null || basketContents == null || recipeIngredients == null)
            {
                Debug.LogError("[KitchenGridGenerator] Null parameter passed to GenerateKitchenGrid.");
                return;
            }

            for (int attempt = 0; attempt < MAX_GRID_RETRIES; attempt++)
            {
                FillGridInternal(grid, basketContents, recipeIngredients);

                // Verify at least 1 valid move exists
                if (RecipeMatchDetector.HasAnyValidMove(grid, recipeIngredients))
                {
                    Debug.Log($"[KitchenGridGenerator] Grid generated successfully on attempt {attempt + 1}.");
                    LogGridIngredientCounts(grid, basketContents, recipeIngredients);
                    return;
                }

                Debug.LogWarning($"[KitchenGridGenerator] No valid moves on attempt {attempt + 1}, retrying...");
            }

            // Last resort: fill, then force-place recipe ingredients to guarantee solvability
            FillGridInternal(grid, basketContents, recipeIngredients);

            if (!RecipeMatchDetector.HasAnyValidMove(grid, recipeIngredients))
            {
                Debug.LogWarning("[KitchenGridGenerator] Could not guarantee a valid move after max retries. Force-seeding recipe ingredients.");
                ForceRecipeIngredientSpread(grid, recipeIngredients);
            }

            LogGridIngredientCounts(grid, basketContents, recipeIngredients);
        }

        /// <summary>
        /// Creates a single tile for kitchen gravity refill (spawning from the top).
        /// In Kitchen, gravity ALWAYS spawns fillers. Ingredients are not free —
        /// they come only from the market basket. If the player runs out,
        /// they must purchase more with cauris.
        /// Anti-cascade: avoids spawning a filler that would create an immediate
        /// 3-in-a-row match with existing neighbors, reducing long cascade chains.
        /// </summary>
        /// <param name="col">Column position for the new tile.</param>
        /// <param name="row">Row position for the new tile.</param>
        /// <param name="recipeIngredients">Unused, kept for API compatibility.</param>
        /// <param name="ingredientRarity">Unused, kept for API compatibility.</param>
        /// <returns>A new filler Tile for the given position.</returns>
        public static Tile CreateKitchenSpawnTile(int col, int row, TileType[] recipeIngredients, float ingredientRarity)
        {
            // Try to pick a filler that won't create an immediate match
            if (_spawnGridRef != null)
            {
                for (int attempt = 0; attempt < 8; attempt++)
                {
                    TileType candidate = GetRandomFiller();
                    if (!WouldCreateFillerMatchFull(_spawnGridRef, col, row, candidate))
                        return new Tile(candidate, new Vector2Int(col, row));
                }
                // All attempts would cause a match — try each filler type explicitly
                TileType[] fallbackFillers = _activeFillerOverride ?? _fillerTypes;
                for (int i = 0; i < fallbackFillers.Length; i++)
                {
                    if (!WouldCreateFillerMatchFull(_spawnGridRef, col, row, fallbackFillers[i]))
                        return new Tile(fallbackFillers[i], new Vector2Int(col, row));
                }
            }

            TileType type = GetRandomFiller();
            return new Tile(type, new Vector2Int(col, row));
        }

        /// <summary>
        /// Grid reference for anti-cascade checks during gravity spawn.
        /// Set by KitchenGameManager before starting the kitchen phase.
        /// </summary>
        private static GridData _spawnGridRef;

        /// <summary>
        /// Sets the grid reference used by CreateKitchenSpawnTile for anti-cascade checks.
        /// Call this once when initializing the kitchen phase.
        /// </summary>
        public static void SetSpawnGridRef(GridData grid)
        {
            _spawnGridRef = grid;
        }

        /// <summary>
        /// Clears the grid reference. Call when leaving the kitchen phase.
        /// </summary>
        public static void ClearSpawnGridRef()
        {
            _spawnGridRef = null;
        }

        /// <summary>
        /// Checks all 4 directions (not just left/below) for filler match prevention
        /// during gravity refill. Checks horizontal and vertical triplets that include
        /// the given position.
        /// </summary>
        private static bool WouldCreateFillerMatchFull(GridData grid, int col, int row, TileType fillerType)
        {
            string displayName = TileTypeHelper.ToDisplayName(fillerType);

            // Horizontal: check all 3 possible triplets containing (col, row)
            for (int offset = 0; offset < 3; offset++)
            {
                int startCol = col - offset;
                int endCol = startCol + 2;
                if (startCol < 0 || endCol >= grid.Cols) continue;

                bool allMatch = true;
                for (int i = 0; i < 3; i++)
                {
                    int c = startCol + i;
                    if (c == col) continue; // skip self
                    var neighbor = grid.GetTile(c, row);
                    if (neighbor == null || neighbor.TileType != displayName)
                    {
                        allMatch = false;
                        break;
                    }
                }
                if (allMatch) return true;
            }

            // Vertical: check all 3 possible triplets containing (col, row)
            for (int offset = 0; offset < 3; offset++)
            {
                int startRow = row - offset;
                int endRow = startRow + 2;
                if (startRow < 0 || endRow >= grid.Rows) continue;

                bool allMatch = true;
                for (int i = 0; i < 3; i++)
                {
                    int r = startRow + i;
                    if (r == row) continue; // skip self
                    var neighbor = grid.GetTile(col, r);
                    if (neighbor == null || neighbor.TileType != displayName)
                    {
                        allMatch = false;
                        break;
                    }
                }
                if (allMatch) return true;
            }

            return false;
        }

        /// <summary>
        /// Fills the grid with basket ingredients placed randomly, then fills
        /// remaining cells with weighted fillers. Prevents initial matches.
        /// </summary>
        private static void FillGridInternal(GridData grid, Dictionary<TileType, int> basketContents, TileType[] recipeIngredients)
        {
            int totalCells = grid.Cols * grid.Rows;

            // Build a list of all ingredient tiles to place from the basket
            var ingredientTiles = new List<TileType>();
            foreach (var kvp in basketContents)
            {
                if (TileTypeHelper.IsIngredient(kvp.Key))
                {
                    for (int i = 0; i < kvp.Value; i++)
                    {
                        ingredientTiles.Add(kvp.Key);
                    }
                }
            }

            // Shuffle ingredient placement order using Fisher-Yates
            ShuffleList(ingredientTiles);

            // Build a flat list of all cell positions and shuffle them for random placement
            var positions = new List<Vector2Int>(totalCells);
            for (int c = 0; c < grid.Cols; c++)
            {
                for (int r = 0; r < grid.Rows; r++)
                {
                    positions.Add(new Vector2Int(c, r));
                }
            }
            ShuffleList(positions);

            // Track which positions get ingredients vs fillers
            var ingredientPositions = new HashSet<Vector2Int>();
            int ingredientIndex = 0;

            // First pass: assign ingredient positions (up to what we have)
            int maxIngredients = Mathf.Min(ingredientTiles.Count, totalCells);
            for (int i = 0; i < positions.Count && ingredientIndex < maxIngredients; i++)
            {
                ingredientPositions.Add(positions[i]);
                ingredientIndex++;
            }

            // Now fill the grid column by column, bottom to top (matching GridGenerator pattern)
            // This allows left/below match checking during placement
            int placedIngredients = 0;
            int fallbackToFiller = 0;

            for (int c = 0; c < grid.Cols; c++)
            {
                for (int r = 0; r < grid.Rows; r++)
                {
                    var pos = new Vector2Int(c, r);

                    if (ingredientPositions.Contains(pos))
                    {
                        // Place an ingredient with match prevention
                        var type = GetSafeIngredientType(grid, c, r, ingredientTiles, recipeIngredients);
                        var tile = new Tile(type, pos);
                        grid.SetTile(c, r, tile);

                        if (TileTypeHelper.IsIngredient(type))
                            placedIngredients++;
                        else
                            fallbackToFiller++;
                    }
                    else
                    {
                        // Place a filler with match prevention
                        var type = GetSafeFillerType(grid, c, r);
                        var tile = new Tile(type, pos);
                        grid.SetTile(c, r, tile);
                    }
                }
            }

            if (fallbackToFiller > 0)
            {
                Debug.LogWarning($"[KitchenGridGenerator] {fallbackToFiller} ingredient(s) fell back to filler! " +
                    $"Placed {placedIngredients}/{ingredientTiles.Count + placedIngredients} ingredients. " +
                    $"Remaining in list: {ingredientTiles.Count}");
            }
            else
            {
                Debug.Log($"[KitchenGridGenerator] All {placedIngredients} ingredients placed successfully.");
            }
        }

        /// <summary>
        /// Returns an ingredient type from the available list that does not create
        /// a recipe match or filler match at the given position.
        /// </summary>
        private static TileType GetSafeIngredientType(GridData grid, int col, int row,
            List<TileType> availableIngredients, TileType[] recipeIngredients)
        {
            if (availableIngredients.Count == 0)
                return GetRandomFiller();

            for (int attempt = 0; attempt < MAX_RETRIES; attempt++)
            {
                int index = Random.Range(0, availableIngredients.Count);
                TileType candidate = availableIngredients[index];

                if (!WouldCreateInitialMatch(grid, col, row, candidate, recipeIngredients))
                {
                    availableIngredients.RemoveAt(index);
                    return candidate;
                }
            }

            // Fallback: try each remaining ingredient
            for (int i = availableIngredients.Count - 1; i >= 0; i--)
            {
                if (!WouldCreateInitialMatch(grid, col, row, availableIngredients[i], recipeIngredients))
                {
                    TileType type = availableIngredients[i];
                    availableIngredients.RemoveAt(i);
                    return type;
                }
            }

            // Last resort: just take the first one (may create a match, but we have grid retries)
            TileType fallback = availableIngredients[0];
            availableIngredients.RemoveAt(0);
            return fallback;
        }

        /// <summary>
        /// Returns a weighted random filler type that does not create a
        /// 3-in-a-row filler match at the given position.
        /// Uses active filler override if set, otherwise defaults.
        /// </summary>
        private static TileType GetSafeFillerType(GridData grid, int col, int row)
        {
            for (int attempt = 0; attempt < MAX_RETRIES; attempt++)
            {
                TileType candidate = GetRandomFiller();
                if (!WouldCreateFillerMatchAtPosition(grid, col, row, candidate))
                    return candidate;
            }

            // Fallback: try each active filler type explicitly
            TileType[] fallbackFillers = _activeFillerOverride ?? _fillerTypes;
            for (int i = 0; i < fallbackFillers.Length; i++)
            {
                if (!WouldCreateFillerMatchAtPosition(grid, col, row, fallbackFillers[i]))
                    return fallbackFillers[i];
            }

            // Last resort: return the first active filler
            return fallbackFillers[0];
        }

        /// <summary>
        /// Checks if placing a tile of the given type at (col, row) would create
        /// a recipe match (3 different recipe ingredients aligned) or a filler match
        /// (3 same fillers aligned) with already-placed neighbors.
        /// Only checks left and below since we fill left-to-right, bottom-to-top.
        /// </summary>
        private static bool WouldCreateInitialMatch(GridData grid, int col, int row,
            TileType candidateType, TileType[] recipeIngredients)
        {
            // Check filler match (3 same fillers in a row)
            if (TileTypeHelper.IsFiller(candidateType))
            {
                if (WouldCreateFillerMatchAtPosition(grid, col, row, candidateType))
                    return true;
            }

            // Check recipe match: temporarily place and check
            // A recipe match is 3 different ingredients all belonging to the recipe
            if (TileTypeHelper.IsIngredient(candidateType))
            {
                // Temporarily place the candidate
                var tempTile = new Tile(candidateType, new Vector2Int(col, row));
                grid.SetTile(col, row, tempTile);

                bool hasRecipeMatch = CheckLocalRecipeMatch(grid, col, row, recipeIngredients);

                // Remove the temporary tile
                grid.ClearTile(col, row);

                if (hasRecipeMatch) return true;
            }

            return false;
        }

        /// <summary>
        /// Checks if there is a recipe match involving position (col, row)
        /// by examining all horizontal and vertical triplets that include this cell.
        /// </summary>
        private static bool CheckLocalRecipeMatch(GridData grid, int col, int row, TileType[] recipeIngredients)
        {
            // Check horizontal triplets containing (col, row)
            for (int offset = 0; offset < 3; offset++)
            {
                int startCol = col - offset;
                if (startCol >= 0 && startCol + 2 < grid.Cols)
                {
                    if (IsRecipeTriplet(grid, startCol, row, 1, 0, recipeIngredients))
                        return true;
                }
            }

            // Check vertical triplets containing (col, row)
            for (int offset = 0; offset < 3; offset++)
            {
                int startRow = row - offset;
                if (startRow >= 0 && startRow + 2 < grid.Rows)
                {
                    if (IsRecipeTriplet(grid, col, startRow, 0, 1, recipeIngredients))
                        return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Checks if 3 consecutive cells form a recipe triplet:
        /// all different, all ingredients, all in the recipe.
        /// </summary>
        private static bool IsRecipeTriplet(GridData grid, int startCol, int startRow,
            int dCol, int dRow, TileType[] recipeIngredients)
        {
            TileType t0 = TileType.None;
            TileType t1 = TileType.None;
            TileType t2 = TileType.None;

            for (int i = 0; i < 3; i++)
            {
                int c = startCol + i * dCol;
                int r = startRow + i * dRow;

                var matchable = grid.GetTile(c, r);
                if (matchable == null) return false;

                var tile = matchable as Tile;
                if (tile == null || !TileTypeHelper.IsIngredient(tile.Type)) return false;

                switch (i)
                {
                    case 0: t0 = tile.Type; break;
                    case 1: t1 = tile.Type; break;
                    case 2: t2 = tile.Type; break;
                }
            }

            // All 3 must be different
            if (t0 == t1 || t0 == t2 || t1 == t2) return false;

            // All 3 must be in the recipe
            bool inRecipe0 = false, inRecipe1 = false, inRecipe2 = false;
            for (int i = 0; i < recipeIngredients.Length; i++)
            {
                if (recipeIngredients[i] == t0) inRecipe0 = true;
                if (recipeIngredients[i] == t1) inRecipe1 = true;
                if (recipeIngredients[i] == t2) inRecipe2 = true;
            }

            return inRecipe0 && inRecipe1 && inRecipe2;
        }

        /// <summary>
        /// Checks if placing a filler of the given type at (col, row) would create
        /// a 3-in-a-row filler match by checking left/below neighbors.
        /// </summary>
        private static bool WouldCreateFillerMatchAtPosition(GridData grid, int col, int row, TileType fillerType)
        {
            string displayName = TileTypeHelper.ToDisplayName(fillerType);

            // Check horizontal: 2 tiles to the left
            if (col >= 2)
            {
                var left1 = grid.GetTile(col - 1, row);
                var left2 = grid.GetTile(col - 2, row);
                if (left1 != null && left2 != null
                    && left1.TileType == displayName && left2.TileType == displayName)
                    return true;
            }

            // Check vertical: 2 tiles below
            if (row >= 2)
            {
                var below1 = grid.GetTile(col, row - 1);
                var below2 = grid.GetTile(col, row - 2);
                if (below1 != null && below2 != null
                    && below1.TileType == displayName && below2.TileType == displayName)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Returns a random filler type. If an active filler override is set, uses
        /// equal-weight distribution among the override fillers. Otherwise falls back
        /// to the default weighted distribution (Charbon 25%, Maggi 25%, Eau 20%, Ustensile 30%).
        /// </summary>
        private static TileType GetRandomFiller()
        {
            // Use override fillers if set (level-specific filler subset)
            if (_activeFillerOverride != null)
            {
                float roll = Random.value;
                for (int i = 0; i < _activeFillerCumulativeWeights.Length; i++)
                {
                    if (roll <= _activeFillerCumulativeWeights[i])
                        return _activeFillerOverride[i];
                }
                return _activeFillerOverride[_activeFillerOverride.Length - 1];
            }

            // Default weighted distribution
            float defaultRoll = Random.value;
            for (int i = 0; i < _fillerCumulativeWeights.Length; i++)
            {
                if (defaultRoll <= _fillerCumulativeWeights[i])
                    return _fillerTypes[i];
            }
            return _fillerTypes[_fillerTypes.Length - 1];
        }

        /// <summary>
        /// Fisher-Yates shuffle for a generic list. In-place, O(n).
        /// </summary>
        private static void ShuffleList<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                T temp = list[i];
                list[i] = list[j];
                list[j] = temp;
            }
        }

        /// <summary>
        /// Emergency measure: places recipe ingredients in adjacent positions on the grid
        /// to guarantee at least one valid swap can create a recipe match.
        /// Replaces filler tiles only (never overwrites existing ingredients).
        /// </summary>
        private static void ForceRecipeIngredientSpread(GridData grid, TileType[] recipeIngredients)
        {
            if (recipeIngredients == null || recipeIngredients.Length < 3) return;

            // Strategy: find a horizontal triplet of filler tiles and place
            // recipe ingredients in a pattern that allows a single swap to match.
            // Pattern: [A][B][filler] with [C] adjacent to one end
            // => swapping C into the triplet creates [A][B][C] = recipe match

            // Try horizontal placement: place A, B adjacent, C one swap away
            for (int row = 0; row < grid.Rows; row++)
            {
                for (int col = 0; col <= grid.Cols - 3; col++)
                {
                    // Check if we can place 3 ingredients in this row
                    bool canPlace = true;
                    for (int i = 0; i < 3; i++)
                    {
                        var existing = grid.GetTile(col + i, row) as Tile;
                        if (existing != null && TileTypeHelper.IsIngredient(existing.Type))
                        {
                            canPlace = false;
                            break;
                        }
                    }

                    if (!canPlace) continue;

                    // Place A at col, B at col+1
                    grid.SetTile(col, row, new Tile(recipeIngredients[0], new Vector2Int(col, row)));
                    grid.SetTile(col + 1, row, new Tile(recipeIngredients[1], new Vector2Int(col + 1, row)));

                    // Place a filler at col+2 and put C somewhere swappable into col+2
                    // Put C at col+3 (if available) or row above/below col+2
                    var fillerType = GetRandomFiller();
                    grid.SetTile(col + 2, row, new Tile(fillerType, new Vector2Int(col + 2, row)));

                    bool placedC = false;

                    // Try right of the triplet
                    if (col + 3 < grid.Cols)
                    {
                        grid.SetTile(col + 3, row, new Tile(recipeIngredients[2], new Vector2Int(col + 3, row)));
                        placedC = true;
                    }

                    // Try above
                    if (!placedC && row + 1 < grid.Rows)
                    {
                        grid.SetTile(col + 2, row + 1, new Tile(recipeIngredients[2], new Vector2Int(col + 2, row + 1)));
                        placedC = true;
                    }

                    // Try below
                    if (!placedC && row - 1 >= 0)
                    {
                        grid.SetTile(col + 2, row - 1, new Tile(recipeIngredients[2], new Vector2Int(col + 2, row - 1)));
                        placedC = true;
                    }

                    if (placedC)
                    {
                        Debug.Log($"[KitchenGridGenerator] Force-seeded recipe ingredients at row {row}, col {col}.");

                        // Verify it actually works
                        if (RecipeMatchDetector.HasAnyValidMove(grid, recipeIngredients))
                        {
                            return;
                        }
                    }
                }
            }

            // Vertical fallback
            for (int col = 0; col < grid.Cols; col++)
            {
                for (int row = 0; row <= grid.Rows - 3; row++)
                {
                    bool canPlace = true;
                    for (int i = 0; i < 3; i++)
                    {
                        var existing = grid.GetTile(col, row + i) as Tile;
                        if (existing != null && TileTypeHelper.IsIngredient(existing.Type))
                        {
                            canPlace = false;
                            break;
                        }
                    }

                    if (!canPlace) continue;

                    grid.SetTile(col, row, new Tile(recipeIngredients[0], new Vector2Int(col, row)));
                    grid.SetTile(col, row + 1, new Tile(recipeIngredients[1], new Vector2Int(col, row + 1)));

                    var fillerType = GetRandomFiller();
                    grid.SetTile(col, row + 2, new Tile(fillerType, new Vector2Int(col, row + 2)));

                    bool placedC = false;

                    if (row + 3 < grid.Rows)
                    {
                        grid.SetTile(col, row + 3, new Tile(recipeIngredients[2], new Vector2Int(col, row + 3)));
                        placedC = true;
                    }

                    if (!placedC && col + 1 < grid.Cols)
                    {
                        grid.SetTile(col + 1, row + 2, new Tile(recipeIngredients[2], new Vector2Int(col + 1, row + 2)));
                        placedC = true;
                    }

                    if (!placedC && col - 1 >= 0)
                    {
                        grid.SetTile(col - 1, row + 2, new Tile(recipeIngredients[2], new Vector2Int(col - 1, row + 2)));
                        placedC = true;
                    }

                    if (placedC && RecipeMatchDetector.HasAnyValidMove(grid, recipeIngredients))
                    {
                        Debug.Log($"[KitchenGridGenerator] Force-seeded recipe ingredients (vertical) at col {col}, row {row}.");
                        return;
                    }
                }
            }

            Debug.LogError("[KitchenGridGenerator] CRITICAL: Could not force-seed recipe ingredients. Grid may be unwinnable.");
        }

        /// <summary>
        /// Logs the actual ingredient counts on the grid vs what was requested from the basket.
        /// Helps diagnose ingredient loss during grid generation.
        /// </summary>
        private static void LogGridIngredientCounts(GridData grid,
            Dictionary<TileType, int> basketContents, TileType[] recipeIngredients)
        {
            var gridCounts = new Dictionary<TileType, int>();
            int totalIngredients = 0;
            int totalFillers = 0;

            for (int c = 0; c < grid.Cols; c++)
            {
                for (int r = 0; r < grid.Rows; r++)
                {
                    var tile = grid.GetTile(c, r) as Tile;
                    if (tile == null) continue;

                    if (TileTypeHelper.IsIngredient(tile.Type))
                    {
                        if (!gridCounts.ContainsKey(tile.Type))
                            gridCounts[tile.Type] = 0;
                        gridCounts[tile.Type]++;
                        totalIngredients++;
                    }
                    else
                    {
                        totalFillers++;
                    }
                }
            }

            var sb = new System.Text.StringBuilder();
            sb.Append($"[KitchenGridGenerator] Grid {grid.Cols}x{grid.Rows} = {grid.Cols * grid.Rows} cells. ");
            sb.Append($"Ingredients: {totalIngredients}, Fillers: {totalFillers}. ");
            sb.Append("Per type:");

            foreach (var kvp in basketContents)
            {
                int onGrid = gridCounts.ContainsKey(kvp.Key) ? gridCounts[kvp.Key] : 0;
                string status = onGrid == kvp.Value ? "OK" : "MISMATCH";
                sb.Append($" {kvp.Key}={onGrid}/{kvp.Value}({status})");
            }

            if (totalIngredients < basketContents.Values.Sum())
                Debug.LogError(sb.ToString());
            else
                Debug.Log(sb.ToString());
        }
    }
}
