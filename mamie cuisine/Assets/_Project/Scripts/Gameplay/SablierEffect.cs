using UnityEngine;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Sablier power-up: boosts the kitchen fire gauge at stage start.
    /// Passive effect applied at kitchen stage start.
    /// Cost: 35 cauris. Effect: +15 fire gauge at kitchen start.
    /// Similar to AllumeFeu but adds a boost instead of setting a fixed value.
    /// </summary>
    public class SablierEffect : IPowerUp
    {
        public PowerUpType PowerUpType => PowerUpType.Sablier;
        public string DisplayName => PowerUpTypeHelper.GetDisplayName(PowerUpType.Sablier);
        public bool IsPassive => true;
        public int RemainingUses => 0;
        public bool RequiresTargeting => false;
        public int TargetCount => 0;

        /// <summary>
        /// Boosts the fire gauge by SABLIER_FIRE_BOOST (15) at kitchen start.
        /// </summary>
        public void Apply(PowerUpContext context)
        {
            if (context.FireGauge == null)
            {
                Debug.LogWarning("[SablierEffect] FireGaugeManager is null, cannot apply.");
                return;
            }

            context.FireGauge.AddBoost(GameConstants.SABLIER_FIRE_BOOST);
            Debug.Log($"[SablierEffect] Applied: +{GameConstants.SABLIER_FIRE_BOOST} fire gauge");
        }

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
