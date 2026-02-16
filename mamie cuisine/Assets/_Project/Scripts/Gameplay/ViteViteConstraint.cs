using MamieCuisine.Data;
using MamieCuisine.Utils;
using UnityEngine;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// "Vite vite !" constraint.
    /// Doubles the fire gauge decay speed, making the fire go out faster.
    /// The player must match more frequently to keep the fire alive.
    ///
    /// Apply: Sets FireGaugeManager.DecayMultiplier to MAMIE_VITE_VITE_FIRE_MULTIPLIER (2x).
    /// Validate: Always returns true (fire gauge handles its own extinction and game over).
    /// </summary>
    public class ViteViteConstraint : IMamieConstraint
    {
        private float _previousDecayMultiplier;

        public MamieConstraintType ConstraintType => MamieConstraintType.ViteVite;

        public string DisplayName => "Vite vite !";

        public void Apply(MamieChallengeContext context)
        {
            if (context.FireGauge == null)
            {
                Debug.LogError("[ViteViteConstraint] FireGauge is null, cannot apply decay multiplier.");
                return;
            }

            // Store the previous multiplier so we can restore it on cleanup
            _previousDecayMultiplier = context.FireGauge.DecayMultiplier;

            context.FireGauge.DecayMultiplier = GameConstants.MAMIE_VITE_VITE_FIRE_MULTIPLIER;

            Debug.Log($"[ViteViteConstraint] Fire decay multiplier set to {GameConstants.MAMIE_VITE_VITE_FIRE_MULTIPLIER}x (was {_previousDecayMultiplier}x).");
        }

        public bool Validate(MamieChallengeContext context, float deltaTime)
        {
            // Fire gauge manages its own extinction logic; no additional check needed
            return true;
        }

        public void OnChallengeEnd()
        {
            // Decay multiplier cleanup is handled by the challenge manager
            // resetting the fire gauge for the next stage
            _previousDecayMultiplier = 0f;
        }
    }
}
