using UnityEngine;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Manages the Market phase budget (Cauris countdown).
    /// Budget decreases by 1 Cauri per second.
    /// Cascade bonuses add time:
    /// - x2 cascade: +2 seconds
    /// - x3 cascade: +4 seconds
    /// - x5+ cascade: +8 seconds
    ///
    /// Market ends when budget reaches 0.
    /// </summary>
    public class BudgetManager
    {
        private float _currentBudget;
        private float _maxBudget;
        private bool _isRunning;
        private float _timeSinceLastDeduction = 0f;

        private const float DEDUCTION_INTERVAL = 1f; // 1 second

        /// <summary>
        /// Fired when the budget changes.
        /// Parameters: (currentBudget, maxBudget)
        /// </summary>
        public System.Action<float, float> OnBudgetChanged;

        /// <summary>
        /// Fired when time is added from cascade bonus.
        /// Parameters: (bonusSeconds, cascadeMultiplier)
        /// </summary>
        public System.Action<int, int> OnTimeBonus;

        /// <summary>
        /// Fired when budget reaches 0.
        /// Market should end immediately.
        /// </summary>
        public System.Action OnBudgetDepleted;

        /// <summary>
        /// Returns the current budget (can be fractional during countdown).
        /// </summary>
        public float CurrentBudget => _currentBudget;

        /// <summary>
        /// Returns the starting budget for this market session.
        /// </summary>
        public float MaxBudget => _maxBudget;

        /// <summary>
        /// Returns true if the countdown is active.
        /// </summary>
        public bool IsRunning => _isRunning;

        /// <summary>
        /// Returns true if budget has reached 0.
        /// </summary>
        public bool IsDepleted => _currentBudget <= 0f;

        /// <summary>
        /// Initializes the budget with the starting amount (in Cauris).
        /// </summary>
        public void Initialize(float startingBudget)
        {
            _maxBudget = startingBudget;
            _currentBudget = startingBudget;
            _isRunning = false;
            _timeSinceLastDeduction = 0f;

            OnBudgetChanged?.Invoke(_currentBudget, _maxBudget);
        }

        /// <summary>
        /// Starts the countdown timer.
        /// </summary>
        public void StartCountdown()
        {
            if (_isRunning) return;

            _isRunning = true;
            _timeSinceLastDeduction = 0f;

            Debug.Log($"[BudgetManager] Countdown started. Budget: {_currentBudget} Cauris");
        }

        /// <summary>
        /// Pauses the countdown timer.
        /// </summary>
        public void PauseCountdown()
        {
            _isRunning = false;
            Debug.Log("[BudgetManager] Countdown paused");
        }

        /// <summary>
        /// Resumes the countdown timer.
        /// </summary>
        public void ResumeCountdown()
        {
            if (_isRunning) return;
            _isRunning = true;
            Debug.Log("[BudgetManager] Countdown resumed");
        }

        /// <summary>
        /// Stops the countdown permanently (market ended).
        /// </summary>
        public void StopCountdown()
        {
            _isRunning = false;
            Debug.Log("[BudgetManager] Countdown stopped");
        }

        /// <summary>
        /// Updates the budget countdown. Should be called every frame from Update().
        /// </summary>
        public void UpdateCountdown(float deltaTime)
        {
            if (!_isRunning || IsDepleted) return;

            _timeSinceLastDeduction += deltaTime;

            // Deduct 1 Cauri per second
            while (_timeSinceLastDeduction >= DEDUCTION_INTERVAL)
            {
                _timeSinceLastDeduction -= DEDUCTION_INTERVAL;
                DeductBudget(1f);

                if (IsDepleted)
                {
                    _isRunning = false;
                    Debug.Log("[BudgetManager] Budget depleted! Market ends.");
                    OnBudgetDepleted?.Invoke();
                    break;
                }
            }
        }

        /// <summary>
        /// Deducts a specific amount from the budget.
        /// </summary>
        private void DeductBudget(float amount)
        {
            _currentBudget = Mathf.Max(0f, _currentBudget - amount);
            OnBudgetChanged?.Invoke(_currentBudget, _maxBudget);
        }

        /// <summary>
        /// Adds time bonus from a cascade.
        /// Called by CascadeController when cascades complete.
        /// </summary>
        public void AddCascadeBonus(int cascadeMultiplier)
        {
            if (cascadeMultiplier <= 1) return; // No bonus for x1 (initial match)

            int bonusSeconds = CascadeController.GetTimeBonusForCascade(cascadeMultiplier);

            if (bonusSeconds > 0)
            {
                _currentBudget += bonusSeconds;

                // Cap at max budget
                if (_currentBudget > _maxBudget)
                    _currentBudget = _maxBudget;

                Debug.Log($"[BudgetManager] Cascade x{cascadeMultiplier} bonus: +{bonusSeconds}s. New budget: {_currentBudget}");

                OnBudgetChanged?.Invoke(_currentBudget, _maxBudget);
                OnTimeBonus?.Invoke(bonusSeconds, cascadeMultiplier);
            }
        }

        /// <summary>
        /// Adds a custom amount of time (for power-ups or Mamie bonuses).
        /// </summary>
        public void AddTime(float seconds)
        {
            if (seconds <= 0) return;

            _currentBudget += seconds;

            // Cap at max budget
            if (_currentBudget > _maxBudget)
                _currentBudget = _maxBudget;

            Debug.Log($"[BudgetManager] Time bonus: +{seconds}s. New budget: {_currentBudget}");
            OnBudgetChanged?.Invoke(_currentBudget, _maxBudget);
        }

        /// <summary>
        /// Returns the budget as an integer (for display).
        /// </summary>
        public int GetBudgetInt()
        {
            return Mathf.CeilToInt(_currentBudget);
        }

        /// <summary>
        /// Returns the budget completion percentage (0-1).
        /// </summary>
        public float GetBudgetPercent()
        {
            if (_maxBudget <= 0) return 0f;
            return _currentBudget / _maxBudget;
        }

        /// <summary>
        /// Returns a summary string for debugging.
        /// </summary>
        public string GetSummary()
        {
            return $"Budget: {GetBudgetInt()}/{Mathf.FloorToInt(_maxBudget)} Cauris ({(GetBudgetPercent() * 100f):F1}%)";
        }
    }
}
