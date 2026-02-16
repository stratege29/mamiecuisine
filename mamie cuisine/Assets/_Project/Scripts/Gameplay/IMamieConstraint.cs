using MamieCuisine.Data;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Interface for Mamie challenge constraints.
    /// Each constraint modifies the kitchen gameplay in a unique way,
    /// adding difficulty or special rules to the Mamie boss challenge.
    ///
    /// Lifecycle:
    ///   1. Apply() is called once before the challenge starts
    ///   2. Validate() is called each frame during the challenge
    ///   3. OnChallengeEnd() is called when the challenge finishes (win or lose)
    /// </summary>
    public interface IMamieConstraint
    {
        /// <summary>The constraint type identifier from the MamieConstraintType enum.</summary>
        MamieConstraintType ConstraintType { get; }

        /// <summary>Display name for UI (e.g., "Sans Maggi !", "Vite vite !").</summary>
        string DisplayName { get; }

        /// <summary>
        /// Called once to apply the constraint before the challenge starts.
        /// Can modify grid, fire gauge, or other game parameters via the context.
        /// </summary>
        /// <param name="context">Shared context holding references to game systems.</param>
        void Apply(MamieChallengeContext context);

        /// <summary>
        /// Called each frame to validate ongoing constraint conditions.
        /// Returns false if the constraint caused a failure (e.g., move limit exceeded).
        /// </summary>
        /// <param name="context">Shared context holding references to game systems.</param>
        /// <param name="deltaTime">Time elapsed since last frame.</param>
        /// <returns>True if the constraint is still satisfied, false if failed.</returns>
        bool Validate(MamieChallengeContext context, float deltaTime);

        /// <summary>
        /// Called when the challenge ends (win or lose). Cleanup any modified state.
        /// </summary>
        void OnChallengeEnd();
    }
}
