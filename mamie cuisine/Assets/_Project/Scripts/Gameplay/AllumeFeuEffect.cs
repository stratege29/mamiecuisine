using UnityEngine;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Allume-Feu power-up: boosts the kitchen fire gauge to the "Good" zone.
    /// Active power-up with 1 use. Player taps to activate.
    /// Cost: 30 cauris. Effect: fire set to 66 (Good zone, 2x multiplier).
    /// </summary>
    public class AllumeFeuEffect : IPowerUp
    {
        private int _remainingUses = 1;

        public PowerUpType PowerUpType => PowerUpType.AllumeFeu;
        public string DisplayName => PowerUpTypeHelper.GetDisplayName(PowerUpType.AllumeFeu);
        public bool IsPassive => false;
        public int RemainingUses => _remainingUses;
        public bool RequiresTargeting => false;
        public int TargetCount => 0;

        public void Apply(PowerUpContext context) { }

        public bool Activate(PowerUpContext context)
        {
            if (_remainingUses <= 0) return false;

            if (context.FireGauge == null)
            {
                Debug.LogWarning("[AllumeFeuEffect] FireGaugeManager is null, cannot apply.");
                return false;
            }

            context.FireGauge.Initialize(GameConstants.ALLUME_FEU_START_VALUE);
            _remainingUses--;
            Debug.Log($"[AllumeFeuEffect] Activated: fire set to {GameConstants.ALLUME_FEU_START_VALUE} (Good zone). Remaining: {_remainingUses}");
            return true;
        }

        public bool ActivateWithTargets(PowerUpContext context, Vector2Int[] targets) => false;
        public void OnStageEnd() { }
    }
}
