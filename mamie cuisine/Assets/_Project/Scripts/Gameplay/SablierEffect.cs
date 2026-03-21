using UnityEngine;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Sablier power-up: boosts the kitchen fire gauge.
    /// Active power-up with 1 use. Player taps to activate.
    /// Cost: 35 cauris. Effect: +15 fire gauge.
    /// </summary>
    public class SablierEffect : IPowerUp
    {
        private int _remainingUses = 1;

        public PowerUpType PowerUpType => PowerUpType.Sablier;
        public string DisplayName => PowerUpTypeHelper.GetDisplayName(PowerUpType.Sablier);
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
                Debug.LogWarning("[SablierEffect] FireGaugeManager is null, cannot apply.");
                return false;
            }

            context.FireGauge.AddBoost(GameConstants.SABLIER_FIRE_BOOST);
            _remainingUses--;
            Debug.Log($"[SablierEffect] Activated: +{GameConstants.SABLIER_FIRE_BOOST} fire. Remaining: {_remainingUses}");
            return true;
        }

        public bool ActivateWithTargets(PowerUpContext context, Vector2Int[] targets) => false;
        public void OnStageEnd() { }
    }
}
