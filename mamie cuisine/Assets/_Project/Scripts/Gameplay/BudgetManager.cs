using UnityEngine;
using MamieCuisine.Core;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Manages the Market phase budget as a move counter (Sprint 19).
    /// Each valid swap consumes 1 move. Invalid swaps (bounce back) are free.
    /// Cascades are free (incentivizes combos).
    /// Market ends when moves reach 0.
    /// Implements IGamePressure for cross-stage pressure abstraction.
    /// </summary>
    public class BudgetManager : IGamePressure
    {
        private int _remainingMoves;
        private int _maxMoves;

        /// <summary>
        /// Fired when the move count changes.
        /// Parameters: (remainingMoves, maxMoves)
        /// </summary>
        public System.Action<float, float> OnBudgetChanged;

        /// <summary>
        /// Fired when all moves are exhausted.
        /// Market should end immediately.
        /// </summary>
        public System.Action OnBudgetDepleted;

        /// <summary>
        /// Returns the remaining moves.
        /// </summary>
        public float CurrentBudget => _remainingMoves;

        /// <summary>
        /// Returns the starting move count.
        /// </summary>
        public float MaxBudget => _maxMoves;

        /// <summary>
        /// Returns true if the countdown is active (always true while market is active).
        /// Kept for API compatibility.
        /// </summary>
        public bool IsRunning { get; private set; }

        /// <summary>
        /// Returns true if all moves are used up.
        /// </summary>
        public bool IsDepleted => _remainingMoves <= 0;

        /// <summary>
        /// Initializes the budget with the starting number of moves.
        /// </summary>
        public void Initialize(float startingMoves)
        {
            _maxMoves = Mathf.RoundToInt(startingMoves);
            _remainingMoves = _maxMoves;
            IsRunning = false;

            OnBudgetChanged?.Invoke(_remainingMoves, _maxMoves);
        }

        /// <summary>
        /// Marks the budget as active. Kept for API compatibility with MarketGameManager.
        /// </summary>
        public void StartCountdown()
        {
            IsRunning = true;
            Debug.Log($"[BudgetManager] Move budget started. Moves: {_remainingMoves}");
        }

        /// <summary>Pauses the budget (no-op for move-based, kept for API compat).</summary>
        public void PauseCountdown() { IsRunning = false; }

        /// <summary>Resumes the budget (no-op for move-based, kept for API compat).</summary>
        public void ResumeCountdown() { IsRunning = true; }

        /// <summary>Stops the budget permanently (market ended).</summary>
        public void StopCountdown()
        {
            IsRunning = false;
            Debug.Log("[BudgetManager] Move budget stopped");
        }

        /// <summary>
        /// No-op for move-based budget. Time-based countdown is removed.
        /// Kept so MarketGameManager.Update() doesn't need changes.
        /// </summary>
        public void UpdateCountdown(float deltaTime)
        {
            // Move-based: no time drain. Moves are consumed via ConsumeMove().
        }

        /// <summary>
        /// Consumes one move after a valid swap. Fires events and checks depletion.
        /// </summary>
        public void ConsumeMove()
        {
            if (IsDepleted || !IsRunning) return;

            _remainingMoves--;
            OnBudgetChanged?.Invoke(_remainingMoves, _maxMoves);

            Debug.Log($"[BudgetManager] Move consumed. Remaining: {_remainingMoves}/{_maxMoves}");

            if (IsDepleted)
            {
                IsRunning = false;
                Debug.Log("[BudgetManager] Moves exhausted! Market ends.");
                OnBudgetDepleted?.Invoke();
            }
        }

        /// <summary>
        /// No-op for move-based budget. Cascade bonuses are removed.
        /// Kept for API compatibility.
        /// </summary>
        public void AddCascadeBonus(int cascadeMultiplier)
        {
            // Move-based: cascades are free, no bonus needed.
        }

        /// <summary>
        /// Adds extra moves (for power-ups like Pousse-Pousse).
        /// </summary>
        public void AddTime(float moves)
        {
            if (moves <= 0) return;

            int extraMoves = Mathf.RoundToInt(moves);
            _remainingMoves += extraMoves;

            // Cap at max
            if (_remainingMoves > _maxMoves)
                _remainingMoves = _maxMoves;

            Debug.Log($"[BudgetManager] Bonus moves: +{extraMoves}. Remaining: {_remainingMoves}");
            OnBudgetChanged?.Invoke(_remainingMoves, _maxMoves);
        }

        /// <summary>
        /// Returns the remaining moves as an integer.
        /// </summary>
        public int GetBudgetInt()
        {
            return _remainingMoves;
        }

        /// <summary>
        /// Returns the move budget completion percentage (0-1).
        /// </summary>
        public float GetBudgetPercent()
        {
            if (_maxMoves <= 0) return 0f;
            return (float)_remainingMoves / _maxMoves;
        }

        /// <summary>
        /// Returns a summary string for debugging.
        /// </summary>
        public string GetSummary()
        {
            return $"Moves: {_remainingMoves}/{_maxMoves} ({(GetBudgetPercent() * 100f):F1}%)";
        }

        #region IGamePressure

        // Pressure = how close to depletion (inverted: 0 = full moves, 1 = no moves)
        float IGamePressure.NormalizedLevel => _maxMoves > 0 ? 1f - ((float)_remainingMoves / _maxMoves) : 1f;

        bool IGamePressure.IsGameOver => IsDepleted;

        // Move-based: matches don't affect move count (cascades are free)
        void IGamePressure.OnMatchOccurred(int matchCount, int cascadeDepth) { }

        // Move-based: no time-based drain
        void IGamePressure.Tick(float deltaTime) { }

        #endregion
    }
}
