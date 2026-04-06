using System;
using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    public class OeilDeMamieEffect : IPowerUp
    {
        private int _remainingUses = 1;
        private bool _isActive;
        private int _remainingTurns;
        private PowerUpContext _context;
        private Action<GameEvents.SwapCompletedEvent> _swapHandler;

        private static Vector2Int[] _lastHighlightPositions;

        public static Vector2Int[] GetLastHighlightPositions() => _lastHighlightPositions;

        public PowerUpType PowerUpType => PowerUpType.OeilDeMamie;
        public string DisplayName => PowerUpTypeHelper.GetDisplayName(PowerUpType.OeilDeMamie);
        public PowerUpRarity Rarity => PowerUpRarity.Common;
        public int RemainingUses => _remainingUses;
        public bool RequiresTargeting => false;
        public int TargetCount => 0;
        public float Duration => 0f;
        public bool IsTimedEffect => false;
        public bool IsActive => _isActive;

        public bool Activate(PowerUpContext context)
        {
            if (_remainingUses <= 0)
            {
                Debug.Log("[OeilDeMamie] No remaining uses.");
                return false;
            }

            if (_isActive)
            {
                Debug.Log("[OeilDeMamie] Already active.");
                return false;
            }

            if (context.GridData == null)
            {
                Debug.LogWarning("[OeilDeMamie] GridData is null.");
                return false;
            }

            _context = context;
            var grid = context.GridData;
            var recipe = context.RecipeIngredients;

            // Find up to OEIL_HIGHLIGHT_COUNT best moves
            int highlightCount = GameConstants.OEIL_HIGHLIGHT_COUNT;
            var highlights = new List<Vector2Int>(highlightCount * 2);
            var usedPositions = new HashSet<int>();

            for (int i = 0; i < highlightCount; i++)
            {
                var move = FindBestMoveExcluding(grid, recipe, usedPositions);
                if (move.x < 0) break;

                var posA = new Vector2Int(move.x, move.y);
                var posB = new Vector2Int(move.z, move.w);
                highlights.Add(posA);
                highlights.Add(posB);

                // Mark these positions so the next search skips them
                usedPositions.Add(move.x * grid.Rows + move.y);
                usedPositions.Add(move.z * grid.Rows + move.w);
            }

            if (highlights.Count == 0)
            {
                Debug.Log("[OeilDeMamie] No valid moves found on the grid.");
                return false;
            }

            _remainingUses--;
            _isActive = true;
            _remainingTurns = GameConstants.OEIL_TURN_DURATION;

            _lastHighlightPositions = highlights.ToArray();

            _swapHandler = OnSwapCompleted;
            GameEvents.Subscribe(_swapHandler);

            GameEvents.Publish(new GameEvents.PowerUpActivatedEvent
            {
                PowerUpType = "OeilDeMamie",
                Position = highlights[0],
                AffectedPositions = _lastHighlightPositions,
                IsMegaCombo = false
            });

            Debug.Log($"[OeilDeMamie] Highlighted {highlights.Count / 2} moves. Active for {_remainingTurns} swaps.");
            return true;
        }

        private void OnSwapCompleted(GameEvents.SwapCompletedEvent evt)
        {
            if (!_isActive) return;

            _remainingTurns--;

            if (_remainingTurns <= 0)
            {
                Deactivate();
            }
        }

        public bool ActivateWithTargets(PowerUpContext context, Vector2Int[] targets)
        {
            return false;
        }

        public void Update(float deltaTime) { }

        public void Deactivate()
        {
            if (!_isActive) return;
            _isActive = false;

            if (_swapHandler != null)
            {
                GameEvents.Unsubscribe(_swapHandler);
                _swapHandler = null;
            }

            Debug.Log("[OeilDeMamie] Deactivated.");
        }

        public void OnStageEnd()
        {
            Deactivate();
            _remainingUses = 0;
        }

        private const int MAX_EVALUATIONS = 50;

        private static Vector4Int FindBestMoveExcluding(GridData grid, TileType[] recipeIngredients,
            HashSet<int> excludedPositions)
        {
            var bestMove = new Vector4Int(-1, -1, -1, -1);
            bool foundRecipeMatch = false;
            int bestScore = 0;
            int evalCount = 0;

            for (int col = 0; col < grid.Cols; col++)
            {
                for (int row = 0; row < grid.Rows; row++)
                {
                    int key = col * grid.Rows + row;
                    if (excludedPositions.Contains(key)) continue;
                    if (grid.GetCell(new Vector2Int(col, row)).IsEmpty) continue;

                    var pos = new Vector2Int(col, row);

                    if (col < grid.Cols - 1)
                    {
                        int rightKey = (col + 1) * grid.Rows + row;
                        if (!excludedPositions.Contains(rightKey)
                            && !grid.GetCell(new Vector2Int(col + 1, row)).IsEmpty)
                        {
                            var right = new Vector2Int(col + 1, row);
                            bool isRecipe = EvaluateSwap(grid, pos, right, recipeIngredients,
                                ref bestMove, ref foundRecipeMatch, ref bestScore);

                            if (++evalCount >= MAX_EVALUATIONS && foundRecipeMatch)
                                return bestMove;
                            if (isRecipe && bestScore >= 200) return bestMove;
                        }
                    }

                    if (row < grid.Rows - 1)
                    {
                        int downKey = col * grid.Rows + (row + 1);
                        if (!excludedPositions.Contains(downKey)
                            && !grid.GetCell(new Vector2Int(col, row + 1)).IsEmpty)
                        {
                            var down = new Vector2Int(col, row + 1);
                            bool isRecipe = EvaluateSwap(grid, pos, down, recipeIngredients,
                                ref bestMove, ref foundRecipeMatch, ref bestScore);

                            if (++evalCount >= MAX_EVALUATIONS && foundRecipeMatch)
                                return bestMove;
                            if (isRecipe && bestScore >= 200) return bestMove;
                        }
                    }
                }
            }

            return bestMove;
        }

        private static bool EvaluateSwap(GridData grid, Vector2Int posA, Vector2Int posB,
            TileType[] recipeIngredients, ref Vector4Int bestMove, ref bool foundRecipeMatch, ref int bestScore)
        {
            bool isKitchenMode = recipeIngredients != null && recipeIngredients.Length >= 3;

            if (!isKitchenMode)
            {
                bool wouldMatch = MatchDetector.WouldCreateMatch(grid, posA, posB);
                if (wouldMatch)
                {
                    grid.SwapTiles(posA, posB);
                    MatchDetector.MarkDirty(posA);
                    MatchDetector.MarkDirty(posB);
                    int matchScore;
                    try
                    {
                        var matches = MatchDetector.FindAllMatches(grid);
                        matchScore = matches.Count;
                    }
                    finally
                    {
                        grid.SwapTiles(posA, posB);
                        MatchDetector.MarkDirty(posA);
                        MatchDetector.MarkDirty(posB);
                    }

                    if (matchScore > bestScore)
                    {
                        bestMove = new Vector4Int(posA.x, posA.y, posB.x, posB.y);
                        foundRecipeMatch = true;
                        bestScore = matchScore;
                    }
                    return true;
                }
                return false;
            }

            grid.SwapTiles(posA, posB);
            bool isRecipeMatch = false;
            int score = 0;
            try
            {
                var recipeMatches = RecipeMatchDetector.FindRecipeMatches(grid, recipeIngredients);
                if (recipeMatches.Count > 0)
                {
                    isRecipeMatch = true;
                    score = 100 * recipeMatches.Count;
                }

                if (!isRecipeMatch)
                {
                    var fillerMatches = RecipeMatchDetector.FindFillerMatches(grid);
                    if (fillerMatches.Count > 0) score = fillerMatches.Count;
                }
            }
            finally
            {
                grid.SwapTiles(posA, posB);
            }

            if (isRecipeMatch)
            {
                if (!foundRecipeMatch || score > bestScore)
                {
                    bestMove = new Vector4Int(posA.x, posA.y, posB.x, posB.y);
                    foundRecipeMatch = true;
                    bestScore = score;
                }
                return true;
            }

            if (score > 0 && !foundRecipeMatch && score > bestScore)
            {
                bestMove = new Vector4Int(posA.x, posA.y, posB.x, posB.y);
                bestScore = score;
            }
            return false;
        }
    }

    public struct Vector4Int
    {
        public int x;
        public int y;
        public int z;
        public int w;

        public Vector4Int(int x, int y, int z, int w)
        {
            this.x = x;
            this.y = y;
            this.z = z;
            this.w = w;
        }
    }
}
