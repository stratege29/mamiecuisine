using MamieCuisine.Data;
using MamieCuisine.Utils;
using UnityEngine;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// "Gout parfait" constraint.
    /// The player must keep the fire gauge in the "Good" or "Hot" zones
    /// for at least 80% of the challenge duration. If the quality ratio
    /// falls below MAMIE_GOUT_PARFAIT_THRESHOLD at the end, the challenge is lost.
    ///
    /// Apply: Nothing special to set up initially.
    /// Validate: Tracks time spent in "Good" or "Hot" zones each frame.
    ///           Does NOT fail during the challenge (only at the end).
    ///           Returns true always; the MamieChallengeManager should call
    ///           CheckQualityRatio() at the end to determine pass/fail.
    /// </summary>
    public class GoutParfaitConstraint : IMamieConstraint
    {
        // Cached zone names to avoid string comparison allocations
        private const string ZONE_GOOD = "Good";
        private const string ZONE_HOT = "Hot";

        public MamieConstraintType ConstraintType => MamieConstraintType.GoutParfait;

        public string DisplayName => "Gout parfait";

        public void Apply(MamieChallengeContext context)
        {
            // Reset tracking values on the context
            context.GreenZoneTime = 0f;
            context.ChallengeElapsedTime = 0f;

            Debug.Log($"[GoutParfaitConstraint] Quality tracking started. Target: {GameConstants.MAMIE_GOUT_PARFAIT_THRESHOLD * 100f}% in Good/Hot zones.");
        }

        public bool Validate(MamieChallengeContext context, float deltaTime)
        {
            if (context.FireGauge == null) return true;

            // Track time spent in Good or Hot zones
            string currentZone = context.FireGauge.CurrentZone;

            // Use reference equality first (string interning), fall back to value comparison
            if (currentZone == ZONE_GOOD || currentZone == ZONE_HOT)
            {
                context.GreenZoneTime += deltaTime;
            }

            // This constraint does not cause mid-challenge failure.
            // The quality ratio is checked at the end by MamieChallengeManager
            // calling CheckQualityRatio().
            return true;
        }

        public void OnChallengeEnd()
        {
            // No persistent state to clean up
        }

        /// <summary>
        /// Returns the current quality ratio (greenZoneTime / totalTime).
        /// Call this at any time to get a live reading for UI display.
        /// Returns 1.0 if no time has elapsed (avoid division by zero).
        /// </summary>
        /// <param name="context">The challenge context with tracking data.</param>
        /// <returns>Quality ratio between 0.0 and 1.0.</returns>
        public float GetQualityRatio(MamieChallengeContext context)
        {
            if (context.ChallengeElapsedTime <= 0f) return 1f;
            return context.GreenZoneTime / context.ChallengeElapsedTime;
        }

        /// <summary>
        /// Checks whether the quality ratio meets the threshold for passing.
        /// Should be called by MamieChallengeManager when the challenge ends
        /// (after all dishes are produced) to determine final pass/fail.
        /// </summary>
        /// <param name="context">The challenge context with tracking data.</param>
        /// <returns>True if the player maintained sufficient fire quality, false otherwise.</returns>
        public bool CheckQualityRatio(MamieChallengeContext context)
        {
            float ratio = GetQualityRatio(context);
            bool passed = ratio >= GameConstants.MAMIE_GOUT_PARFAIT_THRESHOLD;

            Debug.Log($"[GoutParfaitConstraint] Quality check: {ratio:P1} " +
                      $"(threshold: {GameConstants.MAMIE_GOUT_PARFAIT_THRESHOLD:P0}). " +
                      $"Result: {(passed ? "PASSED" : "FAILED")}.");

            return passed;
        }
    }
}
