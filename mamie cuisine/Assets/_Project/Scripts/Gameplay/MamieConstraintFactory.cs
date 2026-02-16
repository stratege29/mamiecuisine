using MamieCuisine.Data;
using UnityEngine;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Factory for creating IMamieConstraint instances from MamieConstraintType enum values.
    /// Returns null for None, which means no constraint is applied.
    /// </summary>
    public static class MamieConstraintFactory
    {
        /// <summary>
        /// Creates the appropriate constraint implementation for the given type.
        /// Returns null if the type is None (no constraint).
        /// </summary>
        /// <param name="type">The constraint type from the level config.</param>
        /// <returns>An IMamieConstraint instance, or null for None.</returns>
        public static IMamieConstraint Create(MamieConstraintType type)
        {
            return type switch
            {
                MamieConstraintType.SansMaggi => new SansMaggiConstraint(),
                MamieConstraintType.ViteVite => new ViteViteConstraint(),
                MamieConstraintType.AvecLesRestes => new AvecLesRestesConstraint(),
                MamieConstraintType.PlatVIP => new PlatVIPConstraint(),
                MamieConstraintType.CommandeSpeciale => new CommandeSpecialeConstraint(),
                MamieConstraintType.GoutParfait => new GoutParfaitConstraint(),
                MamieConstraintType.None => null,
                _ => LogAndReturnNull(type)
            };
        }

        private static IMamieConstraint LogAndReturnNull(MamieConstraintType type)
        {
            Debug.LogWarning($"[MamieConstraintFactory] Unknown constraint type: {type}. No constraint applied.");
            return null;
        }
    }
}
