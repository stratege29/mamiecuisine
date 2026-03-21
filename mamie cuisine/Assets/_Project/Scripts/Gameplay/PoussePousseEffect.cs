using UnityEngine;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Pousse-Pousse power-up: adds bonus moves to the market budget.
    /// Active power-up with 1 use. Player taps to activate.
    /// Cost: 30 cauris. Effect: +5 moves.
    /// </summary>
    public class PoussePousseEffect : IPowerUp
    {
        private int _remainingUses = 1;

        public PowerUpType PowerUpType => PowerUpType.PoussePousse;
        public string DisplayName => PowerUpTypeHelper.GetDisplayName(PowerUpType.PoussePousse);
        public bool IsPassive => false;
        public int RemainingUses => _remainingUses;
        public bool RequiresTargeting => false;
        public int TargetCount => 0;

        public void Apply(PowerUpContext context) { }

        public bool Activate(PowerUpContext context)
        {
            if (_remainingUses <= 0) return false;

            if (context.BudgetManager == null)
            {
                Debug.LogWarning("[PoussePousseEffect] BudgetManager is null, cannot apply.");
                return false;
            }

            context.BudgetManager.AddTime(GameConstants.POUSSE_POUSSE_BONUS_SECONDS);
            _remainingUses--;
            Debug.Log($"[PoussePousseEffect] Activated: +{GameConstants.POUSSE_POUSSE_BONUS_SECONDS} moves. Remaining: {_remainingUses}");
            return true;
        }

        public bool ActivateWithTargets(PowerUpContext context, Vector2Int[] targets) => false;
        public void OnStageEnd() { }
    }
}
