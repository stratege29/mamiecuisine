using UnityEngine;
using MamieCuisine.Data;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Interface for all power-ups (unified: replaces both old IPowerUp and ILegendaryEffect).
    /// Power-ups can be instant (activate once) or timed (need Update each frame).
    /// Some require targeting (player taps a tile before activation).
    /// </summary>
    public interface IPowerUp
    {
        PowerUpType PowerUpType { get; }
        string DisplayName { get; }
        PowerUpRarity Rarity { get; }

        /// <summary>Remaining activations. 0 means depleted.</summary>
        int RemainingUses { get; }

        /// <summary>True if this power-up requires tile selection before activation.</summary>
        bool RequiresTargeting { get; }

        /// <summary>Number of tiles the player must select. 0 if no targeting.</summary>
        int TargetCount { get; }

        /// <summary>Duration in seconds for timed effects. 0 for instant.</summary>
        float Duration { get; }

        /// <summary>True if this is a timed effect (Duration > 0).</summary>
        bool IsTimedEffect { get; }

        /// <summary>True while a timed effect is actively running.</summary>
        bool IsActive { get; }

        /// <summary>
        /// Activates the power-up (no targeting).
        /// Returns false if depleted or requires targeting.
        /// </summary>
        bool Activate(PowerUpContext context);

        /// <summary>
        /// Activates the power-up with player-selected target positions.
        /// Only called for power-ups with RequiresTargeting=true.
        /// </summary>
        bool ActivateWithTargets(PowerUpContext context, Vector2Int[] targets);

        /// <summary>
        /// Called each frame for timed effects. No-op for instant effects.
        /// </summary>
        void Update(float deltaTime);

        /// <summary>
        /// Deactivates a timed effect and cleans up. Called on timer expiry or stage end.
        /// </summary>
        void Deactivate();

        /// <summary>
        /// Called when the current stage ends. Cleanup and reset.
        /// </summary>
        void OnStageEnd();
    }
}
