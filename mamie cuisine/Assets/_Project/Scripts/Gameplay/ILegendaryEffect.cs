using MamieCuisine.Data;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Interface for legendary ingredient effects.
    /// Legendary ingredients are rare consumables with powerful time-limited effects.
    ///
    /// Instant effects (Duration=0): Adjovan places a wildcard tile.
    /// Timed effects (Duration>0): Kankankan and Sel du Village have ongoing effects
    /// that need Update() called each frame and auto-deactivate when the timer expires.
    /// </summary>
    public interface ILegendaryEffect
    {
        /// <summary>The legendary ingredient type enum value.</summary>
        LegendaryIngredientType LegendaryType { get; }

        /// <summary>Localized display name (e.g. "Adjovan").</summary>
        string DisplayName { get; }

        /// <summary>Duration in seconds. 0 for instant effects.</summary>
        float Duration { get; }

        /// <summary>True while a timed effect is active.</summary>
        bool IsActive { get; }

        /// <summary>
        /// Activates the legendary effect. For instant effects, the full effect
        /// happens here. For timed effects, this starts the timer.
        /// </summary>
        /// <param name="context">Shared context with references to game systems.</param>
        void Activate(PowerUpContext context);

        /// <summary>
        /// Called each frame while the effect is active.
        /// Manages the countdown timer and any per-frame logic.
        /// </summary>
        /// <param name="deltaTime">Time elapsed since last frame.</param>
        void Update(float deltaTime);

        /// <summary>
        /// Deactivates the effect and resets any modified game state.
        /// Called automatically when the timer expires or when the stage ends.
        /// </summary>
        void Deactivate();
    }
}
