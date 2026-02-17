using UnityEngine;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Allume-Feu power-up: starts the kitchen fire gauge in the "Good" zone.
    /// Passive effect applied at kitchen stage start.
    /// Cost: 30 cauris. Effect: fire starts at 66 (Good zone) instead of 50 (Ok zone).
    /// </summary>
    public class AllumeFeuEffect : IPowerUp
    {
        public PowerUpType PowerUpType => PowerUpType.AllumeFeu;
        public string DisplayName => PowerUpTypeHelper.GetDisplayName(PowerUpType.AllumeFeu);
        public bool IsPassive => true;
        public int RemainingUses => 0;
        public bool RequiresTargeting => false;
        public int TargetCount => 0;

        /// <summary>
        /// Initializes the fire gauge to ALLUME_FEU_START_VALUE (66),
        /// placing it in the Good zone for a 2x score multiplier at start.
        /// </summary>
        public void Apply(PowerUpContext context)
        {
            if (context.FireGauge == null)
            {
                Debug.LogWarning("[AllumeFeuEffect] FireGaugeManager is null, cannot apply.");
                return;
            }

            context.FireGauge.Initialize(GameConstants.ALLUME_FEU_START_VALUE);
            Debug.Log($"[AllumeFeuEffect] Applied: fire starts at {GameConstants.ALLUME_FEU_START_VALUE} (Good zone)");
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
