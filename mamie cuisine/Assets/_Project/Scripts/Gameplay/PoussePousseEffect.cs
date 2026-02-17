using UnityEngine;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Pousse-Pousse power-up: adds bonus seconds to the market budget.
    /// Passive effect applied at market stage start.
    /// Cost: 30 cauris. Effect: +5 seconds budget.
    /// </summary>
    public class PoussePousseEffect : IPowerUp
    {
        public PowerUpType PowerUpType => PowerUpType.PoussePousse;
        public string DisplayName => PowerUpTypeHelper.GetDisplayName(PowerUpType.PoussePousse);
        public bool IsPassive => true;
        public int RemainingUses => 0;
        public bool RequiresTargeting => false;
        public int TargetCount => 0;

        /// <summary>
        /// Adds POUSSE_POUSSE_BONUS_SECONDS (5) to the market budget timer.
        /// </summary>
        public void Apply(PowerUpContext context)
        {
            if (context.BudgetManager == null)
            {
                Debug.LogWarning("[PoussePousseEffect] BudgetManager is null, cannot apply.");
                return;
            }

            context.BudgetManager.AddTime(GameConstants.POUSSE_POUSSE_BONUS_SECONDS);
            Debug.Log($"[PoussePousseEffect] Applied: +{GameConstants.POUSSE_POUSSE_BONUS_SECONDS}s budget");
        }

        /// <summary>
        /// Passive power-up: cannot be activated manually.
        /// </summary>
        public bool Activate(PowerUpContext context)
        {
            return false;
        }

        public bool ActivateWithTargets(PowerUpContext context, Vector2Int[] targets)
        {
            return false;
        }

        public void OnStageEnd()
        {
            // No cleanup needed
        }
    }
}
