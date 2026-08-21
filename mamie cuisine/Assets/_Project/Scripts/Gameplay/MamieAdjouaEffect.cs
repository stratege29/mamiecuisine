using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    public class MamieAdjouaEffect : IPowerUp
    {
        private const string InputLockOwner = "MamieAdjoua";

        private int _remainingUses = 1;
        private bool _isActive;
        private float _timer;
        private float _autoPlayTimer;
        private PowerUpContext _context;

        public PowerUpType PowerUpType => PowerUpType.MamieAdjoua;
        public string DisplayName => PowerUpTypeHelper.GetDisplayName(PowerUpType.MamieAdjoua);
        public PowerUpRarity Rarity => PowerUpRarity.Legendary;
        public int RemainingUses => _remainingUses;
        public bool RequiresTargeting => false;
        public int TargetCount => 0;
        public float Duration => GameConstants.MAMIE_ADJOUA_DURATION;
        public bool IsTimedEffect => true;
        public bool IsActive => _isActive;

        public bool Activate(PowerUpContext context)
        {
            if (_remainingUses <= 0)
            {
                Debug.Log("[MamieAdjoua] No remaining uses.");
                return false;
            }

            if (_isActive)
            {
                Debug.Log("[MamieAdjoua] Already active.");
                return false;
            }

            if (context.GridController == null || context.GridData == null)
            {
                Debug.LogWarning("[MamieAdjoua] GridController or GridData is null.");
                return false;
            }

            _context = context;
            _remainingUses--;
            _isActive = true;
            _timer = GameConstants.MAMIE_ADJOUA_DURATION;
            _autoPlayTimer = 0f;

            // Own token: pause/popup handlers releasing THEIR locks can no
            // longer hand control back to the player mid-auto-play.
            context.GridController.LockInput(InputLockOwner);

            GameEvents.Publish(new GameEvents.PowerUpActivatedEvent
            {
                PowerUpType = "MamieAdjoua",
                Position = Vector2Int.zero,
                AffectedPositions = System.Array.Empty<Vector2Int>(),
                IsMegaCombo = false
            });

            Debug.Log("[MamieAdjoua] Activated. Auto-play for " + GameConstants.MAMIE_ADJOUA_DURATION + "s.");
            return true;
        }

        public bool ActivateWithTargets(PowerUpContext context, Vector2Int[] targets)
        {
            return false;
        }

        public void Update(float deltaTime)
        {
            if (!_isActive) return;

            _timer -= deltaTime;
            if (_timer <= 0f)
            {
                Deactivate();
                return;
            }

            _autoPlayTimer -= deltaTime;
            if (_autoPlayTimer <= 0f)
            {
                _autoPlayTimer = GameConstants.MAMIE_ADJOUA_AUTO_PLAY_INTERVAL;
                ExecuteBestMove();
            }
        }

        private void ExecuteBestMove()
        {
            if (_context?.GridData == null || _context?.GridController == null) return;

            // Defer while a cascade/pause/popup holds the grid: swapping during
            // the WaitForSeconds gaps of a live cascade corrupted grid/view state
            // (ExecuteSwap only checks IsAnimating, which is false in those gaps).
            if (_context.GridController.IsInputLockedByOther(InputLockOwner)) return;
            if (_context.GridController.IsAnimating) return;

            var bestMove = FindBestMove(_context.GridData, _context.RecipeIngredients);
            if (bestMove.x < 0) return;

            var posA = new Vector2Int(bestMove.x, bestMove.y);
            var posB = new Vector2Int(bestMove.z, bestMove.w);

            _context.GridController.ExecuteSwap(posA, posB);
        }

        public void Deactivate()
        {
            if (!_isActive) return;
            _isActive = false;

            if (_context?.GridController != null)
            {
                _context.GridController.UnlockInput(InputLockOwner);
            }

            Debug.Log("[MamieAdjoua] Deactivated. Input lock released.");
        }

        public void OnStageEnd()
        {
            Deactivate();
            _remainingUses = 0;
        }

        private const int MAX_EVALUATIONS = 50;

        private static Vector4Int FindBestMove(GridData grid, TileType[] recipeIngredients)
        {
            var bestMove = new Vector4Int(-1, -1, -1, -1);
            bool foundRecipeMatch = false;
            int bestScore = 0;
            int evalCount = 0;

            for (int col = 0; col < grid.Cols; col++)
            {
                for (int row = 0; row < grid.Rows; row++)
                {
                    if (grid.GetCell(new Vector2Int(col, row)).IsEmpty) continue;

                    var pos = new Vector2Int(col, row);

                    if (col < grid.Cols - 1 && !grid.GetCell(new Vector2Int(col + 1, row)).IsEmpty)
                    {
                        var right = new Vector2Int(col + 1, row);
                        bool isRecipe = EvaluateSwap(grid, pos, right, recipeIngredients,
                            ref bestMove, ref foundRecipeMatch, ref bestScore);

                        if (++evalCount >= MAX_EVALUATIONS && foundRecipeMatch)
                            return bestMove;
                        if (isRecipe && bestScore >= 200) return bestMove;
                    }

                    if (row < grid.Rows - 1 && !grid.GetCell(new Vector2Int(col, row + 1)).IsEmpty)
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
}
