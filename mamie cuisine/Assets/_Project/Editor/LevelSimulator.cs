using MamieCuisine.Data;
using MamieCuisine.Utils;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// AI strategy for level simulation.
    /// </summary>
    public enum AIStrategy
    {
        Random,
        Greedy,
        RecipeFocused
    }

    /// <summary>
    /// Results of a level simulation run.
    /// </summary>
    public class SimulationResult
    {
        public int TotalRuns;
        public int Wins;
        public float WinRate => TotalRuns > 0 ? (float)Wins / TotalRuns : 0;
        public float AvgScore;
        public float AvgFireValue;
        public int MinScore = int.MaxValue;
        public int MaxScore = int.MinValue;
        public int[] StarDistribution = new int[4]; // [0]=0star, [1]=1star, [2]=2star, [3]=3star

        public void RecordRun(bool won, int score, float avgFire, int stars)
        {
            TotalRuns++;
            if (won) Wins++;
            AvgScore = (AvgScore * (TotalRuns - 1) + score) / TotalRuns;
            AvgFireValue = (AvgFireValue * (TotalRuns - 1) + avgFire) / TotalRuns;
            MinScore = Mathf.Min(MinScore, score);
            MaxScore = Mathf.Max(MaxScore, score);
            if (stars >= 0 && stars < StarDistribution.Length)
            {
                StarDistribution[stars]++;
            }
        }
    }

    /// <summary>
    /// Headless level simulation engine for testing level balance.
    /// Does NOT use MonoBehaviour - pure C# logic for Editor use.
    ///
    /// Match rules (matching the real game):
    ///   - Fillers: 3+ SAME filler type in a row/column -> destroyed, fire/score boost
    ///   - Recipe:  3 DIFFERENT ingredient types in a row/column -> 1 dish produced
    ///              (ingredients are protected and NOT destroyed by filler matches)
    /// </summary>
    public class LevelSimulator
    {
        private const int KITCHEN_ROWS = GameConstants.KITCHEN_ROWS;
        private const int KITCHEN_COLS = GameConstants.KITCHEN_COLS;
        private const int KITCHEN_TOTAL_CELLS = GameConstants.KITCHEN_TOTAL_CELLS;
        private const float KITCHEN_INGREDIENT_RARITY = GameConstants.KITCHEN_INGREDIENT_RARITY;
        private const float FIRE_MAX = GameConstants.FIRE_MAX;
        private const float FIRE_DECAY_BASE_RATE = GameConstants.FIRE_DECAY_BASE_RATE;
        private const float FIRE_BOOST_DISH = GameConstants.FIRE_BOOST_DISH;
        private const float FIRE_BOOST_FILLER = GameConstants.FIRE_BOOST_FILLER;
        private const float FIRE_BOOST_CHARBON = GameConstants.FIRE_BOOST_CHARBON;
        private const float FIRE_BOOST_CASCADE = GameConstants.FIRE_BOOST_CASCADE;
        private const int BASE_MATCH_SCORE = GameConstants.BASE_MATCH_SCORE;
        private const int SCORE_CHARBON = GameConstants.SCORE_CHARBON;
        private const int SCORE_MAGGI = GameConstants.SCORE_MAGGI;
        private const int SCORE_PIMENT = GameConstants.SCORE_PIMENT;
        private const int SCORE_EAU = GameConstants.SCORE_EAU;
        private const int SCORE_USTENSILE = GameConstants.SCORE_USTENSILE;
        private const int COMBO_BONUS_3 = GameConstants.COMBO_BONUS_3;
        private const int COMBO_BONUS_5 = GameConstants.COMBO_BONUS_5;
        private const float STAR_2_MIN_FIRE_AVERAGE = GameConstants.STAR_2_MIN_FIRE_AVERAGE;
        private const float STAR_3_MIN_FIRE_AVERAGE = GameConstants.STAR_3_MIN_FIRE_AVERAGE;
        private const int STAR_3_MIN_CASCADE_X3 = GameConstants.STAR_3_MIN_CASCADE_X3;

        private enum TileType
        {
            Empty = -1,
            Ingredient1 = 0,
            Ingredient2 = 1,
            Ingredient3 = 2,
            Charbon = 10,
            Maggi = 11,
            Piment = 12,
            Eau = 13,
            Ustensile = 14
        }

        private class GridState
        {
            public TileType[,] Grid = new TileType[KITCHEN_ROWS, KITCHEN_COLS];
            public float Fire;
            public int Score;
            public int DishesProduced;
            public int CascadeX3Count;
            public List<float> FireSamples = new List<float>();
        }

        private class Move
        {
            public int Row1, Col1, Row2, Col2;
            public int EstimatedValue; // higher = better move
        }

        private System.Random rng;

        public SimulationResult RunSimulation(SO_LevelConfig level, int trials = 100, AIStrategy strategy = AIStrategy.Greedy)
        {
            if (level == null || level.dish == null)
            {
                Debug.LogWarning("LevelSimulator: Cannot simulate null level or level with null dish.");
                return new SimulationResult();
            }

            SimulationResult result = new SimulationResult();
            rng = new System.Random();

            for (int i = 0; i < trials; i++)
            {
                var (won, score, avgFire, stars) = SimulateSingleRun(level, strategy);
                result.RecordRun(won, score, avgFire, stars);
            }

            return result;
        }

        private (bool won, int score, float avgFire, int stars) SimulateSingleRun(SO_LevelConfig level, AIStrategy strategy)
        {
            GridState state = new GridState
            {
                Fire = level.fireStartValue,
                Score = 0,
                DishesProduced = 0,
                CascadeX3Count = 0
            };

            InitializeGrid(state.Grid);

            int maxMoves = 200;
            int moveCount = 0;

            while (state.Fire > 0 && state.DishesProduced < level.targetDishes && moveCount < maxMoves)
            {
                state.FireSamples.Add(state.Fire);

                // Decay fire
                float decayRate = FIRE_DECAY_BASE_RATE * level.fireDecayMultiplier;
                state.Fire = Mathf.Max(0, state.Fire - decayRate);

                // Find and execute a move
                Move move = SelectMove(state, strategy);
                if (move == null)
                {
                    ShuffleGrid(state.Grid);
                    moveCount++;
                    continue;
                }

                ExecuteMove(state, move);
                moveCount++;
            }

            bool won = state.DishesProduced >= level.targetDishes && state.Fire > 0;
            float avgFire = state.FireSamples.Count > 0 ? (float)state.FireSamples.Average() : 0;
            int stars = CalculateStars(won, avgFire, state.CascadeX3Count);

            return (won, state.Score, avgFire, stars);
        }

        // ─── Grid Initialization ────────────────────────────────────────────

        private void InitializeGrid(TileType[,] grid)
        {
            for (int r = 0; r < KITCHEN_ROWS; r++)
            {
                for (int c = 0; c < KITCHEN_COLS; c++)
                {
                    grid[r, c] = GenerateRandomTile();
                }
            }

            // Ensure no immediate filler matches or recipe matches on startup
            for (int r = 0; r < KITCHEN_ROWS; r++)
            {
                for (int c = 0; c < KITCHEN_COLS; c++)
                {
                    int attempts = 0;
                    while ((HasFillerMatchAt(grid, r, c) || HasRecipeMatchAt(grid, r, c)) && attempts < 20)
                    {
                        grid[r, c] = GenerateRandomTile();
                        attempts++;
                    }
                }
            }
        }

        private TileType GenerateRandomTile()
        {
            float roll = (float)rng.NextDouble();
            if (roll < KITCHEN_INGREDIENT_RARITY / 3f)
                return TileType.Ingredient1;
            else if (roll < KITCHEN_INGREDIENT_RARITY * 2f / 3f)
                return TileType.Ingredient2;
            else if (roll < KITCHEN_INGREDIENT_RARITY)
                return TileType.Ingredient3;
            else
            {
                int fillerIndex = rng.Next(5);
                return (TileType)(10 + fillerIndex);
            }
        }

        // ─── Match Detection ────────────────────────────────────────────────

        private bool IsIngredient(TileType tile)
        {
            return tile == TileType.Ingredient1 || tile == TileType.Ingredient2 || tile == TileType.Ingredient3;
        }

        private bool IsFiller(TileType tile)
        {
            return tile >= TileType.Charbon && tile <= TileType.Ustensile;
        }

        /// <summary>
        /// Checks if position (r,c) is part of a filler match (3+ same filler in a line).
        /// Only applies to filler tiles.
        /// </summary>
        private bool HasFillerMatchAt(TileType[,] grid, int r, int c)
        {
            TileType tile = grid[r, c];
            if (tile == TileType.Empty || IsIngredient(tile)) return false;

            // Horizontal: 3 same
            if (c >= 2 && grid[r, c - 1] == tile && grid[r, c - 2] == tile) return true;
            if (c >= 1 && c < KITCHEN_COLS - 1 && grid[r, c - 1] == tile && grid[r, c + 1] == tile) return true;
            if (c < KITCHEN_COLS - 2 && grid[r, c + 1] == tile && grid[r, c + 2] == tile) return true;

            // Vertical: 3 same
            if (r >= 2 && grid[r - 1, c] == tile && grid[r - 2, c] == tile) return true;
            if (r >= 1 && r < KITCHEN_ROWS - 1 && grid[r - 1, c] == tile && grid[r + 1, c] == tile) return true;
            if (r < KITCHEN_ROWS - 2 && grid[r + 1, c] == tile && grid[r + 2, c] == tile) return true;

            return false;
        }

        /// <summary>
        /// Checks if position (r,c) is part of a recipe match
        /// (3 DIFFERENT ingredient types in a horizontal or vertical line).
        /// </summary>
        private bool HasRecipeMatchAt(TileType[,] grid, int r, int c)
        {
            TileType tile = grid[r, c];
            if (!IsIngredient(tile)) return false;

            // Check horizontal triplets containing (r,c)
            // (r, c-2..c), (r, c-1..c+1), (r, c..c+2)
            if (c >= 2 && IsRecipeTriplet(grid[r, c - 2], grid[r, c - 1], tile)) return true;
            if (c >= 1 && c < KITCHEN_COLS - 1 && IsRecipeTriplet(grid[r, c - 1], tile, grid[r, c + 1])) return true;
            if (c < KITCHEN_COLS - 2 && IsRecipeTriplet(tile, grid[r, c + 1], grid[r, c + 2])) return true;

            // Check vertical triplets containing (r,c)
            if (r >= 2 && IsRecipeTriplet(grid[r - 2, c], grid[r - 1, c], tile)) return true;
            if (r >= 1 && r < KITCHEN_ROWS - 1 && IsRecipeTriplet(grid[r - 1, c], tile, grid[r + 1, c])) return true;
            if (r < KITCHEN_ROWS - 2 && IsRecipeTriplet(tile, grid[r + 1, c], grid[r + 2, c])) return true;

            return false;
        }

        /// <summary>
        /// Returns true if the 3 tiles are 3 DIFFERENT ingredient types (a recipe match).
        /// </summary>
        private bool IsRecipeTriplet(TileType a, TileType b, TileType c)
        {
            if (!IsIngredient(a) || !IsIngredient(b) || !IsIngredient(c)) return false;
            return a != b && b != c && a != c;
        }

        /// <summary>
        /// Checks if a swap at (r,c) creates any valid match (filler or recipe).
        /// Used by HasMatchAt for general detection.
        /// </summary>
        private bool HasMatchAt(TileType[,] grid, int r, int c)
        {
            return HasFillerMatchAt(grid, r, c) || HasRecipeMatchAt(grid, r, c);
        }

        // ─── Move Selection ─────────────────────────────────────────────────

        private Move SelectMove(GridState state, AIStrategy strategy)
        {
            List<Move> validMoves = FindAllValidMoves(state.Grid);
            if (validMoves.Count == 0) return null;

            return strategy switch
            {
                AIStrategy.Random => validMoves[rng.Next(validMoves.Count)],
                AIStrategy.Greedy => validMoves.OrderByDescending(m => m.EstimatedValue).First(),
                AIStrategy.RecipeFocused => SelectRecipeFocusedMove(state.Grid, validMoves),
                _ => validMoves[0]
            };
        }

        private Move SelectRecipeFocusedMove(TileType[,] grid, List<Move> validMoves)
        {
            // Strongly prefer moves that create recipe matches
            foreach (var move in validMoves.OrderByDescending(m => m.EstimatedValue))
            {
                if (WouldCreateRecipeMatch(grid, move))
                    return move;
            }
            return validMoves.OrderByDescending(m => m.EstimatedValue).First();
        }

        private bool WouldCreateRecipeMatch(TileType[,] grid, Move move)
        {
            // Simulate the swap, check for recipe matches, swap back
            Swap(grid, move.Row1, move.Col1, move.Row2, move.Col2);
            bool hasRecipe = HasRecipeMatchAt(grid, move.Row1, move.Col1)
                          || HasRecipeMatchAt(grid, move.Row2, move.Col2);
            Swap(grid, move.Row1, move.Col1, move.Row2, move.Col2);
            return hasRecipe;
        }

        private List<Move> FindAllValidMoves(TileType[,] grid)
        {
            List<Move> moves = new List<Move>();

            for (int r = 0; r < KITCHEN_ROWS; r++)
            {
                for (int c = 0; c < KITCHEN_COLS; c++)
                {
                    // Try swapping right
                    if (c < KITCHEN_COLS - 1)
                    {
                        Swap(grid, r, c, r, c + 1);
                        bool hasMatch = HasMatchAt(grid, r, c) || HasMatchAt(grid, r, c + 1);
                        if (hasMatch)
                        {
                            bool hasRecipe = HasRecipeMatchAt(grid, r, c) || HasRecipeMatchAt(grid, r, c + 1);
                            moves.Add(new Move
                            {
                                Row1 = r, Col1 = c,
                                Row2 = r, Col2 = c + 1,
                                EstimatedValue = hasRecipe ? 100 : EstimateFillerDestroyed(grid, r, c, r, c + 1)
                            });
                        }
                        Swap(grid, r, c, r, c + 1);
                    }

                    // Try swapping down
                    if (r < KITCHEN_ROWS - 1)
                    {
                        Swap(grid, r, c, r + 1, c);
                        bool hasMatch = HasMatchAt(grid, r, c) || HasMatchAt(grid, r + 1, c);
                        if (hasMatch)
                        {
                            bool hasRecipe = HasRecipeMatchAt(grid, r, c) || HasRecipeMatchAt(grid, r + 1, c);
                            moves.Add(new Move
                            {
                                Row1 = r, Col1 = c,
                                Row2 = r + 1, Col2 = c,
                                EstimatedValue = hasRecipe ? 100 : EstimateFillerDestroyed(grid, r, c, r + 1, c)
                            });
                        }
                        Swap(grid, r, c, r + 1, c);
                    }
                }
            }

            return moves;
        }

        private int EstimateFillerDestroyed(TileType[,] grid, int r1, int c1, int r2, int c2)
        {
            int count = 0;
            if (HasFillerMatchAt(grid, r1, c1)) count += 3;
            if (HasFillerMatchAt(grid, r2, c2)) count += 3;
            return count;
        }

        private void Swap(TileType[,] grid, int r1, int c1, int r2, int c2)
        {
            (grid[r1, c1], grid[r2, c2]) = (grid[r2, c2], grid[r1, c1]);
        }

        // ─── Move Execution & Match Processing ─────────────────────────────

        private void ExecuteMove(GridState state, Move move)
        {
            Swap(state.Grid, move.Row1, move.Col1, move.Row2, move.Col2);
            int cascadeSteps = 0;
            ProcessMatches(state, ref cascadeSteps);
        }

        private void ProcessMatches(GridState state, ref int cascadeSteps)
        {
            bool foundMatch = true;
            while (foundMatch)
            {
                foundMatch = false;

                // --- Phase 1: Find and process RECIPE matches (3 different ingredients) ---
                int recipesThisStep = FindAndProcessRecipeMatches(state);
                if (recipesThisStep > 0) foundMatch = true;

                // --- Phase 2: Find and process FILLER matches (3+ same filler) ---
                bool[,] fillerToRemove = new bool[KITCHEN_ROWS, KITCHEN_COLS];
                bool hasFillerMatch = FindFillerMatches(state.Grid, fillerToRemove);

                if (hasFillerMatch)
                {
                    foundMatch = true;
                    RemoveFillerTiles(state, fillerToRemove);
                }

                if (foundMatch)
                {
                    ApplyGravity(state.Grid);
                    cascadeSteps++;

                    if (cascadeSteps >= 3)
                    {
                        state.CascadeX3Count++;
                        state.Fire = Mathf.Min(FIRE_MAX, state.Fire + FIRE_BOOST_CASCADE);
                        state.Score += COMBO_BONUS_3;
                        if (cascadeSteps >= 5) state.Score += COMBO_BONUS_5 - COMBO_BONUS_3;
                    }
                }
            }
        }

        /// <summary>
        /// Scans the grid for recipe matches (3 different ingredients in a line).
        /// Produces dishes and scores but does NOT remove the ingredients (they are protected).
        /// Returns number of recipes found.
        /// </summary>
        private int FindAndProcessRecipeMatches(GridState state)
        {
            var grid = state.Grid;
            int recipesFound = 0;
            // Track which cells were part of a recipe this step to avoid double-counting
            bool[,] usedInRecipe = new bool[KITCHEN_ROWS, KITCHEN_COLS];

            // Scan horizontal triplets
            for (int r = 0; r < KITCHEN_ROWS; r++)
            {
                for (int c = 0; c <= KITCHEN_COLS - 3; c++)
                {
                    if (usedInRecipe[r, c] || usedInRecipe[r, c + 1] || usedInRecipe[r, c + 2])
                        continue;

                    if (IsRecipeTriplet(grid[r, c], grid[r, c + 1], grid[r, c + 2]))
                    {
                        recipesFound++;
                        state.DishesProduced++;
                        state.Score += BASE_MATCH_SCORE;
                        state.Fire = Mathf.Min(FIRE_MAX, state.Fire + FIRE_BOOST_DISH);

                        usedInRecipe[r, c] = true;
                        usedInRecipe[r, c + 1] = true;
                        usedInRecipe[r, c + 2] = true;

                        // CONSUME the matched ingredients — in the real game a
                        // recipe match destroys its tiles (only NON-matched
                        // ingredients are protected). Leaving them in place made
                        // ProcessMatches re-find the same triplet forever: an
                        // infinite loop that hung the whole EditMode test suite.
                        grid[r, c] = TileType.Empty;
                        grid[r, c + 1] = TileType.Empty;
                        grid[r, c + 2] = TileType.Empty;
                    }
                }
            }

            // Scan vertical triplets
            for (int r = 0; r <= KITCHEN_ROWS - 3; r++)
            {
                for (int c = 0; c < KITCHEN_COLS; c++)
                {
                    if (usedInRecipe[r, c] || usedInRecipe[r + 1, c] || usedInRecipe[r + 2, c])
                        continue;

                    if (IsRecipeTriplet(grid[r, c], grid[r + 1, c], grid[r + 2, c]))
                    {
                        recipesFound++;
                        state.DishesProduced++;
                        state.Score += BASE_MATCH_SCORE;
                        state.Fire = Mathf.Min(FIRE_MAX, state.Fire + FIRE_BOOST_DISH);

                        usedInRecipe[r, c] = true;
                        usedInRecipe[r + 1, c] = true;
                        usedInRecipe[r + 2, c] = true;

                        // Consume the matched ingredients (see horizontal scan).
                        grid[r, c] = TileType.Empty;
                        grid[r + 1, c] = TileType.Empty;
                        grid[r + 2, c] = TileType.Empty;
                    }
                }
            }

            return recipesFound;
        }

        /// <summary>
        /// Finds all filler matches (3+ same filler type in a line).
        /// Marks cells for removal. Returns true if any found.
        /// </summary>
        private bool FindFillerMatches(TileType[,] grid, bool[,] toRemove)
        {
            bool found = false;

            for (int r = 0; r < KITCHEN_ROWS; r++)
            {
                for (int c = 0; c < KITCHEN_COLS; c++)
                {
                    if (HasFillerMatchAt(grid, r, c))
                    {
                        MarkFillerMatchForRemoval(grid, r, c, toRemove);
                        found = true;
                    }
                }
            }

            return found;
        }

        private void MarkFillerMatchForRemoval(TileType[,] grid, int r, int c, bool[,] toRemove)
        {
            TileType tile = grid[r, c];
            if (tile == TileType.Empty || IsIngredient(tile)) return;

            // Horizontal
            int hCount = 1;
            int left = c - 1;
            while (left >= 0 && grid[r, left] == tile) { hCount++; left--; }
            int right = c + 1;
            while (right < KITCHEN_COLS && grid[r, right] == tile) { hCount++; right++; }

            if (hCount >= 3)
            {
                for (int i = left + 1; i < right; i++)
                    toRemove[r, i] = true;
            }

            // Vertical
            int vCount = 1;
            int top = r - 1;
            while (top >= 0 && grid[top, c] == tile) { vCount++; top--; }
            int bottom = r + 1;
            while (bottom < KITCHEN_ROWS && grid[bottom, c] == tile) { vCount++; bottom++; }

            if (vCount >= 3)
            {
                for (int i = top + 1; i < bottom; i++)
                    toRemove[i, c] = true;
            }
        }

        /// <summary>
        /// Removes filler tiles marked for removal and awards score/fire.
        /// Ingredients are NEVER removed (protected).
        /// </summary>
        private void RemoveFillerTiles(GridState state, bool[,] toRemove)
        {
            for (int r = 0; r < KITCHEN_ROWS; r++)
            {
                for (int c = 0; c < KITCHEN_COLS; c++)
                {
                    if (!toRemove[r, c]) continue;

                    TileType tile = state.Grid[r, c];

                    // Score for fillers
                    int tileScore = tile switch
                    {
                        TileType.Charbon => SCORE_CHARBON,
                        TileType.Maggi => SCORE_MAGGI,
                        TileType.Piment => SCORE_PIMENT,
                        TileType.Eau => SCORE_EAU,
                        TileType.Ustensile => SCORE_USTENSILE,
                        _ => 0
                    };
                    state.Score += tileScore;

                    // Fire boost
                    float fireBoost = tile switch
                    {
                        TileType.Charbon => FIRE_BOOST_CHARBON,
                        _ when IsFiller(tile) => FIRE_BOOST_FILLER,
                        _ => 0
                    };
                    state.Fire = Mathf.Min(FIRE_MAX, state.Fire + fireBoost);

                    state.Grid[r, c] = TileType.Empty;
                }
            }
        }

        // ─── Gravity & Shuffle ──────────────────────────────────────────────

        private void ApplyGravity(TileType[,] grid)
        {
            for (int c = 0; c < KITCHEN_COLS; c++)
            {
                int writePos = KITCHEN_ROWS - 1;
                for (int r = KITCHEN_ROWS - 1; r >= 0; r--)
                {
                    if (grid[r, c] != TileType.Empty)
                    {
                        grid[writePos, c] = grid[r, c];
                        if (writePos != r) grid[r, c] = TileType.Empty;
                        writePos--;
                    }
                }

                for (int r = writePos; r >= 0; r--)
                {
                    grid[r, c] = GenerateRandomTile();
                }
            }
        }

        private void ShuffleGrid(TileType[,] grid)
        {
            List<TileType> tiles = new List<TileType>();
            for (int r = 0; r < KITCHEN_ROWS; r++)
            {
                for (int c = 0; c < KITCHEN_COLS; c++)
                {
                    if (grid[r, c] != TileType.Empty)
                        tiles.Add(grid[r, c]);
                }
            }

            for (int i = tiles.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (tiles[i], tiles[j]) = (tiles[j], tiles[i]);
            }

            int idx = 0;
            for (int r = 0; r < KITCHEN_ROWS; r++)
            {
                for (int c = 0; c < KITCHEN_COLS; c++)
                {
                    if (idx < tiles.Count)
                        grid[r, c] = tiles[idx++];
                }
            }
        }

        // ─── Stars ──────────────────────────────────────────────────────────

        private int CalculateStars(bool won, float avgFire, int cascadeX3Count)
        {
            if (!won) return 0;

            int stars = 1;
            if (avgFire >= STAR_2_MIN_FIRE_AVERAGE) stars = 2;
            if (avgFire >= STAR_3_MIN_FIRE_AVERAGE && cascadeX3Count >= STAR_3_MIN_CASCADE_X3) stars = 3;

            return stars;
        }
    }
}
