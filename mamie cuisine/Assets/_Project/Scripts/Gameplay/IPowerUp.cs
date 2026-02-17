using UnityEngine;
using MamieCuisine.Data;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Interface for all purchasable power-ups.
    /// Power-ups are either passive (applied once at stage start) or active (player-triggered).
    /// Passive power-ups have IsPassive=true and apply their effect via Apply().
    /// Active power-ups have IsPassive=false and are triggered via Activate().
    /// Targeting power-ups require tile selection before activation (e.g. Pilon, Main de Mamie).
    /// </summary>
    public interface IPowerUp
    {
        /// <summary>The power-up type enum value.</summary>
        PowerUpType PowerUpType { get; }

        /// <summary>Localized display name (e.g. "Pousse-pousse").</summary>
        string DisplayName { get; }

        /// <summary>True if the effect is applied automatically at stage start.</summary>
        bool IsPassive { get; }

        /// <summary>Remaining activations for active power-ups. 0 for passive.</summary>
        int RemainingUses { get; }

        /// <summary>True if this power-up requires tile selection on the grid before activation.</summary>
        bool RequiresTargeting { get; }

        /// <summary>Number of tiles the player must select (1 for Pilon, 2 for Main de Mamie). 0 if no targeting.</summary>
        int TargetCount { get; }

        /// <summary>
        /// Applies the passive effect at stage start.
        /// Called once when the stage begins. No-op for active power-ups.
        /// </summary>
        /// <param name="context">Shared context with references to game systems.</param>
        void Apply(PowerUpContext context);

        /// <summary>
        /// Activates the power-up (player-triggered, no targeting).
        /// Returns false if the power-up is passive or has no remaining uses.
        /// </summary>
        /// <param name="context">Shared context with references to game systems.</param>
        /// <returns>True if activation succeeded.</returns>
        bool Activate(PowerUpContext context);

        /// <summary>
        /// Activates the power-up with player-selected target positions.
        /// Only called for power-ups with RequiresTargeting=true.
        /// Returns false if targets are invalid or no remaining uses.
        /// </summary>
        /// <param name="context">Shared context with references to game systems.</param>
        /// <param name="targets">Grid positions selected by the player.</param>
        /// <returns>True if activation succeeded.</returns>
        bool ActivateWithTargets(PowerUpContext context, Vector2Int[] targets);

        /// <summary>
        /// Called when the current stage ends. Allows cleanup of temporary state.
        /// </summary>
        void OnStageEnd();
    }
}
