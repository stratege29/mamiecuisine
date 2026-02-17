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
            public int EstimatedTilesDestroyed;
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

            int maxMoves = 200; // Safety limit to prevent infinite loops
            int moveCount = 0;

            while (state.Fire > 0 && state.DishesProduced < level.targetDishes && moveCount < maxMoves)
            {
                state.FireSamples.Add(state.Fire);

                // Decay fire
                float decayRate = FIRE_DECAY_BASE_RATE * level.fireDecayMultiplier;
                state.Fire = Mathf.Max(0, state.Fire - decayRate);

                // Find and execute a move
                Move move = SelectMove(state.Grid, strategy);
                if (move == null)
                {
                    // No valid moves - deadlock
                    ShuffleGrid(state.Grid);
                    moveCount++;
                    continue;
                }

                // Execute move
                ExecuteMove(state, move);
                moveCount++;
            }

            bool won = state.DishesProduced >= level.targetDishes && state.Fire > 0;
            float avgFire = state.FireSamples.Count > 0 ? state.FireSamples.Average() : 0;
            int stars = CalculateStars(won, avgFire, state.CascadeX3Count);

            return (won, state.Score, avgFire, stars);
        }

        private void InitializeGrid(TileType[,] grid)
        {
            for (int r = 0; r < KITCHEN_ROWS; r++)
            {
                for (int c = 0; c < KITCHEN_COLS; c++)
                {
                    grid[r, c] = GenerateRandomTile();
                }
            }

            // Ensure no immediate matches
            for (int r = 0; r < KITCHEN_ROWS; r++)
            {
                for (int c = 0; c < KITCHEN_COLS; c++)
                {
                    while (HasMatchAt(grid, r, c))
                    {
                        grid[r, c] = GenerateRandomTile();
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
                // Fillers: Charbon, Maggi, Piment, Eau, Ustensile
                int fillerIndex = rng.Next(5);
                return (TileType)(10 + fillerIndex);
            }
        }

        private bool HasMatchAt(TileType[,] grid, int r, int c)
        {
            TileType tile = grid[r, c];
            if (tile == TileType.Empty) return false;

            // Check horizontal
            if (c >= 2 && grid[r, c - 1] == tile && grid[r, c - 2] == tile) return true;
            if (c >= 1 && c < KITCHEN_COLS - 1 && grid[r, c - 1] == tile && grid[r, c + 1] == tile) return true;
            if (c < KITCHEN_COLS - 2 && grid[r, c + 1] == tile && grid[r, c + 2] == tile) return true;

            // Check vertical
            if (r >= 2 && grid[r - 1, c] == tile && grid[r - 2, c] == tile) return true;
            if (r >= 1 && r < KITCHEN_ROWS - 1 && grid[r - 1, c] == tile && grid[r + 1, c] == tile) return true;
            if (r < KITCHEN_ROWS - 2 && grid[r + 1, c] == tile && grid[r + 2, c] == tile) return true;

            return false;
        }

        private Move SelectMove(TileType[,] grid, AIStrategy strategy)
        {
            List<Move> validMoves = FindAllValidMoves(grid);
            if (validMoves.Count == 0) return null;

            return strategy switch
            {
                AIStrategy.Random => validMoves[rng.Next(validMoves.Count)],
                AIStrategy.Greedy => validMoves.OrderByDescending(m => m.EstimatedTilesDestroyed).First(),
                AIStrategy.RecipeFocused => SelectRecipeFocusedMove(grid, validMoves),
                _ => validMoves[0]
            };
        }

        private Move SelectRecipeFocusedMove(TileType[,] grid, List<Move> validMoves)
        {
            // Prefer moves that create recipe matches (3 different ingredients)
            foreach (var move in validMoves.OrderByDescending(m => m.EstimatedTilesDestroyed))
            {
                if (WouldCreateRecipeMatch(grid, move))
                    return move;
            }

            // Fall back to greedy
            return validMoves.OrderByDescending(m => m.EstimatedTilesDestroyed).First();
        }

        private bool WouldCreateRecipeMatch(TileType[,] grid, Move move)
        {
            // Check if swapping would align 3 different ingredients
            // For simplicity, just check if any of the tiles involved is an ingredient
            TileType tile1 = grid[move.Row1, move.Col1];
            TileType tile2 = grid[move.Row2, move.Col2];
            return IsIngredient(tile1) || IsIngredient(tile2);
        }

        private bool IsIngredient(TileType tile)
        {
            return tile == TileType.Ingredient1 || tile == TileType.Ingredient2 || tile == TileType.Ingredient3;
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
                        if (HasMatchAt(grid, r, c) || HasMatchAt(grid, r, c + 1))
                        {
                            moves.Add(new Move
                            {
                                Row1 = r,
                                Col1 = c,
                                Row2 = r,
                                Col2 = c + 1,
                                EstimatedTilesDestroyed = EstimateDestroyedTiles(grid, r, c, r, c + 1)
                            });
                        }
                        Swap(grid, r, c, r, c + 1); // Swap back
                    }

                    // Try swapping down
                    if (r < KITCHEN_ROWS - 1)
                    {
                        Swap(grid, r, c, r + 1, c);
                        if (HasMatchAt(grid, r, c) || HasMatchAt(grid, r + 1, c))
                        {
                            moves.Add(new Move
                            {
                                Row1 = r,
                                Col1 = c,
                                Row2 = r + 1,
                                Col2 = c,
                                EstimatedTilesDestroyed = EstimateDestroyedTiles(grid, r, c, r + 1, c)
                            });
                        }
                        Swap(grid, r, c, r + 1, c); // Swap back
                    }
                }
            }

            return moves;
        }

        private int EstimateDestroyedTiles(TileType[,] grid, int r1, int c1, int r2, int c2)
        {
            int count = 0;
            if (HasMatchAt(grid, r1, c1)) count += 3;
            if (HasMatchAt(grid, r2, c2)) count += 3;
            return count;
        }

        private void Swap(TileType[,] grid, int r1, int c1, int r2, int c2)
        {
            (grid[r1, c1], grid[r2, c2]) = (grid[r2, c2], grid[r1, c1]);
        }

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
                bool[,] toRemove = new bool[KITCHEN_ROWS, KITCHEN_COLS];

                // Find all matches
                for (int r = 0; r < KITCHEN_ROWS; r++)
                {
                    for (int c = 0; c < KITCHEN_COLS; c++)
                    {
                        if (HasMatchAt(state.Grid, r, c))
                        {
                            MarkMatchesForRemoval(state.Grid, r, c, toRemove);
                            foundMatch = true;
                        }
                    }
                }

                if (foundMatch)
                {
                    // Remove marked tiles and score
                    RemoveTiles(state, toRemove);
                    ApplyGravity(state.Grid);
                    cascadeSteps++;

                    if (cascadeSteps >= 3)
                    {
                        state.CascadeX3Count++;
                        state.Fire = Mathf.Min(FIRE_MAX, state.Fire + FIRE_BOOST_CASCADE);
                        if (cascadeSteps >= 3) state.Score += COMBO_BONUS_3;
                        if (cascadeSteps >= 5) state.Score += COMBO_BONUS_5 - COMBO_BONUS_3; // Add difference
                    }
                }
            }
        }

        private void MarkMatchesForRemoval(TileType[,] grid, int r, int c, bool[,] toRemove)
        {
            TileType tile = grid[r, c];
            if (tile == TileType.Empty) return;

            // Check horizontal match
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

            // Check vertical match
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

        private void RemoveTiles(GridState state, bool[,] toRemove)
        {
            bool hasRecipeMatch = false;
            List<TileType> ingredientsInMatch = new List<TileType>();

            for (int r = 0; r < KITCHEN_ROWS; r++)
            {
                for (int c = 0; c < KITCHEN_COLS; c++)
                {
                    if (toRemove[r, c])
                    {
                        TileType tile = state.Grid[r, c];

                        // Track ingredients for recipe matching
                        if (IsIngredient(tile) && !ingredientsInMatch.Contains(tile))
                        {
                            ingredientsInMatch.Add(tile);
                        }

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
                            _ when tile >= TileType.Charbon => FIRE_BOOST_FILLER,
                            _ => 0
                        };
                        state.Fire = Mathf.Min(FIRE_MAX, state.Fire + fireBoost);

                        state.Grid[r, c] = TileType.Empty;
                    }
                }
            }

            // Check for recipe match (3 different ingredients)
            if (ingredientsInMatch.Count >= 3)
            {
                hasRecipeMatch = true;
                state.DishesProduced++;
                state.Score += BASE_MATCH_SCORE;
                state.Fire = Mathf.Min(FIRE_MAX, state.Fire + FIRE_BOOST_DISH);
            }
        }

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

                // Fill empty spaces with new tiles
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

            // Fisher-Yates shuffle
            for (int i = tiles.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (tiles[i], tiles[j]) = (tiles[j], tiles[i]);
            }

            // Place back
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

        private int CalculateStars(bool won, float avgFire, int cascadeX3Count)
        {
            if (!won) return 0;

            int stars = 1; // Objective met
            if (avgFire >= STAR_2_MIN_FIRE_AVERAGE) stars = 2;
            if (avgFire >= STAR_3_MIN_FIRE_AVERAGE && cascadeX3Count >= STAR_3_MIN_CASCADE_X3) stars = 3;

            return stars;
        }
    }
}
