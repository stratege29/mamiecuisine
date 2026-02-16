using MamieCuisine.Data;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Interface for all purchasable power-ups.
    /// Power-ups are either passive (applied once at stage start) or active (player-triggered).
    /// Passive power-ups have IsPassive=true and apply their effect via Apply().
    /// Active power-ups have IsPassive=false and are triggered via Activate().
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

        /// <summary>
        /// Applies the passive effect at stage start.
        /// Called once when the stage begins. No-op for active power-ups.
        /// </summary>
        /// <param name="context">Shared context with references to game systems.</param>
        void Apply(PowerUpContext context);

        /// <summary>
        /// Activates the power-up (player-triggered).
        /// Returns false if the power-up is passive or has no remaining uses.
        /// </summary>
        /// <param name="context">Shared context with references to game systems.</param>
        /// <returns>True if activation succeeded.</returns>
        bool Activate(PowerUpContext context);

        /// <summary>
        /// Called when the current stage ends. Allows cleanup of temporary state.
        /// </summary>
        void OnStageEnd();
    }
}
